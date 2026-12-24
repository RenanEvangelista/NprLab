using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>The only place of the fight that reads keyboard and mouse.</summary>
    public sealed class PlayerCommands : IFightCommands
    {
        bool captured, started;

        public Vector2 Look { get; private set; }
        public bool DebugPanel { get; private set; }
        public bool CameraImpact { get; private set; } = true;
        public bool Effects { get; private set; } = true;
        public bool FillEnergy { get; private set; }
        public bool ShowKeys => started && !captured;                        // Esc freed the cursor

        public FightInput Read(float cameraYawDeg)
        {
            var input = new FightInput();
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!started) { started = true; Capture(true); }
            if (Input.GetKeyDown(KeyCode.Escape)) Capture(false);
            if (Input.GetKeyDown(KeyCode.F1)) DebugPanel = !DebugPanel;
            if (Input.GetKeyDown(KeyCode.F2)) CameraImpact = !CameraImpact;
            if (Input.GetKeyDown(KeyCode.F3)) Effects = !Effects;
            FillEnergy = Input.GetKeyDown(KeyCode.F4);

            bool click = Input.GetMouseButtonDown(0);
            if (click && !captured) { Capture(true); click = false; }        // this click only takes the cursor back
            Look = captured ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) : Vector2.zero;

            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float z = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            input.Move = Quaternion.Euler(0f, cameraYawDeg, 0f) * Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);
            input.AttackDown = click;
            input.HeavyDown = captured && Input.GetMouseButtonDown(1);
            input.HeavyHeld = captured && Input.GetMouseButton(1);
            input.LaunchDown = Input.GetKeyDown(KeyCode.E);
            input.CometDown = Input.GetKeyDown(KeyCode.Q);
            input.UltDown = Input.GetKeyDown(KeyCode.R);
            input.DodgeDown = Input.GetKeyDown(KeyCode.Space);
            input.RestartDown = Input.GetKeyDown(KeyCode.F5);
#endif
            return input;
        }

        void Capture(bool on)
        {
            captured = on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }
    }
}
