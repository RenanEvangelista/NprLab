using UnityEngine;
using UnityEngine.Rendering;

namespace NprLab.Combat
{
    /// <summary>
    /// Puts the effects of FightInk in the scene: the trail of her blade, every hit and the electricity of the axe. Goes in the presenters of FightDirector
    /// after the animators and the camera. It only reads the fight. Two meshes, two draws; nothing is created during the fight.
    /// </summary>
    public sealed class FightVfx : MonoBehaviour, IFightPresenter, IFightEffects
    {
        public Camera view;
        [Tooltip("The model of the heroine. The bones blade_base, blade_tip and head are looked up here.")] public Transform heroine;
        [Tooltip("Optional: two points on the handle, from the right grip toward the blades, and the head. Without them the bones are looked up by name.")] public Transform handleBase, handleTip, headBone;
        [Tooltip("For H_COMET: the same two points on the axe that flies. While it is out of her hand, trail and electricity follow these. Without them there is neither.")] public Transform thrownBase, thrownTip;
        [Tooltip("Material with NPR Lab/Verse Ink.")] public Material ink;
        [Tooltip("Optional. The old arc: it is turned off, because this component draws the arcs.")] public SwordSmear replaces;
        [Tooltip("Metres from the tip of the blade to the middle of the axe head.")] public float axeHead = 0.24f;
        public float floorHeight;

        static readonly int DimId = Shader.PropertyToID("_VerseDim"), FaceId = Shader.PropertyToID("_VfxFace"), BodyId = Shader.PropertyToID("_VfxBody");

        readonly FightInk drawn = new FightInk();
        readonly Vector4[] body = new Vector4[4];
        IFightView fight;
        Transform bladeBase, bladeTip, head, hips, footL, footR;
        Sheet hits, axe;
        bool wasVisible = true;

        /// <summary>F3. Off, nothing of the effects is drawn, so the cost can be compared.</summary>
        public bool Visible { get; set; } = true;

        /// <summary>For tests and measurements: what is on screen now.</summary>
        public int Triangles => hits == null ? 0 : ((hits.Shown ? hits.Ink.IndexCount : 0) + (axe.Shown ? axe.Ink.IndexCount : 0)) / 3;
        public int Draws => hits == null ? 0 : (hits.Shown ? 1 : 0) + (axe.Shown ? 1 : 0);

        public void Bind(IFightView fight)
        {
            Unbind();
            bladeBase = handleBase != null ? handleBase : Find(heroine, "blade_base"); bladeTip = handleTip != null ? handleTip : Find(heroine, "blade_tip"); head = headBone != null ? headBone : Find(heroine, "head");
            hips = Find(heroine, "mixamorig:Hips"); footL = Find(heroine, "mixamorig:LeftFoot"); footR = Find(heroine, "mixamorig:RightFoot");
            hits ??= new Sheet("Fight ink", transform, ink, drawn.Hits);
            axe ??= new Sheet("Axe ink", transform, ink, drawn.Axe);
            this.fight = fight;
            fight.HitLanded += OnHit; fight.CommandRefused += OnRefused; fight.FightReset += OnReset;
            drawn.AxeHead = axeHead; drawn.Reset();
            if (replaces != null) replaces.Suppressed = true;
        }

        void OnDestroy()
        {
            Unbind();
            Shader.SetGlobalFloat(DimId, 0f);
            hits?.Destroy(); axe?.Destroy();
        }

        void Unbind()
        {
            if (fight == null) return;
            fight.HitLanded -= OnHit; fight.CommandRefused -= OnRefused; fight.FightReset -= OnReset;
            fight = null;
        }

        void OnHit(CombatEvent e) => drawn.Hit(e);
        void OnRefused(CombatEvent e) => drawn.Refused(e);
        void OnReset(CombatEvent e) => drawn.Reset();

        public void Present(float dt)
        {
            if (Visible != wasVisible) { wasVisible = Visible; drawn.Redraw(); }
            var her = fight.Get(FighterId.Heroine);
            Transform low = her.AxeOut ? thrownBase : bladeBase, high = her.AxeOut ? thrownTip : bladeTip;
            bool has = low != null && high != null;
            drawn.Step(new InkFrame
            {
                Her = her, Enemy = fight.Get(FighterId.Enemy), TimeMs = fight.TimeMs, Eye = view.transform.position, Floor = floorHeight,
                HasAxe = has, HandleBase = has ? low.position : default, HandleTip = has ? high.position : default,
            }, dt, Visible);
            Shader.SetGlobalFloat(DimId, Visible ? drawn.Dark : 0f);
            if (!Visible) { hits.Show(false); axe.Show(false); return; }

            var face = head != null ? head.position + Vector3.up * 0.09f : her.Position + Vector3.up * (floorHeight + 1.6f);
            Shader.SetGlobalVector(FaceId, Round(face, VfxStyles.FaceRadius));
            ShowBody(face);
            if (drawn.HitsChanged && drawn.Hits.IndexCount > 0) hits.Upload();
            hits.Show(drawn.Hits.IndexCount > 0);
            if (drawn.AxeShown) axe.Body.SetPositionAndRotation(drawn.AxeAt, Quaternion.FromToRotation(Vector3.up, drawn.AxeAlong));
            if (drawn.AxeChanged) axe.Upload();
            axe.Show(drawn.AxeShown);
        }

        /// <summary>Head, hips and feet for the shader, which keeps the ink off her.</summary>
        void ShowBody(Vector3 face)
        {
            if (hips == null || footL == null || footR == null) return;
            body[0] = Round(face, 0.16f); body[1] = Round(hips.position, 0.25f); body[2] = Round(footL.position, 0.14f); body[3] = Round(footR.position, 0.14f);
            Shader.SetGlobalVectorArray(BodyId, body);
        }

        static Vector4 Round(Vector3 p, float radius) => new Vector4(p.x, p.y, p.z, radius);

        static Transform Find(Transform from, string bone)
        {
            if (from == null || from.name == bone) return from;
            for (int i = 0; i < from.childCount; i++)
            {
                var found = Find(from.GetChild(i), bone);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>One mesh with its renderer.</summary>
        sealed class Sheet
        {
            const MeshUpdateFlags Quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 60f);        // always in view, so it is never measured

            public readonly InkMesh Ink;
            public readonly Transform Body;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;

            public Sheet(string name, Transform parent, Material material, InkMesh drawn)
            {
                Ink = drawn;
                mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                mesh.SetVertexBufferParams(Ink.Vertices.Length,
                    new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                    new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4));
                mesh.SetIndexBufferParams(Ink.Indices.Length, IndexFormat.UInt16);
                mesh.subMeshCount = 1;
                mesh.bounds = Everywhere;
                var body = new GameObject(name);
                Body = body.transform;
                Body.SetParent(parent, false); Body.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                body.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = body.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.enabled = false;
            }

            public bool Shown => renderer.enabled;
            public void Show(bool on) { if (renderer.enabled != on) renderer.enabled = on; }

            public void Upload()
            {
                mesh.SetVertexBufferData(Ink.Vertices, 0, 0, Ink.VertexCount, 0, Quick);
                mesh.SetIndexBufferData(Ink.Indices, 0, 0, Ink.IndexCount, Quick);
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, Ink.IndexCount) { firstVertex = 0, vertexCount = Ink.VertexCount, bounds = Everywhere }, Quick);
            }

            public void Destroy() { if (mesh != null) Object.Destroy(mesh); }
        }
    }
}
