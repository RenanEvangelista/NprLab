using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// How one strike moves the camera. Swing is the way of the blade in the attacker's space: x to her right, y up, z towards the target.
    /// Lead, follow and push are fractions of the picture height; dolly is a fraction of the camera distance, positive is closer.
    /// </summary>
    [Serializable]
    public struct StrikeFeel
    {
        public ActionId action;
        public Vector3 swing;
        [Tooltip("Wind-up: the camera gives way against the swing.")] public float lead;
        [Tooltip("Wind-up: it comes closer (positive) or backs off, until the contact.")] public float approach;
        [Tooltip("Cut: it goes along with the blade, whether or not the strike lands.")] public float follow;
        [Tooltip("Contact: the blow, whole in the first frame.")] public float push;
        [Tooltip("Contact: sudden approach.")] public float punch;
        [Tooltip("Contact: the field of view opens this much, in degrees.")] public float opening;
        [Tooltip("Lean of the picture, in degrees. Positive: clockwise.")] public float lean;
        [Tooltip("After the contact: how far it backs off to show the result.")] public float release;
        [Tooltip("Seconds until the blow has practically gone.")] public float settle;
    }

    [Serializable]
    public sealed class ImpactSettings
    {
        [Tooltip("The single scale: 0 is nothing, 1 is the value of the tables, 1.5 is half as much again.")] public float strength = 1f;

        [Header("Layers, to compare with and without")]
        public bool pushLayer = true;
        public bool dollyLayer = true;
        public bool openingLayer = true;
        public bool leanLayer = true;

        [Header("Shape")]
        [Tooltip("Share of the push made by turning the camera: it moves the background too. The rest moves the eye.")] public float pushByTurning = 0.65f;
        [Tooltip("Metres above the floor of the point that stays still while the camera comes closer.")] public float focusHeight = 0.5f;
        [Tooltip("Below 1 the blow comes back a little past the rest position, like a real recoil.")] public float damping = 0.75f;
        [Tooltip("1/s. Smooths the wind-up and the cut, also when a dodge interrupts them.")] public float driveRate = 45f;
        [Tooltip("The wind-up and the cut are read this much ahead, to make up for that smoothing.")] public int driveLeadMs = 35;
        [Tooltip("Of the extra hits of the same strike, against the first one.")] public float extraHit = 0.35f;

        [Header("Strikes. Any other hit uses the last field")]
        public StrikeFeel[] strikes =
        {
            new StrikeFeel { action = ActionId.H_LIGHT_1, swing = new Vector3(-0.6f, -0.5f, 0.6f), lead = 0.010f, approach = -0.02f, follow = 0.010f, push = 0.018f, punch = 0.06f, opening = 1.5f, lean = -1.2f, settle = 0.20f },
            new StrikeFeel { action = ActionId.H_LIGHT_2, swing = new Vector3(0.6f, 0.5f, 0.6f), lead = 0.011f, approach = -0.02f, follow = 0.012f, push = 0.029f, punch = 0.09f, opening = 1.8f, lean = 1.5f, settle = 0.21f },
            new StrikeFeel { action = ActionId.H_LIGHT_3, swing = new Vector3(-0.8f, -0.1f, 0.6f), lead = 0.014f, approach = -0.03f, follow = 0.015f, push = 0.038f, punch = 0.12f, opening = 2.5f, lean = -2.1f, settle = 0.24f },
            new StrikeFeel { action = ActionId.H_LIGHT_4, swing = new Vector3(0f, -0.9f, 0.45f), lead = 0.022f, approach = 0.07f, follow = 0.025f, push = 0.060f, punch = 0.13f, opening = 6f, lean = 3f, release = 0.07f, settle = 0.32f }
        };
        public StrikeFeel otherHits = new StrikeFeel { swing = new Vector3(0f, 0f, 1f), push = 0.028f, punch = 0.03f, opening = 1.5f, settle = 0.2f };

        /// <summary>Index in strikes, or -1.</summary>
        public int Find(ActionId action)
        {
            for (int i = 0; i < strikes.Length; i++) if (strikes[i].action == action) return i;
            return -1;
        }
    }
}
