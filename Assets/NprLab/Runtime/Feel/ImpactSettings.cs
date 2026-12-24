using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>One soft push of the camera towards the picture, in metres. Never a turn, a lean or a change of lens: those cause motion sickness.</summary>
    [Serializable]
    public struct StrikeFeel
    {
        public ActionId action;
        [Tooltip("Which hit of the strike, from 1.")] public int hit;
        public float forward;
        public float riseSeconds, returnSeconds;
    }

    [Serializable]
    public sealed class ImpactSettings
    {
        [Tooltip("The single scale: 0 is nothing, 1 is the value of the table.")] public float strength = 1f;
        [Tooltip("Hits that are not here do not move the camera: their weight comes from hitstop, animation and effects.")]
        public StrikeFeel[] strikes = { new StrikeFeel { action = ActionId.H_LIGHT_4, hit = 3, forward = 0.16f, riseSeconds = 0.12f, returnSeconds = 0.4f } };
    }
}
