using UnityEngine;

namespace NprLab
{
    /// <summary>The scripted 60-second run used by every measurement. A pure function of time.</summary>
    public static class LabPath
    {
        public const float Duration = 60f;

        struct Beat { public float start; public string clip; public float yaw, distance, height, look, roll; }

        // the slash beats open on the approved frame: yaw 20, distance 2.79, height 0.46, roll -7
        static readonly Beat[] Beats =
        {
            new Beat { start = 0,  clip = "Idle",  yaw = -12, distance = 3.4f,  height = 1.10f, look = 1.05f, roll = 0 },
            new Beat { start = 8,  clip = "Walk",  yaw = 24,  distance = 3.8f,  height = 0.90f, look = 1.00f, roll = -2 },
            new Beat { start = 18, clip = "Run",   yaw = -22, distance = 4.4f,  height = 0.70f, look = 1.00f, roll = 3 },
            new Beat { start = 29, clip = "Slash", yaw = 11,  distance = 2.98f, height = 0.50f, look = 0.98f, roll = -7 },
            new Beat { start = 38, clip = "Slash", yaw = 32,  distance = 2.55f, height = 0.42f, look = 0.98f, roll = -8 },
            new Beat { start = 46, clip = "Run",   yaw = 6,   distance = 5.6f,  height = 1.70f, look = 0.95f, roll = 0 },
            new Beat { start = 54, clip = "Idle",  yaw = -20, distance = 2.2f,  height = 1.30f, look = 1.30f, roll = 0 },
            new Beat { start = 60, clip = "Idle",  yaw = -12, distance = 3.4f,  height = 1.10f, look = 1.05f, roll = 0 },
        };

        public static string ClipAt(float t) => Beats[IndexAt(t)].clip;

        /// <summary>Attack clips do not loop, so the runner restarts them when they end.</summary>
        public static bool IsAttack(string clip) => clip == "Slash";

        public static void Camera(float t, Vector3 origin, Transform cam)
        {
            int i = Mathf.Min(IndexAt(t), Beats.Length - 2);
            Beat a = Beats[i], b = Beats[i + 1];
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.start, b.start, t));
            float yaw = Mathf.Lerp(a.yaw, b.yaw, k) * Mathf.Deg2Rad, d = Mathf.Lerp(a.distance, b.distance, k);
            cam.position = origin + new Vector3(Mathf.Sin(yaw) * d, Mathf.Lerp(a.height, b.height, k), Mathf.Cos(yaw) * d);
            cam.LookAt(origin + new Vector3(0.20f, Mathf.Lerp(a.look, b.look, k), -0.05f));
            cam.Rotate(0, 0, Mathf.Lerp(a.roll, b.roll, k), Space.Self);
        }

        static int IndexAt(float t)
        {
            for (int i = Beats.Length - 1; i > 0; i--) if (t >= Beats[i].start) return i;
            return 0;
        }
    }
}
