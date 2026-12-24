using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>The camera's part in a hit: goes forward once and comes back once, with no speed jump at either end.</summary>
    public sealed class ImpactResponse
    {
        readonly ImpactSettings settings;
        StrikeFeel now;
        float seconds = -1f;

        public ImpactResponse(ImpactSettings settings) { this.settings = settings; }

        public bool Enabled { get; set; } = true;
        /// <summary>Metres towards the picture.</summary>
        public float Forward { get; private set; }

        public void Clear() { seconds = -1f; Forward = 0f; }

        /// <summary>Call from HitLanded, which comes before the Step of the same frame.</summary>
        public void Hit(in CombatEvent hit)
        {
            if (!Enabled || seconds >= 0f) return;                    // one at a time
            for (int i = 0; i < settings.strikes.Length; i++)
                if (settings.strikes[i].action == hit.Action && settings.strikes[i].hit == hit.Hit) { now = settings.strikes[i]; seconds = 0f; return; }
        }

        public void Step(float dt)
        {
            if (seconds < 0f) return;
            seconds += dt;
            float back = seconds - now.riseSeconds;
            if (back >= now.returnSeconds) { Clear(); return; }
            Forward = settings.strength * now.forward * (back < 0f ? Mathf.SmoothStep(0f, 1f, seconds / now.riseSeconds) : Mathf.SmoothStep(1f, 0f, back / now.returnSeconds));
        }
    }
}
