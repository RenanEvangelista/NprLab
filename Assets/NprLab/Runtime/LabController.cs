using UnityEngine;

namespace NprLab
{
    public enum LabVariant { Verse, UrpLit, Cel }

    /// <summary>Owns the scene references, feeds the shared shader globals and switches shading variants.</summary>
    public sealed class LabController : MonoBehaviour
    {
        public Material[] materials;
        public ClipPlayer character;
        public Camera labCamera;
        public Light keyLight;
        public SwordSmear smear;

        static readonly string[] Keywords = { "_NPR_LIT", "_NPR_CEL" };
        static readonly int AnchorId = Shader.PropertyToID("_VerseAnchor"), RimId = Shader.PropertyToID("_VerseRim");
        static readonly int SunId = Shader.PropertyToID("_VerseSun"), SunLightId = Shader.PropertyToID("_VerseSunLight");
        static readonly int GrainId = Shader.PropertyToID("_VerseGrain");

        public LabVariant Variant { get; private set; }

        // directions of the approved frame, converted from the authoring space
        public static readonly Vector3 KeyDirection = new Vector3(0.75f, 0.75f, 0.45f).normalized;
        static readonly Vector3 Rim = new Vector3(-0.90f, 0.42f, -0.30f).normalized;
        static readonly Vector3 Sun = new Vector3(-0.4096f, 0.2213f, -0.8850f).normalized;
        static readonly Vector3 SunLight = new Vector3(-0.75f, 0.38f, -0.80f).normalized;

        void Awake()
        {
            keyLight.transform.rotation = Quaternion.LookRotation(-KeyDirection);
            SetVariant(LabVariant.Verse);
            UpdateFrame();
        }

        public void SetVariant(LabVariant v)
        {
            Variant = v;
            string on = v == LabVariant.UrpLit ? "_NPR_LIT" : v == LabVariant.Cel ? "_NPR_CEL" : null;
            foreach (var m in materials)
            foreach (var k in Keywords)
                if (k == on) m.EnableKeyword(k); else m.DisableKeyword(k);
            VerseCompositeFeature.Enabled = v == LabVariant.Verse;
            smear.Visible = v != LabVariant.UrpLit;
        }

        /// <summary>Call after the character moves.</summary>
        public void UpdateFrame()
        {
            Shader.SetGlobalVector(AnchorId, character.transform.position + Vector3.up);
            Shader.SetGlobalVector(RimId, Rim);
            Shader.SetGlobalVector(SunId, Sun);
            Shader.SetGlobalVector(SunLightId, SunLight);
            float drawing = Mathf.Floor(Time.time * 12f) % 64f;          // paper grain changes on twos
            Shader.SetGlobalVector(GrainId, new Vector4(drawing * 37f, drawing * 17f, 0, 0));
            smear.Refresh();
        }
    }
}
