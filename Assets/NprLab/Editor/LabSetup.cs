using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NprLab.EditorTools
{
    /// <summary>Creates the pipeline asset, materials, scene and player from code. Safe to run again.</summary>
    public static partial class LabSetup
    {
        const string Root = "Assets/NprLab/", Generated = Root + "Generated/", Scene = Generated + "Lab.unity", HeroArt = Root + "Art/Hero/";

        [MenuItem("NPR Lab/1. Set up project")]
        public static void SetUp()
        {
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
            ConfigurePlayer();
            ConfigurePipeline();
            BuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("NPR Lab: setup finished. Press Play, or use NPR Lab > 2. Build player.");
        }

        [MenuItem("NPR Lab/2. Build player")]
        public static void Build() => BuildPlayer(false);

        [MenuItem("NPR Lab/3. Build player (development counters)")]
        public static void BuildDevelopment() => BuildPlayer(true);

        /// <summary>For -executeMethod: sets up and builds, and fails the process on any error.</summary>
        public static void SetUpAndBuild()
        {
            SetUp();
            bool dev = Environment.GetCommandLineArgs().Contains("-nprDevelopment");
            if (!BuildPlayer(dev)) EditorApplication.Exit(1);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.enableFrameTimingStats = true;        // GPU and CPU timings in release builds
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = false;
            PlayerSettings.productName = "NprLab"; PlayerSettings.companyName = "NprLab";
        }

        static void ConfigurePipeline()
        {
            string rendererPath = Generated + "LabRenderer.asset", assetPath = Generated + "LabPipeline.asset";
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, rendererPath);
                ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
            }
            AddFeature<VerseCompositeFeature>(data, "VerseComposite", f => f.SetShader(Need<Shader>(Root + "Shaders/VerseComposite.shader")));
            AddFeature<AuxCaptureFeature>(data, "AuxCapture", f => f.SetShader(Need<Shader>(Root + "Shaders/AuxCapture.shader")));
            Set(data, ("m_RenderingMode", (int)RenderingMode.Forward), ("m_DepthPrimingMode", (int)DepthPrimingMode.Disabled));

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null) { asset = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(asset, assetPath); }
            Set(asset,
                ("m_RequireDepthTexture", false), ("m_RequireOpaqueTexture", false),
                ("m_SupportsHDR", false),      // 8-bit colour with alpha: alpha carries the plate slip
                ("m_MSAA", (int)MsaaQuality._2x), ("m_RenderScale", 1f),
                ("m_MainLightShadowmapResolution", 1024), ("m_ShadowDistance", 16f), ("m_ShadowCascadeCount", 1),
                ("m_SoftShadowsSupported", true), ("m_SoftShadowQuality", (int)SoftShadowQuality.Low),
                ("m_AdditionalLightsRenderingMode", (int)LightRenderingMode.Disabled),
                ("m_SupportsLightCookies", false), ("m_UseSRPBatcher", true));
            GraphicsSettings.defaultRenderPipeline = asset;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; }
            EditorUtility.SetDirty(data); EditorUtility.SetDirty(asset);
        }

        static void AddFeature<T>(UniversalRendererData data, string name, Action<T> init) where T : ScriptableRendererFeature
        {
            if (data.rendererFeatures.Any(f => f is T)) return;
            var feature = ScriptableObject.CreateInstance<T>();
            feature.name = name;
            init(feature);
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
            var so = new SerializedObject(data);
            var list = so.FindProperty("m_RendererFeatures"); var map = so.FindProperty("m_RendererFeatureMap");
            int n = list.arraySize; list.arraySize = n + 1; map.arraySize = n + 1;
            list.GetArrayElementAtIndex(n).objectReferenceValue = feature; map.GetArrayElementAtIndex(n).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(UnityEngine.Object target, params (string name, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (name, value) in values)
            {
                var p = so.FindProperty(name) ?? throw new InvalidOperationException($"{target.name} has no field {name}; this URP version differs from 17.3");
                switch (value)
                {
                    case bool b: p.boolValue = b; break;
                    case int i: p.intValue = i; break;
                    case float f: p.floatValue = f; break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static T Need<T>(string path) where T : UnityEngine.Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            return a != null ? a : throw new FileNotFoundException("NPR Lab needs " + path);
        }

        static Material Mat(string name, string shader)
        {
            string path = Generated + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Need<Shader>(Root + "Shaders/" + shader + ".shader")); AssetDatabase.CreateAsset(m, path); }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material heroMat = Mat("Hero", "VerseHero"), city = Mat("City", "VerseCity"), roof = Mat("Roof", "VerseCity"), sky = Mat("Sky", "VerseSky"), smearMat = Mat("Smear", "VerseSmear");
            heroMat.SetTexture("_BaseMap", Need<Texture2D>(HeroArt + "albedo.png"));
            heroMat.SetTexture("_StrokeMap", Need<Texture2D>(HeroArt + "stroke_map.png"));
            roof.SetFloat("_Roof", 1f); roof.EnableKeyword("_VERSE_ROOF");

            AddCity(city, roof);
            var player = AddCharacter("Hero", heroMat);
            var light = AddLight(sky);
            var cam = AddCamera("Lab camera");
            LabPath.Camera(31f, Vector3.zero, cam.transform);
            var smear = AddSmear(player, smearMat);

            var lab = new GameObject("Lab").AddComponent<LabController>();
            lab.materials = new[] { heroMat, city, roof }; lab.character = player; lab.labCamera = cam; lab.keyLight = light; lab.smear = smear;
            lab.gameObject.AddComponent<LabRunner>().lab = lab;
            lab.gameObject.AddComponent<PlayMode>().lab = lab;

            EditorSceneManager.SaveScene(scene, Scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        }

        // ---- scene parts, shared with the fight (FightSetup.cs) ----

        static GameObject AddCity(Material city, Material roof)
        {
            var set = (GameObject)PrefabUtility.InstantiatePrefab(Need<GameObject>(Root + "Art/City/city.fbx"));
            foreach (var r in set.GetComponentsInChildren<Renderer>())
            {
                Assign(r.gameObject, r.name.StartsWith("Roof") ? roof : city);
                r.shadowCastingMode = ShadowCastingMode.Off;                     // only the character needs the shadow map
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
            }
            return set;
        }

        static ClipPlayer AddCharacter(string name, Material material)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Need<GameObject>(HeroArt + "mesh.fbx"));
            model.name = name; Assign(model, material);
            if (model.GetComponent<Animator>() == null) model.AddComponent<Animator>();
            var player = model.AddComponent<ClipPlayer>();
            player.clips = AssetDatabase.LoadAllAssetsAtPath(HeroArt + "mesh.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).OrderBy(c => c.name).ToArray();
            foreach (var need in new[] { "Idle", "Walk", "Run", "Slash" })
                if (!player.clips.Any(c => c.name.EndsWith(need))) throw new InvalidOperationException("The hero FBX imported without the clip " + need);
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.updateWhenOffscreen = true; r.quality = SkinQuality.Bone4; }
            return player;
        }

        static Light AddLight(Material sky)
        {
            var light = new GameObject("Key light").AddComponent<Light>();
            light.type = LightType.Directional; light.shadows = LightShadows.Soft; light.intensity = 1.2f;
            light.transform.rotation = Quaternion.LookRotation(-LabController.KeyDirection);
            light.shadowBias = 0.02f; light.shadowNormalBias = 0.2f;
            RenderSettings.skybox = sky; RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.30f, 0.24f, 0.42f);
            return light;
        }

        static Camera AddCamera(string name)
        {
            var cam = new GameObject(name) { tag = "MainCamera" }.AddComponent<Camera>();
            cam.fieldOfView = 46f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 160f; cam.allowMSAA = true; cam.allowHDR = false;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            return cam;
        }

        static SwordSmear AddSmear(ClipPlayer player, Material material) =>
            AddSmear(player, material, Find(player.gameObject, "blade_base"), Find(player.gameObject, "blade_tip"));

        static SwordSmear AddSmear(ClipPlayer player, Material material, Transform bladeBase, Transform bladeTip)
        {
            var smear = new GameObject("Sword smear").AddComponent<SwordSmear>();
            smear.GetComponent<MeshRenderer>().sharedMaterial = material;
            smear.player = player; smear.bladeBase = bladeBase; smear.bladeTip = bladeTip;
            return smear;
        }

        static Transform Find(GameObject root, string bone) =>
            root.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == bone) ?? throw new InvalidOperationException("The hero FBX has no bone " + bone);

        static void Assign(GameObject go, Material m)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = Enumerable.Repeat(m, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
        }

        static bool BuildPlayer(bool development) => BuildPlayer(Scene, (development ? "Builds/Development" : "Builds/Release") + "/NprLab.exe", development);

        static bool BuildPlayer(string scene, string exe, bool development)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene }, locationPathName = exe, target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None
            });
            bool ok = report.summary.result == BuildResult.Succeeded;
            if (ok) Debug.Log($"NPR Lab: built {exe}"); else Debug.LogError($"NPR Lab: build failed with {report.summary.totalErrors} errors");
            return ok;
        }
    }
}
