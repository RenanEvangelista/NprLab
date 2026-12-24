using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NprLab.Combat
{
    /// <summary>
    /// The key between the two looks of the fight: Verse and Neon (the night of the reference video). F6, or -nprStyle verse|neon when the player starts.
    /// Neon has its own pipeline asset, renderer, materials, sky and lamps, so nothing of the Verse changes. The lab does not have this component.
    /// -nprNeonOff bloom,reflection,haze,rain,signs,line,msaa,post leaves parts out, to measure what each one costs.
    /// </summary>
    [DefaultExecutionOrder(-50)]                                               // after LabController turned the key light
    public sealed class NeonStyle : MonoBehaviour
    {
        public UniversalRenderPipelineAsset pipeline;
        [Tooltip("Same order: the material of the Verse and the one that takes its place.")] public Material[] verse, neon;
        public Material sky;
        [Tooltip("Signs, rain and the volume: only exist in this look.")] public GameObject extras;
        public MeshRenderer rush;
        public Volume volume;
        public Light keyLight;
        public Camera view;
        public Transform axe, heroine, enemy;
        [Tooltip("Where the reflected city is drawn from, and how far the buildings are.")] public Vector3 centre = new Vector3(0f, 2.5f, 5f);
        public float around = 42f;
        public bool startNeon = true;

        public static readonly Vector3 KeyDirection = new Vector3(0.45f, 0.95f, 0.30f).normalized;
        static readonly int CubeId = Shader.PropertyToID("_NeonCube"), CentreId = Shader.PropertyToID("_NeonCentre"), OnId = Shader.PropertyToID("_NeonOn"), AtId = Shader.PropertyToID("_NeonGlowAt"), TintId = Shader.PropertyToID("_NeonGlowTint"), RushId = Shader.PropertyToID("_VerseRush");

        readonly Vector4[] at = new Vector4[3], tint = { new Vector4(0.20f, 0.045f, 0.40f), new Vector4(0.045f, 0.022f, 0.11f), new Vector4(0.030f, 0.055f, 0.022f) };
        RenderPipelineAsset versePipeline;
        Material verseSky;
        Quaternion verseLight; float verseShadow; Color verseColour;
        RenderTexture cube;
        Renderer[] all;
        string off = "";

        public bool On { get; private set; }

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-nprStyle"), o = Array.IndexOf(args, "-nprNeonOff");
            if (o >= 0 && o + 1 < args.Length) off = args[o + 1];
            versePipeline = QualitySettings.renderPipeline; verseSky = RenderSettings.skybox; verseLight = keyLight.transform.rotation; verseShadow = keyLight.shadowStrength;
            all = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Shader.SetGlobalVectorArray(AtId, at); Shader.SetGlobalVectorArray(TintId, tint);
            extras.SetActive(false);
            if (i >= 0 && i + 1 < args.Length ? args[i + 1] == "neon" : startNeon) Turn(true);
        }

        void OnDisable() { if (On) Turn(false); }                              // the pipeline is a setting of the project: it must not stay changed in the editor
        void OnDestroy() { if (cube != null) { cube.Release(); Destroy(cube); } }

        bool Has(string part) => Array.IndexOf(off.Split(','), part) < 0;

        public void Turn(bool on)
        {
            On = on;
            var from = on ? verse : neon; var to = on ? neon : verse;
            foreach (var r in all)
            {
                if (r == null) continue;
                var list = r.sharedMaterials; bool changed = false;
                for (int k = 0; k < list.Length; k++) { int m = Array.IndexOf(from, list[k]); if (m >= 0) { list[k] = to[m]; changed = true; } }
                if (changed) r.sharedMaterials = list;
            }
            QualitySettings.renderPipeline = on ? pipeline : versePipeline;
            RenderSettings.skybox = on ? sky : verseSky;
            if (keyLight != null) keyLight.transform.rotation = on ? Quaternion.LookRotation(-KeyDirection) : verseLight;
            if (view != null) { view.allowHDR = on; view.GetUniversalAdditionalCameraData().renderPostProcessing = on && Has("post"); }
            if (extras != null) extras.SetActive(on);
            if (!on) { if (rush != null) rush.enabled = false; return; }

            pipeline.msaaSampleCount = Has("msaa") ? 4 : 1;
            if (volume.profile.TryGet<Bloom>(out var bloom)) bloom.active = Has("bloom");
            foreach (var r in extras.GetComponentsInChildren<MeshRenderer>(true)) if (r != rush) r.enabled = Has(r.name);
            if (!Has("line")) foreach (var m in neon) m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            Shader.SetGlobalVector(OnId, new Vector4(Has("reflection") ? 1f : 0f, Has("haze") ? 1f : 0f, 0f, 0f));
            Shader.SetGlobalVector(CentreId, new Vector4(centre.x, centre.y, centre.z, around));
            if (cube == null) DrawCity();
        }

        /// <summary>The city never moves, so its reflection is drawn once: six small pictures, with the fighters and the rain left out.</summary>
        void DrawCity()
        {
            cube = new RenderTexture(256, 256, 16, RenderTextureFormat.DefaultHDR) { name = "Neon city", dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear };
            var eye = new GameObject("Neon city eye").AddComponent<Camera>();
            eye.enabled = false; eye.transform.position = centre; eye.nearClipPlane = 0.1f; eye.farClipPlane = 160f; eye.allowHDR = true; eye.allowMSAA = false; eye.clearFlags = CameraClearFlags.Skybox;
            eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            foreach (var r in all) if (r != null && Moves(r)) r.forceRenderingOff = true;
            bool drawn = eye.RenderToCubemap(cube);
            foreach (var r in all) if (r != null) r.forceRenderingOff = false;
            if (!drawn) Debug.LogError("NPR Lab: the reflection of the city was not drawn");
            Shader.SetGlobalTexture(CubeId, cube);
            Destroy(eye.gameObject);
        }

        bool Moves(Renderer r) => r.transform.IsChildOf(heroine) || r.transform.IsChildOf(enemy) || r.name == "rain" || r == rush;

        void LateUpdate()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F6)) Turn(!On);
#endif
            if (!On) return;
            at[0] = Point(axe.position, 1f); at[1] = Point(heroine.position + Vector3.up, 1f); at[2] = Point(enemy.position + Vector3.up, 1f);
            Shader.SetGlobalVectorArray(AtId, at);
            bool rushing = Shader.GetGlobalFloat(RushId) > 0f;
            if (rush.enabled != rushing) rush.enabled = rushing;
        }

        static Vector4 Point(Vector3 p, float force) => new Vector4(p.x, p.y, p.z, force);
    }
}