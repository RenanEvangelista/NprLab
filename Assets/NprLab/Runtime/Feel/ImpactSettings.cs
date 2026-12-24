using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>One soft push of the camera towards the picture, in metres. Never a turn, a lean or a change of lens: those cause motion sickness.</summary>
    [Serializable]
    public struct StrikeFeel
    {
        public ActionId action;
        [Tooltip("Which hit of the strike, from 1. The first is the contact of the clip.")] public int hit;
        [Tooltip("Metres towards the picture, out and back once.")] public float forward;
        [Tooltip("Metres down, out and back together with it.")] public float drop;
        public float riseSeconds, returnSeconds;
        [Tooltip("Speed lines at the border of the picture: whole at the contact, gone after these seconds. 0 for none.")] public float rushSeconds;
    }

    [Serializable]
    public sealed class ImpactSettings
    {
        [Tooltip("The single scale: 0 is nothing, 1 is the value of the table.")] public float strength = 1f;
        [Tooltip("Hits that are not here do not move the camera: their weight comes from hitstop, animation and effects.")]
        public StrikeFeel[] strikes =
        {
            new StrikeFeel { action = ActionId.H_LIGHT_4, hit = 1, forward = 0.28f, drop = 0.06f, riseSeconds = 0.11f, returnSeconds = 0.4f, rushSeconds = 0.15f },
            new StrikeFeel { action = ActionId.H_HEAVY, hit = 1, forward = 0.38f, drop = 0.06f, riseSeconds = 0.12f, returnSeconds = 0.45f, rushSeconds = 0.18f },
            new StrikeFeel { action = ActionId.H_SLAM, hit = 1, forward = 0.32f, drop = 0.1f, riseSeconds = 0.11f, returnSeconds = 0.42f, rushSeconds = 0.16f },
            new StrikeFeel { action = ActionId.H_CYCLONE, hit = 4, forward = 0.1f, riseSeconds = 0.1f, returnSeconds = 0.3f },
            new StrikeFeel { action = ActionId.H_COMET, hit = 3, forward = 0.12f, riseSeconds = 0.1f, returnSeconds = 0.3f },
            new StrikeFeel { action = ActionId.H_ULT, hit = 1, forward = 0.14f, riseSeconds = 0.14f, returnSeconds = 0.35f },
            new StrikeFeel { action = ActionId.H_ULT, hit = 6, forward = 0.45f, drop = 0.12f, riseSeconds = 0.13f, returnSeconds = 0.55f, rushSeconds = 0.22f }
        };
    }
}
