using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>How one strike moves the camera. Swing is in the attacker's space: x to her right, y up, z towards the target.</summary>
    [Serializable]
    public struct StrikeFeel
    {
        public ActionId action;
        public Vector3 swing;
        [Tooltip("Peak shift, as a fraction of the picture height at the heroine.")] public float push;
        [Tooltip("Peak approach, as a fraction of the camera distance.")] public float zoom;

        public StrikeFeel(ActionId action, Vector3 swing, float push, float zoom) { this.action = action; this.swing = swing; this.push = push; this.zoom = zoom; }
    }

    [Serializable]
    public sealed class ImpactSettings
    {
        [Header("Layers, to compare with and without")]
        public bool pushLayer = true;
        public bool zoomLayer = true;

        [Header("Shape")]
        [Tooltip("The push peaks this long after the contact and is nearly gone at five times it.")] public float pushPeakSeconds = 0.035f;
        [Tooltip("Same for the approach.")] public float zoomPeakSeconds = 0.08f;

        [Header("Strikes. Any other hit uses the last field")]
        public StrikeFeel[] strikes =
        {
            new StrikeFeel(ActionId.H_LIGHT_1, new Vector3(-0.6f, -0.5f, 0.6f), 0.004f, 0f),
            new StrikeFeel(ActionId.H_LIGHT_2, new Vector3(0.6f, 0.5f, 0.6f), 0.006f, 0f),
            new StrikeFeel(ActionId.H_LIGHT_3, new Vector3(-0.7f, -0.3f, 0.6f), 0.014f, 0f),
            new StrikeFeel(ActionId.H_LIGHT_4, new Vector3(0f, -0.8f, 0.6f), 0.030f, 0.05f)
        };
        public StrikeFeel otherHits = new StrikeFeel(ActionId.E_FAST, new Vector3(0f, 0f, 1f), 0.010f, 0f);

        public StrikeFeel For(ActionId action)
        {
            for (int i = 0; i < strikes.Length; i++) if (strikes[i].action == action) return strikes[i];
            return otherHits;
        }
    }
}
