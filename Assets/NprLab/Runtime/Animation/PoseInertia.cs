using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Carries the pose on screen into a new motion. When the action changes it measures how far each bone is from the new pose, and how much faster or slower
    /// it was going, and lets both die out. So nothing stops at the change: the body goes on at its speed and curves into the new motion, which plays from its first instant.
    /// </summary>
    sealed class PoseInertia
    {
        const float FastestStep = 0.5f, MostThrow = 1f, TurnPace = 16f;        // radians: carried on in the first frame, and speed times length; radians per second a large change may take

        readonly Transform[] bones;                      // the first one also keeps its position
        readonly Quaternion[] shown, before, next;
        readonly Vector3[] off, speed;
        Vector3 shownAt, beforeAt, nextAt, gap, gapSpeed;
        float clock, length, longest, lastDt, nextDt;
        bool has, starting, hipsGoOn;

        public PoseInertia(Transform[] bones)
        {
            this.bones = bones;
            shown = new Quaternion[bones.Length]; before = new Quaternion[bones.Length]; next = new Quaternion[bones.Length];
            off = new Vector3[bones.Length]; speed = new Vector3[bones.Length];
        }

        public void Forget() { has = starting = false; length = 0f; }

        /// <summary>The new motion is still mixed with the pose before it.</summary>
        public bool Settling => clock < length;

        /// <summary>How much of the old pose is left, 1 to 0.</summary>
        public float Left => clock < length ? Fade(clock / length) : 0f;

        /// <summary>When the body turned or moved under the skeleton at once: puts the remembered pose where it was seen. In the space of the first bone's parent.</summary>
        public void Reframe(Quaternion turn, Vector3 less)
        {
            shown[0] = turn * shown[0]; before[0] = turn * before[0];
            shownAt = turn * shownAt - less; beforeAt = turn * beforeAt - less;
        }

        /// <summary>Call with the new motion posed this much after the instant it starts on, before that instant is posed. A pose far from the new one takes longer, up to most. hipsToo: false when somebody else carries them on.</summary>
        public void Start(float seconds, float most, float after, bool hipsToo)
        {
            starting = has; clock = 0f; length = has ? seconds : 0f; longest = Mathf.Max(seconds, most); nextDt = after; hipsGoOn = hipsToo;
            for (int i = 0; i < bones.Length; i++) next[i] = bones[i].localRotation;
            nextAt = bones[0].localPosition;
        }

        /// <summary>dt is hers: zero during the hitstop.</summary>
        public void Apply(float dt)
        {
            if (starting)
            {
                starting = false;
                float rate = lastDt > 0f ? 1f / lastDt : 0f, farthest = 0f;
                for (int i = 0; i < bones.Length; i++)
                {
                    var now = bones[i].localRotation;
                    var was = Log(shown[i] * Quaternion.Inverse(before[i])) * rate;
                    off[i] = Log(Exp(Vector3.ClampMagnitude(was * dt, FastestStep)) * shown[i] * Quaternion.Inverse(now));
                    speed[i] = was - Log(next[i] * Quaternion.Inverse(now)) / nextDt;
                    farthest = Mathf.Max(farthest, off[i].magnitude);
                }
                length = Mathf.Clamp(farthest / TurnPace, length, longest);
                for (int i = 0; i < bones.Length; i++) speed[i] = Vector3.ClampMagnitude(speed[i], MostThrow / length);
                var went = hipsGoOn ? (shownAt - beforeAt) * rate : Vector3.zero;
                gap = shownAt + Vector3.ClampMagnitude(went * dt, 0.1f) - bones[0].localPosition;
                gapSpeed = !hipsGoOn ? Vector3.zero : Vector3.ClampMagnitude(went - (nextAt - bones[0].localPosition) / nextDt, 0.2f / length);
            }
            else clock += dt;
            if (clock >= length) return;
            float u = clock / length, u3 = u * u * u, x = Fade(u), v = length * (u + u3 * (-6f + u * (8f - 3f * u)));       // quintic: both reach the end at rest
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = Exp(off[i] * x + speed[i] * v) * bones[i].localRotation;
            bones[0].localPosition += gap * x + gapSpeed * v;
        }

        static float Fade(float u) => 1f + u * u * u * (-10f + u * (15f - 6f * u));

        /// <summary>Call with the finished pose, after the hands and feet are fixed.</summary>
        public void Record(float dt)
        {
            if (dt <= 0f && has) return;
            for (int i = 0; i < bones.Length; i++) { before[i] = has ? shown[i] : bones[i].localRotation; shown[i] = bones[i].localRotation; }
            beforeAt = has ? shownAt : bones[0].localPosition; shownAt = bones[0].localPosition;
            lastDt = dt; has = true;
        }

        /// <summary>Rotation as axis times radians, the short way round.</summary>
        static Vector3 Log(Quaternion q)
        {
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            var v = new Vector3(q.x, q.y, q.z);
            float s = v.magnitude;
            return s < 1e-6f ? v * 2f : v * (2f * Mathf.Atan2(s, q.w) / s);
        }

        static Quaternion Exp(Vector3 v)
        {
            float a = v.magnitude;
            return a < 1e-6f ? Quaternion.identity : Quaternion.AngleAxis(a * Mathf.Rad2Deg, v / a);
        }
    }
}