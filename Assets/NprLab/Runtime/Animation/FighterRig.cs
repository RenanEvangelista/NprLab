using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Puts a Drawing on the skeleton. It reads joint positions only, never the local axes of a bone, so it does not depend on how the FBX was imported.
    /// References come from the first frame of Idle. No allocation after the constructor.
    /// </summary>
    sealed class FighterRig
    {
        struct Limb
        {
            public Transform Upper, Lower, End;
            public float UpperLength, LowerLength;
            public Quaternion UpperFix, LowerFix;            // limb frame to bone rotation
        }

        // rest pose of the FBX: how far these joint lines lean forward when the body stands straight, degrees
        const float PelvisRest = -12.6f, ChestRest = 6.4f, FootRest = 30.4f;
        const float AnkleHeight = 0.085f, FootLength = 0.15f, GripGap = 0.20f, ShortFold = 0.02f, CoatHang = 0.8f;
        static readonly Vector3 ArcHint = new Vector3(-0.10f, 0.62f, 0.80f).normalized;          // PlaneHint of SwordSmear

        readonly Transform model, space, root, pelvis, spine1, spine2, chest, neck, head, bladeBase, bladeTip;
        readonly Transform indexL, pinkyL, middleL, coat;
        readonly Transform[] scarf, scarfEnd, touched;
        readonly Vector3[] homePosition;
        readonly Quaternion[] homeRotation;
        Limb armL, armR, legL, legR;
        readonly Quaternion pelvisFix, chestFix, headFix, footFixL, footFixR, handFixR, handFixL, looseFootL, looseFootR;

        public FighterRig(Transform model)
        {
            this.model = model; space = model.parent;
            root = Bone("Root"); pelvis = Bone("pelvis"); spine1 = Bone("spine_01"); spine2 = Bone("spine_02"); chest = Bone("spine_03");
            neck = Bone("neck_01"); head = Bone("head"); bladeBase = Bone("blade_base"); bladeTip = Bone("blade_tip");
            indexL = Bone("index_01_l"); pinkyL = Bone("pinky_01_l"); middleL = Bone("middle_01_l"); coat = Bone("coat_0");
            scarf = new[] { Bone("scarf0_0"), Bone("scarf1_0") }; scarfEnd = new[] { Bone("scarf0_2"), Bone("scarf1_2") };
            armL = NewLimb("upperarm_l", "lowerarm_l", "hand_l"); armR = NewLimb("upperarm_r", "lowerarm_r", "hand_r");
            legL = NewLimb("thigh_l", "calf_l", "foot_l"); legR = NewLimb("thigh_r", "calf_r", "foot_r");

            touched = new[] { root, coat, scarf[0], scarf[1], pelvis, spine1, spine2, chest, neck, head, armL.Upper, armL.Lower, armL.End, armR.Upper, armR.Lower, armR.End, legL.Upper, legL.Lower, legL.End, legR.Upper, legR.Lower, legR.End };
            homePosition = Array.ConvertAll(touched, t => t.localPosition);
            homeRotation = Array.ConvertAll(touched, t => t.localRotation);

            Vector3 hipRight = At(legR.Upper) - At(legL.Upper), shoulders = At(Bone("clavicle_r")) - At(Bone("clavicle_l"));
            pelvisFix = Quaternion.Inverse(Frame(hipRight, At(spine1) - (At(legL.Upper) + At(legR.Upper)) * 0.5f) * Tilt(-PelvisRest)) * Turned(pelvis);
            chestFix = Quaternion.Inverse(Frame(shoulders, At(neck) - At(chest)) * Tilt(-ChestRest)) * Turned(chest);
            headFix = Turned(head);
            footFixL = FootFix(legL.End, Bone("ball_l")); footFixR = FootFix(legR.End, Bone("ball_r"));

            Calibrate(ref armL, At(armL.Lower) - At(armL.Upper)); Calibrate(ref armR, At(armR.Lower) - At(armR.Upper));
            Calibrate(ref legL, Flat(At(Bone("ball_l")) - At(legL.End))); Calibrate(ref legR, Flat(At(Bone("ball_r")) - At(legR.End)));
            handFixR = Quaternion.Inverse(Turned(armR.Lower)) * Turned(armR.End);
            handFixL = Quaternion.Inverse(Turned(armL.Lower)) * Turned(armL.End);
            looseFootL = Quaternion.Inverse(Turned(legL.Lower)) * Turned(legL.End); looseFootR = Quaternion.Inverse(Turned(legR.Lower)) * Turned(legR.End);
        }

        /// <summary>Of the drawing on screen, over the floor he stands on.</summary>
        public float HipsHeight => At(pelvis).y;

        /// <summary>Call before the base clip is evaluated: bones the clip does not key go back to a known place.</summary>
        public void Reset()
        {
            model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity;
            for (int i = 0; i < touched.Length; i++) { touched[i].localPosition = homePosition[i]; touched[i].localRotation = homeRotation[i]; }
        }

        public void Apply(in Drawing d)
        {
            Quaternion hips = Turn(d.HipsTurn), body = Turn(d.HipsTurn + d.ChestTurn);
            pelvis.position = ToWorld(d.Hips);
            pelvis.rotation = space.rotation * hips * pelvisFix;
            SetChest(space.rotation * body * chestFix);
            // the coat follows the turn of the hips but hangs: most of the lean is taken back, unless the body is lying down
            var tipped = hips * Quaternion.AngleAxis(-d.HipsTurn.y, Vector3.up);
            Swing(coat, Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(tipped), CoatHang * Mathf.Clamp01((60f - Mathf.Abs(d.HipsTurn.x)) / 25f)));
            Stream(d.Travel.sqrMagnitude > 0f ? -d.Travel : new Vector3(-Mathf.Sin((d.HipsTurn.y + d.ChestTurn.y) * Mathf.Deg2Rad) * 0.5f, 0f, -1f));

            float turn = d.HipsTurn.y + d.ChestTurn.y, lean = d.HipsTurn.x + d.ChestTurn.x;
            var look = Turn(new Vector3(lean * 0.35f + d.Nod, turn * 0.35f, 0f));                 // the eyes stay on the opponent
            var gaze = space.rotation * look * headFix;
            neck.rotation = Quaternion.Slerp(Quaternion.identity, gaze * Quaternion.Inverse(head.rotation), 0.5f) * neck.rotation;
            head.rotation = gaze;

            if (d.Loose) { Dangle(legL, d.AirL, hips, looseFootL); Dangle(legR, d.AirR, hips, looseFootR); }
            else { Plant(legL, d.FootL, footFixL); Plant(legR, d.FootR, footFixR); }
            Hold(d, body);
        }

        /// <summary>Leaves the base clip alone except for the axe and a lean of the whole trunk.</summary>
        public void Carry(Vector3 hand, Vector3 blade, Vector3 lean)
        {
            Swing(chest, Turn(lean));
            Stream(Vector3.back);
            GripRight(hand, blade.normalized, chest.rotation * Quaternion.Inverse(chestFix) * Quaternion.Inverse(space.rotation));
        }

        /// <summary>
        /// Turns the model so SwordSmear, which reads its plane from it, draws the arc in the plane of this strike; the skeleton stays where it was.
        /// Not needed anymore once SwordSmear takes the plane from outside.
        /// </summary>
        public void AimArc(Vector3 blade, Vector3 from)
        {
            Vector3 at = root.position; var turned = root.rotation;
            model.rotation = space.rotation * Quaternion.FromToRotation(ArcHint, Vector3.Cross(blade, from).normalized);
            root.SetPositionAndRotation(at, turned);
        }

        // ---- trunk ----

        void SetChest(Quaternion goal)
        {
            spine1.rotation = Quaternion.Slerp(Quaternion.identity, goal * Quaternion.Inverse(chest.rotation), 0.34f) * spine1.rotation;
            spine2.rotation = Quaternion.Slerp(Quaternion.identity, goal * Quaternion.Inverse(chest.rotation), 0.5f) * spine2.rotation;
            chest.rotation = goal;
        }

        /// <summary>Both scarf tails fly this way. By default away from the opponent, so they never cover the contact.</summary>
        void Stream(Vector3 way)
        {
            for (int i = 0; i < scarf.Length; i++) Swing(scarf[i], Quaternion.FromToRotation(At(scarfEnd[i]) - At(scarf[i]), way + Vector3.up * (0.12f + 0.25f * i)));
        }

        /// <summary>Turns a bone by a rotation given in the fighter's space.</summary>
        void Swing(Transform bone, Quaternion by) => bone.rotation = space.rotation * by * Quaternion.Inverse(space.rotation) * bone.rotation;

        // ---- hands ----

        void Hold(in Drawing d, Quaternion body)
        {
            var blade = d.Blade.normalized;
            GripRight(d.Hand, blade, body);
            var elbow = body * new Vector3(-0.75f, -0.62f, -0.20f);
            if (d.OneHand) { Reach(armL, ToWorld(d.Free), elbow); armL.End.rotation = armL.Lower.rotation * handFixL; return; }

            var grip = ToWorld(d.Hand - blade * GripGap);
            Reach(armL, grip, elbow);
            for (int i = 0; i < 2; i++)                                        // the palm, not the wrist, goes to the grip
            {
                armL.End.rotation = armL.Lower.rotation * handFixL;
                armL.End.rotation = Quaternion.FromToRotation(indexL.position - pinkyL.position, space.rotation * blade) * armL.End.rotation;
                var palm = middleL.position - armL.End.position;
                Reach(armL, grip - palm * 0.9f, elbow);
            }
            armL.End.rotation = armL.Lower.rotation * handFixL;
            armL.End.rotation = Quaternion.FromToRotation(indexL.position - pinkyL.position, space.rotation * blade) * armL.End.rotation;
        }

        void GripRight(Vector3 hand, Vector3 blade, Quaternion body)
        {
            var elbow = body * new Vector3(0.75f, -0.62f, -0.20f);
            var grip = ToWorld(hand);
            var wrist = grip;
            for (int i = 0; i < 3; i++)                                        // converges: the grip sits 0.1 m from the wrist
            {
                Reach(armR, wrist, elbow);
                armR.End.rotation = armR.Lower.rotation * handFixR;
                armR.End.rotation = Quaternion.FromToRotation(bladeTip.position - bladeBase.position, space.rotation * blade) * armR.End.rotation;
                wrist = grip - (bladeBase.position - armR.End.position);
            }
        }

        // ---- feet ----

        void Plant(in Limb leg, Vector4 foot, Quaternion fix)
        {
            var toe = Quaternion.AngleAxis(foot.z, Vector3.up);
            float lift = foot.w * Mathf.Deg2Rad, heel = Mathf.Max(foot.w, 0f) * Mathf.Deg2Rad;
            // a raised heel turns around the ball of the foot; a negative lift raises the toes around the heel
            var ankle = new Vector3(foot.x, AnkleHeight + Mathf.Sin(heel) * FootLength, foot.y) + toe * new Vector3(0f, 0f, (1f - Mathf.Cos(heel)) * FootLength);
            Reach(leg, ToWorld(ankle), toe * Vector3.forward);
            leg.End.rotation = space.rotation * toe * Quaternion.AngleAxis(lift * Mathf.Rad2Deg, Vector3.right) * fix;
        }

        /// <summary>A foot off the floor: the ankle goes there, the knee to the front of the hips, and the foot hangs from the shin.</summary>
        void Dangle(in Limb leg, Vector3 ankle, Quaternion hips, Quaternion fix)
        {
            Reach(leg, ToWorld(ankle), hips * new Vector3(0f, 0.15f, 1f));
            leg.End.rotation = leg.Lower.rotation * fix;
        }

        Quaternion FootFix(Transform foot, Transform ball)
        {
            var d = At(ball) - At(foot);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, down = Mathf.Atan2(-d.y, Flat(d).magnitude) * Mathf.Rad2Deg;
            return Quaternion.AngleAxis(FootRest - down, Vector3.right) * Quaternion.AngleAxis(-yaw, Vector3.up) * Turned(foot);
        }

        // ---- two-bone reach ----

        static void Reach(in Limb limb, Vector3 target, Vector3 bend, Quaternion space)
        {
            Vector3 from = limb.Upper.position, way = target - from;
            float a = limb.UpperLength, b = limb.LowerLength, reach = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + ShortFold, (a + b) * 0.998f);
            var dir = way.normalized;
            var normal = Vector3.Cross(dir, space * bend).normalized;
            var side = Vector3.Cross(normal, dir);
            float along = (a * a + reach * reach - b * b) / (2f * reach), off = Mathf.Sqrt(Mathf.Max(a * a - along * along, 0f));
            Vector3 joint = dir * along + side * off, rest = dir * reach - joint;
            limb.Upper.rotation = Quaternion.LookRotation(joint, normal) * limb.UpperFix;
            limb.Lower.rotation = Quaternion.LookRotation(rest, normal) * limb.LowerFix;
        }

        void Reach(in Limb limb, Vector3 target, Vector3 bend) => Reach(limb, target, bend, space.rotation);

        static void Calibrate(ref Limb limb, Vector3 bend, Quaternion inverseSpace)
        {
            Vector3 a = limb.Lower.position - limb.Upper.position, b = limb.End.position - limb.Lower.position;
            limb.UpperLength = a.magnitude; limb.LowerLength = b.magnitude;
            var normal = Vector3.Cross(a + b, Quaternion.Inverse(inverseSpace) * bend).normalized;
            limb.UpperFix = Quaternion.Inverse(Quaternion.LookRotation(a, normal)) * limb.Upper.rotation;
            limb.LowerFix = Quaternion.Inverse(Quaternion.LookRotation(b, normal)) * limb.Lower.rotation;
        }

        void Calibrate(ref Limb limb, Vector3 bend) => Calibrate(ref limb, bend, Quaternion.Inverse(space.rotation));

        // ---- helpers ----

        /// <summary>(lean forward, turn right, lean right): the turn first, then the leans, so a lean always goes toward the opponent.</summary>
        static Quaternion Turn(Vector3 t) =>
            Quaternion.AngleAxis(-t.z, Vector3.forward) * Quaternion.AngleAxis(t.x, Vector3.right) * Quaternion.AngleAxis(t.y, Vector3.up);

        static Quaternion Tilt(float forward) => Quaternion.AngleAxis(forward, Vector3.right);
        static Quaternion Frame(Vector3 right, Vector3 up) => Quaternion.LookRotation(Vector3.Cross(right, up), up);
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        Vector3 ToWorld(Vector3 p) => space.position + space.rotation * p;
        Vector3 At(Transform bone) => Quaternion.Inverse(space.rotation) * (bone.position - space.position);
        Quaternion Turned(Transform bone) => Quaternion.Inverse(space.rotation) * bone.rotation;

        Limb NewLimb(string upper, string lower, string end) => new Limb { Upper = Bone(upper), Lower = Bone(lower), End = Bone(end) };

        Transform Bone(string name)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            throw new InvalidOperationException($"{model.name} has no bone {name}");
        }
    }
}