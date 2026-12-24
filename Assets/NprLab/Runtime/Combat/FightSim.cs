using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// The rules of the fight, in fixed 5 ms steps. No engine calls, no randomness, no allocation per step.
    /// Every time window is half open: a window of 250 ms covers 0 to 249 and is closed at 250.
    /// Slice A: light combo, dodge, E_FAST and light reactions. Comments starting with "B:" or "C:" mark where the next slices plug in.
    /// </summary>
    public sealed class FightSim : IFightView
    {
        public const long StepUs = 5000;
        const long DecideUs = 100000;                    // contract in Docs/specs/D1-visao.md
        const float ImpactHeight = 1.1f;                 // where effects are drawn; no rule reads it

        enum Command { None, Attack, Dodge }             // B: Launch, Heavy, Ult

        readonly FightData data;
        readonly IEnemyBrain brain;
        readonly Fighter heroine = new Fighter(FighterId.Heroine), enemy = new Fighter(FighterId.Enemy);

        int seed;
        long timeUs, carryUs, nextDecideUs, bufferAgeUs, bufferLimitUs, memoryEndUs;       // memoryEndUs is on her clock, so hitstop holds it
        Command buffered;
        ActionId memory;                                 // light attack kept while she runs, dodges or stops
        float dodgeLength;                               // decided once, when she dodges
        bool approaching;                                // decided once, when her strike starts
        FightInput pending;
        Vector3 enemyMove;
        Vector3 running;                                 // her velocity in H_RUN, and in H_IDLE while she brakes

        public event Action<CombatEvent> ActionStarted, HitLanded, Died, FightReset;
#pragma warning disable CS0067                           // B raises these
        public event Action<CombatEvent> PerfectDodge, Parried, PhaseChanged, CommandRefused;
#pragma warning restore CS0067

        public FightState State { get; private set; }
        public int Phase { get; private set; } = 1;
        public long TimeMs => timeUs / 1000;
        public FightData Data => data;

        /// <summary>From the camera, once per frame. It is an input of the simulation, like the buttons.</summary>
        public bool EnemyOnScreen { get; set; } = true;

        /// <summary>Off for practice: at zero health he keeps taking hits until RefillEnemy.</summary>
        public bool EnemyCanDie { get; set; } = true;

        public void RefillEnemy() { if (enemy.Action != ActionId.E_DEATH) enemy.Health = data.EnemyHealth; }

        public FightSim(FightData data, IEnemyBrain brain, int seed)
        {
            this.data = data; this.brain = brain;
            Restart(seed);
        }

        // ---- time ----

        /// <summary>Advances by real time. Button presses go to the first step of this call, or wait for the next call if no step fits.</summary>
        public void Advance(long deltaUs, in FightInput input)
        {
            pending.AttackDown |= input.AttackDown; pending.HeavyDown |= input.HeavyDown; pending.LaunchDown |= input.LaunchDown;
            pending.DodgeDown |= input.DodgeDown; pending.UltDown |= input.UltDown; pending.RestartDown |= input.RestartDown;
            pending.Move = input.Move; pending.HeavyHeld = input.HeavyHeld;
            for (carryUs += deltaUs; carryUs >= StepUs; carryUs -= StepUs)
            {
                Step(pending);
                pending = new FightInput { Move = input.Move, HeavyHeld = input.HeavyHeld };
            }
        }

        /// <summary>One 5 ms step: commands at the current time, then clocks, movement and contacts at the new time.</summary>
        public void Step(in FightInput input)
        {
            if (input.RestartDown) { Restart(seed + 1); return; }
            ThinkEnemy();
            CommandHeroine(input);

            timeUs += StepUs;
            long heroineDelta = heroine.Tick(StepUs), enemyDelta = enemy.Tick(StepUs);
            if (!heroine.Frozen) bufferAgeUs += StepUs;
            Move(heroine, enemy, heroineDelta, data.HeroineSpeed);
            Move(enemy, heroine, enemyDelta, data.EnemySpeed);
            Separate(heroineDelta);
            // same step: hers counts first, so a double knockout is a win
            Strike(heroine, enemy);
            Strike(enemy, heroine);
        }

        void Restart(int newSeed)
        {
            seed = newSeed;
            timeUs = nextDecideUs = bufferAgeUs = 0; buffered = Command.None; enemyMove = running = Vector3.zero; memoryEndUs = 0;
            State = FightState.Fighting; Phase = 1;
            // the camera looks towards -z, so +x is the left of the screen: her side, under her health bar
            heroine.Spawn(new Vector3(data.StartDistance / 2f, 0f, data.FloorCenterZ), -90f, data.HeroineHealth);
            enemy.Spawn(new Vector3(-data.StartDistance / 2f, 0f, data.FloorCenterZ), 90f, data.EnemyHealth);
            heroine.Set(ActionId.H_IDLE, data.Action(ActionId.H_IDLE, Phase));
            enemy.Set(ActionId.E_IDLE, data.Action(ActionId.E_IDLE, Phase));
            brain?.Reset(seed);
            FightReset?.Invoke(Event(heroine, enemy, heroine.Action, heroine.Position));
        }

        // ---- heroine ----

        void CommandHeroine(in FightInput input)
        {
            if (heroine.Action == ActionId.H_DEATH) return;
            if (IsLight(heroine.Action) && heroine.Done) RememberCombo();       // before an attack given at this very instant
            if (bufferAgeUs > bufferLimitUs) buffered = Command.None;

            var fresh = input.DodgeDown ? Command.Dodge : input.AttackDown ? Command.Attack : Command.None;   // the loser is dropped
            bool freshOpen = IsOpen(fresh), bufferedOpen = IsOpen(buffered);
            if (freshOpen && (!bufferedOpen || Rank(fresh) <= Rank(buffered)))
            {
                buffered = Command.None;
                Execute(fresh, input.Move);
                return;
            }
            var ready = bufferedOpen ? buffered : Command.None;
            if (bufferedOpen) buffered = Command.None;
            if (fresh != Command.None && !freshOpen) {
                buffered = fresh; bufferAgeUs = 0;
                bufferLimitUs = fresh == Command.Attack && heroine.Action == ActionId.H_LIGHT_4 ? data.BufferLight4Us : data.BufferUs;
            }
            if (ready != Command.None) { Execute(ready, input.Move); return; }

            if (heroine.HitstopUs > 0) return;
            bool moving = input.Move.sqrMagnitude > 1e-4f;
            if (moving && heroine.Action != ActionId.H_RUN && CanCancel(ActionId.H_RUN)) Begin(heroine, ActionId.H_RUN);
            else if (!moving && (heroine.Done || heroine.Action == ActionId.H_RUN)) Begin(heroine, ActionId.H_IDLE);
            if (heroine.Action != ActionId.H_RUN) return;
            heroine.Heading = Vector3.ClampMagnitude(Flat(input.Move), 1f);
            heroine.Face(heroine.Heading);
        }

        /// <summary>True when the heroine could switch to this action right now.</summary>
        public bool CanCancel(ActionId to) => CancelInMs(to) == 0;

        /// <summary>Time on her clock until this cancel opens: 0 when open, -1 when this action never leads there or a hitstop holds it.</summary>
        public int CancelInMs(ActionId to)
        {
            // only a dodge may cut the hitstop, and only the hitstop of her own strike
            if (heroine.HitstopUs > 0 && !(heroine.OwnHitstop && to == ActionId.H_DODGE)) return -1;
            // B: H_PARRY and H_COUNTER only inside their windows. C: air branches of H_LAUNCH
            bool done = heroine.Done && heroine.Action != ActionId.H_DEATH;
            if (IsLight(to))
            {
                if (to != NextLight()) return -1;
                if (KeepsCombo(Origin)) to = ActionId.H_LIGHT_1;               // the remembered strike uses its row
            }
            long from = data.CancelUs(Origin, to);
            return from < 0 ? -1 : done ? 0 : (int)((Math.Max(0, from - heroine.ActionUs) + 999) / 1000);
        }

        bool IsOpen(Command c) => c != Command.None && CanCancel(Target(c));

        // B: Attack becomes H_COUNTER or H_PARRY here
        ActionId Target(Command c) =>
            c == Command.Dodge ? ActionId.H_DODGE : NextLight();

        // ---- combo memory ----

        static bool IsLight(ActionId a) => a >= ActionId.H_LIGHT_1 && a <= ActionId.H_LIGHT_4;
        static bool KeepsCombo(ActionId a) => a == ActionId.H_IDLE || a == ActionId.H_RUN || a == ActionId.H_DODGE;

        /// <summary>Row of the cancel table that applies now: a finished action counts as idle.</summary>
        ActionId Origin => heroine.Done && heroine.Action != ActionId.H_DEATH ? ActionId.H_IDLE : heroine.Action;

        ActionId NextLight()
        {
            var origin = Origin;
            return KeepsCombo(origin) && heroine.ClockUs < memoryEndUs ? memory : data.NextLight(origin);
        }

        /// <summary>The next strike when this one reached its first contact time, hit or miss; the same one when it was cut before.</summary>
        void RememberCombo()
        {
            memory = heroine.ActionUs >= heroine.Data.Lines[0].ContactUs ? data.NextLight(heroine.Action) : heroine.Action;
            memoryEndUs = heroine.ClockUs + data.ComboMemoryUs;
        }

        /// <summary>Place in the priority list of the ficha; lower wins.</summary>
        static int Rank(Command c) => c == Command.Dodge ? 0 : 6;

        void Execute(Command c, Vector3 move)
        {
            var target = Target(c);
            heroine.HitstopUs = 0;
            if (c == Command.Dodge)
            {
                move = Flat(move);
                Begin(heroine, target, AimDodge(move.sqrMagnitude > 1e-4f ? move.normalized : -heroine.Forward));      // no stick: straight back
                return;
            }
            var toEnemy = Flat(enemy.Position - heroine.Position);
            heroine.Face(toEnemy);
            approaching = Approaches(target) && toEnemy.magnitude <= data.ApproachLimit + 1e-4f;
            Begin(heroine, target, heroine.Forward);
        }

        /// <summary>
        /// Sets the length of the dodge and returns its direction, so that it does not end inside him: longer to stop on the far side,
        /// shorter to stop before him, whichever changes less; when neither fits, the table length past his side.
        /// </summary>
        Vector3 AimDodge(Vector3 way)
        {
            ref readonly var line = ref data.Action(ActionId.H_DODGE, Phase).Lines[0];
            dodgeLength = line.Advance;
            // where he will be when she gets there: a push goes on without him, and so does his walk
            var him = Flat(OnFloor(enemy.Position + enemy.PushLeft + (enemy.Action == ActionId.E_MOVE ? enemy.Heading * (data.EnemySpeed * line.EndUs * 1e-6f) : Vector3.zero)));
            var from = Flat(heroine.Position);
            float clear = data.StopDistance + 0.001f, along = Vector3.Dot(him - from, way);
            if (Clears(from + way * dodgeLength, him, clear, true)) return way;

            float aside = (him - from - way * along).magnitude, half = Mathf.Sqrt(Mathf.Max(0f, clear * clear - aside * aside));
            float before = along - half, beyond = along + half;
            bool fitsBeyond = beyond >= line.Advance - data.DodgeAdjust && beyond <= line.Advance + data.DodgeAdjust + 0.01f && Clears(from + way * beyond, him, clear - 0.001f, false);
            bool fitsBefore = before >= line.Advance - data.DodgeAdjust && Clears(from + way * before, him, clear - 0.001f, false);
            if (fitsBeyond && (along <= line.Advance || !fitsBefore)) { dodgeLength = beyond; return way; }
            if (fitsBefore) { dodgeLength = before; return way; }

            // the side she is already on; straight at him, the one with more floor
            var right = new Vector3(way.z, 0f, -way.x);
            float side = Vector3.Dot(from - him, right);
            if (Mathf.Abs(side) < 0.01f) side = Vector3.Dot(new Vector3(0f, 0f, data.FloorCenterZ) - from, right);
            if (side < 0f) right = -right;
            for (int pass = 0; pass < 2; pass++)                               // sliding along the border is better than turning far away
                for (int degrees = 1; degrees <= (pass == 0 ? 60 : 180); degrees++)
                {
                    float cos = Mathf.Cos(degrees * Mathf.Deg2Rad), sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
                    if (Clears(from + (way * cos + right * sin) * dodgeLength, him, clear, pass == 1)) return way * cos + right * sin;
                    if (Clears(from + (way * cos - right * sin) * dodgeLength, him, clear, pass == 1)) return way * cos - right * sin;
                }
            return way;
        }

        /// <summary>Ending there leaves her at this distance from him. Past the border she would stop on it.</summary>
        bool Clears(Vector3 end, Vector3 him, float distance, bool pastBorder)
        {
            var stop = OnFloor(end);
            return (stop - him).magnitude >= distance && (pastBorder || (stop - end).magnitude < 1e-4f);
        }

        /// <summary>Strikes whose first line stretches to reach the enemy. The air ones and H_ULT keep their fixed advance.</summary>
        static bool Approaches(ActionId a) => IsLight(a) || a == ActionId.H_HEAVY || a == ActionId.H_LAUNCH;

        /// <summary>Stretched advance of this step: whatever is missing to arrive at the goal exactly on the contact. Already closer, she stays.</summary>
        float ApproachStep(in ActionLine line, long wasUs, long movedUs)
        {
            float missing = Flat(enemy.Position - heroine.Position).magnitude - data.ApproachGoal;
            return Mathf.Clamp(missing / ((line.ContactUs - wasUs) * 1e-6f), 0f, data.ApproachMaxSpeed) * movedUs * 1e-6f;
        }

        // ---- enemy ----

        bool AttackRunning => enemy.ClockUs < enemy.BusyUntilUs;

        /// <summary>The brain may choose. During E_HIT this means only that a new attack may interrupt the reaction.</summary>
        public bool EnemyCanAct => State == FightState.Fighting && enemy.HitstopUs == 0 && !AttackRunning
            && (enemy.Action == ActionId.E_IDLE || enemy.Action == ActionId.E_MOVE || enemy.Action == ActionId.E_HIT);

        void ThinkEnemy()
        {
            if (enemy.HitstopUs > 0 || enemy.Action == ActionId.E_DEATH) return;
            if (enemy.Done) Begin(enemy, ActionId.E_IDLE);

            bool canAct = EnemyCanAct;
            if (!canAct) enemyMove = Vector3.zero;
            if (enemy.ClockUs >= nextDecideUs)
            {
                nextDecideUs += DecideUs;
                if (canAct && brain != null)
                {
                    var context = new BrainContext { Self = View(enemy), Target = View(heroine), Phase = Phase, TimeMs = enemy.ClockUs / 1000, OnScreen = EnemyOnScreen, CanAct = true };
                    var intent = brain.Decide(context);
                    enemyMove = Vector3.ClampMagnitude(Flat(intent.Move), 1f);
                    if (intent.Action == ActionId.E_FAST)                      // B: the other three attacks
                    {
                        Begin(enemy, intent.Action);
                        enemy.BusyUntilUs = enemy.ClockUs + enemy.Data.DurationUs;
                        enemyMove = Vector3.zero;
                    }
                }
            }
            if (enemy.Action != ActionId.E_IDLE && enemy.Action != ActionId.E_MOVE) return;
            var want = enemyMove.sqrMagnitude > 1e-4f ? ActionId.E_MOVE : ActionId.E_IDLE;
            if (enemy.Action != want) Begin(enemy, want);
            enemy.Heading = enemyMove;
        }

        // ---- movement ----

        void Move(Fighter f, Fighter other, long deltaUs, float speed)
        {
            f.Previous = f.Position;
            if (deltaUs <= 0) return;
            if (f == enemy) AimEnemy(deltaUs);

            var step = Vector3.zero;
            bool keepOut = true;
            if (f.Data.Lines.Length == 0) step = (f == heroine ? Accelerate(deltaUs) : f.Heading * speed) * (deltaUs * 1e-6f);
            else
            {
                ref readonly var line = ref f.Data.Lines[f.Line];
                if (line.Advance > 0f && !(f == heroine && line.Strikes && TooClose))      // too close, Separate takes her back instead
                {
                    // a strike closes in until contact; a dodge spreads over its whole length
                    long end = line.Strikes ? line.ContactUs : line.EndUs, was = Math.Max(f.ActionUs - deltaUs, line.StartUs);
                    long moved = Math.Min(f.ActionUs, end) - was;
                    if (moved > 0) step = f.Heading * (f == heroine && approaching && f.Line == 0 && line.Strikes ? ApproachStep(line, was, moved) : (f == heroine && f.Action == ActionId.H_DODGE ? dodgeLength : line.Advance) * moved / (end - line.StartUs));
                    keepOut = f.Action != ActionId.H_DODGE;                    // the only action that passes through him
                }
                if (f.PushLeft != Vector3.zero)
                {
                    long left = f.Data.DurationUs - (f.ActionUs - deltaUs);
                    var push = f.PushLeft * Mathf.Clamp01(deltaUs / (float)left);
                    f.PushLeft -= push; step += push;
                }
            }
            if (step == Vector3.zero) return;

            var next = f.Position + step;
            if (keepOut) next = KeepOut(f.Position, next, other.Position);
            next = OnFloor(next);
            // the border may push the slide back into the other one: then there is no room to go this way
            if (keepOut && Flat(next - other.Position).magnitude < Mathf.Min(data.StopDistance, Flat(f.Position - other.Position).magnitude) - 1e-4f) return;
            f.Position = next;
        }

        Vector3 OnFloor(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -data.FloorHalfX, data.FloorHalfX);
            p.z = Mathf.Clamp(p.z, data.FloorCenterZ - data.FloorHalfZ, data.FloorCenterZ + data.FloorHalfZ);
            return p;
        }

        /// <summary>
        /// Her running velocity after this much time. It always points where she faces, so a turn never slides sideways:
        /// up to 90 degrees keeps the speed, and turning back loses it all.
        /// </summary>
        Vector3 Accelerate(long deltaUs)
        {
            float now = running.magnitude, want = heroine.Heading.magnitude * data.HeroineSpeed;
            var way = want > 0f ? heroine.Heading.normalized : running.normalized;
            if (want > 0f && now > 0f) now *= Mathf.Clamp01(1f + Vector3.Dot(running / now, way));
            long ramp = want > now ? data.RunStartUs : data.RunStopUs;
            now = ramp > 0 ? Mathf.MoveTowards(now, want, data.HeroineSpeed * deltaUs / ramp) : want;
            return running = way * now;
        }

        bool TooClose => Flat(enemy.Position - heroine.Position).magnitude < data.StopDistance - 1e-4f;

        /// <summary>
        /// A dodge may leave her inside him. A strike opens the stop distance exactly on the contact, anything else at running speed.
        /// She never goes back faster than a dodge. What the speed or the border takes from her, he gives way.
        /// </summary>
        void Separate(long deltaUs)
        {
            if (deltaUs <= 0 || State != FightState.Fighting || heroine.Action == ActionId.H_DODGE || !TooClose) return;
            var gap = Flat(enemy.Position - heroine.Position);
            float distance = gap.magnitude, missing = data.StopDistance - distance;
            float walked = distance - Flat(enemy.Position - heroine.Previous).magnitude, back = data.HeroineSpeed * deltaUs * 1e-6f - walked, most = float.MaxValue;
            if (heroine.Data.Lines.Length > 0)
            {
                ref readonly var line = ref heroine.Data.Lines[heroine.Line];
                long was = heroine.ActionUs - deltaUs;
                if (line.Strikes && was < line.ContactUs)
                {
                    back = missing * Math.Min(1f, deltaUs / (float)(line.ContactUs - was));
                    ref readonly var dodge = ref data.Action(ActionId.H_DODGE, Phase).Lines[0];
                    most = dodge.Advance * deltaUs / dodge.EndUs;
                }
            }
            back = Mathf.Clamp(back, 0f, missing);
            var toHim = distance > 1.1e-3f ? gap / distance : heroine.Forward;     // below this Face does not turn her
            heroine.Position = OnFloor(heroine.Position - toHim * Mathf.Min(back, most));
            float lost = distance + back - Flat(enemy.Position - heroine.Position).magnitude;
            if (lost > 1e-4f) enemy.Position = OnFloor(enemy.Position + toHim * lost);
        }

        void AimEnemy(long deltaUs)
        {
            if (State != FightState.Fighting) return;
            var toHeroine = Flat(heroine.Position - enemy.Position);
            float turn = data.EnemyTurnSpeed * deltaUs * 1e-6f;
            if (enemy.Data.Lines.Length == 0) { if (!AttackRunning) enemy.Face(toHeroine, turn); return; }
            ref readonly var line = ref enemy.Data.Lines[enemy.Line];
            if (!line.Strikes) return;
            if (enemy.ActionUs <= line.ActiveUs - data.AimLockUs) enemy.Face(toHeroine, turn);
            enemy.Heading = enemy.Forward;
        }

        /// <summary>Nobody walks closer than the stop distance: the path slides around the other fighter.</summary>
        Vector3 KeepOut(Vector3 from, Vector3 to, Vector3 other)
        {
            float before = Flat(from - other).magnitude, after = Flat(to - other).magnitude, ring = Mathf.Min(data.StopDistance, before);
            if (after >= ring || before < 1e-4f) return to;
            var side = after > 1e-4f ? Flat(to - other) / after : Flat(from - other) / before;
            return other + side * ring;
        }

        // ---- contacts ----

        void Strike(Fighter source, Fighter target)
        {
            if (State != FightState.Fighting || source.Frozen || source.Data.Lines.Length == 0) return;
            ref readonly var line = ref source.Data.Lines[source.Line];
            uint bit = 1u << source.Line;
            if (!line.Strikes || (source.Landed & bit) != 0 || source.ActionUs < line.ContactUs || source.ActionUs >= line.ActiveEndUs) return;
            if (target.Invulnerable) return;
            var to = Flat(target.Position - source.Position);
            float distance = to.magnitude;
            if (distance > line.Reach || distance > 1e-4f && Vector3.Angle(source.Forward, to) > line.HalfArc) return;

            source.Landed |= bit;
            target.Health = Math.Max(0, target.Health - line.Damage);
            source.HitstopUs = Math.Max(source.HitstopUs, line.HitstopUs); source.OwnHitstop = true;
            target.HitstopUs = Math.Max(target.HitstopUs, line.HitstopUs); target.OwnHitstop = false;

            var hit = Event(source, target, source.Action, (source.Position + target.Position) * 0.5f + Vector3.up * ImpactHeight);
            hit.Hit = line.Hit; hit.Damage = line.Damage; hit.HitstopMs = (int)(line.HitstopUs / 1000);     // B: energy
            HitLanded?.Invoke(hit);

            if (target.Health == 0 && (target == heroine || EnemyCanDie))
            {
                State = target == enemy ? FightState.Won : FightState.Lost;
                Died?.Invoke(hit);
                Begin(target, target == enemy ? ActionId.E_DEATH : ActionId.H_DEATH);
                return;
            }
            if (target == enemy && enemy.Armored) return;                      // takes the damage, keeps attacking, is not pushed
            var push = target.PushLeft + (distance > 1e-4f ? to / distance : source.Forward) * line.Push;
            Begin(target, target == enemy ? ActionId.E_HIT : ActionId.H_HIT_LIGHT);        // B: H_HIT_HEAVY for E_HEAVY and E_AREA
            target.PushLeft = push;                                            // spread over the reaction
        }

        // ---- shared ----

        void Begin(Fighter f, ActionId action, Vector3 heading = default)
        {
            if (f == heroine)
            {
                if (!KeepsCombo(action)) memoryEndUs = 0;                      // any strike uses it up; so do a hit taken and death
                else if (IsLight(f.Action)) RememberCombo();
                if (action == ActionId.H_DODGE) running = heading * data.HeroineSpeed;       // running out of a dodge is already at full speed
                else if (action != ActionId.H_RUN && !(action == ActionId.H_IDLE && f.Action == ActionId.H_RUN)) running = Vector3.zero;
            }
            f.Set(action, data.Action(action, Phase));
            f.Heading = heading;
            ActionStarted?.Invoke(Event(f, f == heroine ? enemy : heroine, action, action == ActionId.H_DODGE ? f.Position + heading : f.Position));
        }

        CombatEvent Event(Fighter source, Fighter target, ActionId action, Vector3 point) =>
            new CombatEvent { Source = source.Id, Target = target.Id, Action = action, TimeMs = TimeMs, Point = point };

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        public FighterView Get(FighterId id)
        {
            var f = id == FighterId.Heroine ? heroine : enemy;
            var view = View(f);
            // adds the part of a step left over from the last frame, so 5 ms steps never show as jitter
            // ... except once a strike has arrived: she would show past her stop and come back
            bool arrived = f.HitstopUs > 0 || f.Data.Lines.Length > 0 && f.Data.Lines[f.Line].Strikes && f.ActionUs >= f.Data.Lines[f.Line].ContactUs;
            if (!arrived) view.Position += (f.Position - f.Previous) * (carryUs / (float)StepUs);
            return view;
        }

        static FighterView View(Fighter f) => new FighterView
        {
            Action = f.Action, Hit = f.Data.Lines.Length > 0 ? f.Data.Lines[f.Line].Hit : 0, ActionMs = (int)(Math.Min(f.ActionUs, f.Data.DurationUs) / 1000),
            Health = f.Health, Energy = f.Energy, Position = f.Position, FacingDeg = f.FacingDeg,
            Invulnerable = f.Invulnerable, InHitstop = f.HitstopUs > 0
        };
    }
}
