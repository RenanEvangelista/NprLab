using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// The mathematics of the fight camera, without scene objects. It stands behind her, over the right shoulder. The mouse always rules the angles;
    /// after a pause it turns by itself, slowly, until the enemy shows beside her. During a strike it may turn in one faster curve, and moves a little with the strike.
    /// The horizon is always level.
    /// </summary>
    public sealed class FightCameraRig
    {
        readonly FightCameraSettings settings;
        Vector3 pivot, pivotSpeed, pivotTarget;
        float distance, distanceSpeed, distanceTarget, sinceMouse, turnSpeed;
        float turnWay;                                                // -1 or 1 while correcting, 0 at rest
        bool reframing;
        float turnAccel, reframeLeft, reframeGoal, reframeGap, misplaced, heading;       // reframeGoal: where he should be beside her, in degrees
        float side = 1f, shoulder, shoulderSpeed;                      // which side of her he shows on: 1 right, -1 left
        float open, openSpeed, tilt, tiltSpeed, jump, jumpSpeed;      // of the combo: part of the distance, degrees, metres
        float hipsBefore = -1f, riseTarget, charged;
        bool plunging;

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
        /// <summary>Framing of the combo: the fast turn, the strikes and the jump. Off, only the follow and the slow turn stay.</summary>
        public bool Combo { get; set; } = true;
        public bool Reframing => reframing;
        /// <summary>Degrees per second of the turn it makes by itself.</summary>
        public float AssistSpeed => turnSpeed;

        /// <summary>Jumps to the starting view. For the start and the restart, when the fighters themselves jump.</summary>
        public void Snap(Vector3 heroine)
        {
            YawDeg = settings.startYaw; PitchDeg = settings.startPitch; Rotation = Turn(YawDeg, PitchDeg);
            turnSpeed = turnWay = turnAccel = misplaced = 0f; sinceMouse = 0f; reframing = false;
            side = 1f; shoulder = settings.shoulder; shoulderSpeed = 0f;
            open = openSpeed = tilt = tiltSpeed = jump = jumpSpeed = riseTarget = charged = 0f; hipsBefore = -1f; plunging = false;
            pivot = pivotTarget = heroine + Vector3.up * settings.pivotHeight; pivotSpeed = Vector3.zero;
            heading = YawDeg; distance = distanceTarget = Free(); distanceSpeed = 0f;
            Place();
        }

        /// <summary>Hips: metres above the floor. Phase: time of the strike over the time of its contact, 0 when there is no strike.</summary>
        public void Step(in FighterView heroine, Vector3 enemy, Vector2 look, float hips, float phase, float dt)
        {
            if (dt <= 0f) return;
            sinceMouse = look.sqrMagnitude > 1e-6f ? 0f : sinceMouse + dt;
            Vector3 way = enemy - heroine.Position; way.y = 0f;
            if (way.sqrMagnitude > 0.09f) heading = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;                  // one inside the other there is no way to him: keep the last
            if (!Reframe(heroine, enemy, way.magnitude, phase > 0f, dt))
            {
                float wanted = settings.assist && sinceMouse >= settings.assistDelay ? Correction(heroine, way.magnitude, phase > 0f) : 0f;
                if (wanted == 0f) turnWay = 0f;
                float ease = sinceMouse < settings.assistDelay ? settings.assistLetGo : settings.assistEase;
                turnSpeed += (wanted - turnSpeed) * (1f - Mathf.Exp(-ease * dt));
                YawDeg += turnSpeed * dt;
            }
            YawDeg = Mathf.Repeat(YawDeg + look.x * settings.yawPerMouseUnit, 360f);
            PitchDeg = Mathf.Clamp(PitchDeg - look.y * settings.pitchPerMouseUnit, settings.minPitch, settings.maxPitch);
            Side(way.magnitude, phase > 0f, dt);
            Frame(heroine, enemy.y, hips, phase, dt);
            Rotation = Turn(YawDeg, Mathf.Clamp(PitchDeg + tilt, settings.minPitch, settings.maxPitch));
            var target = heroine.Position + Vector3.up * settings.pivotHeight;
            if (Combo && settings.jumpFraming) target.y -= heroine.Position.y;     // the jump framing owns the height: her hips already carry it
            Damped.Follow(ref pivot.x, ref pivotSpeed.x, pivotTarget.x, target.x, settings.followRate, dt);
            Damped.Follow(ref pivot.z, ref pivotSpeed.z, pivotTarget.z, target.z, settings.followRate, dt);
            Damped.Follow(ref pivot.y, ref pivotSpeed.y, pivotTarget.y, target.y, settings.verticalRate, dt);
            pivotTarget = target;

            float free = Free();
            Damped.Follow(ref distance, ref distanceSpeed, distanceTarget, free, free < distance ? settings.closeInRate : settings.backOffRate, dt);
            distanceTarget = free;
            Place();
        }

        /// <summary>Stays on the shoulder that shows him; back to the right one when they part.</summary>
        void Side(float apart, bool striking, float dt)
        {
            float beside = Mathf.DeltaAngle(YawDeg, heading);
            if (!Combo || !settings.switchShoulder || apart > settings.assistRange) side = 1f;
            else if (reframing) side = Mathf.Sign(reframeGoal);
            else if (striking && Mathf.Abs(beside) > 15f && Mathf.Abs(beside) < 90f) side = Mathf.Sign(beside);
            Damped.Follow(ref shoulder, ref shoulderSpeed, side * settings.shoulder, side * settings.shoulder, settings.shoulderRate, dt);
        }

        /// <summary>The small moves that go with the strike and the jump. Only targets change with the action; what is seen is one long curve.</summary>
        void Frame(in FighterView heroine, float enemyHeight, float hips, float phase, float dt)
        {
            float near = 0f, lower = 0f, rise = 0f;
            if (Combo && settings.strikeFraming && phase > 0f)
                for (int i = 0; i < settings.framing.Length; i++)
                    if (settings.framing[i].action == heroine.Action)
                    {
                        ref readonly var f = ref settings.framing[i];
                        near = phase < 1f ? f.before : f.after; lower = phase < 1f ? f.beforePitch : f.afterPitch;
                    }
            charged = heroine.Action == ActionId.H_HEAVY && phase < 1f ? charged + (heroine.Charging ? dt : 0f) : 0f;
            if (Combo && settings.strikeFraming && charged > 0f) near -= settings.chargeClose * Mathf.Clamp01(charged / settings.chargeSeconds);

            if (Combo && settings.jumpFraming) rise = Mathf.Max(Mathf.Max(0f, hips - settings.hipsHeight - settings.hipsIgnore) * (heroine.Airborne ? settings.launchRise : settings.jumpRise), enemyHeight * settings.enemyRise);
            rise = Mathf.Min(rise, settings.mostRise);
            // the drop of a blow is three frames: following it would hide it, so the height waits for the contact
            bool falling = hipsBefore >= 0f && hipsBefore - hips > settings.plungeSpeed * dt;
            hipsBefore = hips;
            plunging = phase > 0f && phase < 1f && (plunging || falling && jump > 0.1f);
            if (plunging) rise = Mathf.Max(rise, riseTarget);
            riseTarget = rise;

            near = Mathf.Clamp(near * settings.comboStrength, -settings.mostOpen, settings.mostOpen);
            lower *= settings.comboStrength; rise *= settings.comboStrength;
            Damped.Follow(ref open, ref openSpeed, near, near, settings.framingRate, dt);
            Damped.Follow(ref tilt, ref tiltSpeed, lower, lower, settings.framingRate, dt);
            Damped.Follow(ref jump, ref jumpSpeed, rise, rise, settings.jumpRate, dt);
        }

        /// <summary>
        /// The turn of the middle of the combo: one curve that starts and ends with no speed and no acceleration, aimed at a goal that may move meanwhile.
        /// The mouse ends it at once. True while it owns the turn.
        /// </summary>
        bool Reframe(in FighterView heroine, Vector3 enemy, float apart, bool striking, float dt)
        {
            if (!Combo || !settings.reframe || sinceMouse < settings.reframeDelay) { reframing = false; misplaced = 0f; return false; }
            if (!reframing)
            {
                misplaced = striking && apart > 0.3f && Misplaced(heroine.Position, enemy) ? misplaced + dt : 0f;
                if (misplaced < 0.06f) return false;                   // not for a body that only goes by
                reframing = true; misplaced = 0f; turnAccel = 0f; turnWay = 0f;
                Plan(apart);
            }
            float gap = Mathf.DeltaAngle(YawDeg, heading - reframeGoal);
            if (Mathf.Abs(Mathf.DeltaAngle(gap, reframeGap)) > 50f) { Plan(apart); gap = Mathf.DeltaAngle(YawDeg, heading - reframeGoal); }      // they crossed: a new curve from this speed
            // the least abrupt way from here, at this speed, to the goal at rest, solved again in small steps
            int steps = Mathf.CeilToInt(dt * 240f - 1e-3f);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                float t = Mathf.Max(reframeLeft, 0.12f);
                turnAccel += (60f * gap / (t * t * t) - 36f * turnSpeed / (t * t) - 9f * turnAccel / t) * h;
                turnSpeed += turnAccel * h;
                YawDeg += turnSpeed * h; gap -= turnSpeed * h; reframeLeft -= h;
            }
            reframeGap = gap;
            if (reframeLeft <= 0f && Mathf.Abs(gap) < 0.5f && Mathf.Abs(turnSpeed) < 6f || reframeLeft < -0.5f) reframing = false;
            return true;
        }

        /// <summary>The closest good place for him, on either side of her.</summary>
        void Plan(float apart)
        {
            float beside = Mathf.DeltaAngle(YawDeg, heading), inside = settings.settleInside, least = Least(apart, true) + inside, most = Least(apart, true) + settings.deadZone - inside;
            float right = Nearest(beside, least, most), left = Nearest(beside, -most, -least);
            reframeGoal = !settings.switchShoulder || Mathf.Abs(Mathf.DeltaAngle(beside, right)) <= Mathf.Abs(Mathf.DeltaAngle(beside, left)) ? right : left;
            reframeGap = Mathf.DeltaAngle(YawDeg, heading - reframeGoal);
            reframeLeft = Mathf.Max(settings.reframeSeconds, 1.875f * Mathf.Abs(reframeGap) / settings.reframeSpeed);
        }

        static float Nearest(float beside, float least, float most) =>
            beside >= least && beside <= most ? beside : Mathf.Abs(Mathf.DeltaAngle(beside, least)) < Mathf.Abs(Mathf.DeltaAngle(beside, most)) ? least : most;

        /// <summary>He is out of the picture or near its side, one hides the other, or the camera is no longer behind her.</summary>
        bool Misplaced(Vector3 heroine, Vector3 enemy)
        {
            const float Chest = 1.1f, HalfBody = 0.32f;
            if (Mathf.Abs(Mathf.DeltaAngle(YawDeg, heading)) > settings.reframeBeside) return true;
            if (!Project(enemy + Vector3.up * Chest, out var him) || him.x < settings.reframeEdge || him.x > 1f - settings.reframeEdge) return true;
            if (!Project(heroine + Vector3.up * Chest, out var her)) return false;
            var ahead = Rotation * Vector3.forward;
            float scale = HalfBody / (2f * Mathf.Tan(VerticalFovDeg * 0.5f * Mathf.Deg2Rad) * Aspect);
            float hers = scale / Mathf.Max(Vector3.Dot(heroine - Eye, ahead), 0.5f), his = scale / Mathf.Max(Vector3.Dot(enemy - Eye, ahead), 0.5f);
            return Mathf.Min(hers + his - Mathf.Abs(him.x - her.x), 2f * Mathf.Min(hers, his)) > settings.reframeCover * 2f * Mathf.Min(hers, his);
        }

        float Least(float apart, bool striking) => Mathf.Lerp(striking && Combo ? Mathf.Max(settings.clearStrike, settings.clearNear) : settings.clearNear, settings.clearFar, Mathf.InverseLerp(1.2f, 4f, apart));

        /// <summary>
        /// The speed that brings the enemy beside her, or 0 when he already is well placed. Never faster than its limit,
        /// so passing him, when the way to him flips, only starts a slow turn.
        /// </summary>
        float Correction(in FighterView heroine, float apart, bool striking)
        {
            bool moving = heroine.Action == ActionId.H_RUN, busy = !moving && heroine.Action != ActionId.H_IDLE;
            if (apart < 0.3f || !busy && apart > settings.assistRange) return 0f;
            if (moving && Mathf.Abs(Mathf.DeltaAngle(heroine.FacingDeg, heading)) > 135f) return 0f;        // she is leaving: let her

            float beside = Mathf.DeltaAngle(YawDeg, heading);         // positive: he is to the right of the view
            float least = Least(apart, striking), most = least + settings.deadZone, left = side > 0f ? Outside(beside, least, most) : Outside(beside, -most, -least);
            if (Combo && settings.reframe && settings.switchShoulder && striking)                 // during a strike the other side is as good, if it is closer
            {
                float other = side > 0f ? Outside(beside, -most, -least) : Outside(beside, least, most);
                if (Mathf.Abs(other) + 10f < Mathf.Abs(left)) left = other;
            }
            if (Mathf.Abs(left) < 0.2f) return 0f;
            turnWay = Mathf.Sign(left);
            float limit = busy ? Mathf.Lerp(settings.assistSpeedInStrike, settings.assistSpeedInStrikeFar, Mathf.InverseLerp(20f, 90f, Mathf.Abs(left))) : settings.assistSpeed;
            return Mathf.Clamp(left * settings.assistArrive, -limit, limit);
        }

        /// <summary>Degrees the camera has to turn to bring him into a zone; 0 inside it.</summary>
        float Outside(float beside, float least, float most)
        {
            if (turnWay != 0f) { least += settings.settleInside; most -= settings.settleInside; }
            if (Mathf.Repeat(beside - least, 360f) <= most - least) return 0f;
            // both ways round to the zone; the one already begun stays unless it gets clearly longer, or she could make it swing by moving behind
            float right = Mathf.Repeat(beside - most, 360f), leftward = Mathf.Repeat(least - beside, 360f);
            return right - turnWay * 60f <= leftward + turnWay * 60f ? right : -leftward;
        }

        Vector3 Shoulder => pivot + Vector3.up * jump + Rotation * new Vector3(shoulder, 0f, 0f);

        void Place()
        {
            // outside the follow of the distance, which is slow on purpose after an obstacle; with one behind, it only comes closer
            float opened = Mathf.Min(open + jump * settings.jumpOpen, settings.mostOpen);
            if (distanceTarget < settings.distance) opened = Mathf.Min(opened, 0f);
            var eye = Shoulder + Rotation * new Vector3(0f, 0f, -distance * (1f + opened));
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
