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

        void OnHit(CombatEvent e) { impact.Hit(e, fight.Get(e.Source).FacingDeg); }

        void OnReset(CombatEvent e) { snap = true; }

        public void Present(float dt)
        {
            if (ImpactEnabled != director.Commands.CameraImpact) ImpactEnabled = director.Commands.CameraImpact;
            Vector3 heroine = fight.Get(FighterId.Heroine).Position, enemy = fight.Get(FighterId.Enemy).Position;
            rig.VerticalFovDeg = view.fieldOfView; rig.Aspect = view.aspect;
            if (snap) { snap = false; rig.Snap(heroine, enemy); impact.Clear(); }
            rig.Step(heroine, enemy, director.Commands.Look, dt);
            impact.Step(fight.TimeMs, dt);
            rig.Place(impact.Push, impact.Zoom);
            view.transform.SetPositionAndRotation(rig.Eye, rig.Rotation);
        }
    }
}
