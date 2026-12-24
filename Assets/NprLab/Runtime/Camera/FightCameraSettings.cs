using System;
using UnityEngine;

namespace NprLab.Combat
{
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

        [Header("Impact")]
        public ImpactSettings impact = new ImpactSettings();
    }
}
