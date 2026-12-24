using UnityEngine;

namespace NprLab
{
    /// <summary>Hands-on mode: third-person movement, orbit camera, variant keys and a small readout.</summary>
    public sealed class PlayMode : MonoBehaviour
    {
        public LabController lab;
        public float walkSpeed = 1.5f, runSpeed = 4.4f;
        public Vector2 roofHalfSize = new Vector2(6f, 2.4f);

        float yaw = 200f, pitch = 4f, distance = 3.4f, smoothMs;
        bool attacking, showHelp = true;
        readonly FrameTiming[] timing = new FrameTiming[1];

        void Update()
        {
            if (LabRunner.Active) return;
            float dt = Time.deltaTime;
            smoothMs = Mathf.Lerp(smoothMs, Time.unscaledDeltaTime * 1000f, 0.05f);
            FrameTimingManager.CaptureFrameTimings();
            var ch = lab.character;
#if ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < 3; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) lab.SetVariant((LabVariant)i);
            if (Input.GetKeyDown(KeyCode.T)) ch.posesPerSecond = ch.posesPerSecond > 0f ? 0f : 12f;
            if (Input.GetKeyDown(KeyCode.H)) showHelp = !showHelp;
            if (Input.GetMouseButton(1))
            {
                yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * 3f, 145f, 245f);      // the city only exists on the sunset side
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -12f, 40f);
            }
            distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * 0.3f, 1.8f, 6f);
            var stick = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            bool run = Input.GetKey(KeyCode.LeftShift), hit = Input.GetMouseButtonDown(0);
#else
            var stick = Vector3.zero; bool run = false, hit = false;
#endif
            Transform body = ch.transform;
            if (hit && !attacking) attacking = ch.Play("Slash", true);
            if (attacking && ch.NormalizedTime >= 1f) attacking = false;
            if (!attacking)
            {
                var move = Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(stick, 1f);
                if (move.sqrMagnitude > 0.01f)
                {
                    body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(move), 1f - Mathf.Exp(-14f * dt));
                    var p = body.position + move * ((run ? runSpeed : walkSpeed) * dt);
                    body.position = new Vector3(Mathf.Clamp(p.x, -roofHalfSize.x, roofHalfSize.x), p.y, Mathf.Clamp(p.z, -roofHalfSize.y, roofHalfSize.y));
                    ch.Play(run ? "Run" : "Walk");
                }
                else ch.Play("Idle");
            }
            ch.Tick(dt);
        }

        void LateUpdate()
        {
            if (LabRunner.Active) return;
            lab.UpdateFrame();
            var rot = Quaternion.Euler(pitch, yaw, 0);
            var target = lab.character.transform.position + Vector3.up;
            var eye = target - rot * Vector3.forward * distance;
            eye.y = Mathf.Max(eye.y, 0.25f);
            lab.labCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        }

        void OnGUI()
        {
            if (LabRunner.Active || !showHelp) return;
            double gpu = FrameTimingManager.GetLatestTimings(1, timing) > 0 ? timing[0].gpuFrameTime : 0;
            GUI.Box(new Rect(10, 10, 330, 116), GUIContent.none);
            GUI.Label(new Rect(20, 16, 320, 108),
                $"{lab.Variant}   frame {smoothMs:0.0} ms   GPU {(gpu > 0 ? gpu.ToString("0.0") + " ms" : "n/a")}\n" +
                "1 Verse   2 URP Lit   3 Cel\nWASD move, Shift run, left click slash\n" +
                "Right drag orbit, wheel zoom\nT poses on twos / every frame   H hide this");
        }
    }
}
