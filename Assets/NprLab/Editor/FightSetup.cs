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
            try { return BuildPlayer(FightScene, FightExe, false); }
            finally { PlayerSettings.productName = lab; AssetDatabase.SaveAssets(); }
        }

        static void BuildFightScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material heroMat = Mat("Hero", "VerseHero"), enemyMat = Mat("Enemy", "VerseHero"), city = Mat("City", "VerseCity"), roof = Mat("Roof", "VerseCity"), sky = Mat("Sky", "VerseSky"), smearMat = Mat("Smear", "VerseSmear");
            var strokes = Need<Texture2D>(HeroArt + "stroke_map.png");
            heroMat.SetTexture("_BaseMap", Need<Texture2D>(HeroArt + "albedo.png")); heroMat.SetTexture("_StrokeMap", strokes);
            enemyMat.SetTexture("_BaseMap", EnemyAlbedo()); enemyMat.SetTexture("_StrokeMap", strokes);
            roof.SetFloat("_Roof", 1f); roof.EnableKeyword("_VERSE_ROOF");

            var set = AddCity(city, roof);
            AddSurroundings(set, city, roof);
            var heroine = AddCharacter("Heroine model", heroMat);
            var enemy = AddCharacter("Enemy model", enemyMat);
            Transform heroineBody = Body("Heroine", heroine, new Vector3(2f, 0f, 1.5f), -90f), enemyBody = Body("Enemy", enemy, new Vector3(-2f, 0f, 1.5f), 90f);
            AddAxe(heroine.gameObject, heroMat);

            var light = AddLight(sky);
            var cam = AddCamera("Fight camera");
            cam.transform.SetPositionAndRotation(new Vector3(6.4f, 2.2f, 3.3f), Quaternion.Euler(11f, 249f, 0f));     // the rig places it when the fight starts
            var smear = AddSmear(heroine, smearMat);

            var root = new GameObject("Fight");
            var lab = root.AddComponent<LabController>();
            lab.materials = new[] { heroMat, enemyMat, city, roof }; lab.character = heroine; lab.labCamera = cam; lab.keyLight = light; lab.smear = smear;

            var heroineAnimator = heroine.gameObject.AddComponent<FighterAnimator>(); heroineAnimator.id = FighterId.Heroine; heroineAnimator.smear = smear;
            var enemyAnimator = enemy.gameObject.AddComponent<FighterAnimator>(); enemyAnimator.id = FighterId.Enemy;
            var director = root.AddComponent<FightDirector>();
            var rig = root.AddComponent<FightCamera>(); rig.director = director; rig.view = cam; rig.obstacles = Obstacles(set);
            var vfx = root.AddComponent<FightVfx>(); vfx.view = cam; vfx.heroine = heroine.transform; vfx.ink = Mat("Ink", "Vfx/VerseInk"); vfx.replaces = smear;
            var hud = root.AddComponent<FightHud>(); hud.director = director;
            director.fightJson = Need<TextAsset>(FightJson); director.lab = lab; director.practiceTarget = true;
            director.heroineBody = heroineBody; director.enemyBody = enemyBody;
            director.presenters = new MonoBehaviour[] { heroineAnimator, enemyAnimator, rig, vfx, hud };
            var capture = root.AddComponent<FightCapture>(); capture.director = director; capture.rig = rig; capture.vfx = vfx;
            var runner = root.AddComponent<FightRunner>(); runner.director = director; runner.rig = rig; runner.heroine = heroineAnimator;

            if (!EditorSceneManager.SaveScene(scene, FightScene)) throw new IOException("Could not save " + FightScene);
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

        // ---- provisional axe: two plates near the tip of the sword ----

        static void AddAxe(GameObject model, Material material)
        {
            Transform tip = Find(model, "blade_tip"), foot = Find(model, "blade_base");
            var axe = new GameObject("Axe head");
            axe.AddComponent<MeshFilter>().sharedMesh = Save(AxeMesh(), "AxeHead");
            axe.AddComponent<MeshRenderer>().sharedMaterial = material;
            var along = (tip.position - foot.position).normalized;
            axe.transform.SetPositionAndRotation(tip.position - along * 0.24f, Quaternion.LookRotation(Vector3.Cross(BladeSide(model, tip, along), along), along));
            axe.transform.SetParent(tip, true);
        }

        /// <summary>World direction of the wide side of the sword, so the edges of the axe cut where the sword cuts.</summary>
        static Vector3 BladeSide(GameObject model, Transform tip, Vector3 along)
        {
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int hand = Array.IndexOf(skin.bones, tip.parent);          // the sword is skinned to the hand; the blade bones are only markers
                if (hand < 0) continue;
                var toWorld = tip.parent.localToWorldMatrix * skin.sharedMesh.bindposes[hand];
                var weights = skin.sharedMesh.boneWeights;
                var points = skin.sharedMesh.vertices.Where((v, i) => weights[i].boneIndex0 == hand && weights[i].weight0 > 0.99f)
                    .Select(v => toWorld.MultiplyPoint3x4(v) - tip.position).Where(v => Vector3.Dot(v, along) > -0.8f).ToArray();
                if (points.Length < 3) continue;
                Vector3 a = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right).normalized, b = Vector3.Cross(along, a), best = a;
                float widest = 0f;
                for (int deg = 0; deg < 180; deg += 3)
                {
                    var d = a * Mathf.Cos(deg * Mathf.Deg2Rad) + b * Mathf.Sin(deg * Mathf.Deg2Rad);
                    float width = points.Max(v => Vector3.Dot(v, d)) - points.Min(v => Vector3.Dot(v, d));
                    if (width > widest) { widest = width; best = d; }
                }
                return best;
            }
            throw new InvalidOperationException("The hero FBX has no vertices on the blade");
        }

        /// <summary>x: toward the edges, y: along the handle. Colours come from the grip and the blade of the hero's albedo.</summary>
        static Mesh AxeMesh()
        {
            const int Steps = 12;
            const float Radius = 0.34f, Spread = 58f, Bevel = 0.07f, Neck = 0.075f, Thick = 0.028f;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            int Add(Vector3 p, Vector3 normal, bool edge)
            {
                v.Add(p); n.Add(normal.normalized);
                uv.Add(edge ? new Vector2(0.0156f, 0.146f + p.y * 0.12f) : new Vector2(0.3235f + p.z * 0.1f, 0.2393f + p.y * 0.12f));
                return v.Count - 1;
            }
            foreach (float side in new[] { 1f, -1f })
            {
                var centre = new Vector3(side * 0.16f, 0f, 0f);
                void Face(int a, int b, int c)
                {
                    if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), v[a] + v[b] + v[c] - centre * 3f) < 0f) (b, c) = (c, b);
                    tri.Add(a); tri.Add(b); tri.Add(c);
                }
                void Quad(int a, int b, int c, int d) { Face(a, b, c); Face(a, c, d); }
                foreach (float z in new[] { 1f, -1f })
                {
                    var last = new int[4];
                    for (int i = 0; i <= Steps; i++)
                    {
                        float t = i * 2f / Steps - 1f, deg = t * Spread * Mathf.Deg2Rad, full = 1f - t * t * t * t;
                        var dir = new Vector3(side * Mathf.Cos(deg), Mathf.Sin(deg), 0f);
                        Vector3 outer = dir * Radius, middle = dir * (Radius - Bevel * full) + new Vector3(0f, 0f, z * Thick * 0.7f * full), inner = new Vector3(side * 0.015f, t * Neck, z * Thick);
                        var now = new[]
                        {
                            Add(inner, new Vector3(0f, t * 0.5f, z), false), Add(middle, dir * 0.35f + new Vector3(0f, 0f, z), false),
                            Add(middle, dir * 0.35f + new Vector3(0f, 0f, z), true), Add(outer, dir, true)
                        };
                        if (i > 0) { Quad(last[0], last[1], now[1], now[0]); Quad(last[2], last[3], now[3], now[2]); }
                        last = now;
                    }
                }
                foreach (float t in new[] { 1f, -1f })                    // closes the plate above and below
                {
                    float deg = t * Spread * Mathf.Deg2Rad;
                    var up = new Vector3(-side * 0.5f, t, 0f);
                    Face(Add(new Vector3(side * 0.015f, t * Neck, Thick), up, false), Add(new Vector3(side * 0.015f, t * Neck, -Thick), up, false),
                        Add(new Vector3(side * Mathf.Cos(deg), Mathf.Sin(deg), 0f) * Radius, up, false));
                }
            }
            var mesh = new Mesh { name = "Axe head" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.SetTangents(Enumerable.Repeat(new Vector4(0f, 1f, 0f, 1f), v.Count).ToList());
            mesh.RecalculateBounds();
            return mesh;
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
