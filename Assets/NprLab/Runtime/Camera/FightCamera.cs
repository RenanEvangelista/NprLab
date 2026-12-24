using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Moves the scene camera. Goes in the presenters of FightDirector after the animators and before the HUD.</summary>
    public sealed class FightCamera : MonoBehaviour, ICameraRig, IFightPresenter
    {
        public FightDirector director;
        public Camera view;
        public FightCameraSettings settings = new FightCameraSettings();
        [Tooltip("Boxes the camera may not go through. Filled by the scene set up.")] public Bounds[] obstacles;

        static readonly int RushId = Shader.PropertyToID("_VerseRush");
        IFightView fight;
        FightCameraRig rig;
        ImpactResponse impact;
        readonly float[] contactMs = new float[FightData.ActionCount];
        Transform hips;
        bool snap;

        public float YawDeg => rig != null ? rig.YawDeg : settings.startYaw;
        /// <summary>Degrees per second of the turn towards the enemy.</summary>
        public float AssistSpeed => rig.AssistSpeed;

        public bool Reframing => rig.Reframing;

        /// <summary>Follows IFightCommands.CameraImpact (F2). Off, the camera only follows and turns slowly.</summary>
        public bool ImpactEnabled
        {
            get => impact.Enabled;
            set { impact.Enabled = rig.Combo = value; if (!value) impact.Clear(); }
        }

        public bool IsOnScreen(Vector3 point) =>
            rig == null || rig.Project(point, out var p) && p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f;

        public void Bind(IFightView fight)
        {
            this.fight = fight;
            rig = new FightCameraRig(settings) { Obstacles = obstacles };
            impact = new ImpactResponse(settings.impact);
            var data = ((FightSim)fight).Data;                                 // the contact times have one source: fight.json
            for (int i = 0; i < contactMs.Length; i++) { var lines = data.Action((ActionId)i, 1).Lines; contactMs[i] = lines.Length > 0 && lines[0].ContactUs > 0 ? lines[0].ContactUs / 1000f : 0f; }
            hips = System.Array.Find(director.heroineBody.GetComponentsInChildren<Transform>(), t => t.name.EndsWith("Hips", System.StringComparison.OrdinalIgnoreCase));
            fight.HitLanded += OnHit;
            fight.FightReset += OnReset;
            snap = true;
            Present(0f);
        }

        void OnDisable() => Shader.SetGlobalFloat(RushId, 0f);             // a global outlives the scene

        void OnDestroy()
        {
            if (fight == null) return;
            fight.HitLanded -= OnHit;
            fight.FightReset -= OnReset;
        }

        void OnHit(CombatEvent e) { impact.Hit(e); }

        void OnReset(CombatEvent e) { snap = true; }

        public void Present(float dt)
        {
            if (ImpactEnabled != director.Commands.CameraImpact) ImpactEnabled = director.Commands.CameraImpact;
            var her = fight.Get(FighterId.Heroine);
            rig.VerticalFovDeg = view.fieldOfView; rig.Aspect = view.aspect;
            if (snap) { snap = false; rig.Snap(her.Position); impact.Clear(); }
            rig.Step(her, fight.Get(FighterId.Enemy).Position, director.Commands.Look, hips != null ? hips.position.y : her.Position.y, contactMs[(int)her.Action] > 0f ? Mathf.Max(her.ActionMs, 1) / contactMs[(int)her.Action] : 0f, dt);
            impact.Step(dt);
            Shader.SetGlobalFloat(RushId, impact.Rush);
            // ahead and down only: it neither turns nor tilts the background
            var eye = rig.Eye + rig.Rotation * new Vector3(0f, 0f, impact.Forward) + Vector3.down * impact.Down;
            eye.y = Mathf.Max(eye.y, settings.eyeMinHeight);
            view.transform.SetPositionAndRotation(eye, rig.Rotation);
        }
    }
}
