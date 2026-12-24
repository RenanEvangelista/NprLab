using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Shows a fighter as held drawings, about 12 per second. The drawing depends only on the action and its ActionMs,
    /// so it freezes in hitstop, changes at once when the action changes, and shows the contact drawing from the contact time on.
    /// One thing has its own clock, which hitstop also stops: the reaction to a big blow, longer than E_HIT.
    /// Lives on the model, which must be a child of the body the FightDirector moves.
    /// </summary>
    [RequireComponent(typeof(ClipPlayer))]
    public sealed class FighterAnimator : MonoBehaviour, IFightPresenter
    {
        public FighterId id;
        [Tooltip("Optional. The drawn arc of this fighter's blade.")] public SwordSmear smear;

        ClipPlayer player;
        FighterRig rig;
        IFightView fight;
        readonly float[] contactMs = new float[(int)ActionId.H_LIGHT_4 + 1];
        int idleClip, runClip, slashClip;

        int started, shownStart = -1, shownDrawing = -1;                      // which start of which action is on screen
        Vector3 dodge = Vector3.back;
        float recoil = 1f, recoilTurn;
        float blow = -1f, blowPace = 1f, sunk;                                 // ms into the reaction to a big blow, -1 when none; how low a new hit found him
        int blows, airHits, airHitMs;
        long getUpMs, dropMs;
        bool slammed;
        int jolts;                                                            // extra hits of the strike that is throwing the body back

        /// <summary>Goes up by one at each new drawing; for tests and captures.</summary>
        public int DrawingCount { get; private set; }
        public bool ShowsContact { get; private set; }

        public void Bind(IFightView view)
        {
            if (transform.parent == null) throw new InvalidOperationException($"{name}: the model must be a child of the body that FightDirector moves");
            player = GetComponent<ClipPlayer>();
            idleClip = Clip("Idle"); runClip = Clip("Run"); slashClip = Clip("Slash");
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
            player.Pose(idleClip, 0f);
            rig = new FighterRig(transform);

            var data = ((FightSim)view).Data;                                  // contact times have one source: fight.json
            for (var a = ActionId.H_LIGHT_1; a <= ActionId.H_LIGHT_4; a++) contactMs[(int)a] = data.Action(a, 1).Lines[0].ContactUs / 1000f;

            dropMs = data.DropAtUs / 1000; getUpMs = data.GetUpAtUs / 1000;

            if (smear != null)                                                 // whole on the contact drawing, not 0.17 s later
            {
                smear.contact = FighterPoses.ArcContact - 0.02f; smear.grow = 0.01f;
                smear.hold = FighterPoses.ArcHold; smear.end = FighterPoses.ArcEnd;
            }
            Unbind();
            fight = view;
            fight.ActionStarted += OnStarted; fight.HitLanded += OnHit; fight.FightReset += OnReset;
        }

        void OnDestroy() => Unbind();

        void Unbind()
        {
            if (fight == null) return;
            fight.ActionStarted -= OnStarted; fight.HitLanded -= OnHit; fight.FightReset -= OnReset;
            fight = null;
        }

        void OnReset(CombatEvent e) { started++; blow = -1f; sunk = 0f; airHits = 0; airHitMs = -1; slammed = false; }

        void OnStarted(CombatEvent e)
        {
            if (e.Source != id) return;
            started++;
            if (e.Action == ActionId.E_LAUNCHED) { airHits = 0; airHitMs = -1; slammed = false; }
            if (e.Action != ActionId.H_DODGE) return;
            var view = fight.Get(id);
            var way = Quaternion.AngleAxis(-view.FacingDeg, Vector3.up) * (e.Point - view.Position);
            way.y = 0f;
            dodge = way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.back;
        }

        void OnHit(CombatEvent e)
        {
            if (e.Target != id) return;
            var view = fight.Get(id);
            var now = view.Action;                                             // this event comes before the reaction restarts
            if (now == ActionId.E_LAUNCHED)
            {
                slammed |= e.Action == ActionId.H_SLAM && e.Hit == 1;
                if (view.ActionMs > FighterPoses.Launched[2].At) { airHits++; airHitMs = view.ActionMs; started++; }
                blow = -1f; return;
            }
            if (id == FighterId.Enemy && IsBlow(e)) { blow = 0f; blowPace = e.Action == ActionId.H_LIGHT_4 ? 1f : 1.2f; blows++; sunk = 0f; return; }
            if (blow >= 0f && blow < FighterPoses.Blow[1].At + 200f && e.Hit > 1) return;       // the shock wave of the blow that is already throwing him
            sunk = blow >= 0f ? Mathf.Max(0f, 0.80f - rig.HipsHeight) : 0f;
            blow = -1f;
            bool reeling = now == ActionId.E_HIT || now == ActionId.H_HIT_LIGHT || now == ActionId.H_HIT_HEAVY;
            jolts = e.Hit > 1 && reeling ? jolts + 1 : 0;
            bool light = e.Action >= ActionId.H_LIGHT_1 && e.Action <= ActionId.H_LIGHT_4;
            recoil = light ? FighterPoses.Of(e.Action).Recoil : FighterPoses.HeroineRecoil;
            recoilTurn = light ? FighterPoses.Of(e.Action).RecoilTurn : id == FighterId.Enemy ? (e.Hit & 1) == 0 ? -30f : 30f : 0f;
        }

        static bool IsBlow(in CombatEvent e) => e.Hit == 1 && (e.Action == ActionId.H_LIGHT_4 || e.Action == ActionId.H_HEAVY || e.Action == ActionId.H_SLAM) || e.Action == ActionId.H_ULT && e.Hit == 6;

        public void Present(float dt)
        {
            var v = fight.Get(id);
            if (blow >= 0f)
            {
                if (blow < FighterPoses.BlowEnd && (v.Action == ActionId.E_HIT || v.Action == ActionId.E_IDLE)) { ShowBlow(v.InHitstop ? 0f : dt * 1000f / blowPace); return; }
                blow = -1f; started++;
            }
            switch (v.Action)
            {
                case ActionId.E_LAUNCHED: ShowLaunched(v.ActionMs); break;
                case ActionId.H_LIGHT_1: case ActionId.H_LIGHT_2: case ActionId.H_LIGHT_3: case ActionId.H_LIGHT_4: ShowStrike(v); break;
                case ActionId.H_DODGE: ShowDodge(v.ActionMs); break;
                case ActionId.H_HIT_LIGHT: case ActionId.H_HIT_HEAVY: case ActionId.E_HIT: ShowRecoil(v.ActionMs); break;
                case ActionId.H_DEATH: case ActionId.E_DEATH: ShowDeath(v.ActionMs); break;
                case ActionId.H_RUN: ShowRun(v, FightSpeed(true)); break;
                case ActionId.E_MOVE: ShowRun(v, FightSpeed(false)); break;
                default: ShowGuard(v.ActionMs); break;                         // idle, and actions that have no drawings yet
            }
        }

        float FightSpeed(bool heroine) => heroine ? ((FightSim)fight).Data.HeroineSpeed : ((FightSim)fight).Data.EnemySpeed;

        // ---- actions ----

        void ShowStrike(in FighterView v)
        {
            ref readonly var strike = ref FighterPoses.Of(v.Action);
            float contact = contactMs[(int)v.Action];
            int wind = strike.WindUp.Length, drawing;
            if (v.ActionMs < contact)
            {
                for (drawing = wind - 1; drawing > 0 && v.ActionMs < strike.WindUp[drawing].At * contact; drawing--) { }
                if (IsNew(drawing)) Draw(slashClip, strike.WindUp[drawing]);
                return;
            }
            for (drawing = strike.After.Length; drawing > 0 && v.ActionMs - contact < strike.After[drawing - 1].At; drawing--) { }
            if (!IsNew(wind + drawing)) return;
            Draw(slashClip, drawing == 0 ? strike.Contact : strike.After[drawing - 1]);
            ShowsContact = drawing == 0;
            rig.AimArc(strike.Contact.Blade, strike.ArcFrom);
            if (smear != null) smear.sweepDegrees = strike.Sweep;
        }

        void ShowGuard(int ms)
        {
            int drawing = OnTwos(ms);
            if (!IsNew(drawing)) return;
            var d = FighterPoses.Guard;
            float breath = Mathf.Sin(drawing / (FighterPoses.DrawingsPerSecond * FighterPoses.GuardSeconds) * 2f * Mathf.PI) * FighterPoses.GuardBreath;
            d.Hips.y += breath; d.Hand.y += breath * 1.6f; d.ChestTurn.x -= breath * 120f;
            if (id == FighterId.Enemy) { d.OneHand = true; d.Free = new Vector3(-0.34f, 1.05f, 0.24f); }          // his sword is one-handed, except in E_HEAVY
            Draw(idleClip, d);
        }

        void ShowRun(in FighterView v, float speed)
        {
            int drawing = OnTwos(v.ActionMs);
            if (!IsNew(drawing)) return;
            Begin();
            player.Pose(runClip, drawing / FighterPoses.DrawingsPerSecond * speed / FighterPoses.RunClipSpeed);
            rig.Carry(FighterPoses.RunHand, FighterPoses.RunBlade, FighterPoses.RunLean);
        }

        void ShowDodge(int ms)
        {
            var set = FighterPoses.Dodge;
            int drawing = set.Length - 1;
            while (drawing > 0 && ms < set[drawing].At) drawing--;
            if (!IsNew(drawing)) return;
            ref readonly var s = ref set[drawing];
            Vector3 way = dodge, across = new Vector3(way.z, 0f, -way.x);
            // the left foot takes the side it is already on, so the legs never cross
            bool leftLeads = way.x < -0.3f || Mathf.Abs(way.x) <= 0.3f && way.z > 0f;
            float wide = Mathf.Abs(way.z) * 0.15f, lift = drawing == 2 ? 0f : 8f;
            var lead = new Vector4(way.x * s.LeadFoot, way.z * s.LeadFoot, way.x * 25f, lift);
            var trail = new Vector4(-way.x * s.TrailFoot, -way.z * s.TrailFoot, way.x * 15f, way.z < -0.3f ? 0f : s.TrailHeel);
            lead.x += leftLeads ? -wide : wide; trail.x += leftLeads ? wide : -wide;
            var d = new Drawing
            {
                Hips = new Vector3(0f, s.Height, 0f), HipsTurn = new Vector3(way.z * s.Lean * 0.6f, way.x * 25f, way.x * s.Lean * 0.6f),
                ChestTurn = new Vector3(way.z * s.Lean * 0.6f + 8f, way.x * 10f, way.x * s.Lean * 0.6f),
                Hand = new Vector3(0.20f + Mathf.Max(way.z, 0f) * 0.20f, 0.84f + s.Height * 0.10f, 0.18f) - way * (0.28f + s.Drag * 0.4f),
                Travel = way, Blade = -way * 0.85f + across * 0.25f + Vector3.up * 0.22f,
                FootL = leftLeads ? lead : trail, FootR = leftLeads ? trail : lead
            };
            Begin();
            player.Pose(runClip, drawing / FighterPoses.DrawingsPerSecond);
            rig.Apply(d);
        }

        void ShowRecoil(int ms)
        {
            var set = FighterPoses.Recoil;
            if (jolts > 0) ms += (int)set[1].At;                               // an extra hit goes on from the deepest drawing, never back to the first
            int drawing = set.Length - 1;
            while (drawing > 0 && ms < set[drawing].At) drawing--;
            if (!IsNew(drawing)) return;
            ref readonly var s = ref set[drawing];
            float back = s.Back * recoil, step = s.StepBack * recoil, turn = s.Turn * recoilTurn, drop = s.Drop * recoil + sunk * (1f - drawing / (float)set.Length);
            if (jolts > 0 && drawing < 3)                                      // whole while held, half on the first drawing of the recovery
            {
                ref readonly var jolt = ref FighterPoses.Jolt;
                float sum = drawing == 1 ? jolts : jolts * 0.5f;
                back += sum * jolt.Back; step += sum * jolt.StepBack; drop += sum * jolt.Drop;
                turn += sum * jolt.Turn * (recoilTurn < 0f ? -1f : 1f);
            }
            Draw(idleClip, new Drawing
            {
                Hips = new Vector3(0f, 0.93f - drop, -step * 0.6f), HipsTurn = new Vector3(-back * 0.35f, turn * 0.4f, -turn * 0.15f),
                ChestTurn = new Vector3(-back * 0.85f, turn * 0.8f, -turn * 0.3f), Nod = -back * 0.4f,
                Hand = Vector3.Lerp(new Vector3(0.36f, 1.02f, 0.20f), new Vector3(0.68f, 1.24f, -0.10f - step), s.Open),
                Blade = Vector3.Lerp(FighterPoses.Guard.Blade, new Vector3(0.90f, 0.25f, 0.10f), s.Open),
                OneHand = true, Free = Vector3.Lerp(new Vector3(-0.32f, 1.05f, 0.24f), new Vector3(-0.62f, 1.36f, 0.20f), s.Open),
                FootL = new Vector4(-0.18f, 0.24f, -8f, s.Open > 0.6f ? -14f : 0f), FootR = new Vector4(0.22f, -0.30f - step, 40f, 0f)
            });
        }

        void ShowBlow(float step)
        {
            var set = FighterPoses.Blow;
            int drawing = set.Length - 1;
            while (drawing > 0 && blow < set[drawing].At) drawing--;
            if (IsNew(blows * 1000 + drawing, true)) Draw(idleClip, set[drawing]);
            blow += step;
        }

        void ShowLaunched(int ms)
        {
            bool folded = airHitMs >= 0 && ms < airHitMs + FighterPoses.JoltMs;
            if (ms >= getUpMs) Pick(FighterPoses.GetUp, ms - getUpMs, 400, slammed ? -1 : 1);
            else if (folded) { if (IsNew(300 + airHits)) Draw(idleClip, FighterPoses.AirHit[airHits % FighterPoses.AirHit.Length]); }
            else if (ms >= dropMs) Pick(FighterPoses.Dropping, ms - dropMs, 200, -1);
            else if (ms < FighterPoses.Launched[2].At + FighterPoses.FloatMs) Pick(FighterPoses.Launched, ms, 0, -1);
            else
            {
                int drawing = (int)((ms - FighterPoses.Launched[2].At) / FighterPoses.FloatMs);
                if (IsNew(100 + drawing)) Draw(idleClip, FighterPoses.Afloat[drawing % FighterPoses.Afloat.Length]);
            }
        }

        void Pick(Drawing[] set, float ms, int family, int skip)
        {
            int drawing = set.Length - 1;
            while (drawing > 0 && (ms < set[drawing].At || drawing == skip)) drawing--;
            if (IsNew(family + drawing)) Draw(idleClip, set[drawing]);
        }

        void ShowDeath(int ms)
        {
            var set = FighterPoses.Death;
            int drawing = set.Length - 1;
            while (drawing > 0 && ms < set[drawing].At) drawing--;
            if (IsNew(drawing)) Draw(idleClip, set[drawing]);
        }

        // ---- drawings ----

        static int OnTwos(int ms) => (int)(ms * FighterPoses.DrawingsPerSecond / 1000f);

        /// <summary>acrossActions: the same drawing goes on although the action under it changed.</summary>
        bool IsNew(int drawing, bool acrossActions = false)
        {
            if ((acrossActions || started == shownStart) && drawing == shownDrawing) return false;
            shownStart = started; shownDrawing = drawing; DrawingCount++; ShowsContact = false;
            return true;
        }

        void Begin() => rig.Reset();

        void Draw(int clip, in Drawing d)
        {
            Begin();
            player.Pose(clip, d.Clip);
            rig.Apply(d);
        }

        int Clip(string clip)
        {
            int i = player.IndexOf(clip);
            return i >= 0 ? i : throw new InvalidOperationException($"{name}: ClipPlayer has no clip {clip}");
        }
    }
}