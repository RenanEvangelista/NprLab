using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// The mathematics of the fight camera, without scene objects. Only the mouse turns it: following and framing just move the eye,
    /// so a held movement key keeps its world direction.
    /// </summary>
    public sealed class FightCameraRig
    {
        readonly FightCameraSettings settings;
        Vector3 aim, aimSpeed, aimTarget;
        float distance, distanceSpeed, distanceTarget;

        public FightCameraRig(FightCameraSettings settings)
        {
            this.settings = settings;
            YawDeg = settings.startYaw; PitchDeg = settings.startPitch; Rotation = Turn(YawDeg, PitchDeg);
        }

        /// <summary>Of the scene camera. Set before Snap and Step.</summary>
        public float VerticalFovDeg { get; set; } = 46f;
        public float Aspect { get; set; } = 16f / 9f;

        public float YawDeg { get; private set; }
        public float PitchDeg { get; private set; }
        public Vector3 Eye { get; private set; }
        public Quaternion Rotation { get; private set; }

        /// <summary>Jumps to the final framing and keeps the angles. For the start and the restart, when the fighters themselves jump.</summary>
        public void Snap(Vector3 heroine, Vector3 enemy)
        {
            aim = aimTarget = AimFor(heroine, enemy); aimSpeed = Vector3.zero;
            distance = distanceTarget = DistanceFor(heroine, enemy); distanceSpeed = 0f;
        }

        public void Step(Vector3 heroine, Vector3 enemy, Vector2 look, float dt)
        {
            YawDeg = Mathf.Clamp(YawDeg + look.x * settings.yawPerMouseUnit, settings.minYaw, settings.maxYaw);
            PitchDeg = Mathf.Clamp(PitchDeg - look.y * settings.pitchPerMouseUnit, settings.minPitch, settings.maxPitch);
            Rotation = Turn(YawDeg, PitchDeg);

            var newAim = AimFor(heroine, enemy);
            Damped.Follow(ref aim, ref aimSpeed, aimTarget, newAim, settings.aimRate, dt);
            aimTarget = newAim;

            // the target opens at once and closes slowly; the follow itself has a single rate, so it never overshoots or depends on the frame rate
            float needed = DistanceFor(heroine, enemy);
            float held = Mathf.Max(needed, needed + (distanceTarget - needed) * Mathf.Exp(-settings.closeRate * dt));
            Damped.Follow(ref distance, ref distanceSpeed, distanceTarget, held, settings.distanceRate, dt);
            distanceTarget = held;
        }

        /// <summary>Places the eye. Push is a fraction of the picture height, zoom a fraction of the distance; both add to the follow without feeding it.</summary>
        public void Place(Vector3 push, float zoom)
        {
            var back = Rotation * Vector3.back;
            float d = distance;
            if (back.x > 1e-4f) d = Mathf.Min(d, (settings.eyeMaxX - aim.x) / back.x);
            else if (back.x < -1e-4f) d = Mathf.Min(d, (settings.eyeMaxX + aim.x) / -back.x);
            if (back.z > 1e-4f) d = Mathf.Min(d, (settings.eyeMaxZ - aim.z) / back.z);

            float pictureHeight = 2f * d * HalfHeight;
            var eye = aim + back * (d * (1f - zoom)) + push * pictureHeight;
            eye.y = Mathf.Max(eye.y, settings.eyeMinHeight);
            Eye = eye;
        }

        /// <summary>Picture coordinates from 0 to 1, with y up. False when the point is behind the eye.</summary>
        public bool Project(Vector3 point, out Vector2 picture)
        {
            var p = InCamera(point - Eye);
            float half = HalfHeight * p.z;
            picture = half > 1e-4f ? new Vector2(0.5f + 0.5f * p.x / (half * Aspect), 0.5f + 0.5f * p.y / half) : Vector2.zero;
            return half > 1e-4f;
        }

        /// <summary>Quaternion.Euler(pitch, yaw, 0) without the call into the engine, so the rig also runs outside Unity.</summary>
        public static Quaternion Turn(float yawDeg, float pitchDeg = 0f)
        {
            float y = yawDeg * Mathf.Deg2Rad * 0.5f, p = pitchDeg * Mathf.Deg2Rad * 0.5f;
            float sy = Mathf.Sin(y), cy = Mathf.Cos(y), sp = Mathf.Sin(p), cp = Mathf.Cos(p);
            return new Quaternion(cy * sp, sy * cp, -sy * sp, cy * cp);
        }

        Vector3 AimFor(Vector3 heroine, Vector3 enemy) =>
            heroine + Vector3.ClampMagnitude((enemy - heroine) * settings.enemyWeight, settings.maxAimOffset) + Vector3.up * settings.aimHeight;

        /// <summary>Grows with the separation, and more when somebody close to the lens would be cut.</summary>
        float DistanceFor(Vector3 heroine, Vector3 enemy)
        {
            float d = Mathf.Lerp(settings.nearDistance, settings.apartDistance, Mathf.InverseLerp(settings.nearSeparation, settings.farSeparation, (enemy - heroine).magnitude));
            return Mathf.Min(settings.maxDistance, Mathf.Max(d, Mathf.Max(DistanceToFit(heroine), DistanceToFit(enemy))));
        }

        /// <summary>Distance from the aim at which this whole body is inside the picture, margin included.</summary>
        float DistanceToFit(Vector3 body)
        {
            Vector3 feet = InCamera(body - aim), head = InCamera(body + Vector3.up * settings.bodyHeight - aim);
            float half = HalfHeight * (1f - settings.pictureMargin);
            float tall = Mathf.Max(Mathf.Abs(feet.y) / half - feet.z, Mathf.Abs(head.y) / half - head.z);
            float wide = (Mathf.Max(Mathf.Abs(feet.x), Mathf.Abs(head.x)) + settings.bodyRadius) / (half * Aspect) - Mathf.Min(feet.z, head.z);
            return Mathf.Max(tall, wide) + settings.bodyRadius;
        }

        float HalfHeight => Mathf.Tan(VerticalFovDeg * 0.5f * Mathf.Deg2Rad);

        Vector3 InCamera(Vector3 offset) => new Quaternion(-Rotation.x, -Rotation.y, -Rotation.z, Rotation.w) * offset;
    }
}
