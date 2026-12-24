using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>The camera around one strike, before and after its first contact. Distance in parts of the normal one, negative is closer; pitch in degrees, negative is lower.</summary>
    [Serializable]
    public struct StrikeFraming
    {
        public ActionId action;
        public float before, after, beforePitch, afterPitch;
    }

    /// <summary>Every tuning value of the fight camera and of the impact response.</summary>
    [Serializable]
    public sealed class FightCameraSettings
    {
        [Header("Mouse")]
        [Tooltip("Degrees per unit of Mouse X / Mouse Y.")] public float yawPerMouseUnit = 2.5f;
        public float pitchPerMouseUnit = 1.8f;

        [Header("Angles, degrees. The yaw is free")]
        public float startYaw = 249f;
        public float startPitch = 11f, minPitch = -6f, maxPitch = 42f;

        [Header("Behind her, metres")]
        public float distance = 4.8f;
        [Tooltip("Height of the point the camera looks at.")] public float pivotHeight = 1.3f;
        [Tooltip("To the right of her, so she stands a little to the left of the picture.")] public float shoulder = 0.65f;

        [Header("Follow rates, 1/s. Higher is tighter. Only her position is followed, never the pose")]
        public float followRate = 8f;
        public float verticalRate = 6f;

        [Header("Turn towards the enemy")]
        public bool assist = true;
        [Tooltip("Seconds without mouse before it may start.")] public float assistDelay = 0.6f;
        [Tooltip("With her this close, or while she strikes.")] public float assistRange = 5f;
        [Tooltip("Degrees between the view and the way to him, at which he shows beside her: with both together, and at 4 m.")] public float clearNear = 28f;
        public float clearFar = 17f;
        [Tooltip("Dead zone: degrees beyond that without any correction.")] public float deadZone = 24f;
        [Tooltip("Once started, it goes this far into the dead zone before it rests.")] public float settleInside = 6f;
        [Tooltip("Degrees per second at most.")] public float assistSpeed = 46f;
        [Tooltip("The same during a strike or a dodge: with him a little out of place, and with him 90 degrees or more out.")] public float assistSpeedInStrike = 20f;
        public float assistSpeedInStrikeFar = 42f;
        [Tooltip("1/s. How the speed falls as it arrives, and how fast it changes.")] public float assistArrive = 1.6f;
        public float assistEase = 4f;
        [Tooltip("1/s. How fast it lets go when the mouse moves.")] public float assistLetGo = 25f;

        [Header("Obstacles, metres")]
        public float obstacleMargin = 0.3f;
        public float minDistance = 1.6f;
        [Tooltip("1/s. Closer, then back to the full distance.")] public float closeInRate = 12f;
        public float backOffRate = 2.5f;
        public float eyeMinHeight = 0.35f;

        [Header("During the combo. F2 turns all of it off")]
        [Tooltip("Scale of the strike and jump framing: 0 is nothing, 1 is the table, 1.5 is half as much again. The final blow has its own, in Impact.")] public float comboStrength = 1f;
        [Tooltip("Turns in one curve when he leaves the picture or she hides him, without waiting for the pause of the mouse.")] public bool reframe = true;
        [Tooltip("Seconds without mouse before it may start.")] public float reframeDelay = 0.45f;
        [Tooltip("Fraction of the picture, at the sides, that counts as leaving.")] public float reframeEdge = 0.16f;
        [Tooltip("Share of him covered, or of her by him, that counts as hidden.")] public float reframeCover = 0.6f;
        [Tooltip("Seconds of the curve. Wide turns take longer, to stay under the speed.")] public float reframeSeconds = 0.55f;
        [Tooltip("Degrees per second at the middle of the curve.")] public float reframeSpeed = 85f;
        [Tooltip("Degrees between the view and the way to him beyond which she no longer has her back to the camera.")] public float reframeBeside = 66f;
        [Tooltip("During a strike, instead of Clear Near: wider, so the contact shows them apart.")] public float clearStrike = 38f;
        [Tooltip("When he ends up on her left, the camera goes to her other shoulder instead of swinging round.")] public bool switchShoulder = true;
        [Tooltip("1/s. 5 takes about 0.6 seconds.")] public float shoulderRate = 5f;
        [Tooltip("Each strike changes the distance and the height a little.")] public bool strikeFraming = true;
        public StrikeFraming[] framing =
        {
            new StrikeFraming { action = ActionId.H_LIGHT_1, before = -0.10f, after = -0.08f, beforePitch = -2f, afterPitch = -2f },
            new StrikeFraming { action = ActionId.H_LIGHT_2, before = -0.12f, after = -0.12f, beforePitch = -4f, afterPitch = -3f },
            new StrikeFraming { action = ActionId.H_LIGHT_3, before = 0f, after = 0.03f, beforePitch = -1f, afterPitch = 0f },
            new StrikeFraming { action = ActionId.H_LIGHT_4, before = 0.13f, after = 0f, beforePitch = -3f, afterPitch = 0f },
            new StrikeFraming { action = ActionId.H_HEAVY, before = -0.05f, after = 0.06f, beforePitch = -2f, afterPitch = 0f },
            new StrikeFraming { action = ActionId.H_LAUNCH, before = 0f, after = 0.04f, beforePitch = -2f, afterPitch = -3f },
            new StrikeFraming { action = ActionId.H_AIR_1, before = 0.04f, after = 0.04f, beforePitch = -3f, afterPitch = -3f },
            new StrikeFraming { action = ActionId.H_AIR_2, before = 0.04f, after = 0.06f, beforePitch = -3f, afterPitch = -1f },
            new StrikeFraming { action = ActionId.H_SLAM, before = 0.08f, after = 0f, beforePitch = 0f, afterPitch = 0f },
            new StrikeFraming { action = ActionId.H_CYCLONE, before = 0.06f, after = 0.10f, beforePitch = 1f, afterPitch = 2f },
            new StrikeFraming { action = ActionId.H_COMET, before = -0.04f, after = 0.12f, beforePitch = 0f, afterPitch = 0f },
            new StrikeFraming { action = ActionId.H_ULT, before = -0.08f, after = 0.15f, beforePitch = -2f, afterPitch = 0f }
        };
        [Tooltip("1/s. 6 takes about half a second.")] public float framingRate = 6f;
        [Tooltip("Heavy: how much closer it comes, slowly, while the charge is held, and the seconds that takes.")] public float chargeClose = 0.12f;
        public float chargeSeconds = 0.6f;
        [Tooltip("Rises and opens with her hips when she jumps.")] public bool jumpFraming = true;
        [Tooltip("Height of the hips standing, and how much more is only body swing and is ignored.")] public float hipsHeight = 0.95f;
        public float hipsIgnore = 0.2f;
        [Tooltip("1/s, of the jump only. She leaves the floor fast, so it follows closer than the strikes.")] public float jumpRate = 9f;
        [Tooltip("Share of the jump the camera rises.")] public float jumpRise = 0.6f;
        [Tooltip("The same share while both are up after a launch: she goes higher and stays longer.")] public float launchRise = 0.74f;
        [Tooltip("Metres it rises at most: higher, and her feet would leave the picture when she lands.")] public float mostRise = 1.2f;
        [Tooltip("The same share for the enemy, when he is up there without her.")] public float enemyRise = 0.45f;
        [Tooltip("Her hips falling faster than this before the contact, m/s, is a plunge: the camera holds its height, so the picture shows the whole drop, and comes down with the blow.")] public float plungeSpeed = 6f;
        [Tooltip("Part of the distance it opens for each metre the camera rises, and the most it opens with everything added.")] public float jumpOpen = 0.2f;
        public float mostOpen = 0.28f;

        [Header("Impact")]
        public ImpactSettings impact = new ImpactSettings();
    }
}
