using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// The mathematics of the fight camera, without scene objects. It stands behind her, over the right shoulder. The mouse always rules the angles;
    /// after a pause it turns by itself, slowly, until the enemy shows beside her. The horizon is always level.
    /// </summary>
    public sealed class FightCameraRig
    {
        readonly FightCameraSettings settings;
        Vector3 pivot, pivotSpeed, pivotTarget;
        float distance, distanceSpeed, distanceTarget, sinceMouse, turnSpeed;
        float turnWay;                                                // -1 or 1 while correcting, 0 at rest

        public FightCameraRig(FightCameraSettings settings)
        {
            this.settings = settings;
            YawDeg = settings.startYaw; PitchDeg = settings.startPitch; Rotation = Turn(YawDeg, PitchDeg);
        }

        /// <summary>Of the scene camera. Set before Project.</summary>
        public float VerticalFovDeg { get; set; } = 46f;
        public float Aspect { get; set; } = 16f / 9f;
        /// <summary>What the camera may not go through. Null for none.</summary>
        public Bounds[] Obstacles { get; set; }

        public float YawDeg { get; private set; }
        public float PitchDeg { get; private set; }
        public Vector3 Eye { get; private set; }
        public Quaternion Rotation { get; private set; }
        /// <summary>Degrees per second of the turn it makes by itself.</summary>
        public float AssistSpeed => turnSpeed;

        /// <summary>Jumps to the starting view. For the start and the restart, when the fighters themselves jump.</summary>
        public void Snap(Vector3 heroine)
        {
            YawDeg = settings.startYaw; PitchDeg = settings.startPitch; Rotation = Turn(YawDeg, PitchDeg);
            turnSpeed = turnWay = 0f; sinceMouse = 0f;
            pivot = pivotTarget = heroine + Vector3.up * settings.pivotHeight; pivotSpeed = Vector3.zero;
            distance = distanceTarget = Free(); distanceSpeed = 0f;
            Place();
        }

        public void Step(in FighterView heroine, Vector3 enemy, Vector2 look, float dt)
        {
            if (dt <= 0f) return;
            sinceMouse = look.sqrMagnitude > 1e-6f ? 0f : sinceMouse + dt;
            float wanted = settings.assist && sinceMouse >= settings.assistDelay ? Correction(heroine, enemy) : 0f;
            if (wanted == 0f) turnWay = 0f;
            float ease = sinceMouse < settings.assistDelay ? settings.assistLetGo : settings.assistEase;
            turnSpeed += (wanted - turnSpeed) * (1f - Mathf.Exp(-ease * dt));
            YawDeg = Mathf.Repeat(YawDeg + look.x * settings.yawPerMouseUnit + turnSpeed * dt, 360f);
            PitchDeg = Mathf.Clamp(PitchDeg - look.y * settings.pitchPerMouseUnit, settings.minPitch, settings.maxPitch);
            Rotation = Turn(YawDeg, PitchDeg);

            var target = heroine.Position + Vector3.up * settings.pivotHeight;
            Damped.Follow(ref pivot.x, ref pivotSpeed.x, pivotTarget.x, target.x, settings.followRate, dt);
            Damped.Follow(ref pivot.z, ref pivotSpeed.z, pivotTarget.z, target.z, settings.followRate, dt);
            Damped.Follow(ref pivot.y, ref pivotSpeed.y, pivotTarget.y, target.y, settings.verticalRate, dt);
            pivotTarget = target;

            float free = Free();
            Damped.Follow(ref distance, ref distanceSpeed, distanceTarget, free, free < distance ? settings.closeInRate : settings.backOffRate, dt);
            distanceTarget = free;
            Place();
        }

        /// <summary>
        /// The speed that brings the enemy beside her, or 0 when he already is well placed. Never faster than its limit,
        /// so passing him, when the way to him flips, only starts a slow turn.
        /// </summary>
        float Correction(in FighterView heroine, Vector3 enemy)
        {
            Vector3 way = enemy - heroine.Position; way.y = 0f;
            float apart = way.magnitude;
            bool moving = heroine.Action == ActionId.H_RUN, busy = !moving && heroine.Action != ActionId.H_IDLE;
            if (apart < 0.3f || !busy && apart > settings.assistRange) return 0f;
            float heading = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            if (moving && Mathf.Abs(Mathf.DeltaAngle(heroine.FacingDeg, heading)) > 135f) return 0f;        // she is leaving: let her

            float beside = Mathf.DeltaAngle(YawDeg, heading);         // positive: he is to the right of the view
            float least = Mathf.Lerp(settings.clearNear, settings.clearFar, Mathf.InverseLerp(1.2f, 4f, apart)), most = least + settings.deadZone;
            if (turnWay != 0f) { least += settings.settleInside; most -= settings.settleInside; }
            if (Mathf.Repeat(beside - least, 360f) <= most - least) return 0f;
            // both ways round to the zone; the one already begun stays unless it gets clearly longer, or she could make it swing by moving behind
            float right = Mathf.Repeat(beside - most, 360f), leftward = Mathf.Repeat(least - beside, 360f);
            float left = right - turnWay * 60f <= leftward + turnWay * 60f ? right : -leftward;
            if (Mathf.Abs(left) < 0.2f) return 0f;
            turnWay = Mathf.Sign(left);
            float limit = busy ? Mathf.Lerp(settings.assistSpeedInStrike, settings.assistSpeedInStrikeFar, Mathf.InverseLerp(20f, 90f, Mathf.Abs(left))) : settings.assistSpeed;
            return Mathf.Clamp(left * settings.assistArrive, -limit, limit);
        }

        Vector3 Shoulder => pivot + Rotation * new Vector3(settings.shoulder, 0f, 0f);

        void Place()
        {
            var eye = Shoulder + Rotation * new Vector3(0f, 0f, -distance);
            eye.y = Mathf.Max(eye.y, settings.eyeMinHeight);
            Eye = eye;
        }

        /// <summary>How far back the eye may go before an obstacle.</summary>
        float Free()
        {
            float free = settings.distance;
            if (Obstacles == null) return free;
            var ray = new Ray(Shoulder, Rotation * Vector3.back);
            for (int i = 0; i < Obstacles.Length; i++)
            {
                var box = Obstacles[i]; box.Expand(settings.obstacleMargin * 2f);
                if (box.IntersectRay(ray, out float at)) free = Mathf.Min(free, Mathf.Max(at, settings.minDistance));
            }
            return free;
        }

        /// <summary>Picture coordinates from 0 to 1, with y up. False when the point is behind the eye.</summary>
        public bool Project(Vector3 point, out Vector2 picture)
        {
            var p = new Quaternion(-Rotation.x, -Rotation.y, -Rotation.z, Rotation.w) * (point - Eye);
            float half = Mathf.Tan(VerticalFovDeg * 0.5f * Mathf.Deg2Rad) * p.z;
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
    }
}
