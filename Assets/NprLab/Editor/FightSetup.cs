using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NprLab.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NprLab.EditorTools
{
    /// <summary>The fight scene and its player. The lab scene, its player and the build settings are not touched.</summary>
    public static partial class LabSetup
    {
        const string FightScene = Generated + "Fight.unity", FightExe = "Builds/Fight/NprLabLuta.exe", FightTitle = "NprLab Luta", FightJson = Root + "Data/Combat/fight.json";

        [MenuItem("NPR Lab/4. Set up fight scene")]
        public static void SetUpFight()
        {
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
            FightData.FromJson(Need<TextAsset>(FightJson).text);          // bad data stops here, not in the player
            ConfigurePlayer();
            ConfigurePipeline();
            BuildFightScene();
            AssetDatabase.SaveAssets();
            Debug.Log("NPR Lab: fight scene ready. Press Play, or use NPR Lab > 5. Build fight player.");
        }

        [MenuItem("NPR Lab/5. Build fight player")]
        public static void BuildFight() => BuildFightPlayer();

        /// <summary>For -executeMethod: sets up and builds the fight, and fails the process on any error.</summary>
        public static void SetUpAndBuildFight()
        {
            SetUpFight();
            if (!BuildFightPlayer()) EditorApplication.Exit(1);
        }

        /// <summary>The window title is the product name, which belongs to the project: it changes only while this player is built.</summary>
        static bool BuildFightPlayer()
        {
            string lab = PlayerSettings.productName;
            PlayerSettings.productName = FightTitle;
            // the build keeps only the shader variants of the pipelines in the quality levels, so the night one sits in a spare level while it runs
            int level = QualitySettings.GetQualityLevel(), spare = level == 0 ? 1 : 0;
            QualitySettings.SetQualityLevel(spare, false); var before = QualitySettings.renderPipeline; QualitySettings.renderPipeline = NeonPipeline();
            QualitySettings.SetQualityLevel(level, false);
            try { return BuildPlayer(FightScene, FightExe, false); }
            finally
            {
                PlayerSettings.productName = lab;
                QualitySettings.SetQualityLevel(spare, false); QualitySettings.renderPipeline = before; QualitySettings.SetQualityLevel(level, false);
                AssetDatabase.SaveAssets();
            }
        }

        static void BuildFightScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material heroineMat = Mat("Heroine", "VerseHero"), axeMat = Mat("Axe", "VerseHero"), enemyMat = Mat("Enemy", "VerseHero"), city = Mat("City", "VerseCity"), roof = Mat("Roof", "VerseCity"), sky = Mat("Sky", "VerseSky"), smearMat = Mat("Smear", "VerseSmear");
            Paint(heroineMat, Need<Texture2D>(HeroineArt + "albedo_heroina.png"), HeroineArt + "stroke_map_heroina.png");
            Paint(axeMat, Need<Texture2D>(HeroineArt + "albedo_machado.png"), HeroineArt + "stroke_map_machado.png");
            foreach (var m in new[] { heroineMat, axeMat })                    // her shadow keeps its colour; everyone else has the approved look as it is
            {
                m.SetFloat("_RimWidth", 0.42f); m.SetFloat("_RimForce", 0.9f); m.SetFloat("_Shade", 0.85f); m.SetFloat("_ShadeInk", 0.7f); m.SetFloat("_QuietFace", 0.8f);
            }
            Paint(enemyMat, EnemyAlbedo(), HeroArt + "stroke_map.png");
            roof.SetFloat("_Roof", 1f); roof.EnableKeyword("_VERSE_ROOF");

            var set = AddCity(city, roof);
            AddSurroundings(set, city, roof);
            var heroine = AddHeroine(heroineMat);
            var enemy = AddCharacter("Enemy model", enemyMat);
            Transform heroineBody = Body("Heroine", heroine, new Vector3(2f, 0f, 1.5f), -90f), enemyBody = Body("Enemy", enemy, new Vector3(-2f, 0f, 1.5f), 90f);
            var (handleBase, handleTip, axeHead) = AddAxe(heroine.gameObject, axeMat);

            var light = AddLight(sky);
            var cam = AddCamera("Fight camera");
            cam.transform.SetPositionAndRotation(new Vector3(6.4f, 2.2f, 3.3f), Quaternion.Euler(11f, 249f, 0f));     // the rig places it when the fight starts
            var smear = AddSmear(heroine, smearMat, handleBase, handleTip);

            var root = new GameObject("Fight");
            var lab = root.AddComponent<LabController>();
            lab.materials = new[] { heroineMat, axeMat, enemyMat, city, roof }; lab.character = heroine; lab.labCamera = cam; lab.keyLight = light; lab.smear = smear;

            var heroineAnimator = heroine.gameObject.AddComponent<ClipFighter>(); heroineAnimator.id = FighterId.Heroine;
            heroineAnimator.table = Need<TextAsset>(HeroineArt + "Clips/clipes.json"); heroineAnimator.weapon = Find(heroine.gameObject, "arma_r");
            var enemyAnimator = enemy.gameObject.AddComponent<FighterAnimator>(); enemyAnimator.id = FighterId.Enemy;
            var director = root.AddComponent<FightDirector>();
            var rig = root.AddComponent<FightCamera>(); rig.director = director; rig.view = cam; rig.obstacles = Obstacles(set);
            var vfx = root.AddComponent<FightVfx>(); vfx.view = cam; vfx.heroine = heroine.transform; vfx.ink = Mat("Ink", "Vfx/VerseInk"); vfx.replaces = smear;
            vfx.handleBase = handleBase; vfx.handleTip = handleTip; vfx.axeHead = axeHead; vfx.headBone = Find(heroine.gameObject, "mixamorig:Head");
            var hud = root.AddComponent<FightHud>(); hud.director = director;
            director.fightJson = Need<TextAsset>(FightJson); director.lab = lab; director.practiceTarget = true;
            director.heroineBody = heroineBody; director.enemyBody = enemyBody;
            director.presenters = new MonoBehaviour[] { heroineAnimator, enemyAnimator, rig, vfx, hud };
            var capture = root.AddComponent<FightCapture>(); capture.director = director; capture.rig = rig; capture.vfx = vfx;
            AddNeon(root, lab.materials, light, cam, handleTip, heroineBody, enemyBody);
            var runner = root.AddComponent<FightRunner>(); runner.director = director; runner.rig = rig; runner.heroine = heroineAnimator;

            if (!EditorSceneManager.SaveScene(scene, FightScene)) throw new IOException("Could not save " + FightScene);
        }

        static void Paint(Material m, Texture2D albedo, string strokes)
        {
            m.SetTexture("_BaseMap", albedo); m.SetTexture("_StrokeMap", Need<Texture2D>(strokes));
        }

        /// <summary>The simulation moves the body; the model hangs from it at zero.</summary>
        static Transform Body(string name, ClipPlayer model, Vector3 position, float facing)
        {
            var body = new GameObject(name).transform;
            body.SetPositionAndRotation(position, Quaternion.Euler(0f, facing, 0f));
            model.transform.SetParent(body, false);
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            return body;
        }

        // ---- enemy colour: the hero's albedo with the palette of regions.py swapped ----

        static readonly (uint from, uint to)[] EnemyPalette =
        {
            (0x3a3560, 0x5a6b52), (0x18c7d8, 0xff7a1f), (0x2c2850, 0x8a5a3a), (0x4a4380, 0xc9a27e), (0xeaffff, 0xfff2c0), (0x43265e, 0x7a4a2c),
            (0x2f55c9, 0x9fe03a), (0xe0216f, 0x2f7a4a), (0xffb21a, 0xf4f0dc), (0xbff7ff, 0xffe2a8), (0xc22a55, 0x3a5a3a)
        };
        const uint InkColour = 0x0d0730;

        static Texture2D EnemyAlbedo()
        {
            const string path = Generated + "EnemyAlbedo.png";
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            image.LoadImage(File.ReadAllBytes(HeroArt + "albedo.png"));
            var pixels = image.GetPixels32();
            var known = new Dictionary<int, Color32>();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                int key = p.r << 16 | p.g << 8 | p.b;
                if (!known.TryGetValue(key, out var c)) known[key] = c = Repaint(new Vector3(p.r, p.g, p.b));
                pixels[i] = new Color32(c.r, c.g, c.b, p.a);              // alpha is the surface class, not opacity
            }
            image.SetPixels32(pixels);
            var png = image.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(image);
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png)) { File.WriteAllBytes(path, png); AssetDatabase.ImportAsset(path); }

            // same rules as LabImport for Art/
            var t = (TextureImporter)AssetImporter.GetAtPath(path);
            if (t.sRGBTexture)
            {
                t.sRGBTexture = false; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.anisoLevel = 4; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 4096;
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 4096, format = TextureImporterFormat.BC7, compressionQuality = 50 });
                t.SaveAndReimport();
            }
            return Need<Texture2D>(path);
        }

        /// <summary>Every texel is a palette colour or a mix of one with ink, so find which mix and redo it.</summary>
        static Color32 Repaint(Vector3 p)
        {
            Vector3 ink = Bytes(InkColour), best = p;
            float error = float.MaxValue;
            foreach (var (from, to) in EnemyPalette)
            {
                var line = Bytes(from) - ink;
                float k = Mathf.Clamp01(Vector3.Dot(p - ink, line) / line.sqrMagnitude), e = (ink + line * k - p).sqrMagnitude + (1f - k) * 0.5f;
                if (e < error) { error = e; best = Vector3.Lerp(ink, Bytes(to), k); }
            }
            return new Color32((byte)(best.x + 0.5f), (byte)(best.y + 0.5f), (byte)(best.z + 0.5f), 255);
        }

        static Vector3 Bytes(uint hex) => new Vector3(hex >> 16 & 255, hex >> 8 & 255, hex & 255);

        // ---- heroine: her own model, axe and clips ----

        const string HeroineArt = Root + "Art/Heroine/";

        static ClipPlayer AddHeroine(Material material)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Need<GameObject>(HeroineArt + "heroina.fbx"));
            model.name = "Heroine model"; Assign(model, material);
            if (model.GetComponent<Animator>() == null) model.AddComponent<Animator>();
            var player = model.AddComponent<ClipPlayer>();
            player.clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { HeroineArt + "Clips" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, StringComparer.Ordinal)
                .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()).Where(c => !c.name.StartsWith("__preview") && Fits(c, model)).ToArray();
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.updateWhenOffscreen = true; r.quality = SkinQuality.Bone4; }
            return player;
        }

        /// <summary>A clip whose bones have other names or another parent would leave her still without a word, so it is left out with a warning.</summary>
        static bool Fits(AnimationClip clip, GameObject model)
        {
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                if (b.type != typeof(Transform) || model.transform.Find(b.path) != null) continue;
                Debug.LogWarning($"NPR Lab: clip {clip.name} left out, the heroine has no {b.path}");
                return false;
            }
            return true;
        }

        /// <summary>The origin of machado.fbx is the right grip and its handle runs along the Y axis of arma_r. Returns two points on the handle and the head of the axe from the second one.</summary>
        static (Transform foot, Transform tip, float head) AddAxe(GameObject model, Material material)
        {
            var hand = Find(model, "arma_r");
            var axe = (GameObject)PrefabUtility.InstantiatePrefab(Need<GameObject>(HeroineArt + "machado.fbx"));
            axe.name = "Axe"; Assign(axe, material);
            axe.transform.SetParent(hand, false);
            axe.transform.localPosition = Vector3.zero; axe.transform.localRotation = Quaternion.identity;
            float low = hand.InverseTransformPoint(Find(axe, "blade_base").position).y, high = hand.InverseTransformPoint(Find(axe, "blade_tip").position).y;
            if (high < 0.3f) throw new InvalidOperationException($"The axe does not point along the hand: {high:0.00} m");
            Transform Mark(string name, float along)
            {
                var t = new GameObject(name).transform;
                t.SetParent(axe.transform, false); t.position = hand.TransformPoint(new Vector3(0f, along, 0f));
                return t;
            }
            return (Mark("handle_base", 0.07f), Mark("handle_tip", high), (high - low) * 0.5f);
        }
        // ---- the fight camera turns freely; the lab's city only fills the sunset side ----

        /// <summary>Copies of pieces of city.fbx: buildings all around, more roof, and the roof slab again as the street far below.</summary>
        static void AddSurroundings(GameObject set, Material city, Material roof)
        {
            var filters = set.GetComponentsInChildren<MeshFilter>();
            var buildings = Pieces(filters.First(f => f.name.StartsWith("City")));
            var top = Pieces(filters.First(f => f.name.StartsWith("Roof"))).OrderByDescending(p => p.bounds.size.x * p.bounds.size.z).ToList();
            Mesh slab = top[0], wall = top[1];                             // the floor, then the long parapet
            var around = new List<CombineInstance>(); var floor = new List<CombineInstance>();

            // buildings: the arc from the middle outward, turned past the end of the original
            var pivot = new Vector3(0.95f, 0f, 2.62f);
            foreach (var b in buildings)
            {
                var c = b.bounds.center - pivot;
                float yaw = Mathf.Repeat(Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg, 360f);
                if (yaw < 200f) around.Add(Copy(b, Turn(pivot, -58f)));
                if (yaw > 232f) around.Add(Copy(b, Turn(pivot, 40f)));
                // the side opposite to the sun: 26 to 84, 312 to 354 and what is left between them
                if (yaw < 200f) AddBehind(around, b, Turn(pivot, -116f));
                if (yaw > 232f) AddBehind(around, b, Turn(pivot, 80f));
                if (yaw < 177f) AddBehind(around, b, Turn(pivot, -150f));
            }
            around.Add(Copy(slab, Fit(slab, new Vector3(0f, -14f, -20f), new Vector3(320f, 1f, 320f))));

            foreach (float side in new[] { 1f, -1f })
            {
                var end = WallEnd(wall, side);                            // the copy starts inside the slanted original, a little behind its face
                floor.Add(Copy(slab, Fit(slab, new Vector3(side * 15f, 0f, 8.9f), new Vector3(10f, 1f, 26.2f))));
                floor.Add(Copy(wall, Wall(wall, new Vector3((end.x + side * 19.8f) * 0.5f, 0f, end.z - 0.06f), 0f, Mathf.Abs(side * 20.2f - end.x))));
                floor.Add(Copy(wall, Wall(wall, new Vector3(side * 20f, 0f, 8.9f), 90f, 26.2f)));
            }
            floor.Add(Copy(slab, Fit(slab, new Vector3(0f, 0f, -3.7f), new Vector3(20f, 1f, 1f))));
            floor.Add(Copy(slab, Fit(slab, new Vector3(0f, 0f, 15.8f), new Vector3(20f, 1f, 12.4f))));
            floor.Add(Copy(wall, Wall(wall, new Vector3(0f, 0f, 22f), 0f, 40.3f)));

            Place("City copies", around, city); Place("Roof copies", floor, roof);
        }

        /// <summary>The roof is longer on this side, so a building that would stand in it is left out, together with whatever is on its top.</summary>
        static void AddBehind(List<CombineInstance> around, Mesh building, Matrix4x4 where)
        {
            var c = where.MultiplyPoint3x4(building.bounds.center);
            if (Mathf.Abs(c.x) < 27f && c.z > -11f && c.z < 29f) return;
            around.Add(Copy(building, where));
        }

        /// <summary>What stands on the roof, for the camera. The slab and the long slanted parapet are left out.</summary>
        static Bounds[] Obstacles(GameObject set)
        {
            var boxes = Pieces(set.GetComponentsInChildren<MeshFilter>().First(f => f.name.StartsWith("Roof"))).OrderByDescending(p => p.bounds.size.x * p.bounds.size.z).Select(p => p.bounds).ToArray();
            return boxes.Skip(2).ToArray();
        }

        static void Place(string name, List<CombineInstance> parts, Material material)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = Save(mesh, name.Replace(" ", ""));
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static CombineInstance Copy(Mesh mesh, Matrix4x4 where) => new CombineInstance { mesh = mesh, transform = where };

        static Matrix4x4 Turn(Vector3 pivot, float yaw) => Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0f, yaw, 0f)) * Matrix4x4.Translate(-pivot);

        static Matrix4x4 Fit(Mesh m, Vector3 centre, Vector3 size) =>
            Matrix4x4.TRS(centre, Quaternion.identity, new Vector3(size.x / m.bounds.size.x, 1f, size.z / m.bounds.size.z)) * Matrix4x4.Translate(-m.bounds.center);

        /// <summary>The parapet of the lab is slanted: straighten it, scale it to a length and turn it.</summary>
        static Matrix4x4 Wall(Mesh m, Vector3 centre, float yaw, float length)
        {
            Vector3 c = m.bounds.center, line = WallEnd(m, 1f) - WallEnd(m, -1f);
            c.y = 0f;
            return Matrix4x4.TRS(centre, Quaternion.Euler(0f, yaw, 0f), new Vector3(length / line.magnitude, 1f, 1f)) * Matrix4x4.Rotate(Quaternion.FromToRotation(line, Vector3.right)) * Matrix4x4.Translate(-c);
        }

        /// <summary>Middle of one end of the parapet: side 1 is the end toward +x.</summary>
        static Vector3 WallEnd(Mesh m, float side)
        {
            var end = m.vertices.Where(v => (v.x - m.bounds.center.x) * side > 0f).Aggregate(Vector3.zero, (sum, v) => sum + v) / m.vertices.Count(v => (v.x - m.bounds.center.x) * side > 0f);
            end.y = 0f;
            return end;
        }

        /// <summary>Splits a mesh of city.fbx into its connected pieces, in world space.</summary>
        static List<Mesh> Pieces(MeshFilter source)
        {
            Matrix4x4 m = source.transform.localToWorldMatrix, forNormals = m.inverse.transpose;
            Vector3[] v = source.sharedMesh.vertices, n = source.sharedMesh.normals; int[] tri = source.sharedMesh.triangles;
            for (int i = 0; i < v.Length; i++) { v[i] = m.MultiplyPoint3x4(v[i]); n[i] = forNormals.MultiplyVector(n[i]).normalized; }

            // flat shading splits the vertices of a box, so corners are matched by position
            var corner = new Dictionary<Vector3Int, int>(); var parent = new int[v.Length];
            int Top(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            for (int i = 0; i < v.Length; i++)
            {
                var key = Vector3Int.RoundToInt(v[i] * 1000f);
                if (!corner.TryGetValue(key, out int first)) corner[key] = first = i;
                parent[i] = first;
            }
            for (int i = 0; i < tri.Length; i += 3) { parent[Top(tri[i + 1])] = Top(tri[i]); parent[Top(tri[i + 2])] = Top(tri[i]); }

            var pieces = new List<Mesh>();
            foreach (var group in Enumerable.Range(0, tri.Length / 3).GroupBy(t => Top(tri[t * 3])))
            {
                var index = group.SelectMany(t => new[] { tri[t * 3], tri[t * 3 + 1], tri[t * 3 + 2] }).ToArray();
                var used = index.Distinct().ToArray(); var place = used.Select((old, i) => (old, i)).ToDictionary(p => p.old, p => p.i);
                var piece = new Mesh();
                piece.SetVertices(used.Select(i => v[i]).ToArray()); piece.SetNormals(used.Select(i => n[i]).ToArray());
                piece.SetTriangles(index.Select(i => place[i]).ToArray(), 0);
                piece.RecalculateBounds();
                pieces.Add(piece);
            }
            return pieces;
        }

        /// <summary>Overwrites in place, so a second set up keeps the same asset.</summary>
        static Mesh Save(Mesh mesh, string name)
        {
            string path = Generated + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, old);
            EditorUtility.SetDirty(old);
            return old;
        }
    }
}
