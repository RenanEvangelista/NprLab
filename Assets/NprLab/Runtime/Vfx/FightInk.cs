using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>What the effects read from the scene in one frame, after the poses are on the bones. Points in world space.</summary>
    public struct InkFrame
    {
        public FighterView Her, Enemy;
        public long TimeMs;
        /// <summary>Two points on the handle of the axe, wherever the axe is: in her hand, or on its way when Her.AxeOut.</summary>
        public Vector3 HandleBase, HandleTip;
        public bool HasAxe;
        public Vector3 Eye;
        public float Floor;
    }

    /// <summary>
    /// Decides what is on screen: which hits, which trail, how much electricity. Builds both meshes, at most once per frame. No engine calls and no
    /// allocation after the constructor: the tests and the preview outside Unity run exactly this. FightVfx puts the result in the scene.
    /// </summary>
    public sealed class FightInk
    {
        const float SwingSeconds = 0.05f, TrailPull = -0.12f;      // the trail lies just behind the axe
        const int MaxHits = 12, HitTriangles = 6400, AxeTriangles = 600;

        struct Active
        {
            public HitStyle Style;
            public HitPose Pose;
            public long StartMs;
            public int Drawing;                          // -1: landed in this frame, not posed yet
            public bool Muted;
        }

        public readonly InkMesh Hits = new InkMesh(HitTriangles), Axe = new InkMesh(AxeTriangles);
        /// <summary>The mesh was rebuilt in this frame.</summary>
        public bool HitsChanged { get; private set; }
        public bool AxeChanged { get; private set; }
        public bool AxeShown { get; private set; }
        /// <summary>Head of the axe and direction of the handle: the space of the Axe mesh.</summary>
        public Vector3 AxeAt { get; private set; }
        public Vector3 AxeAlong { get; private set; }
        /// <summary>How dark the city is. Only H_ULT changes it.</summary>
        public float Dark { get; private set; }
        /// <summary>Metres from the tip of the blade to the middle of the axe head.</summary>
        public float AxeHead = 0.24f;

        readonly Active[] active = new Active[MaxHits];
        readonly long[] flashes = new long[VfxStyles.FlashesPerSecond];
        int count, serial, flash, axeDrawing, charge;
        float clock, darkClock, charging;
        readonly BladeTrail blade = new BladeTrail();
        TrailStyle trail;                                // null: no trail on screen
        bool cutting, wasStopped, axeWasOut, dirty, full;
        float sinceCut;
        int dry;
        Vector3 herPlace;
        ActionId action;                                 // of the last frame
        int actionMs;
        bool answered;                                   // this action already hit somebody, or the floor showed the blow

        public void Reset()
        {
            count = 0; Dark = 0f; dirty = true; trail = null; cutting = false; blade.Forget();
            action = ActionId.H_IDLE; actionMs = 0; answered = false; charging = 0f; AxeShown = false;
            for (int i = 0; i < flashes.Length; i++) flashes[i] = -1000;
        }

        /// <summary>Only takes note: the poses of this frame are not on the bodies yet.</summary>
        public void Hit(in CombatEvent e)
        {
            if (e.Source != FighterId.Heroine) return;
            if (e.Action != action) StartAction(e.Action, 0);
            answered = true;
            var style = VfxStyles.Of(e.Action, e.Hit);
            if (style != null) Begin(style, e.TimeMs);
        }

        public void Refused(in CombatEvent e) { if (e.Source == FighterId.Heroine) Begin(VfxStyles.Refused, e.TimeMs); }

        public void Redraw() => dirty = true;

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

        void RemoveAt(int i)
        {
            for (count--; i < count; i++) active[i] = active[i + 1];
        }

        /// <summary>show: off, the clocks go on and nothing is built.</summary>
        public void Step(in InkFrame f, float dt, bool show)
        {
            HitsChanged = AxeChanged = false;
            ref readonly var her = ref f.Her;
            clock = (clock + dt) % 600f;
            StartAction(her.Action, her.ActionMs);
            StepDark(her, dt);
            if (her.AxeOut != axeWasOut) { axeWasOut = her.AxeOut; blade.Forget(); cutting = false; trail = null; dirty = true; }     // no line from her hand to an axe that is elsewhere
            if (f.HasAxe && (!her.InHitstop || !wasStopped)) StepTrail(f, dt);      // the contact pose counts, then the trail waits with her
            wasStopped = her.InHitstop; herPlace = her.Position;
            var style = VfxStyles.TrailOf(her.Action);
            if (style?.Miss != null && !answered && her.ActionMs >= style.MissMs) { answered = true; Begin(style.Miss, f.TimeMs); }

            for (int i = 0; i < count; i++)
            {
                ref var a = ref active[i];
                if (a.Drawing < 0) { Hold(ref a.Pose, f); a.Drawing = 0; dirty = true; }          // the contact pose is on the bones now
                long age = f.TimeMs - a.StartMs;
                if (age >= a.Style.EndMs) { RemoveAt(i--); dirty = true; continue; }
                int drawing = (int)(age * VfxStyles.DrawingsPerSecond / 1000f);
                if (drawing != a.Drawing) { a.Drawing = drawing; dirty = true; }
            }
            if (!show) { AxeShown = false; return; }
            if (dirty)
            {
                dirty = false; HitsChanged = true;
                Hits.Clear(); Hits.Eye = f.Eye;
                if (trail != null)
                {
                    blade.Build(trail.Sweep, dry == 2 ? 0.30f : 0f);
                    Hits.Ribbon(blade, trail, dry, TrailPull, f.Floor);
                }
                for (int i = 0; i < count; i++) VfxDrawing.Draw(Hits, active[i].Style, active[i].Pose, active[i].Drawing, active[i].Muted);
            }
            StepAxe(f, dt);
        }

        void StartAction(ActionId now, int ms)
        {
            if (now != action || ms < actionMs) answered = false;
            action = now; actionMs = ms;
        }

        /// <summary>
        /// Notes where the blade is and decides when a cut starts and ends, by the real speed of the tip. The trail grows every frame, glued to the
        /// blade; after the cut it stays whole for a moment, then dries. The steps into and out of a hitstop are short: they do not end a cut.
        /// </summary>
        void StepTrail(in InkFrame f, float dt)
        {
            ref readonly var her = ref f.Her;
            var dash = her.Position - herPlace; dash.y = 0f;
            blade.Note(f.HandleBase, f.HandleTip, dash, dt);
            var style = VfxStyles.TrailOf(her.Action);
            if (cutting && (style != trail || blade.Speed < VfxStyles.CutEnds && !wasStopped && !her.InHitstop)) { cutting = false; sinceCut = 0f; }
            else if (!cutting && style != null && her.ActionMs >= style.StartsMs && her.ActionMs <= style.UntilMs && blade.Speed > VfxStyles.CutStarts)
            {
                cutting = true; trail = style;
                blade.Begin(ToWorld(her.FacingDeg, style.Turns), style.Falls);
            }
            else if (cutting) blade.Grow();
            if (trail == null) return;
            if (!cutting) sinceCut += dt;
            int now = cutting ? 0 : sinceCut <= trail.Stays ? 1 : 2;
            if (sinceCut > trail.Stays + VfxStyles.TrailDries && !cutting) { trail = null; dirty = true; }
            else if (cutting || now != dry) dirty = true;
            dry = now;
        }

        static Vector3 ToWorld(float facingDeg, Vector3 v)
        {
            float a = facingDeg * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector3(c * v.x + s * v.z, v.y, c * v.z - s * v.x);
        }

        void Hold(ref HitPose pose, in InkFrame f)
        {
            ref readonly var her = ref f.Her;
            var up = Vector3.up * f.Floor;
            pose.Forward = ToWorld(her.FacingDeg, Vector3.forward); pose.Right = new Vector3(pose.Forward.z, 0f, -pose.Forward.x);
            pose.Her = her.Position + up; pose.Target = f.Enemy.Position + up; pose.Floor = f.Floor;
            pose.HasBlade = f.HasAxe;
            pose.Axe = pose.Her + pose.ToWorld(new Vector3(0.3f, 1.7f, 0.3f));
            if (!pose.HasBlade) return;
            pose.Blade = (f.HandleTip - f.HandleBase).normalized;
            pose.Grip = f.HandleBase - pose.Blade * 0.07f;
            pose.Axe = f.HandleTip - pose.Blade * AxeHead;
            pose.Before = blade.Before(SwingSeconds);
            pose.HasSwing = Vector3.Angle(pose.Before, pose.Blade) > 12f && pose.Before != Vector3.zero;
        }

        /// <summary>
        /// Two messages, two shapes. A closed ring with a star: 100 of energy, the ultimate is ready; it stays whatever she does.
        /// Lightning around the head that grows a step at a time: H_HEAVY is being charged; it leaves with the blow.
        /// </summary>
        void StepAxe(in InkFrame f, float dt)
        {
            ref readonly var her = ref f.Her;
            bool gathers = her.Action == ActionId.H_HEAVY && (her.Charging || her.ActionMs <= VfxStyles.ChargeEndsMs), strikes = her.Action == ActionId.H_HEAVY && !gathers && !answered;
            charging = gathers ? charging + dt : strikes ? charging : 0f;
            int level = !gathers && !strikes ? 0 : Mathf.Clamp(1 + (int)(charging / VfxStyles.ChargeStepSeconds), 1, VfxStyles.ChargeLevels);
            bool ready = her.Energy >= VfxStyles.EnergyFull || her.Action == ActionId.H_ULT;
            AxeShown = f.HasAxe && (level > 0 || ready);
            if (!AxeShown) return;
            AxeAlong = (f.HandleTip - f.HandleBase).normalized; AxeAt = f.HandleTip - AxeAlong * AxeHead;
            int drawing = (int)(clock * VfxStyles.DrawingsPerSecond);
            if (drawing == axeDrawing && level == charge && ready == full && Axe.IndexCount > 0) return;
            axeDrawing = drawing; charge = level; full = ready; AxeChanged = true;
            // the space of the mesh: y along the handle. The same turn that FightVfx gives to its transform
            Axe.Clear(); Axe.Eye = Swing(AxeAlong, Vector3.up, f.Eye - AxeAt);
            VfxDrawing.DrawAxe(Axe, ready, level, drawing);
        }

        /// <summary>v after the shortest turn that takes from to to. Both unit vectors.</summary>
        public static Vector3 Swing(Vector3 from, Vector3 to, Vector3 v)
        {
            var axis = Vector3.Cross(from, to);
            float s = axis.magnitude, c = Vector3.Dot(from, to);
            if (s < 1e-5f) return c > 0f ? v : new Vector3(v.x, -v.y, -v.z);
            return InkMesh.Turn(v, axis / s, Mathf.Atan2(s, c) * Mathf.Rad2Deg);
        }

        /// <summary>The city darkens during H_ULT, one step per drawing, and comes back slowly so it never counts as a flash.</summary>
        void StepDark(in FighterView her, float dt)
        {
            const float Drawing = 1f / VfxStyles.DrawingsPerSecond;
            bool on = her.Action == ActionId.H_ULT && her.Hit <= 6;
            for (darkClock += dt; darkClock >= Drawing; darkClock -= Drawing)
                Dark = Mathf.MoveTowards(Dark, on ? VfxStyles.DarkScene : 0f, on ? VfxStyles.DarkIn : VfxStyles.DarkOut);
        }
    }
}
