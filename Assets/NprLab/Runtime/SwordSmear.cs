using UnityEngine;
using UnityEngine.Rendering;

namespace NprLab
{
    /// <summary>
    /// The drawn arc behind the blade. It is a designed shape, not a motion trail: it grows on contact,
    /// holds with the pose, then retreats toward the blade. The shader paints the bands.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SwordSmear : MonoBehaviour
    {
        public ClipPlayer player;
        public Transform bladeBase, bladeTip;
        public string clip = "Slash";
        public float contact = 10f / 24f, grow = 4f / 24f, hold = 18f / 24f, end = 23f / 24f, sweepDegrees = 158f;

        const int Segments = 72;
        const float Inner = 0.58f, Outer = 1.40f;
        static readonly Vector3 PlaneHint = new Vector3(-0.10f, 0.62f, 0.80f).normalized;   // in the character's space

        Mesh mesh;
        MeshRenderer body;
        readonly Vector3[] vertices = new Vector3[(Segments + 1) * 2];
        [Tooltip("Optional: the camera. The plane then tilts around the blade until the arc is at least this open to it.")] public Transform openTo;
        [Range(0f, 0.9f)] public float opening = 0.40f;

        Vector3 planeAxis;
        bool hasPlane;

        public bool Visible { get; set; } = true;
        /// <summary>Set by FightVfx, which draws the arcs of the fight itself. Wins over Visible.</summary>
        public bool Suppressed { get; set; }

        /// <summary>World axis of the strike: Cross(blade at contact, where the blade came from). Without it the plane comes from the character, as before.</summary>
        public void SetPlane(Vector3 worldAxis) { planeAxis = worldAxis.normalized; hasPlane = true; }
        public void ClearPlane() => hasPlane = false;

        void Awake()
        {
            body = GetComponent<MeshRenderer>();
            body.shadowCastingMode = ShadowCastingMode.Off;
            body.receiveShadows = false;
            var uv = new Vector2[vertices.Length];
            var tri = new int[Segments * 6];
            for (int i = 0; i <= Segments; i++)
            {
                float age = i / (float)Segments;
                uv[i * 2] = new Vector2(age, Inner); uv[i * 2 + 1] = new Vector2(age, Outer);
                if (i == Segments) break;
                int t = i * 6, v = i * 2;
                tri[t] = v; tri[t + 1] = v + 1; tri[t + 2] = v + 3; tri[t + 3] = v; tri[t + 4] = v + 3; tri[t + 5] = v + 2;
            }
            mesh = new Mesh { name = "Sword smear" };
            mesh.MarkDynamic();
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = tri;
            GetComponent<MeshFilter>().sharedMesh = mesh;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        public void Refresh()
        {
            if (mesh == null) return;
            float t = player.ClipTime, sweep = 0f;
            if (Visible && !Suppressed && player.CurrentClip.EndsWith(clip, System.StringComparison.Ordinal) && t >= contact && t < end)
                sweep = t < contact + grow ? Mathf.Lerp(0.15f, 1f, (t - contact) / grow) : t < hold ? 1f : Mathf.InverseLerp(end, hold, t);
            body.enabled = sweep > 0.01f;
            if (!body.enabled) return;

            Vector3 dir = (bladeTip.position - bladeBase.position).normalized, grip = bladeBase.position - dir * 0.07f;
            Vector3 axis = Vector3.ProjectOnPlane(hasPlane ? planeAxis : player.transform.TransformDirection(PlaneHint), dir).normalized;
            if (openTo != null) axis = ArcPlane.Open(axis, dir, openTo.position - grip, opening);
            for (int i = 0; i <= Segments; i++)
            {
                Vector3 d = Quaternion.AngleAxis(sweepDegrees * sweep * i / Segments, axis) * dir;
                vertices[i * 2] = grip + d * Inner; vertices[i * 2 + 1] = grip + d * Outer;
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }
    }
}
