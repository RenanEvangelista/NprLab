using System;
using System.Collections.Generic;
using System.Linq;
using NprLab.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NprLab.EditorTools
{
    /// <summary>The night look of the fight: its own pipeline, materials, signs and rain. The assets of the Verse are not touched.</summary>
    public static partial class LabSetup
    {
        const string NeonArt = HeroineArt + "Neon/";

        static UniversalRenderPipelineAsset NeonPipeline()
        {
            string rendererPath = Generated + "NeonRenderer.asset", assetPath = Generated + "NeonPipeline.asset";
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, rendererPath);
                ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
            }
            data.postProcessData = Need<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
            Set(data, ("m_RenderingMode", (int)RenderingMode.Forward), ("m_DepthPrimingMode", (int)DepthPrimingMode.Disabled));
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null) { asset = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(asset, assetPath); }
            Set(asset,
                ("m_RequireDepthTexture", false), ("m_RequireOpaqueTexture", false),
                ("m_SupportsHDR", true), ("m_HDRColorBufferPrecision", (int)HDRColorBufferPrecision._32Bits),      // 11-bit floats: as many bytes as the 8-bit colour of the Verse
                ("m_MSAA", (int)MsaaQuality._4x), ("m_RenderScale", 1f),
                ("m_MainLightShadowmapResolution", 1024), ("m_ShadowDistance", 16f), ("m_ShadowCascadeCount", 1),
                ("m_SoftShadowsSupported", true), ("m_SoftShadowQuality", (int)SoftShadowQuality.Low),
                ("m_AdditionalLightsRenderingMode", (int)LightRenderingMode.Disabled),
                ("m_SupportsLightCookies", false), ("m_UseSRPBatcher", true), ("m_ColorGradingLutSize", 16));
            EditorUtility.SetDirty(data); EditorUtility.SetDirty(asset);
            return asset;
        }

        static VolumeProfile NeonProfile()
        {
            string path = Generated + "NeonProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            T Part<T>() where T : VolumeComponent
            {
                if (profile.TryGet<T>(out var c)) return c;
                c = profile.Add<T>(); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            var bloom = Part<Bloom>();
            bloom.threshold.Override(0.92f); bloom.intensity.Override(0.75f); bloom.scatter.Override(0.62f); bloom.tint.Override(new Color(0.93f, 0.86f, 1f));
            bloom.clamp.Override(12f); bloom.filter.Override(BloomFilterMode.Dual); bloom.downscale.Override(BloomDownscaleMode.Half); bloom.maxIterations.Override(5); bloom.highQualityFiltering.Override(false);
            var vignette = Part<Vignette>();
            vignette.intensity.Override(0.27f); vignette.smoothness.Override(0.45f); vignette.color.Override(new Color(0.01f, 0.02f, 0.03f));
            EditorUtility.SetDirty(bloom); EditorUtility.SetDirty(vignette); EditorUtility.SetDirty(profile);
            return profile;
        }

        static void AddNeon(GameObject root, Material[] verse, Light light, Camera cam, Transform axe, Transform heroine, Transform enemy)
        {
            Material hers = Mat("NeonHeroine", "Neon/NeonFigure"), axeMat = Mat("NeonAxe", "Neon/NeonFigure"), his = Mat("NeonEnemy", "Neon/NeonFigure"), city = Mat("NeonCity", "Neon/NeonWorld"), slab = Mat("NeonSlab", "Neon/NeonWorld");
            Dress(hers, "heroina"); Dress(axeMat, "machado");
            his.SetTexture("_BaseMap", EnemyAlbedo()); his.SetFloat("_Saturation", 0.62f); his.SetFloat("_Value", 0.74f);
            slab.SetFloat("_Floor", 1f); slab.EnableKeyword("_NEON_FLOOR");

            var extras = new GameObject("Neon");
            Add(extras, "signs", Signs(), Mat("NeonSign", "Neon/NeonSign"));
            Add(extras, "rain", Rain(900), Mat("NeonRain", "Neon/NeonRain"));
            var cover = new Mesh { name = "Neon cover", vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 3), new Vector3(3, -1) }, triangles = new[] { 0, 1, 2 }, bounds = new Bounds(Vector3.zero, Vector3.one * 500f) };
            var rush = Add(extras, "rush", Save(cover, "NeonCover"), Mat("NeonRush", "Neon/NeonRush")); rush.enabled = false;
            var volume = new GameObject("volume").AddComponent<Volume>(); volume.transform.SetParent(extras.transform, false);
            volume.isGlobal = true; volume.sharedProfile = NeonProfile();

            var style = root.AddComponent<NeonStyle>();
            style.pipeline = NeonPipeline(); style.verse = verse; style.neon = new[] { hers, axeMat, his, city, slab }; style.sky = Mat("NeonSky", "Neon/NeonSky");
            style.extras = extras; style.rush = rush; style.volume = volume; style.keyLight = light; style.view = cam; style.axe = axe; style.heroine = heroine; style.enemy = enemy;
            extras.SetActive(false);
        }

        static void Dress(Material m, string who)
        {
            m.SetTexture("_BaseMap", Need<Texture2D>(NeonArt + "albedo_" + who + ".png")); m.SetTexture("_MaskMap", Need<Texture2D>(NeonArt + "mascara_" + who + ".png")); m.SetFloat("_Masked", 1f);
        }
        static MeshRenderer Add(GameObject parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name); go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        static Mesh Rain(int drops)
        {
            var random = new System.Random(5); var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i < drops; i++)
            {
                var p = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                int first = v.Count;
                foreach (var c in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(-1, 1) }) { v.Add(p); uv.Add(c); }
                tri.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            var m = new Mesh { name = "Neon rain" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            return Save(m, "NeonRain");
        }

        // ---- signs: rays from the slab find the walls that are seen, and each sign must fit whole on its wall ----

        static readonly Color32[] SignColours = { new Color32(255, 78, 150, 255), new Color32(60, 214, 226, 255), new Color32(255, 78, 150, 255), new Color32(150, 92, 255, 255), new Color32(255, 170, 84, 255), new Color32(44, 226, 170, 255), new Color32(150, 92, 255, 255), new Color32(60, 214, 226, 255) };

        static Mesh Signs()
        {
            var walls = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f => f.name.StartsWith("City")).Select(f => { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; return c; }).ToArray();
            Physics.SyncTransforms();
            var random = new System.Random(11);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var v = new List<Vector3>(); var colour = new List<Color32>(); var uv = new List<Vector2>(); var data = new List<Vector4>(); var tri = new List<int>(); var placed = new List<(Vector3 at, float size)>();
            void Quad(Vector3 at, Vector3 right, Vector3 up, Color32 c, Vector4 d)
            {
                int first = v.Count;
                foreach (var q in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }) { v.Add(at + right * (q.x * 2f - 1f) + up * (q.y * 2f - 1f)); uv.Add(q); colour.Add(c); data.Add(d); }
                tri.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            bool Hit(Vector3 from, Vector3 way, out RaycastHit best)
            {
                best = default; best.distance = float.MaxValue;
                foreach (var w in walls) if (w.Raycast(new Ray(from, way), out var h, 150f) && h.distance < best.distance) best = h;
                return best.distance < 150f;
            }
            var centre = new Vector3(0f, 1.8f, 5f);
            for (int i = 0; i < 900 && placed.Count < 46; i++)
            {
                float yaw = Mathf.Round(i * 137.508f % 360f / 24f) * 24f + R(-8f, 8f), rise = R(-6f, 1f) + R(0f, 1f) * R(0f, 14f);      // in groups, most of them low, as a street seen from its end
                var way = Quaternion.Euler(-rise, yaw, 0f) * Vector3.forward;
                if (!Hit(centre, way, out var hit) || Mathf.Abs(hit.normal.y) > 0.3f || Vector3.Dot(hit.normal, -way) < 0.35f) continue;
                float scale = Mathf.Clamp(hit.distance / 42f, 0.7f, 1.5f), kind = R(0f, 1f);
                bool tube = kind > 0.80f, tall = kind < 0.42f;
                int glyphs = random.Next(3, 6);
                float cell = R(0f, 1f) < 0.22f ? R(1.1f, 1.5f) * scale : R(0.40f, 0.80f) * scale;
                Vector2 half = tube ? new Vector2(R(1.0f, 1.8f) * scale, 0.11f * scale) : tall ? new Vector2(cell * 0.62f, cell * glyphs * 0.5f) : new Vector2(cell * glyphs * 0.5f, cell * 0.62f);
                Vector3 n = hit.normal, right = Vector3.Cross(Vector3.up, n).normalized, at = hit.point + n * 0.35f;
                if (placed.Any(p => (p.at - at).magnitude < 1.4f * (p.size + Mathf.Max(half.x, half.y)))) continue;
                bool fits = true;
                foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                {
                    var corner = at + right * (c.x * half.x) + Vector3.up * (c.y * half.y);
                    fits &= Hit(corner, -n, out var back) && back.distance < 0.6f;
                    fits &= Hit(centre, (corner - centre).normalized, out var seen) && seen.distance > (corner - centre).magnitude - 0.6f;      // nothing stands before it
                }
                if (!fits) continue;
                placed.Add((at, Mathf.Max(half.x, half.y)));
                var tint = tube ? (R(0f, 1f) > 0.35f ? new Color32(190, 240, 246, 255) : new Color32(255, 214, 150, 255)) : SignColours[random.Next(SignColours.Length)];
                Quad(at + n * 0.05f, right * (half.x + 4.2f * scale), Vector3.up * (half.y + 4.2f * scale), tint, new Vector4(0, 1, 1, 1));
                Quad(at, right * half.x, Vector3.up * half.y, tint, tube ? new Vector4(0, 2, half.x / half.y, 1) : tall ? new Vector4(i % 97, 0, 1, glyphs) : new Vector4(i % 97, 0, glyphs, 1));
            }
            foreach (var w in walls) UnityEngine.Object.DestroyImmediate(w);
            Debug.Log($"NPR Lab: {placed.Count} signs");
            var m = new Mesh { name = "Neon signs", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetColors(colour); m.SetUVs(0, uv); m.SetUVs(1, data); m.SetTriangles(tri, 0); m.RecalculateBounds();
            return Save(m, "NeonSigns");
        }
    }
}