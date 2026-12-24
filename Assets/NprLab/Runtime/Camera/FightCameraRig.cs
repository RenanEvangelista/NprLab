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
        Vector2 shift, shiftSpeed, shiftTarget;                       // of the eye, along the picture: x right, y up
        float side = 1f;                                              // side of the lens where he passes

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
            shift = shiftTarget = ShiftFor(heroine, enemy); shiftSpeed = Vector2.zero;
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

            var newShift = ShiftFor(heroine, enemy);
            Damped.Follow(ref shift.x, ref shiftSpeed.x, shiftTarget.x, newShift.x, settings.shiftRate, dt);
            Damped.Follow(ref shift.y, ref shiftSpeed.y, shiftTarget.y, newShift.y, settings.shiftRate, dt);
            shiftTarget = newShift;
        }

        /// <summary>From the eye to the plane where the fighters are.</summary>
        public float Distance { get; private set; }

        /// <summary>Places the eye. The impact is added outside, on top of this pose, so it feeds neither the follow nor her commands.</summary>
        public void Place()
        {
            var back = Rotation * Vector3.back;
            var middle = aim + Rotation * new Vector3(shift.x, shift.y, 0f);
            float d = distance;
            if (back.x > 1e-4f) d = Mathf.Min(d, (settings.eyeMaxX - middle.x) / back.x);
            else if (back.x < -1e-4f) d = Mathf.Min(d, (settings.eyeMaxX + middle.x) / -back.x);
            if (back.z > 1e-4f) d = Mathf.Min(d, (settings.eyeMaxZ - middle.z) / back.z);

            Distance = d;
            var eye = middle + back * d;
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

        /// <summary>Grows with the separation, and more when somebody would not fit whole.</summary>
        float DistanceFor(Vector3 heroine, Vector3 enemy)
        {
            float d = Mathf.Lerp(settings.nearDistance, settings.apartDistance, Mathf.InverseLerp(settings.nearSeparation, settings.farSeparation, (enemy - heroine).magnitude));
            float high = HalfHeight * (1f - settings.pictureMargin), wide = high * Aspect;
            float tall = Reach(new Vector3(0f, 1f, -high), heroine, enemy) + Reach(new Vector3(0f, -1f, -high), heroine, enemy);
            float broad = Reach(new Vector3(1f, 0f, -wide), heroine, enemy) + Reach(new Vector3(-1f, 0f, -wide), heroine, enemy);
            return Mathf.Min(settings.maxDistance, Mathf.Max(d, Mathf.Max(tall / (2f * high), broad / (2f * wide))));
        }

        /// <summary>The smallest shift that puts everybody inside at the current distance. She wins when both do not fit.</summary>
        Vector2 ShiftFor(Vector3 heroine, Vector3 enemy)
        {
            float high = HalfHeight * (1f - settings.pictureMargin), wide = high * Aspect;
            float forHim = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(settings.letGoFrom, settings.letGoTo, (enemy - heroine).magnitude));
            float y = forHim > 0f ? forHim * Inside(0f, 1, high, enemy, heroine, settings.enemyTop) : 0f;
            float x = forHim > 0f ? forHim * Inside(0f, 0, wide, enemy, heroine, settings.enemyTop) : 0f;
            return new Vector2(Inside(PassBy(x, heroine, enemy), 0, wide, heroine, enemy, settings.heroineTop), Inside(y, 1, high, heroine, enemy, settings.heroineTop));
        }

        float Inside(float wanted, int axis, float half, Vector3 body, Vector3 other, float top)
        {
            var normal = new Vector3(0f, 0f, -half);
            normal[axis] = 1f; float least = Reach(normal, body, other, top) - half * distance;
            normal[axis] = -1f; float most = half * distance - Reach(normal, body, other, top);
            return least > most ? (least + most) * 0.5f : Mathf.Clamp(wanted, least, most);
        }

        /// <summary>When he is far from her and on the lens side, slides the eye so he neither covers her nor stands at the lens.</summary>
        float PassBy(float x, Vector3 heroine, Vector3 enemy)
        {
            Vector3 her = InCamera(heroine - aim), him = InCamera(enemy - aim);
            float toHim = him.z + distance, toHer = her.z + distance, apart = toHer - toHim;
            float atLens = settings.lensClearance * Mathf.SmoothStep(1f, 0f, (Mathf.Abs(toHim) - settings.lensClearance) / settings.lensClearanceFade);
            // sideways distance from the eye to him that opens the view of her, when she is about straight ahead
            float inFront = toHim > 0f && apart > 0f ? settings.viewClearance * toHer / apart * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(settings.farSeparation - settings.viewClearanceFade, settings.farSeparation, apart)) : 0f;
            float room = Mathf.Max(atLens, Mathf.Min(inFront, settings.lensClearance));
            float beside = side * (him.x - x);
            // changes side only when he is clearly on the other one; in line with her he is near zero, where any noise would choose
            if (beside < -settings.sideHold) { side = -side; beside = -beside; }
            return x - side * Mathf.Max(0f, room - beside);
        }

        float Reach(Vector3 normal, Vector3 heroine, Vector3 enemy) => Mathf.Max(Reach(normal, heroine, enemy, settings.heroineTop), Reach(normal, enemy, heroine, settings.enemyTop));

        /// <summary>
        /// How far the fighter goes along a direction given in camera space, measured from the aim. Its shape is three level circles: hem, head and weapon.
        /// The coat hangs away from the other fighter, whom both face in combat; the real facing would move the camera at every turn.
        /// </summary>
        float Reach(Vector3 normal, Vector3 body, Vector3 other, float top)
        {
            var world = Rotation * normal;
            var hem = Vector3.ClampMagnitude(body - other, 1f) * (settings.coatLength - settings.coatRadius);
            float level = Mathf.Sqrt(world.x * world.x + world.z * world.z), feet = Vector3.Dot(world, body - aim);
            return feet + Mathf.Max(Vector3.Dot(world, hem) + level * settings.coatRadius,
                Mathf.Max(level * settings.bodyRadius + world.y * settings.bodyHeight, level * settings.weaponRadius + world.y * top));
        }
        float HalfHeight => Mathf.Tan(VerticalFovDeg * 0.5f * Mathf.Deg2Rad);

        Vector3 InCamera(Vector3 offset) => new Quaternion(-Rotation.x, -Rotation.y, -Rotation.z, Rotation.w) * offset;
    }
}
