using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Position in world (or model) space. Data: along the stroke, across it in metres, tone, depth pull in metres. Tone: see VerseInk.shader.</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct InkVertex
    {
        public Vector3 Position;
        public Color32 Colour;
        public Vector4 Data;
    }

    /// <summary>Flat colours of one drawn shape, from the outside in.</summary>
    public struct InkLook
    {
        public Color32 Line, Rim, Core, Fill;

        static readonly Color32 Ink = Hex(0x0d0730), Magenta = Hex(0xff2f9a), Paper = Hex(0xfff8ee), Cyan = Hex(0x5cecff), Ash = Hex(0x6a5a9c);
        public static readonly InkLook Hot = new InkLook { Line = Ink, Rim = Magenta, Core = Paper, Fill = Cyan };
        /// <summary>No white: colour plate, extra hits and hits over the flash limit.</summary>
        public static readonly InkLook Flat = new InkLook { Line = Ink, Rim = Hex(0xb81f86), Core = Magenta, Fill = Magenta };
        /// <summary>No white either, but it stands out against the magenta city: the bursts of the quick hits.</summary>
        public static readonly InkLook Cool = new InkLook { Line = Ink, Rim = Magenta, Core = Cyan, Fill = Cyan };
        public static readonly InkLook Crack = new InkLook { Line = Ink, Rim = Ink, Core = Magenta, Fill = Ink };
        public static readonly InkLook Dead = new InkLook { Line = Ink, Rim = Hex(0x3b2a6e), Core = Ash, Fill = Ash };

        static Color32 Hex(uint h) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255);
    }

    /// <summary>
    /// Builds drawn shapes as flat polygons in fixed arrays. The colours of one shape sit side by side instead of on top of each other,
    /// so a shape costs one layer of blending. Managed code only: it also runs outside Unity. No allocation after the constructor.
    /// </summary>
    public sealed class InkMesh
    {
        const float Degrees = Mathf.Deg2Rad;
        const float ForkWidth = 0.20f;

        public readonly InkVertex[] Vertices;
        public readonly ushort[] Indices;
        public int VertexCount, IndexCount;
        /// <summary>Camera position, in the space of the mesh. Thin strokes turn to it.</summary>
        public Vector3 Eye;

        public InkMesh(int maxTriangles)
        {
            Vertices = new InkVertex[Mathf.Min(maxTriangles * 2, ushort.MaxValue)];
            Indices = new ushort[maxTriangles * 3];
        }

        public void Clear() { VertexCount = IndexCount = 0; }

        // ---- arcs and rings ----

        /// <summary>
        /// The path of an edge. It runs around axis from the direction start: lead degrees ahead of it, sweep degrees behind.
        /// width is a share of nothing: metres at the thickest place, inwards from radius. wear 0 is wet ink, 1 is gone.
        /// </summary>
        public void Arc(Vector3 centre, Vector3 start, Vector3 axis, float radius, float width, float lead, float sweep, float wear, bool filled, in InkLook look, float pull)
        {
            float total = lead + sweep;
            int steps = Mathf.Clamp(Mathf.CeilToInt(total / 6f), 6, 40);
            bool ring = total >= 359f;
            if (!Room((steps + 1) * 12, steps * 36)) return;
            int before = 0;
            for (int i = 0; i <= steps; i++)
            {
                float s = i / (float)steps, ahead = s * total;
                float w = width;
                if (ring) w *= 0.62f + 0.38f * Mathf.Sin(s * 2f * Mathf.PI + 0.6f);
                else w *= Mathf.Pow(1f - s, 0.62f) * (lead > 0f ? Mathf.Pow(Mathf.Min(1f, ahead / 26f), 0.7f) : 1f);
                float tone = Mathf.Clamp01(wear + (ring ? 0f : Mathf.Max(0f, s - 0.45f) * 1.25f));
                Vector3 d = Turn(start, axis, ahead - lead);
                int now = VertexCount;
                Strip(centre, d, radius, w, 0f, 0.07f, look.Line, s, tone, pull);
                Strip(centre, d, radius, w, 0.07f, 0.25f, look.Rim, s, tone * 0.8f, pull);
                Strip(centre, d, radius, w, 0.25f, filled ? 0.56f : 0.90f, look.Core, s, tone * 0.7f, pull);
                Strip(centre, d, radius, w, filled ? 0.56f : 0.90f, filled ? 0.62f : 1f, look.Line, s, tone, pull);
                if (filled)
                {
                    Strip(centre, d, radius, w, 0.62f, 0.92f, look.Fill, s, Mathf.Clamp01(tone + 0.12f), pull);
                    Strip(centre, d, radius, w, 0.95f, 1f, look.Core, s, tone, pull);
                }
                if (i > 0) for (int k = 0; k < VertexCount - now; k += 2) Quad(before + k, before + k + 1, now + k + 1, now + k);
                before = now;
            }
        }

        void Strip(Vector3 centre, Vector3 d, float radius, float width, float from, float to, Color32 colour, float along, float tone, float pull)
        {
            float a = radius - width * from, b = radius - width * to;
            Add(centre + d * a, colour, along, a, tone, pull); Add(centre + d * b, colour, along, b, tone, pull);
        }

        // ---- star bursts ----

        /// <summary>
        /// A star with uneven spikes, right and up in metres per unit. hollow 0 is solid; towards 1 only the outline is left.
        /// dots adds a halftone rim around it, as a share of the radius.
        /// </summary>
        public void Burst(Vector3 centre, Vector3 right, Vector3 up, float radius, int spikes, int seed, float hollow, float wear, float dots, in InkLook look, float pull)
        {
            int count = spikes * 2, layers = dots > 0f ? 5 : 4;
            if (!Room((count + 1) * layers * 2 + 1, count * layers * 6)) return;
            int before = 0;
            for (int i = 0; i <= count; i++)
            {
                int k = i % count;
                bool tip = (k & 1) == 0;
                float turn = (i + (tip ? (Random(seed, k) - 0.5f) * 0.9f : 0f)) * 360f / count;
                float r = radius * (tip ? Mathf.Lerp(0.62f, 1f, Random(seed, k + 50)) : Mathf.Lerp(0.34f, 0.46f, Random(seed, k + 50)));
                Vector3 d = right * Mathf.Cos(turn * Degrees) + up * Mathf.Sin(turn * Degrees);
                float line = tip ? 0.90f : 0.88f, rim = tip ? 0.66f : 0.72f, along = i / (float)count;
                int now = VertexCount;
                if (dots > 0f) { Spoke(centre, d, r * (1f + dots * 0.8f) + radius * dots * 0.2f, r, look.Rim, along, -0.55f, pull); }
                Spoke(centre, d, r, r * Mathf.Max(line, hollow), look.Line, along, wear, pull);
                Spoke(centre, d, r * Mathf.Max(line, hollow), r * Mathf.Max(rim, hollow), look.Rim, along, wear, pull);
                Spoke(centre, d, r * Mathf.Max(rim, hollow), r * hollow, look.Core, along, wear, pull);
                if (i > 0) for (int v = 0; v < VertexCount - now; v += 2) Quad(before + v, before + v + 1, now + v + 1, now + v);
                before = now;
            }
        }

        void Spoke(Vector3 centre, Vector3 d, float outer, float inner, Color32 colour, float along, float tone, float pull)
        {
            Add(centre + d * outer, colour, along * 3f, outer, tone, pull); Add(centre + d * inner, colour, along * 3f, inner, tone, pull);
        }

        // ---- straight strokes ----

        /// <summary>One pen flick: a long lens that is thickest near its start.</summary>
        public void Flick(Vector3 from, Vector3 to, float width, float wear, in InkLook look, float pull)
        {
            if (!Room(20, 54)) return;
            Vector3 way = to - from, side = Side(from, way) * (width * 0.5f);
            int v = VertexCount;
            Lens(from, way, side, 0f, 1f, look.Line, wear, pull); Lens(from, way, side * 0.66f, 0.05f, 0.92f, look.Line, wear, pull);
            Lens(from, way, side * 0.66f, 0.05f, 0.92f, look.Rim, wear, pull); Lens(from, way, side * 0.34f, 0.10f, 0.78f, look.Rim, wear, pull);
            Lens(from, way, side * 0.34f, 0.10f, 0.78f, look.Core, wear, pull);
            for (int k = 0; k < 4; k++)
            {
                int next = (k + 1) & 3;
                Quad(v + k, v + next, v + 4 + next, v + 4 + k); Quad(v + 8 + k, v + 8 + next, v + 12 + next, v + 12 + k);
            }
            Quad(v + 16, v + 17, v + 18, v + 19);
        }

        void Lens(Vector3 from, Vector3 way, Vector3 side, float start, float end, Color32 colour, float wear, float pull)
        {
            Vector3 middle = from + way * 0.34f;
            float half = side.magnitude;
            Add(from + way * start, colour, start, 0f, wear, pull); Add(middle + side, colour, 0.34f, half, wear, pull);
            Add(from + way * end, colour, end, 0f, wear, pull); Add(middle - side, colour, 0.34f, -half, wear, pull);
        }

        /// <summary>Drawn lightning: long strokes forward, short ones back, thickest after the first corner and sharp at the end. Wide ones fork. flat draws it on the ground.</summary>
        public void Bolt(Vector3 from, Vector3 to, float width, float jag, int corners, int seed, float wear, bool flat, in InkLook look, float pull)
        {
            int last = Mathf.Max(corners, 1) + 1, forkAt = (last + 1) / 2;
            if (!Room((last + 1) * 10, last * 30)) return;
            Vector3 way = to - from, across = flat ? Vector3.Cross(Vector3.up, way).normalized : Side(from, way), fork = from;
            jag = Mathf.Min(jag, way.magnitude / last * 0.55f);
            int before = 0;
            for (int i = 0; i <= last; i++)
            {
                bool end = i == 0 || i == last, odd = (i & 1) == 1;
                float s = (i + (end ? 0f : odd ? 0.26f : -0.16f)) / last, swing = end ? 0f : (odd ? 1f : -1f) * Mathf.Lerp(0.6f, 1f, Random(seed, i));
                var p = from + way * s + across * (swing * jag);
                if (i == forkAt) fork = p;
                float half = i == last ? 0f : width * 0.5f * (i == 0 ? 0.30f : Mathf.Lerp(1.05f, 0.35f, s));
                int now = VertexCount;
                Slab(p, across, -half, -half * 0.66f, look.Line, s, wear, pull);
                Slab(p, across, -half * 0.66f, -half * 0.34f, look.Rim, s, wear, pull);
                Slab(p, across, -half * 0.34f, half * 0.34f, look.Core, s, wear, pull);
                Slab(p, across, half * 0.34f, half * 0.66f, look.Rim, s, wear, pull);
                Slab(p, across, half * 0.66f, half, look.Line, s, wear, pull);
                if (i > 0) for (int v = 0; v < 10; v += 2) Quad(before + v, before + v + 1, now + v + 1, now + v);
                before = now;
            }
            if (width < ForkWidth) return;
            float turn = (forkAt & 1) == 1 ? 1f : -1f;                         // outwards, to the side the bolt already leans
            Bolt(fork, fork + way * 0.32f + across * (turn * 0.24f * way.magnitude), Mathf.Min(width * 0.5f, ForkWidth * 0.9f), jag * 0.6f, 2, seed + 7, wear, flat, look, pull);
        }
        /// <summary>A torn slab of light standing on the ground.</summary>
        public void Column(Vector3 foot, float height, float width, int seed, float hollow, float wear, in InkLook look, float pull)
        {
            const int Steps = 11;
            if (!Room((Steps + 1) * 10, Steps * 30)) return;
            Vector3 side = Side(foot, Vector3.up);
            int before = 0;
            for (int i = 0; i <= Steps; i++)
            {
                float s = i / (float)Steps, body = i == Steps ? 0f : Mathf.Lerp(1f, 0.16f, Mathf.Pow(s, 0.8f)), tooth = (i & 1) == 0 ? 1.12f : 0.66f;
                float left = body * tooth * Mathf.Lerp(0.85f, 1.1f, Random(seed, i)) * width * 0.5f, right = body * (1.78f - tooth) * Mathf.Lerp(0.85f, 1.1f, Random(seed, i + 30)) * width * 0.5f;
                Vector3 p = foot + Vector3.up * (height * (s + (i > 0 && i < Steps ? (Random(seed, i + 60) - 0.5f) * 0.05f : 0f)));
                int now = VertexCount;
                Slab(p, side, -left, -left * Mathf.Max(0.86f, hollow), look.Line, s, wear, pull);
                Slab(p, side, -left * Mathf.Max(0.86f, hollow), -left * Mathf.Max(0.58f, hollow), look.Rim, s, wear, pull);
                Slab(p, side, -left * Mathf.Max(0.58f, hollow), -left * hollow, look.Core, s, wear, pull);
                Slab(p, side, right * hollow, right * Mathf.Max(0.58f, hollow), look.Core, s, wear, pull);
                Slab(p, side, right * Mathf.Max(0.58f, hollow), right * Mathf.Max(0.86f, hollow), look.Rim, s, wear, pull);
                Slab(p, side, right * Mathf.Max(0.86f, hollow), right, look.Line, s, wear, pull);
                if (i > 0) for (int v = 0; v < VertexCount - now; v += 2) Quad(before + v, before + v + 1, now + v + 1, now + v);
                before = now;
            }
        }

        void Slab(Vector3 p, Vector3 side, float a, float b, Color32 colour, float along, float wear, float pull)
        {
            Add(p + side * a, colour, along, a, wear, pull); Add(p + side * b, colour, along, b, wear, pull);
        }

        /// <summary>A ground wave with teeth pointing out. It lies on the ground and rises at the teeth.</summary>
        public void Wave(Vector3 centre, float radius, float thickness, float teeth, int seed, float wear, in InkLook look, float pull)
        {
            const int Steps = 44;
            if (!Room((Steps + 1) * 6, Steps * 18)) return;
            int before = 0;
            for (int i = 0; i <= Steps; i++)
            {
                int k = i % Steps;
                bool tip = (k & 1) == 0;
                float turn = (i + (tip ? (Random(seed, k) - 0.5f) * 0.5f : 0f)) * 360f / Steps * Degrees, jump = tip ? teeth * Mathf.Lerp(0.3f, 1f, Random(seed, k + 50)) : 0f;
                var d = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                float outer = radius - teeth + jump, inner = radius - teeth - thickness * Mathf.Lerp(0.6f, 1f, Random(seed, k + 90)), along = i * 6f / Steps;
                Vector3 top = centre + d * outer + Vector3.up * (jump * 0.55f), low = centre + d * inner;
                int now = VertexCount;
                Vector3 one = Vector3.Lerp(top, low, 0.16f), two = Vector3.Lerp(top, low, 0.55f);
                Add(top, look.Line, along, 0f, wear, pull); Add(one, look.Line, along, 0.05f, wear, pull);
                Add(one, look.Rim, along, 0.05f, wear, pull); Add(two, look.Rim, along, 0.2f, wear, pull);
                Add(two, look.Core, along, 0.2f, wear, pull); Add(low, look.Core, along, 0.4f, wear, pull);
                if (i > 0) for (int v = 0; v < 6; v += 2) Quad(before + v, before + v + 1, now + v + 1, now + v);
                before = now;
            }
        }

        // ---- helpers ----

        /// <summary>Seeded, so a shape keeps its silhouette from one drawing to the next. 0 to 1.</summary>
        public static float Random(int seed, int i)
        {
            unchecked
            {
                uint h = (uint)(seed * 374761393 + i * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }

        /// <summary>Quaternion.AngleAxis without the call into the engine. axis must be a unit vector.</summary>
        public static Vector3 Turn(Vector3 v, Vector3 axis, float degrees)
        {
            float c = Mathf.Cos(degrees * Degrees), s = Mathf.Sin(degrees * Degrees);
            return v * c + Vector3.Cross(axis, v) * s + axis * (Vector3.Dot(axis, v) * (1f - c));
        }

        Vector3 Side(Vector3 at, Vector3 way) => Vector3.Cross(way, Eye - at).normalized;

        bool Room(int vertices, int indices) => VertexCount + vertices <= Vertices.Length && IndexCount + indices <= Indices.Length;

        void Add(Vector3 p, Color32 colour, float along, float across, float tone, float pull)
        {
            ref var v = ref Vertices[VertexCount++];
            v.Position = p; v.Colour = colour; v.Data = new Vector4(along, across, tone, pull);
        }

        void Quad(int a, int b, int c, int d)
        {
            Indices[IndexCount++] = (ushort)a; Indices[IndexCount++] = (ushort)b; Indices[IndexCount++] = (ushort)c;
            Indices[IndexCount++] = (ushort)a; Indices[IndexCount++] = (ushort)c; Indices[IndexCount++] = (ushort)d;
        }
    }
}
