using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>What the impact adds to the camera. Shift is along the picture, in fractions of its height; dolly in fractions of the distance; angles in degrees.</summary>
    public struct CameraOffset
    {
        public Vector2 Shift;
        public float Dolly, Opening, Lean;

        public static CameraOffset operator +(in CameraOffset a, in CameraOffset b) => new CameraOffset { Shift = a.Shift + b.Shift, Dolly = a.Dolly + b.Dolly, Opening = a.Opening + b.Opening, Lean = a.Lean + b.Lean };
        public static CameraOffset operator *(in CameraOffset a, float k) => new CameraOffset { Shift = a.Shift * k, Dolly = a.Dolly * k, Opening = a.Opening * k, Lean = a.Lean * k };
    }

    /// <summary>
    /// The camera's part in each strike. The wind-up and the cut are a function of her action clock, so they hold in hitstop and need no contact;
    /// the blow is a spring that starts displaced in the very frame of the contact. No randomness: every motion follows the blade.
    /// </summary>
    public sealed class ImpactResponse
    {
        readonly ImpactSettings settings;
        CameraOffset drive, driveSpeed, kick, kickSpeed;
        float kickRate = 20f;

        public ImpactResponse(ImpactSettings settings) { this.settings = settings; }

        public bool Enabled { get; set; } = true;
        public CameraOffset Offset { get; private set; }

        public void Clear() { drive = driveSpeed = kick = kickSpeed = Offset = default; }

        /// <summary>Call from HitLanded, which comes before the Step of the same frame.</summary>
        public void Hit(in CombatEvent hit, float attackerFacingDeg, Quaternion camera)
        {
            if (!Enabled) return;
            int i = settings.Find(hit.Action);
            ref readonly var feel = ref settings.otherHits;
            if (i >= 0) feel = ref settings.strikes[i];
            float share = hit.Hit > 1 ? settings.extraHit : 1f;
            var way = OnPicture(feel.swing, attackerFacingDeg, camera);
            var blow = new CameraOffset { Shift = way * feel.push, Dolly = feel.punch, Opening = feel.opening, Lean = feel.lean * 0.5f } * share;
            // a new blow takes over from what is left of the last one instead of piling up
            kick = hit.Hit > 1 ? kick + blow : kick * 0.25f + blow;
            if (hit.Hit <= 1) { kickSpeed = default; kickRate = 4.5f / Mathf.Max(0.05f, feel.settle); }
        }

        public void Step(in FighterView heroine, float contactMs, Quaternion camera, float dt)
        {
            if (!Enabled) return;
            Spring(ref kick, ref kickSpeed, dt);
            Chase(ref drive, ref driveSpeed, Drive(heroine, contactMs, camera), dt);
            var sum = (drive + kick) * settings.strength;
            if (!settings.pushLayer) sum.Shift = default;
            if (!settings.dollyLayer) sum.Dolly = 0f;
            if (!settings.openingLayer) sum.Opening = 0f;
            if (!settings.leanLayer) sum.Lean = 0f;
            Offset = sum;
        }

        CameraOffset Drive(in FighterView heroine, float contactMs, Quaternion camera)
        {
            int i = settings.Find(heroine.Action);
            if (i < 0 || contactMs <= 0f) return default;
            ref readonly var feel = ref settings.strikes[i];
            float ms = heroine.ActionMs + settings.driveLeadMs, t = ms / contactMs, after = (ms - contactMs) / (feel.settle * 1000f);
            float windUp = Ramp(0f, 0.45f, t) * (1f - Ramp(0.55f, 0.95f, t)), cut = Ramp(0.6f, 1f, t) * (1f - Ramp(0.2f, 1.3f, after));
            float near = Ramp(0f, 0.8f, t) * (1f - Ramp(0f, 0.5f, after)), away = Ramp(0.1f, 0.8f, after) * (1f - Ramp(0.8f, 2f, after));
            return new CameraOffset
            {
                Shift = OnPicture(feel.swing, heroine.FacingDeg, camera) * (feel.follow * cut - feel.lead * windUp),
                Dolly = feel.approach * near - feel.release * away,
                Lean = feel.lean * (cut - 0.4f * windUp)
            };
        }

        /// <summary>
        /// The swing as seen on the picture. Seen from the side or from behind it keeps nearly the same size, so a strike never loses its blow because of the camera angle;
        /// only a swing straight along the view gets smaller, and then the approach carries it.
        /// </summary>
        static Vector2 OnPicture(Vector3 swing, float facingDeg, Quaternion camera)
        {
            var world = FightCameraRig.Turn(facingDeg) * swing.normalized;
            var seen = new Vector2(Vector3.Dot(world, camera * Vector3.right), Vector3.Dot(world, camera * Vector3.up));
            return seen / Mathf.Max(0.35f, seen.magnitude);
        }

        static float Ramp(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        void Chase(ref CameraOffset value, ref CameraOffset speed, in CameraOffset target, float dt)
        {
            float rate = settings.driveRate;
            Damped.Follow(ref value.Shift.x, ref speed.Shift.x, target.Shift.x, target.Shift.x, rate, dt);
            Damped.Follow(ref value.Shift.y, ref speed.Shift.y, target.Shift.y, target.Shift.y, rate, dt);
            Damped.Follow(ref value.Dolly, ref speed.Dolly, target.Dolly, target.Dolly, rate, dt);
            Damped.Follow(ref value.Lean, ref speed.Lean, target.Lean, target.Lean, rate, dt);
        }

        /// <summary>Exact solution of a damped spring at rest in zero, so 30 and 60 FPS show the same blow.</summary>
        void Spring(ref CameraOffset value, ref CameraOffset speed, float dt)
        {
            float damping = Mathf.Clamp(settings.damping, 0.2f, 0.99f), pull = kickRate * damping, turn = kickRate * Mathf.Sqrt(1f - damping * damping);
            float decay = Mathf.Exp(-pull * dt), c = Mathf.Cos(turn * dt), s = Mathf.Sin(turn * dt) / turn;
            var was = value; var fast = speed;
            value = (was * (c + pull * s) + fast * s) * decay;
            speed = (fast * (c - pull * s) + was * (-kickRate * kickRate * s)) * decay;
        }
    }
}
