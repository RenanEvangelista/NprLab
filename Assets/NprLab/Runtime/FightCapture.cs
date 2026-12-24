using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Pictures of a scripted fight, for checking the scene: NprLabLuta.exe -nprFightShots folder
    /// Without the argument it does nothing. It measures nothing; the FightRunner will.
    /// Every frame of a played sequence, for a video at real speed: NprLabLuta.exe -nprFightVideo folder [-nprImpactOff]
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class FightCapture : MonoBehaviour
    {
        sealed class Script : IFightCommands
        {
            public FightInput Next;
            public Vector2 NextLook;
            public Vector2 Look { get; private set; }
            public bool DebugPanel { get; set; }
            public bool CameraImpact { get; set; } = true;

            public FightInput Read(float cameraYawDeg)
            {
                var now = Next;
                Next = new FightInput { Move = now.Move };                 // a press lasts one frame, a direction stays
                Look = NextLook; NextLook = Vector2.zero;
                return now;
            }
        }

        public FightDirector director;
        public FightCamera rig;

        readonly Script script = new Script();
        string folder;

        void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-nprFightVideo");
            bool video = i >= 0;
            if (!video) i = Array.IndexOf(args, "-nprFightShots");
            script.CameraImpact = Array.IndexOf(args, "-nprImpactOff") < 0;
            if (i < 0 || i + 1 >= args.Length) { enabled = false; return; }
            folder = Path.GetFullPath(args[i + 1]);
            Directory.CreateDirectory(folder);
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            Time.captureDeltaTime = 1f / 60f; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;      // same pictures, sooner
            Application.logMessageReceived += OnLog;
            director.Commands = script;
            StartCoroutine(video ? Video() : Run());
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception) Application.Quit(1);
        }

        FighterView Heroine => director.Sim.Get(FighterId.Heroine);
        FighterView Enemy => director.Sim.Get(FighterId.Enemy);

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

        /// <summary>Two full combos, a dodge, a moving combo. Same commands at the same frames on every run, so two videos can be laid side by side.</summary>
        IEnumerator Video()
        {
            var numbers = System.Globalization.CultureInfo.InvariantCulture;
            string last = "";
            track.Append("frame,action,ms,hit,distance,herX,herY,farX,farY,fov\n");
            var far = new Vector3(-8f, 6f, -30f);                      // a point of the city, to see how the background moves
            yield return Frames(30);
            director.Sim.HitLanded += e => last = e.Action + ":" + e.Hit;
            for (int f = 0; f < 600; f++)
            {
                float t = f / 60f;
                bool strike = t > 0.9f && t < 4.6f || t > 6f && t < 9f;
                script.Next.Move = t > 0.4f && t < 0.75f ? Vector3.left : t > 4.8f && t < 5.4f ? Vector3.forward + Vector3.right : t > 6f && t < 9f ? Vector3.left * 0.7f : Vector3.zero;
                script.Next.AttackDown = strike && f % 6 == 0;
                script.Next.DodgeDown = f == 330;
                last = "";
                yield return new WaitForEndOfFrame();
                Vector3 a = rig.view.WorldToViewportPoint(Heroine.Position + Vector3.up), b = rig.view.WorldToViewportPoint(far);
                track.Append(string.Format(numbers, "{0},{1},{2},{3},{4:0.000},{5:0.0},{6:0.0},{7:0.0},{8:0.0},{9:0.00}\n", f, Heroine.Action, Heroine.ActionMs, last,
                    Vector3.Distance(Heroine.Position, Enemy.Position), a.x * 1280f, a.y * 720f, b.x * 1280f, b.y * 720f, rig.view.fieldOfView));
                var full = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, $"f{recorded++:0000}.jpg"), full.EncodeToJPG(95));
                Destroy(full);
            }
            File.WriteAllText(Path.Combine(folder, "track.csv"), track.ToString());
            Application.Quit(0);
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
            foreach (var (yaw, pitch) in new[] { (145f, 9f), (145f, 20f), (145f, 2f), (200f, 9f), (245f, 9f), (245f, 20f), (245f, 2f) })
            {
                var s = rig.settings;
                script.NextLook = new Vector2((yaw - rig.YawDeg) / s.yawPerMouseUnit, 100f);          // all the way up, then down to the wanted pitch
                yield return null; yield return null;
                script.NextLook = new Vector2(0f, (s.minPitch - pitch) / s.pitchPerMouseUnit);
                yield return Frames(50);
                yield return Shot($"{name}_{yaw:0}_{pitch:0}");
            }
            script.NextLook = new Vector2((200f - rig.YawDeg) / rig.settings.yawPerMouseUnit, 0f);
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
