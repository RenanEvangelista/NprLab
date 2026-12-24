using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Scripting;
using Debug = UnityEngine.Debug;

namespace NprLab.Combat
{
    /// <summary>The fixed 60 s of the measurement: what the player does at each instant. It never looks at the fight, so every run gets the same commands.</summary>
    public static class FightPath
    {
        public const float Duration = 60f;

        static readonly Vector3 Left = Vector3.right, Right = Vector3.left, Front = Vector3.forward, Back = Vector3.back;      // on the screen: the camera looks toward -z

        struct Beat { public float From; public Vector3 Move; public float Click, Dodge, YawFrom, YawTo, Pitch; }

        static Beat At(float from, Vector3 move, float click = 0f, float dodge = 0f, float yaw = 200f, float yawTo = -1f, float pitch = 9f) =>
            new Beat { From = from, Move = move.normalized, Click = click, Dodge = dodge, YawFrom = yaw, YawTo = yawTo < 0f ? yaw : yawTo, Pitch = pitch };

        // Click and Dodge are intervals in seconds; 0 is never. Clicks every 0.1 s take each cancel at the first instant, through the buffer.
        static readonly Beat[] beats =
        {
            At(0f, Left), At(0.8f, Front), At(1.4f, Right, dodge: 0.6f), At(2.6f, Vector3.zero),
            At(3f, Vector3.zero, click: 0.1f),                                                               // standing combos
            At(8f, Left, click: 0.4f), At(10f, Front + Left, click: 0.7f), At(12f, Right, click: 0.4f),       // moving combos
            At(14f, Vector3.zero, click: 0.1f, yaw: 200f, yawTo: 145f), At(16f, Vector3.zero, click: 0.1f, yaw: 145f, yawTo: 245f, pitch: 20f),
            At(20f, Vector3.zero, click: 0.1f, yaw: 245f, yawTo: 200f, pitch: 2f),
            At(23f, Left + Front), At(25f, Vector3.zero, yaw: 200f, yawTo: 245f), At(26f, Vector3.zero, yaw: 245f, yawTo: 145f), At(28f, Back, yaw: 145f, yawTo: 200f),      // the corners
            At(30f, Vector3.zero, click: 0.25f, dodge: 1f), At(33f, Right + Back), At(36f, Vector3.zero, yaw: 200f, yawTo: 245f), At(37f, Vector3.zero, yaw: 245f, yawTo: 145f),
            At(39f, Front, yaw: 145f, yawTo: 200f), At(41f, Vector3.zero, click: 0.1f),
            At(44f, Left, click: 0.35f, dodge: 1.3f), At(47f, Back, click: 0.35f, dodge: 1.3f), At(50f, Right, click: 0.35f, dodge: 1.3f),
            At(53f, Vector3.zero, click: 0.1f, yaw: 200f, yawTo: 230f), At(57f, Front + Right, click: 0.3f, dodge: 0.9f, yaw: 230f, yawTo: 170f)
        };

        /// <summary>Commands between two instants of the path, and the camera angles at the end.</summary>
        public static FightInput Commands(float was, float now, out float yaw, out float pitch)
        {
            int i = beats.Length - 1;
            while (i > 0 && now < beats[i].From) i--;
            ref readonly var b = ref beats[i];
            float end = i + 1 < beats.Length ? beats[i + 1].From : Duration, since = now - b.From, before = was - b.From;
            yaw = Mathf.Lerp(b.YawFrom, b.YawTo, since / (end - b.From)); pitch = b.Pitch;
            return new FightInput { Move = b.Move, AttackDown = Crossed(b.Click, before, since), DodgeDown = Crossed(b.Dodge, before, since) };
        }

        static bool Crossed(float every, float before, float now) => every > 0f && Mathf.Floor(now / every) > (before < 0f ? 0f : Mathf.Floor(before / every));
    }

    /// <summary>
    /// Unattended measurement of the fight. Without -nprFight it does nothing.
    ///   NprLabLuta.exe -nprFight perf,alloc,response,framing -nprOut folder [-nprWarmup 600] [-nprRuns 3] [-nprSeconds 60] [-nprCap 0] [-nprCommands 200] [-nprNote text]
    /// </summary>
    [DefaultExecutionOrder(-100)]                                              // before the director; so LateUpdate marks the end of its Update
    public sealed class FightRunner : MonoBehaviour
    {
        [Serializable] sealed class Machine
        {
            public string gpu, api, cpu, os, unity, resolution, battery; public int systemMemoryMB, graphicsMemoryMB, frameCap; public bool developmentBuild; public float warmupSeconds;
        }
        [Serializable] sealed class Response
        {
            public int fps, commands, missed; public double frameMedianMs;
            public Distribution toFrameEndMs, toSubmitMs;                     // from the command to the end of the frame that shows the pose, and to the end of its drawing calls
            public Distribution attackToFrameEndMs, dodgeToFrameEndMs;
        }
        [Serializable] sealed class Allocation
        {
            public string counter; public bool counterWorks; public int frames, framesThatAllocated, collections;
            public double bytesPerFrame, maxBytesInAFrame, withoutHud, fightStopped, fightStoppedWithoutHud;
        }
        [Serializable] sealed class Cut { public float second, separation, yaw; public string who, border; public float outsidePercent, outsideWithoutScarfPercent; }
        [Serializable] sealed class Framing
        {
            public int samples, samplesUpTo4m; public double bothWholePercent, heroineWholePercent, enemyWholePercent;                // everything, up to 4 m: the criterion
            public double bothWholeWithoutScarfPercent, heroineWholeWithoutScarfPercent, enemyWholeWithoutScarfPercent;      // body, coat and weapon: tells the scarf apart
            public int mainHits, contactPoseSameFrame; public List<Cut> worst = new List<Cut>();
        }
        [Serializable] sealed class Report
        {
            public bool official; public string note; public Machine machine; public List<PerfRun> runs = new List<PerfRun>(); public List<Distribution> fightCpuMs = new List<Distribution>();
            public Allocation allocation; public List<Response> response = new List<Response>(); public Framing framing;
        }

        /// <summary>Plays FightPath, or one press at a time: a press that arrives after a read waits for the next one, as Unity's input does.</summary>
        sealed class Script : IFightCommands
        {
            public bool OnPath, Restart;
            public float Seconds;
            public FightInput Press;
            public long ReadAt, ArrivesAt;
            public FightCamera Rig;
            float pitch;

            public Vector2 Look { get; private set; }
            public bool DebugPanel => false;

            public void Begin(bool onPath) { OnPath = onPath; Seconds = 0f; ArrivesAt = long.MaxValue; Restart = true; }

            public FightInput Read(float cameraYawDeg)
            {
                ReadAt = Stopwatch.GetTimestamp();
                var s = Rig.settings;
                if (pitch == 0f) pitch = s.startPitch;
                float yaw = s.startYaw, wantedPitch = s.startPitch;
                var input = new FightInput();
                if (OnPath)
                {
                    float was = Seconds;
                    Seconds += Time.deltaTime;
                    input = FightPath.Commands(was % FightPath.Duration, Seconds % FightPath.Duration, out yaw, out wantedPitch);
                }
                else if (ReadAt >= ArrivesAt) { input = Press; ArrivesAt = long.MaxValue; }
                Look = new Vector2((yaw - cameraYawDeg) / s.yawPerMouseUnit, (pitch - wantedPitch) / s.pitchPerMouseUnit);
                pitch = wantedPitch;
                input.RestartDown = Restart; Restart = false;
                return input;
            }
        }

        public FightDirector director;
        public FightCamera rig;
        public FighterAnimator heroine;

        readonly Script script = new Script();
        readonly WaitForEndOfFrame endOfFrame = new WaitForEndOfFrame();
        readonly Report report = new Report();
        List<double> fightCpu;                                                // only when measuring
        bool timing;

        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }
        static float Number(string name, float fallback) =>
            float.TryParse(Arg(name, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : fallback;
        static string OutDir() { string d = Path.GetFullPath(Arg("-nprOut", "npr_fight")); Directory.CreateDirectory(d); return d; }
        static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

        void Awake()
        {
            string parts = Arg("-nprFight", "");
            if (parts == "") { enabled = false; return; }
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            QualitySettings.vSyncCount = 0;
            script.Rig = rig; fightCpu = new List<double>(65536);
            director.Commands = script;
            Application.logMessageReceived += OnLog;                          // an exception in the fight must not end as a good number
            StartCoroutine(Guard(Run(parts.Split(','))));
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        static void OnLog(string message, string stack, LogType type) { if (type == LogType.Exception) Application.Quit(1); }

        void LateUpdate() { if (timing) fightCpu.Add(Ms(Stopwatch.GetTimestamp() - script.ReadAt)); }

        /// <summary>A coroutine exception would otherwise leave the player open forever.</summary>
        static IEnumerator Guard(IEnumerator inner)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(inner);
            while (stack.Count > 0)
            {
                object next;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    next = stack.Peek().Current;
                }
                catch (Exception e) { Debug.LogException(e); Application.Quit(1); yield break; }
                if (next is IEnumerator nested) { stack.Push(nested); continue; }
                yield return next;
            }
            Application.Quit(0);
        }

        IEnumerator Run(string[] parts)
        {
            foreach (var p in parts) if (Array.IndexOf(new[] { "perf", "alloc", "response", "framing" }, p) < 0) throw new ArgumentException("-nprFight does not know " + p);
            float warmup = Number("-nprWarmup", 600), seconds = Number("-nprSeconds", 60);
            int runs = (int)Number("-nprRuns", 3), cap = (int)Number("-nprCap", 0);
            Application.targetFrameRate = cap > 0 ? cap : -1;
            for (int i = 0; i < 5; i++) yield return null;                     // the window takes its size

            report.machine = new Machine
            {
                gpu = SystemInfo.graphicsDeviceName, api = SystemInfo.graphicsDeviceType.ToString(), cpu = SystemInfo.processorType, os = SystemInfo.operatingSystem, unity = Application.unityVersion,
                resolution = $"{Screen.width}x{Screen.height}", battery = SystemInfo.batteryStatus.ToString(), systemMemoryMB = SystemInfo.systemMemorySize, graphicsMemoryMB = SystemInfo.graphicsMemorySize,
                developmentBuild = Debug.isDebugBuild, warmupSeconds = warmup, frameCap = cap
            };

            script.Begin(true);
            for (float t = 0; t < warmup; t += Time.unscaledDeltaTime) yield return null;
            if (Array.IndexOf(parts, "perf") >= 0) for (int r = 1; r <= runs; r++) yield return Perf(r, seconds);
            Mark("frame times");
            if (Array.IndexOf(parts, "alloc") >= 0) yield return Allocations(Mathf.Min(seconds / 3f, 20f));
            if (Array.IndexOf(parts, "response") >= 0) foreach (int fps in new[] { 30, 60 }) yield return Responses(fps, (int)Number("-nprCommands", 200));
            Mark("memory and response");
            Application.targetFrameRate = -1;
            if (Array.IndexOf(parts, "framing") >= 0) yield return Frame();
            Mark("framing");

            bool plugged = SystemInfo.batteryStatus != BatteryStatus.Discharging && report.machine.battery != BatteryStatus.Discharging.ToString();
            report.note = Arg("-nprNote", "");
            report.official = report.note == "" && plugged && warmup >= 600 && runs >= 3 && seconds >= 60 && cap == 0 && report.runs.Count > 0 && !Debug.isDebugBuild && report.machine.resolution == "1280x720";
            string dir = OutDir();
            File.WriteAllText(Path.Combine(dir, "metrics.json"), JsonUtility.ToJson(report, true));
            Debug.Log("NPR Lab wrote the fight metrics in " + dir);
        }

        // ---- frame times ----

        static void Mark(string part) => Debug.Log($"NPR Lab: {part} done at {Time.realtimeSinceStartup:0} s");

        IEnumerator Perf(int run, float seconds)
        {
            script.Begin(true); GC.Collect();
            yield return null; yield return null;
            fightCpu.Clear(); timing = true;
            using (var rec = new PerfRecorder())
            {
                for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) { rec.Sample(); yield return null; }
                timing = false;
                report.runs.Add(rec.Finish("Fight", run));
            }
            report.fightCpuMs.Add(Distribution.From(fightCpu));
        }

        // ---- memory: apart from the frame times, because the collector is off ----

        static object keep;

        IEnumerator Allocations(float seconds)
        {
            var a = report.allocation = new Allocation();
            using var counter = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            yield return null;
            // release players may lack the counter: ask for a known amount and see who notices
            var mode = GarbageCollector.GCMode;
            GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;         // a collection in between would hide the block
            long heap = GC.GetTotalMemory(false);
            keep = new byte[1 << 20];
            bool heapSees = GC.GetTotalMemory(false) - heap >= 1 << 20;
            yield return null;
            bool counterSees = counter.Valid && counter.LastValue >= 1 << 20;
            keep = null;
            a.counter = counterSees ? "GC Allocated In Frame" : "GC.GetTotalMemory, collector off"; a.counterWorks = counterSees || heapSees;

            FightHud hud = null;
            try
            {
                var one = new double[4];
                hud = director.GetComponent<FightHud>();
                for (int pass = 0; pass < 4; pass++)
                {
                    director.enabled = pass < 2; hud.enabled = pass % 2 == 0;     // the other passes tell what the HUD and the engine allocate, with the picture still being drawn
                    script.Begin(true);
                    GarbageCollector.GCMode = GarbageCollector.Mode.Enabled; GC.Collect(); GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;
                    for (int i = 0; i < 10; i++) yield return null;
                    int collections = GC.CollectionCount(0), frames = 0, dirty = 0;
                    long was = GC.GetTotalMemory(false), sum = 0, max = 0;
                    for (float t = 0; t < (pass == 0 ? seconds : seconds / 2f); t += Time.unscaledDeltaTime)
                    {
                        yield return null;
                        long now = GC.GetTotalMemory(false), bytes = counterSees ? counter.LastValue : Math.Max(0, now - was);
                        was = now; frames++; sum += bytes;
                        if (bytes > 0) dirty++;
                        if (bytes > max) max = bytes;
                    }
                    one[pass] = sum / (double)frames;
                    if (pass == 0) { a.frames = frames; a.framesThatAllocated = dirty; a.maxBytesInAFrame = max; a.collections = GC.CollectionCount(0) - collections; }
                }
                a.bytesPerFrame = one[0]; a.withoutHud = one[1]; a.fightStopped = one[2]; a.fightStoppedWithoutHud = one[3];
            }
            finally { director.enabled = true; if (hud != null) hud.enabled = true; GarbageCollector.GCMode = mode; }
        }

        // ---- from the command to the first new pose ----

        /// <summary>
        /// Commands arrive at random instants, as a player's do, and wait for the next read, as Unity's input does. Only commands that the rules accept at once count:
        /// a wait in the buffer is a rule of the ficha, not a delay. Keyboard, driver and screen are not included.
        /// </summary>
        IEnumerator Responses(int fps, int commands)
        {
            Application.targetFrameRate = fps;
            script.Begin(false);
            for (int i = 0; i < fps; i++) yield return null;
            var random = new System.Random(1);
            List<double> all = new List<double>(commands), submit = new List<double>(commands), attack = new List<double>(commands), dodge = new List<double>(commands), frames = new List<double>(commands * 40);
            int missed = 0;
            bool strike = false, started = false;
            void OnStarted(CombatEvent e) { if (e.Source == FighterId.Heroine && (strike ? IsLight(e.Action) : e.Action == ActionId.H_DODGE)) started = true; }
            director.Sim.ActionStarted += OnStarted;
            for (int n = 0; n < commands; n++)
            {
                strike = n % 2 == 0;
                int rest = random.Next(2, 2 + fps / 5);
                for (int i = 0; i < rest; i++) { yield return null; frames.Add(Time.unscaledDeltaTime * 1000.0); }
                for (int i = 0; i < fps * 2 && !Open(strike); i++) yield return null;

                // here the read of this frame is over; the command arrives somewhere in the next interval
                long arrives = script.ReadAt + (long)(random.NextDouble() * Stopwatch.Frequency / fps);
                int drawing = heroine.DrawingCount;
                bool shown = false;
                started = false;
                script.Press = new FightInput { AttackDown = strike, DodgeDown = !strike }; script.ArrivesAt = arrives;
                for (int i = 0; i < 10 && !shown; i++)
                {
                    yield return null;
                    if (!started) { drawing = heroine.DrawingCount; continue; }
                    yield return endOfFrame;
                    if (heroine.DrawingCount == drawing) continue;
                    shown = true;
                    double drawn = Ms(Stopwatch.GetTimestamp() - arrives);
                    yield return null;
                    double end = Ms(script.ReadAt - arrives);                 // the next frame begins: the pose had its whole frame
                    all.Add(end); submit.Add(drawn); (strike ? attack : dodge).Add(end);
                }
                if (!shown) missed++;
            }
            director.Sim.ActionStarted -= OnStarted;
            report.response.Add(new Response
            {
                fps = fps, commands = all.Count, missed = missed, frameMedianMs = Distribution.From(frames).median, toFrameEndMs = Distribution.From(all), toSubmitMs = Distribution.From(submit),
                attackToFrameEndMs = Distribution.From(attack), dodgeToFrameEndMs = Distribution.From(dodge)
            });
        }

        static bool IsLight(ActionId a) => a >= ActionId.H_LIGHT_1 && a <= ActionId.H_LIGHT_4;

        bool Open(bool strike)
        {
            if (!strike) return director.Sim.CanCancel(ActionId.H_DODGE);
            for (var a = ActionId.H_LIGHT_1; a <= ActionId.H_LIGHT_4; a++) if (director.Sim.CanCancel(a)) return true;
            return false;
        }

        // ---- both whole in the picture ----

        /// <summary>Limits in the picture, from 0 to 1.</summary>
        sealed class Box
        {
            public Vector2 Min, Max;
            public void Clear() { Min = Vector2.positiveInfinity; Max = Vector2.negativeInfinity; }
            public void Add(Vector2 min, Vector2 max) { Min = Vector2.Min(Min, min); Max = Vector2.Max(Max, max); }

            /// <summary>How far it goes out of the picture, in fractions of it; 0 when whole.</summary>
            public float Outside(out string border)
            {
                float left = -Min.x, right = Max.x - 1f, low = -Min.y, high = Max.y - 1f, most = Mathf.Max(Mathf.Max(left, right), Mathf.Max(low, high));
                border = most <= 0f ? "" : most == left ? "left" : most == right ? "right" : most == low ? "bottom" : "top";
                return Mathf.Clamp01(most);
            }
        }

        /// <summary>One figure: its skinned meshes in the pose of this frame, plus what hangs from the bones. Vertices, not bounds.</summary>
        sealed class Figure
        {
            public readonly Box All = new Box(), Body = new Box();             // Body is everything but the scarf
            readonly SkinnedMeshRenderer[] skins; readonly MeshFilter[] solids;
            readonly bool[][] scarf;
            readonly Mesh baked = new Mesh(); readonly List<Vector3> points = new List<Vector3>(32768);

            public Figure(Transform root)
            {
                skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(); solids = root.GetComponentsInChildren<MeshFilter>();
                // the mesh is not readable in a player, so its weights are unknown: pull the scarf bones away and see which vertices follow
                var chains = root.GetComponentsInChildren<Transform>().Where(t => IsScarf(t) && !IsScarf(t.parent)).ToArray();
                var before = skins.Select(Bake).ToArray();
                foreach (var t in chains) t.position += Vector3.up * 100f;
                var after = skins.Select(Bake).ToArray();
                foreach (var t in chains) t.position -= Vector3.up * 100f;
                scarf = before.Select((b, i) => b.Select((p, v) => Vector3.Distance(p, after[i][v]) > 10f).ToArray()).ToArray();
            }

            static bool IsScarf(Transform t) => t.name.StartsWith("scarf", StringComparison.OrdinalIgnoreCase);
            Vector3[] Bake(SkinnedMeshRenderer s) { s.BakeMesh(baked, true); return baked.vertices.Select(s.transform.TransformPoint).ToArray(); }

            public void Measure(Matrix4x4 worldToClip)
            {
                All.Clear(); Body.Clear();
                for (int i = 0; i < skins.Length; i++) { skins[i].BakeMesh(baked, true); baked.GetVertices(points); Grow(skins[i].transform.localToWorldMatrix, worldToClip, scarf[i]); }
                foreach (var f in solids) { f.sharedMesh.GetVertices(points); Grow(f.transform.localToWorldMatrix, worldToClip, null); }
            }

            void Grow(Matrix4x4 toWorld, Matrix4x4 worldToClip, bool[] loose)
            {
                for (int i = 0; i < points.Count; i++)
                {
                    var p = toWorld.MultiplyPoint3x4(points[i]);
                    if (p.y < 0f) continue;                                    // the leaning poses push the coat through the floor, where nobody sees it
                    var c = worldToClip * new Vector4(p.x, p.y, p.z, 1f);
                    bool behind = c.w <= 0.01f;                               // behind the lens
                    Vector2 at = behind ? default : new Vector2(c.x / c.w * 0.5f + 0.5f, c.y / c.w * 0.5f + 0.5f), min = behind ? -Vector2.one : at, max = behind ? Vector2.one * 2f : at;
                    All.Add(min, max);
                    if (loose == null || !loose[i]) Body.Add(min, max);
                }
            }
        }

        /// <summary>The frame on screen with the measured boxes, so the measurement itself can be checked by eye. Call at the end of a frame.</summary>
        static void Picture(string name, params Box[] boxes)
        {
            var full = ScreenCapture.CaptureScreenshotAsTexture();
            int w = full.width, h = full.height;
            var px = full.GetPixels32();
            for (int i = 0; i < boxes.Length; i++)
            {
                var color = i < 2 ? new Color32(255, 0, 200, 255) : new Color32(255, 160, 0, 255);
                int x0 = Mathf.Clamp((int)(boxes[i].Min.x * w), 0, w - 1), x1 = Mathf.Clamp((int)(boxes[i].Max.x * w), 0, w - 1), y0 = Mathf.Clamp((int)(boxes[i].Min.y * h), 0, h - 1), y1 = Mathf.Clamp((int)(boxes[i].Max.y * h), 0, h - 1);
                for (int x = x0; x <= x1; x++) px[y0 * w + x] = px[y1 * w + x] = color;
                for (int y = y0; y <= y1; y++) px[y * w + x0] = px[y * w + x1] = color;
            }
            var opaque = new Texture2D(w, h, TextureFormat.RGB24, false);     // the alpha is the plate slip, not opacity
            opaque.SetPixels32(px);
            File.WriteAllBytes(Path.Combine(OutDir(), name + ".png"), opaque.EncodeToPNG());
            Destroy(full); Destroy(opaque);
        }

        IEnumerator Frame()
        {
            const float Step = 1f / 60f; const int Every = 6;
            var r = report.framing = new Framing();
            Figure her = new Figure(director.heroineBody), him = new Figure(director.enemyBody);
            var boxes = new[] { her.All, her.Body, him.All, him.Body };
            var cuts = new List<Cut>();
            int both = 0, herAll = 0, himAll = 0, bothBodies = 0, herBody = 0, himBody = 0;
            bool hit = false; float worst = 0f;
            void OnHit(CombatEvent e) { if (e.Source == FighterId.Heroine && e.Hit == 1) hit = true; }
            director.Sim.HitLanded += OnHit;
            Time.captureDeltaTime = Step;                                      // same frames on any machine
            script.Begin(true);
            for (int f = 0; f < FightPath.Duration / Step; f++)
            {
                hit = false;
                yield return endOfFrame;
                if (hit) { r.mainHits++; if (heroine.ShowsContact) r.contactPoseSameFrame++; }
                if (f % Every != 0) continue;
                r.samples++;
                float apart = Vector3.Distance(director.Sim.Get(FighterId.Heroine).Position, director.Sim.Get(FighterId.Enemy).Position);
                if (apart > 4f) continue;
                r.samplesUpTo4m++;
                var clip = rig.view.projectionMatrix * rig.view.worldToCameraMatrix;
                her.Measure(clip); him.Measure(clip);
                float a = her.All.Outside(out string aBorder), b = him.All.Outside(out string bBorder), c = her.Body.Outside(out string cBorder), d = him.Body.Outside(out string dBorder);
                if (a <= 0f) herAll++;
                if (b <= 0f) himAll++;
                if (a <= 0f && b <= 0f) both++;
                if (c <= 0f) herBody++;
                if (d <= 0f) himBody++;
                if (c <= 0f && d <= 0f) bothBodies++;
                if (r.samplesUpTo4m % 100 == 50) Picture($"framing_check_{r.samplesUpTo4m}", boxes);
                if (a <= 0f && b <= 0f) continue;
                float body = Mathf.Max(c, d);
                bool hers = body > 0f ? c >= d : a >= b;
                cuts.Add(new Cut
                {
                    second = script.Seconds, separation = apart, yaw = rig.YawDeg, who = hers ? "heroine" : "enemy", border = body > 0f ? hers ? cBorder : dBorder : hers ? aBorder : bBorder,
                    outsidePercent = 100f * (hers ? a : b), outsideWithoutScarfPercent = 100f * body
                });
                if (body > worst) { worst = body; Picture("framing_worst", boxes); }
            }
            Time.captureDeltaTime = 0f;
            director.Sim.HitLanded -= OnHit;
            double Percent(int count) => 100.0 * count / Math.Max(1, r.samplesUpTo4m);
            r.bothWholePercent = Percent(both); r.heroineWholePercent = Percent(herAll); r.enemyWholePercent = Percent(himAll);
            r.bothWholeWithoutScarfPercent = Percent(bothBodies); r.heroineWholeWithoutScarfPercent = Percent(herBody); r.enemyWholeWithoutScarfPercent = Percent(himBody);
            r.worst = cuts.OrderByDescending(c => c.outsideWithoutScarfPercent).ThenByDescending(c => c.outsidePercent).Take(12).ToList();
        }
    }
}