using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Moves the scene camera. Goes in the presenters of FightDirector after the animators and before the HUD.</summary>
    public sealed class FightCamera : MonoBehaviour, ICameraRig, IFightPresenter
    {
        public FightDirector director;
        public Camera view;
        public FightCameraSettings settings = new FightCameraSettings();

        IFightView fight;
        FightCameraRig rig;
        ImpactResponse impact;
        readonly float[] contactMs = new float[(int)ActionId.H_LIGHT_4 + 1];
        float restFov;
        bool snap;

        public float YawDeg => rig != null ? rig.YawDeg : settings.startYaw;

        /// <summary>Follows IFightCommands.CameraImpact (F2). Off, the camera only follows.</summary>
        public bool ImpactEnabled
        {
            get => impact.Enabled;
            set { impact.Enabled = value; if (!value) impact.Clear(); }
        }

        public bool IsOnScreen(Vector3 point) =>
            rig == null || rig.Project(point, out var p) && p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f;

        public void Bind(IFightView fight)
        {
            this.fight = fight;
            rig = new FightCameraRig(settings);
            impact = new ImpactResponse(settings.impact);
            restFov = view.fieldOfView;
            var data = ((FightSim)fight).Data;                                 // the contact times have one source: fight.json
            for (var a = ActionId.H_LIGHT_1; a <= ActionId.H_LIGHT_4; a++) contactMs[(int)a] = data.Action(a, 1).Lines[0].ContactUs / 1000f;
            fight.HitLanded += OnHit;
            fight.FightReset += OnReset;
            snap = true;
            Present(0f);
        }

        void OnDestroy()
        {
            if (fight == null) return;
            fight.HitLanded -= OnHit;
            fight.FightReset -= OnReset;
        }

        void OnHit(CombatEvent e) { impact.Hit(e, fight.Get(e.Source).FacingDeg, rig.Rotation); }

        void OnReset(CombatEvent e) { snap = true; }

        public void Present(float dt)
        {
            if (ImpactEnabled != director.Commands.CameraImpact) ImpactEnabled = director.Commands.CameraImpact;
            var her = fight.Get(FighterId.Heroine);
            var enemy = fight.Get(FighterId.Enemy).Position;
            rig.VerticalFovDeg = restFov; rig.Aspect = view.aspect;
            if (snap) { snap = false; rig.Snap(her.Position, enemy); impact.Clear(); }
            rig.Step(her.Position, enemy, director.Commands.Look, dt);
            rig.Place();
            impact.Step(her, (int)her.Action < contactMs.Length ? contactMs[(int)her.Action] : 0f, rig.Rotation, dt);
            Show(impact.Offset, (her.Position + enemy) * 0.5f + Vector3.up * settings.impact.focusHeight);
        }

        /// <summary>The camera of the picture: the pose of the rig plus the impact.</summary>
        void Show(in CameraOffset add, Vector3 focus)
        {
            float half = Mathf.Tan(restFov * 0.5f * Mathf.Deg2Rad), byTurning = settings.impact.pushByTurning, degrees = 2f * half * byTurning * Mathf.Rad2Deg;
            var slide = add.Shift * (2f * half * rig.Distance * (1f - byTurning));
            // straight towards the fighters, not the middle of the picture: they grow in place instead of sliding out through the bottom
            var eye = rig.Eye + (focus - rig.Eye) * add.Dolly + rig.Rotation * new Vector3(slide.x, slide.y, 0f);
            eye.y = Mathf.Max(eye.y, settings.eyeMinHeight);
            view.transform.SetPositionAndRotation(eye, rig.Rotation * Quaternion.Euler(-add.Shift.y * degrees, add.Shift.x * degrees, -add.Lean));
            view.fieldOfView = restFov + add.Opening;
        }
    }
}