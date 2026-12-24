using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Carries the pose on screen into a new motion. When the action changes it measures how far each bone is from the new pose, and how fast it was going,
    /// and lets that difference die out. The new motion plays from its first instant, so nothing waits for the transition.
    /// </summary>
    sealed class PoseInertia
    {
        readonly Transform[] bones;                      // the first one also keeps its position
        readonly Quaternion[] shown, before;
        readonly Vector3[] axis;
        readonly float[] angle, speed;
        Vector3 shownAt, beforeAt, way;
        float gap, gapSpeed, clock, length, lastDt;
        bool has, starting;

        public PoseInertia(Transform[] bones)
        {
            this.bones = bones;
            shown = new Quaternion[bones.Length]; before = new Quaternion[bones.Length];
            axis = new Vector3[bones.Length]; angle = new float[bones.Length]; speed = new float[bones.Length];
        }

        public void Forget() { has = starting = false; length = 0f; }

        /// <summary>The new motion is still mixed with the pose before it.</summary>
        public bool Settling => clock < length;

        /// <summary>When the body turned or moved under the skeleton at once: puts the remembered pose where it was seen. In the space of the first bone's parent.</summary>
        public void Reframe(Quaternion turn, Vector3 less)
        {
            shown[0] = turn * shown[0]; before[0] = turn * before[0];
            shownAt = turn * shownAt - less; beforeAt = turn * beforeAt - less;
        }

        public void Start(float seconds) { starting = has; clock = 0f; length = has ? seconds : 0f; }

        /// <summary>dt is hers: zero during the hitstop.</summary>
        public void Apply(float dt)
        {
            if (starting)
            {
                starting = false;
                float rate = lastDt > 0f ? 1f / lastDt : 0f;
                for (int i = 0; i < bones.Length; i++)
                {
                    var off = Log(shown[i] * Quaternion.Inverse(bones[i].localRotation));
                    angle[i] = off.magnitude; axis[i] = angle[i] > 1e-5f ? off / angle[i] : Vector3.up;
                    speed[i] = Vector3.Dot(Log(shown[i] * Quaternion.Inverse(before[i])), axis[i]) * rate;
                }
                way = shownAt - bones[0].localPosition; gap = way.magnitude; way = gap > 1e-6f ? way / gap : Vector3.up;
                gapSpeed = Vector3.Dot(shownAt - beforeAt, way) * rate;
            }
            clock += dt;
            if (clock >= length) return;
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = Quaternion.AngleAxis(Left(angle[i], speed[i], clock, length) * Mathf.Rad2Deg, axis[i]) * bones[i].localRotation;
            bones[0].localPosition += way * Left(gap, gapSpeed, clock, length);
        }

        /// <summary>Call with the finished pose, after the hands and feet are fixed.</summary>
        public void Record(float dt)
        {
            if (dt <= 0f && has) return;
            for (int i = 0; i < bones.Length; i++) { before[i] = has ? shown[i] : bones[i].localRotation; shown[i] = bones[i].localRotation; }
            beforeAt = has ? shownAt : bones[0].localPosition; shownAt = bones[0].localPosition;
            lastDt = dt; has = true;
        }

        /// <summary>Quintic from x with speed v to rest at zero, without crossing zero.</summary>
        static float Left(float x, float v, float t, float end)
        {
            if (x < 1e-6f) return 0f;
            v = Mathf.Min(v, 0f);
            if (v < 0f) end = Mathf.Min(end, -5f * x / v);
            if (t >= end) return 0f;
            float e2 = end * end, e3 = e2 * end, a = Mathf.Max(0f, (-8f * v * end - 20f * x) / e2);
            float p5 = -(a * e2 + 6f * v * end + 12f * x) / (2f * e3 * e2), p4 = (3f * a * e2 + 16f * v * end + 30f * x) / (2f * e2 * e2), p3 = -(3f * a * e2 + 12f * v * end + 20f * x) / (2f * e3);
            return ((((p5 * t + p4) * t + p3) * t + a * 0.5f) * t + v) * t + x;
        }

        /// <summary>Rotation as axis times radians, the short way round.</summary>
        static Vector3 Log(Quaternion q)
        {
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            var v = new Vector3(q.x, q.y, q.z);
            float s = v.magnitude;
            return s < 1e-6f ? v * 2f : v * (2f * Mathf.Atan2(s, q.w) / s);
        }
    }
}