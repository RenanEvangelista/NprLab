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

        [Header("Angles, degrees. The city only exists on the sunset side")]
        public float startYaw = 200f;
        public float minYaw = 145f, maxYaw = 245f;
        public float startPitch = 9f, minPitch = 2f, maxPitch = 20f;

        [Header("Aim, metres")]
        public float aimHeight = 0.95f;
        [Tooltip("0 aims at the heroine, 0.5 at the middle.")] public float enemyWeight = 0.42f;
        [Tooltip("Beyond this the aim stops moving towards him, so she never leaves the picture.")] public float maxAimOffset = 1.9f;

        [Header("Distance, metres")]
        public float nearDistance = 3.4f;
        [Tooltip("With the fighters at the far separation, side by side.")] public float apartDistance = 5.5f;
        [Tooltip("Limit when somebody is close to the lens and needs more room.")] public float maxDistance = 6.5f;
        [Tooltip("Fighters this close or closer get the near distance.")] public float nearSeparation = 1.4f;
        public float farSeparation = 4f;

        [Header("What has to fit in the picture")]
        public float bodyHeight = 1.8f;
        public float bodyRadius = 0.35f;
        [Tooltip("Free fraction kept at each border.")] public float pictureMargin = 0.12f;

        [Header("Follow rates, 1/s. Higher is tighter")]
        public float aimRate = 12f;
        public float distanceRate = 12f;
        [Tooltip("Slow, so the distance does not breathe with every combo.")] public float closeRate = 1f;

        [Header("Where the eye may be, metres. The floor goes to x = 10 and z = 9.6")]
        public float eyeMaxX = 9.2f;
        public float eyeMaxZ = 9.2f, eyeMinHeight = 0.35f;

        [Header("Impact")]
        public ImpactSettings impact = new ImpactSettings();
    }
}
