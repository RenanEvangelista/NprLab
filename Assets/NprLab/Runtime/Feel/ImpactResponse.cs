using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>The camera's part in a hit: goes forward and down once and comes back once, with no speed jump at either end, and speed lines for an instant.</summary>
    public sealed class ImpactResponse
    {
        readonly ImpactSettings settings;
        StrikeFeel now;
        float seconds = -1f, fromForward, fromDown;

        public ImpactResponse(ImpactSettings settings) { this.settings = settings; }

        public bool Enabled { get; set; } = true;
        /// <summary>Metres towards the picture.</summary>
        public float Forward { get; private set; }
        /// <summary>Metres towards the floor.</summary>
        public float Down { get; private set; }
        /// <summary>Speed lines, from 1 at the contact to 0. In real time, so they live on through the hitstop.</summary>
        public float Rush { get; private set; }

        public void Clear() { seconds = -1f; Forward = Down = Rush = 0f; }

        /// <summary>Call from HitLanded, which comes before the Step of the same frame.</summary>
        public void Hit(in CombatEvent hit)
        {
            if (!Enabled) return;
            for (int i = 0; i < settings.strikes.Length; i++)
            {
                ref readonly var s = ref settings.strikes[i];
                if (s.action != hit.Action || s.hit != hit.Hit) continue;
                if (seconds >= 0f && s.forward < now.forward && seconds < now.riseSeconds) return;      // a weaker one does not cut a stronger one that is still going in
                now = s; seconds = 0f; fromForward = Forward; fromDown = Down;             // from where it is, so two blows in a row never jump
                return;
            }
        }

        public void Step(float dt)
        {
            if (seconds < 0f) return;
            Rush = now.rushSeconds > 0f ? Mathf.Clamp01(settings.strength) * Mathf.Clamp01(1f - seconds / now.rushSeconds) : 0f;      // whole in the frame of the contact
            seconds += dt;
            float back = seconds - now.riseSeconds;
            if (back >= now.returnSeconds) { Clear(); return; }
            float part = back < 0f ? Mathf.SmoothStep(0f, 1f, seconds / now.riseSeconds) : Mathf.SmoothStep(1f, 0f, back / now.returnSeconds);
            Forward = At(fromForward, settings.strength * now.forward, back, part);
            Down = At(fromDown, settings.strength * now.drop, back, part);
        }

        static float At(float from, float peak, float back, float part) => back < 0f ? Mathf.Lerp(from, peak, part) : peak * part;
    }
}