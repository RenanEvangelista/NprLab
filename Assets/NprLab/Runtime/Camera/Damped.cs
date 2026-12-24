using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Critically damped follow, solved exactly while the target moves in a straight line during the frame.
    /// It never overshoots a still target, and 30 and 60 FPS give the same path.
    /// </summary>
    public static class Damped
    {
        /// <summary>Rate is in 1/s: a target moving at speed v is followed 2v/rate behind.</summary>
        public static void Follow(ref float value, ref float speed, float targetBefore, float targetNow, float rate, float dt)
        {
            if (dt <= 0f) return;
            float slope = (targetNow - targetBefore) / dt, lag = 2f * slope / rate;
            float gap = value - targetBefore + lag, b = speed - slope + rate * gap, decay = Mathf.Exp(-rate * dt);
            value = targetNow - lag + (gap + b * dt) * decay;
            speed = slope + (b - rate * (gap + b * dt)) * decay;
        }

        public static void Follow(ref Vector3 value, ref Vector3 speed, Vector3 targetBefore, Vector3 targetNow, float rate, float dt)
        {
            Follow(ref value.x, ref speed.x, targetBefore.x, targetNow.x, rate, dt);
            Follow(ref value.y, ref speed.y, targetBefore.y, targetNow.y, rate, dt);
            Follow(ref value.z, ref speed.z, targetBefore.z, targetNow.z, rate, dt);
        }

        /// <summary>Speed that, given to a resting value with rate 1/peakSeconds, makes it peak at this height after peakSeconds.</summary>
        public static float SpeedForPeak(float peak, float peakSeconds) => peak * 2.7182818f / peakSeconds;
    }
}
