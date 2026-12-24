using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Turns contacts into one short camera push along the swing, plus an approach on the strong ones. No randomness, no engine calls.</summary>
    public sealed class ImpactResponse
    {
        const float MinAge = 0.008f;                     // a contact on the last step of the frame already shows in that frame

        readonly ImpactSettings settings;
        Vector3 push, pushSpeed, newPushSpeed;
        float zoom, zoomSpeed, newZoomSpeed;
        long hitTimeMs;
        bool pending;

        public ImpactResponse(ImpactSettings settings) { this.settings = settings; }

        public bool Enabled { get; set; } = true;

        /// <summary>World direction, as a fraction of the picture height.</summary>
        public Vector3 Push => push;

        /// <summary>Fraction of the camera distance.</summary>
        public float Zoom => zoom;

        public void Clear()
        {
            push = pushSpeed = newPushSpeed = Vector3.zero;
            zoom = zoomSpeed = newZoomSpeed = 0f; pending = false;
        }

        /// <summary>Call from HitLanded. The motion starts in the next Step, which belongs to the same frame.</summary>
        public void Hit(in CombatEvent hit, float attackerFacingDeg)
        {
            if (!Enabled) return;
            if (hit.Hit > 1 && hit.Action >= ActionId.H_LIGHT_1 && hit.Action <= ActionId.H_LIGHT_4) return;      // extra contacts of a light attack: ficha 4b
            var feel = settings.For(hit.Action);
            if (settings.pushLayer) newPushSpeed += FightCameraRig.Turn(attackerFacingDeg) * feel.swing.normalized * Damped.SpeedForPeak(feel.push, settings.pushPeakSeconds);
            if (settings.zoomLayer) newZoomSpeed += Damped.SpeedForPeak(feel.zoom, settings.zoomPeakSeconds);
            hitTimeMs = hit.TimeMs; pending = true;
        }

        public void Step(long fightTimeMs, float dt)
        {
            float age = pending ? Mathf.Clamp((fightTimeMs - hitTimeMs) * 0.001f, Mathf.Min(MinAge, dt), dt) : 0f;
            Relax(dt - age);
            if (!pending) return;
            pushSpeed += newPushSpeed; zoomSpeed += newZoomSpeed;
            newPushSpeed = Vector3.zero; newZoomSpeed = 0f; pending = false;
            Relax(age);
        }

        void Relax(float dt)
        {
            Damped.Follow(ref push, ref pushSpeed, Vector3.zero, Vector3.zero, 1f / settings.pushPeakSeconds, dt);
            Damped.Follow(ref zoom, ref zoomSpeed, 0f, 0f, 1f / settings.zoomPeakSeconds, dt);
        }
    }
}
