using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Pictures of a scripted fight, for checking the scene: NprLabLuta.exe -nprFightShots folder
    /// Without the argument it does nothing. It measures nothing; the FightRunner will.
    /// Every frame of a played sequence, for a video at real speed: NprLabLuta.exe -nprFightVideo folder [-nprImpactOff] [-nprNoFrames] [-nprCombo]
    /// -nprCombo plays the other script: run, combo, dodge, half turn, a combo with him lost from view in the middle, and the dodge through him.
    /// -nprKit plays the routes of version 7: Base, Martelo, a held heavy, Mergulho, Subida and a launch without the dive. -nprFps 120 records more pictures per second.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class FightCapture : MonoBehaviour
    {
        sealed class Script : IFightCommands
        {
            public FightInput Next;
            public Vector2 NextLook;
            public Vector2 Keys;                                       // as WASD: relative to the camera
            public Vector2 Look { get; private set; }
            public bool DebugPanel { get; set; }
            public bool CameraImpact { get; set; } = true;

            public FightInput Read(float cameraYawDeg)
            {
                var now = Next;
                if (Keys != Vector2.zero) now.Move = FightCameraRig.Turn(cameraYawDeg) * Vector3.ClampMagnitude(new Vector3(Keys.x, 0f, Keys.y), 1f);
                Next = new FightInput { Move = Next.Move };                 // a press lasts one frame, a direction stays
                Look = NextLook; NextLook = Vector2.zero;
                return now;
            }
        }

        public FightDirector director;
        public FightCamera rig;
        public FightVfx vfx;

        readonly Script script = new Script();
        int fps = 60;
        string folder;

        void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-nprFightVideo");
            bool video = i >= 0;
            if (Array.IndexOf(args, "-nprVfxOff") >= 0) vfx.Visible = false;                    // also for the FightRunner, to compare the cost
            bool hits = !video && (i = Array.IndexOf(args, "-nprFightHits")) >= 0;
            bool model = !video && !hits && (i = Array.IndexOf(args, "-nprFightModel")) >= 0;
            bool look = !video && !hits && !model && (i = Array.IndexOf(args, "-nprFightLook")) >= 0;
            if (!video && !hits && !model && !look) i = Array.IndexOf(args, "-nprFightShots");
            script.CameraImpact = Array.IndexOf(args, "-nprImpactOff") < 0;
            SetValues(args);                                                                    // also for the FightRunner
            if (i < 0 || i + 1 >= args.Length) { enabled = false; return; }
            folder = Path.GetFullPath(args[i + 1]);
            Directory.CreateDirectory(folder);
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            int rate = Array.IndexOf(args, "-nprFps");
            if (rate >= 0) fps = int.Parse(args[rate + 1]);
            Time.captureDeltaTime = 1f / fps; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;      // same pictures, sooner
            Application.logMessageReceived += OnLog;
            director.Commands = script;
            StartCoroutine(look ? Look() : video ? Video() : hits ? Hits() : model ? Model() : Run());
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception) Application.Quit(1);
        }

        FighterView Heroine => director.Sim.Get(FighterId.Heroine);
        FighterView Enemy => director.Sim.Get(FighterId.Enemy);

        /// <summary>-nprSet _RimWidth=1,_Shade=0 changes values of her materials and global values for one run, to compare pictures.</summary>
        void SetValues(string[] args)
        {
            int i = Array.IndexOf(args, "-nprSet");
            if (i < 0) return;
            foreach (var pair in args[i + 1].Split(','))
            {
                var p = pair.Split('=');
                float value = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
                if (p[0] == "shadows") { director.lab.keyLight.shadows = value > 0f ? LightShadows.Soft : LightShadows.None; continue; }
                if (p[0] == "reframeSpeed") { rig.settings.reframeSpeed = value; continue; }
                Shader.SetGlobalFloat(p[0], value);
                foreach (var r in director.heroineBody.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial.HasFloat(p[0])) r.sharedMaterial.SetFloat(p[0], value);
            }
        }

        /// <summary>Pictures for judging the look, and a turn of the camera around both: NprLabLuta.exe -nprFightLook folder [-nprTurn]</summary>
        IEnumerator Look()
        {
            yield return Frames(60);
            yield return Shot("1_costas_5m");
            yield return Approach(1.7f);
            yield return Frames(30); yield return Shot("2_com_o_inimigo");
            for (var a = ActionId.H_LIGHT_1; a <= ActionId.H_LIGHT_2; a++)
            {
                for (int i = 0; i < 90 && !director.Sim.CanCancel(a); i++) yield return null;
                int before = Enemy.Health; script.Next.AttackDown = true;
                for (int i = 0; i < 60 && Enemy.Health == before; i++) yield return null;
            }
            yield return Frames(3); yield return Shot("3_golpe");
            yield return Frames(90);
            GetComponent<FightHud>().enabled = false;
            foreach (var r in director.enemyBody.GetComponentsInChildren<Renderer>()) r.enabled = false;
            var bones = director.heroineBody.GetComponentsInChildren<Transform>(); var head = Array.Find(bones, t => t.name == "mixamorig:Head");
            var eye = rig.view.transform;
            void Aim(Vector3 at, float turn, float far, float up)
            {
                var way = Quaternion.Euler(0f, director.heroineBody.eulerAngles.y + turn, 0f) * Vector3.forward;
                eye.position = at + way * far + Vector3.up * up; eye.rotation = Quaternion.LookRotation(at - eye.position);
            }
            var views = new (string name, bool face, float turn, float far, float aim, float up)[] { ("4_rosto", true, 14f, 0.75f, 0.05f, 0.0f), ("4b_rosto_lado", true, -40f, 0.85f, 0.05f, 0.05f), ("5_como_ref7", false, 10f, 2.3f, 1.12f, 0.1f), ("5b_como_ref0", false, -30f, 3.3f, 1.05f, 0.1f), ("6_costas_perto", false, 160f, 2.8f, 1.1f, 0.5f) };
            foreach (var v in views)
            {
                yield return null;                                             // the director has placed the camera; move it before the picture
                Aim(v.face ? head.position + Vector3.up * v.aim : director.heroineBody.position + Vector3.up * v.aim, v.turn, v.far, v.up);
                yield return Shot(v.name);
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-nprTurn") >= 0)
            {
                foreach (var r in director.enemyBody.GetComponentsInChildren<Renderer>()) r.enabled = true;
                for (int f = 0; f < 480; f++)
                {
                    yield return null;
                    Aim((director.heroineBody.position + director.enemyBody.position) * 0.5f + Vector3.up * 1.05f, 200f + f * 0.75f, 5.2f, 0.75f);
                    yield return new WaitForEndOfFrame();
                    var full = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder, $"f{f:0000}.jpg"), full.EncodeToJPG(95)); Destroy(full);
                }
            }
            Application.Quit(0);
        }

        /// <summary>Clean pictures of the heroine for whoever paints her, no HUD and no enemy, each view in light and in shadow: NprLabLuta.exe -nprFightModel folder</summary>
        IEnumerator Model()
        {
            GetComponent<FightHud>().enabled = false;
            foreach (var r in director.enemyBody.GetComponentsInChildren<Renderer>()) r.enabled = false;
            var hers = director.heroineBody.GetComponentsInChildren<Renderer>();
            bool masks = Array.IndexOf(Environment.GetCommandLineArgs(), "-nprMask") >= 0;      // also the same views without her, to measure areas
            yield return Frames(60);
            Transform Bone(string bone) => Array.Find(director.heroineBody.GetComponentsInChildren<Transform>(), t => t.name == "mixamorig:" + bone);
            Transform left = Bone("LeftArm"), right = Bone("RightArm"), head = Bone("Head");
            float sun = Mathf.Atan2(LabController.KeyDirection.x, LabController.KeyDirection.z) * Mathf.Rad2Deg;
            // name, camera angle from her front, distance, height it looks at, height of the camera
            var views = new (string name, float turn, float far, float aim, float eye)[]
            {
                ("1_costas_4m8", 180f, 4.8f, 1.15f, 2.1f), ("2_costas_perto", 180f, 2.6f, 1.05f, 1.5f), ("3_tres_quartos", 38f, 2.6f, 1.0f, 1.45f), ("4_frente", 0f, 2.6f, 1.0f, 1.35f), ("5_rosto", 12f, 0.62f, 0f, 0.05f)
            };
            foreach (bool lit in new[] { true, false })
                foreach (var v in views)
                {
                    yield return null;                                         // the director has placed everything; turn her and the camera before the picture
                    bool face = v.name == "5_rosto";
                    var body = director.heroineBody;
                    var across = right.position - left.position;
                    float chest = face ? body.eulerAngles.y : Mathf.Atan2(-across.z, across.x) * Mathf.Rad2Deg, from = lit ? sun - 25f : sun + 180f;
                    body.rotation = Quaternion.Euler(0f, body.eulerAngles.y + from - v.turn - chest, 0f);
                    var aim = face ? head.position + Vector3.up * 0.03f : body.position + Vector3.up * v.aim;
                    var way = Quaternion.Euler(0f, from, 0f) * Vector3.forward;
                    var eye = rig.view.transform;
                    eye.position = aim + way * v.far + Vector3.up * (face ? v.eye : v.eye - v.aim);
                    eye.rotation = Quaternion.LookRotation(aim - eye.position);
                    Vector3 stand = eye.position; var gaze = eye.rotation;
                    yield return Shot(v.name + (lit ? "_luz" : "_sombra"));
                    if (!masks) continue;
                    foreach (var r in hers) r.enabled = false;
                    yield return null;
                    eye.SetPositionAndRotation(stand, gaze);
                    yield return Shot(v.name + (lit ? "_luz" : "_sombra") + "_vazio");
                    foreach (var r in hers) r.enabled = true;
                }
            Application.Quit(0);
        }

        /// <summary>The effect of each strike, drawing by drawing, from the camera of the game: NprLabLuta.exe -nprFightHits folder</summary>
        IEnumerator Hits()
        {
            yield return Frames(20);
            foreach (var beside in new[] { 0f, 28f, -28f })                                     // the camera where it rests, then straight behind her on both sides
            {
                script.Next.RestartDown = true;
                yield return Frames(10);
                yield return Approach(1.7f);
                if (beside != 0f)
                {
                    var way = Enemy.Position - Heroine.Position;
                    float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + (beside > 0f ? 0f : -beside);
                    script.NextLook = new Vector2(Mathf.DeltaAngle(rig.YawDeg, yaw) / rig.settings.yawPerMouseUnit, 0f);
                    yield return Frames(2);
                }
                string view = beside == 0f ? "a_padrao" : beside > 0f ? "b_atras" : "c_outro_lado";
                for (var a = ActionId.H_LIGHT_1; a <= ActionId.H_LIGHT_4; a++)
                {
                    for (int i = 0; i < 90 && !director.Sim.CanCancel(a); i++) yield return null;
                    int before = Enemy.Health;
                    script.Next.AttackDown = true;
                    for (int i = 0; i < 60 && Enemy.Health == before; i++) yield return null;
                    for (int k = 0; k < 4; k++) { yield return Shot($"{view}_{(int)(a - ActionId.H_LIGHT_1) + 1}_{k * 83:000}ms"); yield return Frames(4); }
                }
            }
            Application.Quit(0);
        }

        IEnumerator Run()
        {
            yield return Frames(20);
            yield return Shot("01_parada");

            script.Next.Move = Vector3.right;
            yield return Frames(14); yield return Shot("02_corrida_a");
            yield return Frames(5); yield return Shot("02_corrida_b");
            script.Next.Move = Vector3.zero;
            yield return Frames(6);

            script.Next.DodgeDown = true;
            yield return Frames(3); yield return Shot("03_esquiva_a");
            yield return Frames(6); yield return Shot("03_esquiva_b");
            yield return Frames(30);
            yield return Approach(1.7f);

            yield return Combo("04_golpe", true);
            yield return Frames(5); yield return Shot("05_alvo_reage_a");
            yield return Frames(6); yield return Shot("05_alvo_reage_b");
            script.DebugPanel = true;
            yield return Frames(40); yield return Shot("06_painel");
            script.DebugPanel = false;


            // the camera, close and with both apart, then with her in the corners of the floor
            yield return Turns("08_giro_perto");
            script.Next.RestartDown = true;
            yield return Frames(10);
            yield return Turns("09_giro_longe");
            yield return GoTo(new Vector3(-5.8f, 0f, 4.3f)); yield return Turns("10_canto_esq_frente");
            yield return GoTo(new Vector3(-5.8f, 0f, -1.3f)); yield return Turns("11_canto_esq_fundo");
            script.Next.RestartDown = true;
            yield return Frames(10);
            yield return GoTo(new Vector3(5.8f, 0f, 4.3f)); yield return Turns("12_canto_dir_frente");
            yield return GoTo(new Vector3(5.8f, 0f, -1.3f)); yield return Turns("13_canto_dir_fundo");

            // the empty bar and the refill
            for (int i = 0; i < 60 && Enemy.Health > 0; i++) { yield return Approach(1.7f); yield return Combo(null, false); if (Enemy.Health > 0) yield return Frames(30); }
            yield return Shot("14_vida_vazia");
            yield return Frames(60); yield return Shot("14_vida_cheia");
            Debug.Log("NPR Lab: fight pictures in " + folder);
            Application.Quit(0);
        }

        // ---- video ----

        readonly System.Text.StringBuilder track = new System.Text.StringBuilder();
        int recorded;

        /// <summary>
        /// Eighteen seconds as a player would do them: runs to him, full combo, turns the camera during the next one and lets go, goes around him, passes through him and strikes again.
        /// track.csv has the camera of every frame, for the comfort numbers, and what is seen of both bodies every third frame.
        /// </summary>
        IEnumerator Video()
        {
            var numbers = System.Globalization.CultureInfo.InvariantCulture;
            bool pictures = Array.IndexOf(Environment.GetCommandLineArgs(), "-nprNoFrames") < 0;
            string last = "";
            track.Append("frame,part,action,hit,distance,mouse,yaw,pitch,roll,x,y,z,fov,assist,beside,herInside,himInside,himSeen,herSeen,reframing,rush,headX,headY\n");
            bool other = Array.IndexOf(Environment.GetCommandLineArgs(), "-nprCombo") >= 0;
            var head = Array.Find(director.heroineBody.GetComponentsInChildren<Transform>(), h => h.name.EndsWith("Head", StringComparison.OrdinalIgnoreCase));
            var clips = director.heroineBody.GetComponentInChildren<ClipFighter>();
            var moves = new System.Text.StringBuilder("frame,action,hit,clip,palm,holdL,holdR,lx,lz,rx,rz,hips,ahead,distance,ly,ry,ms,stop,himAction,himY,gap,inside,lineX,lineZ,edgeX,edgeY,edgeZ\n");
            bool kit = Array.IndexOf(Environment.GetCommandLineArgs(), "-nprKit") >= 0;
            Seen her = new Seen(director.heroineBody), him = new Seen(director.enemyBody);
            var axe = Array.Find(director.heroineBody.GetComponentsInChildren<Transform>(), h => h.name == "Axe");
            var axeMesh = axe != null ? axe.GetComponentInChildren<MeshFilter>() : null;
            yield return Frames(30);
            director.Sim.HitLanded += e => last = e.Action + ":" + e.Hit;
            Vector3 through = Vector3.zero; float inside = 0f, his = 0f, seen = 0f, shown = 0f;
            for (int f = 0; f < (kit ? 40 * fps : other ? 1800 : 1140) && stage < (kit ? Kit.Length : Parts.Length); f++)
            {
                float t = f / (float)fps;
                Vector3 way = Enemy.Position - Heroine.Position; way.y = 0f;
                string part = t < 0.8f ? "parada" : t < 1.9f ? "corrida" : t < 5f ? "combo" : t < 5.9f ? "mouse" : t < 9f ? "volta ao inimigo" : t < 9.6f ? "pausa" : t < 12.6f ? "da a volta" : t < 13.6f ? "pausa 2" : t < 14.2f ? "atravessa" : "combo 2";
                script.Keys = Vector2.zero; script.Next.Move = Vector3.zero;
                if (t > 0.8f && t < 1.3f) script.Keys = new Vector2(1f, -1f);                    // away and to the side, then straight at him
                else if (t >= 1.3f && t < 2.2f && way.magnitude > 1.9f) script.Next.Move = way.normalized;
                else if (part == "da a volta") script.Next.Move = (Vector3.Cross(Vector3.up, way.normalized) * -1f + way.normalized * Mathf.Clamp(way.magnitude - 2.4f, -1f, 1f)).normalized;
                else if (part == "atravessa") { if (through == Vector3.zero) through = way.normalized; script.Next.Move = through; }
                script.Next.AttackDown = (t > 2.2f && t < 8.4f || t > 14.6f && t < 17.6f) && f % 6 == 0;
                script.Next.DodgeDown = f == (int)(13.7f * 60f);                                // the dodge passes through him
                float turning = part == "mouse" ? Mathf.Sin((t - 5f) / 0.9f * Mathf.PI) : 0f;     // about 85 degrees to the left, while she strikes
                script.NextLook = new Vector2(-turning, turning * 0.1f);
                if (other) { part = Parts[stage]; turning = Play(way); }
                else if (kit) { part = Kit[stage].name; turning = 0f; PlayKit(way); }
                last = "";
                yield return new WaitForEndOfFrame();

                if (f % 3 == 0)
                {
                    her.Measure(rig.view); him.Measure(rig.view);
                    inside = her.Inside; his = him.Inside; seen = him.Share(her); shown = her.Share(him);
                }
                var eye = rig.view.transform; var turn = eye.eulerAngles;
                float beside = Mathf.DeltaAngle(turn.y, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                track.Append(string.Format(numbers, "{0},{1},{2},{3},{4:0.000},{5:0.00},{6:0.0000},{7:0.0000},{8:0.0000},{9:0.0000},{10:0.0000},{11:0.0000},{12:0.00},{13:0.00},{14:0.0},{15:0.000},{16:0.000},{17:0.000},{18:0.000},{19},{20:0.00},{21:0.000},{22:0.000}\n",
                    f, part, Heroine.Action, last, way.magnitude, Mathf.Abs(turning), turn.y, turn.x, turn.z, eye.position.x, eye.position.y, eye.position.z, rig.view.fieldOfView, rig.AssistSpeed, beside, inside, his, seen, shown,
                    rig.Reframing ? 1 : 0, Shader.GetGlobalFloat("_VerseRush"), rig.view.WorldToViewportPoint(head.position).x, rig.view.WorldToViewportPoint(head.position).y));
                if (clips != null) moves.Append(string.Format(numbers, "{0},{1},{2},{3:0.0000},{4:0.0000},{5},{6},{7:0.0000},{8:0.0000},{9:0.0000},{10:0.0000},{11:0.000},{12:0.000},{13:0.000},{14:0.000},{15:0.000},{16},{17},{18},{19:0.000}{20}\n",
                    f, Heroine.Action, last, clips.ClipSeconds, clips.PalmGap, clips.Holds(true) ? 1 : 0, clips.Holds(false) ? 1 : 0, clips.ToeAt(true).x, clips.ToeAt(true).z, clips.ToeAt(false).x, clips.ToeAt(false).z, clips.HipsHeight, clips.Ahead, way.magnitude, clips.ToeAt(true).y, clips.ToeAt(false).y, Heroine.ActionMs, Heroine.InHitstop ? 1 : 0, Enemy.Action, Enemy.Position.y, axeMesh != null ? Blade(him, axeMesh, axe, way.normalized, numbers) : ",,,,,,,"));
                if (!pictures) continue;
                var full = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, $"f{recorded++:0000}.jpg"), full.EncodeToJPG(95));
                Destroy(full);
            }
            File.WriteAllText(Path.Combine(folder, "track.csv"), track.ToString());
            if (clips != null) File.WriteAllText(Path.Combine(folder, "clips.csv"), moves.ToString());         // for checking contacts, the left hand and the feet
            Application.Quit(0);
        }

        /// <summary>
        /// The head of the axe against his body: the shortest way between them and how many of his vertices are in it, then where its middle is from him,
        /// to the right of her line to him and along it, and where on the head he is nearest. Metres; the head is the box of its mesh from the lower end of the blades up.
        /// </summary>
        static string Blade(Seen him, MeshFilter mesh, Transform axe, Vector3 line, IFormatProvider numbers)
        {
            var low = Array.Find(axe.GetComponentsInChildren<Transform>(), t => t.name == "blade_base");
            var box = mesh.sharedMesh.bounds;
            Vector3 up = mesh.transform.InverseTransformDirection(axe.parent.up), a = box.min, b = box.max;
            int along = Mathf.Abs(up.x) > 0.7f ? 0 : Mathf.Abs(up.y) > 0.7f ? 1 : 2;
            float foot = mesh.transform.InverseTransformPoint(low.position)[along];
            if (up[along] > 0f) a[along] = foot; else b[along] = foot;
            float least = float.MaxValue; int within = 0; var nearest = Vector3.zero;
            foreach (var p in him.Points())
            {
                var q = mesh.transform.InverseTransformPoint(p);
                var on = new Vector3(Mathf.Clamp(q.x, a.x, b.x), Mathf.Clamp(q.y, a.y, b.y), Mathf.Clamp(q.z, a.z, b.z));
                float away = Vector3.Distance(p, mesh.transform.TransformPoint(on));
                if (away <= 1e-5f) within++;
                if (away < least) { least = away; nearest = on - (a + b) * 0.5f; }
            }
            var middle = mesh.transform.TransformPoint((a + b) * 0.5f) - him.Root.position;
            return string.Format(numbers, ",{0:0.000},{1},{2:0.000},{3:0.000},{4:0.000},{5:0.000},{6:0.000}", least, within, Vector3.Dot(middle, Vector3.Cross(Vector3.up, line)), Vector3.Dot(middle, line), nearest.x, nearest.y, nearest.z);
        }

        static readonly string[] Parts = { "parada", "corrida", "combo 1", "pausa", "esquiva", "corre para longe", "meia-volta", "combo 2 some de vista", "pausa 2", "atravessa", "combo 3", "vira 90 graus", "esquiva sem direcao", "recuo e golpe", "recuo e corrida", "fim" };
        int stage, since;
        bool finalBlow; int look;
        Vector3 ahead;

        /// <summary>The commands of one frame of the other script. Follows the actions, not the clock. Returns how much the mouse moves.</summary>
        float Play(Vector3 way)
        {
            script.Keys = Vector2.zero; script.Next = default; script.NextLook = Vector2.zero;
            bool next = false; float mouse = 0f;
            if (since == 0) { ahead = way.normalized; finalBlow = false; look = 0; }
            switch (stage)
            {
                case 0: next = since > 48; break;
                case 1: if (since < 45) script.Keys = new Vector2(1f, -1f); else { script.Next.Move = way.normalized; next = way.magnitude < 1.9f; } break;
                case 4: script.Next.Move = Vector3.Cross(Vector3.up, ahead); script.Next.DodgeDown = since == 0; next = since > 40; break;
                case 5: script.Next.Move = -ahead; next = since > 55; break;
                case 6: script.Next.Move = way.normalized; next = way.magnitude < 1.9f; break;
                case 11: script.Next.Move = since < 50 ? -ahead : Vector3.Cross(Vector3.up, ahead); next = since > 95; break;
                case 12: if (since < 30) script.Next.Move = way.normalized; script.Next.DodgeDown = since == 60; next = since > 110; break;       // she faces him, so it takes her back
                case 13: script.Next.DodgeDown = since == 0; script.Next.AttackDown = since == 12; next = since > 80; break;              // the strike 200 ms into the retreat
                case 14: script.Next.DodgeDown = since == 0; if (since >= 18) script.Next.Move = way.normalized; next = since > 60; break;     // the run 300 ms into it
                case 9: script.Next.Move = ahead; script.Next.DodgeDown = since == 0; next = since > 32; break;
                case 2: case 7: case 10:
                    finalBlow |= Heroine.Action == ActionId.H_LIGHT_4;
                    script.Next.AttackDown = !finalBlow && since % 6 == 0;
                    next = finalBlow && Heroine.Action != ActionId.H_LIGHT_4 || since > 400;
                    if (stage == 7 && Heroine.Action == ActionId.H_LIGHT_2 && look == 0) look = 1;
                    if (look > 0 && look <= 12) { look++; mouse = 1f; script.NextLook = new Vector2(-130f / 12f / rig.settings.yawPerMouseUnit, 0f); }      // 130 degrees in 0.2 s, then hands off
                    break;
                default: next = since > 30; break;
            }
            since++;
            if (next) { stage++; since = 0; }
            return mouse;
        }

        // ---- the routes of version 7 ----

        const int EarlyMs = 60;                                        // presses this long before the cancel opens, as a player who knows the route
        static readonly (string name, ActionId[] route)[] Kit =
        {
            ("parada", null), ("aproxima", null),
            ("Base", new[] { ActionId.H_LIGHT_1, ActionId.H_LIGHT_2, ActionId.H_LIGHT_3, ActionId.H_LIGHT_4 }), ("aproxima", null),
            ("Martelo", new[] { ActionId.H_LIGHT_1, ActionId.H_LIGHT_2, ActionId.H_LIGHT_3, ActionId.H_LIGHT_4, ActionId.H_HEAVY }), ("aproxima", null),
            ("Pesado carregado", new[] { ActionId.H_HEAVY }), ("aproxima", null),
            ("Mergulho", new[] { ActionId.H_LIGHT_1, ActionId.H_LAUNCH, ActionId.H_SLAM }), ("aproxima", null),
            ("Subida", new[] { ActionId.H_LIGHT_1, ActionId.H_LIGHT_2, ActionId.H_LAUNCH, ActionId.H_AIR_1, ActionId.H_AIR_2, ActionId.H_SLAM, ActionId.H_LIGHT_3, ActionId.H_LIGHT_4 }), ("aproxima", null),
            ("Queda", new[] { ActionId.H_LAUNCH }), ("fim", null)
        };
        int strike; bool pressed;

        void PlayKit(Vector3 way)
        {
            script.Keys = Vector2.zero; script.Next = default;
            var sim = director.Sim;
            var route = Kit[stage].route;
            bool next, free = Heroine.Action == ActionId.H_IDLE && !Heroine.Airborne || Heroine.Action == ActionId.H_RUN;
            if (since == 0) { strike = 0; pressed = false; }
            if (route == null)
            {
                bool launches = stage + 1 < Kit.Length && Kit[stage + 1].route != null && Array.IndexOf(Kit[stage + 1].route, ActionId.H_LAUNCH) >= 0;
                next = since > fps * (Kit[stage].name == "aproxima" ? 0.9f : 0.7f) && (!launches || sim.CooldownMs(ActionId.H_LAUNCH) == 0);
                if (Kit[stage].name == "aproxima" && since > fps * 0.5f && way.magnitude > 2.2f) { script.Next.Move = way.normalized; next = false; }
            }
            else
            {
                if (pressed && Heroine.Action == route[strike]) { strike++; pressed = false; }
                script.Next.HeavyHeld = Kit[stage].name == "Pesado carregado" && since < fps * 0.65f;
                if (strike < route.Length && !pressed)
                {
                    int wait = sim.CancelInMs(route[strike]);
                    if (wait >= 0 && wait <= EarlyMs)
                    {
                        pressed = true;
                        var a = route[strike];
                        script.Next.LaunchDown = a == ActionId.H_LAUNCH;
                        script.Next.HeavyDown = a == ActionId.H_HEAVY || a == ActionId.H_SLAM;
                        script.Next.AttackDown = !script.Next.LaunchDown && !script.Next.HeavyDown;
                    }
                }
                next = strike >= route.Length && free;
            }
            since++;
            if (next) { stage++; since = 0; }
        }

        /// <summary>What the picture shows of a body: coat and all, without scarf and weapon. The mesh is dense, so its vertices fill a grid of 8 pixel squares.</summary>
        sealed class Seen
        {
            const int W = 160, H = 90;
            readonly SkinnedMeshRenderer[] skins; readonly bool[][] scarf;
            readonly Mesh baked = new Mesh(); readonly System.Collections.Generic.List<Vector3> points = new System.Collections.Generic.List<Vector3>();
            readonly float[] depth = new float[W * H];

            /// <summary>Share of its vertices inside the picture.</summary>
            public float Inside { get; private set; }

            public readonly Transform Root;
            /// <summary>His skin in the world, without the scarf.</summary>
            public System.Collections.Generic.IEnumerable<Vector3> Points()
            {
                for (int i = 0; i < skins.Length; i++) { var all = Bake(skins[i]); for (int k = 0; k < all.Length; k++) if (!scarf[i][k]) yield return all[k]; }
            }

            public Seen(Transform root)
            {
                Root = root;
                skins = root.GetComponentsInChildren<SkinnedMeshRenderer>();
                // the weights are not readable in a player: pull the scarf bones away and see which vertices follow
                bool IsScarf(Transform t) => t.name.StartsWith("scarf", StringComparison.OrdinalIgnoreCase);
                var chains = Array.FindAll(root.GetComponentsInChildren<Transform>(), t => IsScarf(t) && !IsScarf(t.parent));
                var before = Array.ConvertAll(skins, Bake);
                foreach (var t in chains) t.position += Vector3.up * 100f;
                var after = Array.ConvertAll(skins, Bake);
                foreach (var t in chains) t.position -= Vector3.up * 100f;
                scarf = new bool[skins.Length][];
                for (int i = 0; i < skins.Length; i++) { scarf[i] = new bool[before[i].Length]; for (int k = 0; k < scarf[i].Length; k++) scarf[i][k] = Vector3.Distance(before[i][k], after[i][k]) > 10f; }
            }

            Vector3[] Bake(SkinnedMeshRenderer s) { s.BakeMesh(baked, true); return Array.ConvertAll(baked.vertices, s.transform.TransformPoint); }

            public void Measure(Camera view)
            {
                Array.Clear(depth, 0, depth.Length);
                int all = 0, within = 0;
                var clip = view.projectionMatrix * view.worldToCameraMatrix;
                for (int i = 0; i < skins.Length; i++)
                {
                    skins[i].BakeMesh(baked, true); baked.GetVertices(points);
                    var world = skins[i].transform.localToWorldMatrix;
                    for (int k = 0; k < points.Count; k++)
                    {
                        if (scarf[i][k]) continue;
                        var p = world.MultiplyPoint3x4(points[k]);
                        if (p.y < 0f) continue;                        // the coat goes through the floor in the leaning poses
                        all++;
                        var c = clip * new Vector4(p.x, p.y, p.z, 1f);
                        if (c.w <= 0.1f) continue;
                        float x = c.x / c.w * 0.5f + 0.5f, y = c.y / c.w * 0.5f + 0.5f;
                        if (x < 0f || x >= 1f || y < 0f || y >= 1f) continue;
                        within++;
                        int at = (int)(y * H) * W + (int)(x * W);
                        if (depth[at] == 0f || c.w < depth[at]) depth[at] = c.w;
                    }
                }
                Inside = all > 0 ? within / (float)all : 0f;
            }

            /// <summary>Share of its picture not covered by the other, which counts only where it is nearer.</summary>
            public float Share(Seen other)
            {
                int own = 0, free = 0;
                for (int i = 0; i < depth.Length; i++) if (depth[i] > 0f) { own++; if (other.depth[i] == 0f || other.depth[i] > depth[i]) free++; }
                return own > 0 ? free / (float)own : 0f;
            }
        }

        IEnumerator Combo(string name, bool shots)
        {
            for (var a = ActionId.H_LIGHT_1; a <= ActionId.H_LIGHT_4 && Enemy.Health > 0; a++)
            {
                for (int i = 0; i < 90 && !director.Sim.CanCancel(a); i++) yield return null;
                int before = Enemy.Health;
                script.Next.AttackDown = true;
                yield return null; yield return null;
                if (shots) yield return Shot($"{name}{(int)(a - ActionId.H_LIGHT_1) + 1}_a_preparo");
                for (int i = 0; i < 60 && Enemy.Health == before && Heroine.Action == a; i++) yield return null;
                if (Enemy.Health == before) Debug.LogWarning($"NPR Lab: {a} did not hit, distance {(Enemy.Position - Heroine.Position).magnitude:0.00}");
                if (!shots) continue;
                yield return Shot($"{name}{(int)(a - ActionId.H_LIGHT_1) + 1}_b_contato");
                Debug.Log($"NPR Lab: {a} contact picture at {Heroine.ActionMs} ms, enemy {Enemy.Action}");
                yield return Frames(7); yield return Shot($"{name}{(int)(a - ActionId.H_LIGHT_1) + 1}_c_depois");
            }
        }

        IEnumerator Turns(string name)
        {
            for (int yaw = 0; yaw < 360; yaw += 45)
            {
                var s = rig.settings;
                float pitch = yaw % 90 == 0 ? s.startPitch : s.minPitch;                         // low on the diagonals, where the most horizon shows
                script.NextLook = new Vector2(Mathf.DeltaAngle(rig.YawDeg, yaw) / s.yawPerMouseUnit, 100f);     // all the way up, then down to the wanted pitch
                yield return null; yield return null;
                script.NextLook = new Vector2(0f, (s.minPitch - pitch) / s.pitchPerMouseUnit);
                yield return Frames(30);                                                         // before the correction starts
                yield return Shot($"{name}_{yaw:000}");
            }
            script.NextLook = new Vector2(Mathf.DeltaAngle(rig.YawDeg, rig.settings.startYaw) / rig.settings.yawPerMouseUnit, 0f);
            yield return Frames(3);
        }

        IEnumerator Approach(float distance)
        {
            for (int i = 0; i < 200; i++)
            {
                var way = Enemy.Position - Heroine.Position;
                if (way.magnitude <= distance) break;
                script.Next.Move = way.normalized;
                yield return null;
            }
            script.Next.Move = Vector3.zero;
            yield return Frames(4);
        }

        IEnumerator GoTo(Vector3 place)
        {
            for (int i = 0; i < 300; i++)
            {
                var way = place - Heroine.Position;
                if (way.magnitude < 0.15f) break;
                script.Next.Move = way.normalized;
                yield return null;
            }
            script.Next.Move = Vector3.zero;
            yield return Frames(20);
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var full = ScreenCapture.CaptureScreenshotAsTexture();
            var opaque = new Texture2D(full.width, full.height, TextureFormat.RGB24, false);         // the alpha is the plate slip, not opacity
            opaque.SetPixels32(full.GetPixels32());
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), opaque.EncodeToPNG());
            Destroy(full); Destroy(opaque);
        }
    }
}
