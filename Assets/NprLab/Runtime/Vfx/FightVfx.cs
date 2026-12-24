using UnityEngine;
using UnityEngine.Rendering;

namespace NprLab.Combat
{
    /// <summary>
    /// Draws the trail of her blade, the effect of every hit and the electricity of the axe. Goes in the presenters of FightDirector after the animators and the camera.
    /// It only reads the fight. Everything is two meshes, rebuilt at most once per drawing or hit; nothing is created during the fight.
    /// </summary>
    public sealed class FightVfx : MonoBehaviour, IFightPresenter
    {
        const float SwingSeconds = 0.05f, TrailPull = -0.12f;      // the trail lies just behind the axe
        const int MaxHits = 12, HitTriangles = 5000, AxeTriangles = 300;

        struct Active
        {
            public HitStyle Style;
            public HitPose Pose;
            public long StartMs;
            public int Drawing;                          // -1: landed in this frame, not posed yet
            public bool Muted;
        }

        public Camera view;
        [Tooltip("The model of the heroine. The bones blade_base, blade_tip and head are looked up here.")] public Transform heroine;
        [Tooltip("Optional: two points on the handle, from the right grip toward the blades, and the head. Without them the bones are looked up by name.")] public Transform handleBase, handleTip, headBone;
        [Tooltip("Material with NPR Lab/Verse Ink.")] public Material ink;
        [Tooltip("Optional. The old arc: it is turned off, because this component draws the arcs.")] public SwordSmear replaces;
        [Tooltip("Metres from the tip of the blade to the middle of the axe head.")] public float axeHead = 0.24f;
        public float floorHeight;

        static readonly int DimId = Shader.PropertyToID("_VerseDim"), FaceId = Shader.PropertyToID("_VfxFace"), BodyId = Shader.PropertyToID("_VfxBody");

        IFightView fight;
        Transform bladeBase, bladeTip, head, hips, footL, footR;
        Sheet hits, axe;
        readonly Active[] active = new Active[MaxHits];
        readonly long[] flashes = new long[VfxStyles.FlashesPerSecond];
        int count, serial, flash, axeDrawing, axeState;
        float dark, clock, darkClock;
        readonly BladeTrail blade = new BladeTrail();
        readonly Vector4[] body = new Vector4[4];
        TrailStyle trail;                                // null: no trail on screen
        bool cutting, wasStopped;
        float sinceCut;
        int dry;
        bool dirty, wasVisible = true;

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
            hits ??= new Sheet("Fight ink", transform, ink, HitTriangles);
            axe ??= new Sheet("Axe ink", transform, ink, AxeTriangles);
            this.fight = fight;
            fight.HitLanded += OnHit; fight.CommandRefused += OnRefused; fight.FightReset += OnReset;
            Clear();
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

        void OnReset(CombatEvent e) => Clear();

        void Clear()
        {
            count = 0; dark = 0f; dirty = true; trail = null; cutting = false; blade.Forget();
            for (int i = 0; i < flashes.Length; i++) flashes[i] = -1000;
        }

        void OnHit(CombatEvent e)
        {
            if (e.Source != FighterId.Heroine) return;
            var style = VfxStyles.Of(e.Action, e.Hit);
            if (style != null) Begin(style, e.TimeMs);
        }

        void OnRefused(CombatEvent e) { if (e.Source == FighterId.Heroine) Begin(VfxStyles.Refused, e.TimeMs); }

        /// <summary>Only takes note: the poses of this frame are not on the bodies yet.</summary>
        void Begin(HitStyle style, long timeMs)
        {
            if (style.Strength >= 3) count = 0;
            if (count == MaxHits) RemoveAt(0);
            bool muted = false;
            if (style.Flash)
            {
                muted = timeMs - flashes[flash] < 1000;                        // flashes[flash] is the oldest one
                if (!muted) { flashes[flash] = timeMs; flash = (flash + 1) % flashes.Length; }
            }
            serial = (serial + 1) % 10000;
            active[count++] = new Active { Style = style, StartMs = timeMs, Drawing = -1, Muted = muted, Pose = new HitPose { Seed = serial * 131 } };
            dirty = true;
        }

        public void Present(float dt)
        {
            if (Visible != wasVisible) { wasVisible = Visible; dirty = true; }
            clock = (clock + dt) % 600f;
            var her = fight.Get(FighterId.Heroine);
            StepDark(her, dt);
            if (bladeBase != null && bladeTip != null && (!her.InHitstop || !wasStopped)) StepTrail(her, dt);      // the contact pose counts, then the trail waits with her
            wasStopped = her.InHitstop;

            for (int i = 0; i < count; i++)
            {
                ref var a = ref active[i];
                if (a.Drawing < 0) { Hold(ref a.Pose, her); a.Drawing = 0; dirty = true; }          // the contact pose is on the bones now
                long age = fight.TimeMs - a.StartMs;
                if (age >= a.Style.EndMs) { RemoveAt(i--); dirty = true; continue; }
                int drawing = (int)(age * VfxStyles.DrawingsPerSecond / 1000f);
                if (drawing != a.Drawing) { a.Drawing = drawing; dirty = true; }
            }
            if (!Visible) { hits.Show(false); axe.Show(false); return; }

            var face = head != null ? head.position + Vector3.up * 0.09f : her.Position + Vector3.up * (floorHeight + 1.6f);
            Shader.SetGlobalVector(FaceId, new Vector4(face.x, face.y, face.z, VfxStyles.FaceRadius));
            ShowBody(face);
            if (dirty)
            {
                dirty = false;
                hits.Ink.Clear(); hits.Ink.Eye = view.transform.position;
                if (trail != null)
                {
                    blade.Build(trail.Sweep, dry == 2 ? 0.30f : 0f);
                    hits.Ink.Ribbon(blade, trail, dry, TrailPull);
                }
                for (int i = 0; i < count; i++) VfxDrawing.Draw(hits.Ink, active[i].Style, active[i].Pose, active[i].Drawing, active[i].Muted);
                if (hits.Ink.IndexCount > 0) hits.Upload();
            }
            hits.Show(hits.Ink.IndexCount > 0);
            ShowAxe(her);
        }

        /// <summary>
        /// Notes where the blade is and decides when a cut starts and ends, by the real speed of the tip. The trail grows every frame, glued to the
        /// blade; after the cut it stays whole for one drawing, then dries. The steps into and out of a hitstop are short: they do not end a cut.
        /// </summary>
        void StepTrail(in FighterView her, float dt)
        {
            blade.Note(bladeBase.position, bladeTip.position, dt);
            var style = VfxStyles.TrailOf(her.Action);
            if (cutting && (style != trail || blade.Speed < VfxStyles.CutEnds && !wasStopped && !her.InHitstop)) { cutting = false; sinceCut = 0f; }
            else if (!cutting && style != null && her.ActionMs >= style.StartsMs && blade.Speed > VfxStyles.CutStarts) { cutting = true; trail = style; blade.Begin(Quaternion.AngleAxis(her.FacingDeg, Vector3.up) * style.Turns); }
            else if (cutting) blade.Grow();
            if (trail == null) return;
            if (!cutting) sinceCut += dt;
            int now = cutting ? 0 : sinceCut <= VfxStyles.TrailStays ? 1 : 2;
            if (sinceCut > VfxStyles.TrailStays + VfxStyles.TrailDries && !cutting) { trail = null; dirty = true; }
            else if (cutting || now != dry) dirty = true;
            dry = now;
        }

        /// <summary>Head, hips and feet for the shader, which keeps the ink off her.</summary>
        void ShowBody(Vector3 face)
        {
            if (hips == null || footL == null || footR == null) return;
            body[0] = Round(face, 0.16f); body[1] = Round(hips.position, 0.25f); body[2] = Round(footL.position, 0.14f); body[3] = Round(footR.position, 0.14f);
            Shader.SetGlobalVectorArray(BodyId, body);
        }

        static Vector4 Round(Vector3 p, float radius) => new Vector4(p.x, p.y, p.z, radius);

        void Hold(ref HitPose pose, in FighterView her)
        {
            float facing = her.FacingDeg * Mathf.Deg2Rad;
            var up = Vector3.up * floorHeight;
            pose.Forward = new Vector3(Mathf.Sin(facing), 0f, Mathf.Cos(facing)); pose.Right = new Vector3(pose.Forward.z, 0f, -pose.Forward.x);
            pose.Her = her.Position + up; pose.Target = fight.Get(FighterId.Enemy).Position + up; pose.Floor = floorHeight;
            pose.HasBlade = bladeBase != null && bladeTip != null;
            pose.Axe = pose.Her + pose.ToWorld(new Vector3(0.3f, 1.7f, 0.3f));
            if (!pose.HasBlade) return;
            pose.Blade = (bladeTip.position - bladeBase.position).normalized;
            pose.Grip = bladeBase.position - pose.Blade * 0.07f;
            pose.Axe = bladeTip.position - pose.Blade * axeHead;
            pose.Before = blade.Before(SwingSeconds);
            pose.HasSwing = Vector3.Angle(pose.Before, pose.Blade) > 12f && pose.Before != Vector3.zero;
        }

        void ShowAxe(in FighterView her)
        {
            bool roused = her.Action == ActionId.H_ULT;
            int state = roused || her.Energy >= VfxStyles.EnergyFull ? 2 : her.Energy >= VfxStyles.EnergyHeavy ? 1 : 0;
            if (state == 0 || bladeTip == null || bladeBase == null) { axe.Show(false); axeState = 0; return; }
            var along = (bladeTip.position - bladeBase.position).normalized;
            axe.Body.SetPositionAndRotation(bladeTip.position - along * axeHead, Quaternion.FromToRotation(Vector3.up, along));
            int drawing = (int)(clock * VfxStyles.DrawingsPerSecond);
            if (drawing != axeDrawing || state != axeState)
            {
                axeDrawing = drawing; axeState = state;
                axe.Ink.Clear(); axe.Ink.Eye = axe.Body.InverseTransformPoint(view.transform.position);
                VfxDrawing.DrawAxe(axe.Ink, state, drawing);
                axe.Upload();
            }
            axe.Show(true);
        }

        /// <summary>The city darkens during H_ULT, one step per drawing, and comes back slowly so it never counts as a flash.</summary>
        void StepDark(in FighterView her, float dt)
        {
            const float Step = 1f / VfxStyles.DrawingsPerSecond;
            bool on = her.Action == ActionId.H_ULT && her.Hit <= 6;
            for (darkClock += dt; darkClock >= Step; darkClock -= Step)
                dark = Mathf.MoveTowards(dark, on ? VfxStyles.DarkScene : 0f, on ? VfxStyles.DarkIn : VfxStyles.DarkOut);
            Shader.SetGlobalFloat(DimId, Visible ? dark : 0f);
        }

        void RemoveAt(int i)
        {
            for (count--; i < count; i++) active[i] = active[i + 1];
        }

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

            public Sheet(string name, Transform parent, Material material, int triangles)
            {
                Ink = new InkMesh(triangles);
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
