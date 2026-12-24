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

        [Header("What has to fit in the picture, metres")]
        public float bodyHeight = 1.8f;
        public float bodyRadius = 0.35f;
        [Tooltip("From the middle of the body to the hem behind it, in the longest lunge.")] public float coatLength = 1.6f;
        [Tooltip("Half the width of the hem.")] public float coatRadius = 0.55f;
        [Tooltip("The axe raised in the fourth strike. Always reserved, so no strike moves the camera.")] public float heroineTop = 2.95f;
        [Tooltip("The sword in guard.")] public float enemyTop = 2.05f;
        [Tooltip("How far a raised weapon leans from the body.")] public float weaponRadius = 0.4f;
        [Tooltip("Free fraction kept at each border.")] public float pictureMargin = 0.06f;

        [Header("When he is far and on the lens side")]
        [Tooltip("Between these separations the camera stops trying to keep him whole.")] public float letGoFrom = 5.2f;
        public float letGoTo = 6.5f;
        [Tooltip("The eye slides sideways to stay this far from his middle.")] public float lensClearance = 2.2f;
        [Tooltip("The slide starts this much earlier.")] public float lensClearanceFade = 1.2f;
        [Tooltip("Free space between him and the line from the eye to her.")] public float viewClearance = 0.8f;
        [Tooltip("This one starts so many metres before the far separation.")] public float viewClearanceFade = 0.8f;
        [Tooltip("How far he crosses to the other side before the eye changes side.")] public float sideHold = 0.5f;

        [Header("Follow rates, 1/s. Higher is tighter")]
        public float aimRate = 8f;
        public float distanceRate = 12f;
        [Tooltip("Slow, so the distance does not breathe with every combo.")] public float closeRate = 1f;
        [Tooltip("Of the shift that keeps everybody inside the picture.")] public float shiftRate = 12f;

        [Header("Where the eye may be, metres. The floor goes to x = 20 and z = 22")]
        public float eyeMaxX = 18f;
        public float eyeMaxZ = 18f, eyeMinHeight = 0.35f;

        [Header("Impact")]
        public ImpactSettings impact = new ImpactSettings();
    }
}
