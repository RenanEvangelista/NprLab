using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Shows a fighter with whole clips baked on a mixamorig skeleton, a new pose every frame. It owns no rules: the time comes from ActionMs, so hitstop holds the pose.
    /// On top of the clip: the pose on screen flows into the next motion, planted feet stay on the floor and the left hand stays on the handle.
    /// Running, starting, stopping and turning move her hips exactly as the clip does, so the feet hold the floor; "ahead" is how far that is from the body of
    /// FightSim, and the pace of the clip brings it back to zero.
    /// Lives on the model, which must be a child of the body the FightDirector moves. No allocation after Bind.
    /// </summary>
    [RequireComponent(typeof(ClipPlayer))]
    public sealed class ClipFighter : MonoBehaviour, IFightPresenter
    {
        public FighterId id;
        [Tooltip("clipes.json: which clip each action plays and where its contact is.")] public TextAsset table;
        [Tooltip("The bone that carries the weapon; its Y axis is the handle.")] public Transform weapon;

        const string Rig = "mixamorig:";
        const float SimStepMs = 5f, TurnRate = 14f, StrikeTurnRate = 26f, ExitMs = 220f, SharpTurn = 120f;
        const float StartSpeed = 2.5f, StopSpeed = 1.2f, TurnSpeed = 2.5f;      // m/s: starts only from below, stops and turns only from above
        const float LongestAhead = 1f, RestAhead = 0.25f;
        const float GlideRate = 11f, MostLean = 14f, CarryRate = 25f;                            // a change of direction while running: how fast the hips follow, 1/s, and degrees into the turn
        const int Phases = 16;
        static readonly Quaternion HalfTurn = new Quaternion(0f, 1f, 0f, 0f);
        const float Grace = 0.045f, MissedMs = 100f, MostOver = 0.35f, ClearOfContact = 0.06f, HandOver = 0.14f;          // seconds past the exit where the next strike may still come; a launch that hit nobody; metres over her standing hips; the change of pose is over before a drop of 50 ms begins; seconds for the left hand to leave or take the handle between clips for one hand and for two

        ClipPlayer player;
        IFightView fight;
        FightSim sim;
        Transform hips, leftHand, leftKnuckle, leftArm, leftForeArm;
        Transform[] bones;
        Vector3[] homeAt;
        Quaternion[] homeTurn;
        PoseInertia inertia;
        PlantedFoot footL, footR;

        ClipMotion[] actions, gaits;
        readonly float[] contactMs = new float[FightData.ActionCount], actionMs = new float[FightData.ActionCount];
        ClipMotion guard, start, stop, turnL, turnR, retreat, charge, fall, finale, now;

        int started, shownStart = -1;
        ActionId shown;
        bool strike, hold, braking, begun, joined, blocked, charging, falling, finaleRefused, ending;        // ending: the finale is on screen, in the strike and past its end
        float ms, clock, speed, speedWas, pace, facing, lag, lagWhole, lean, handHold, turned, aim;       // pace: speed of this very frame
        float runSpeed, runStart, brakeEntry, joinedLeft, ground, standing;
        Vector3 place, moved, ahead, carried, went, offset, toeSeenL, toeSeenR;                       // world space
        Quaternion parentWas, weaponWas;
        Vector3 gripSeen, gripWas;                       // the left hand from the weapon: on screen, and when the clip changed
        Quaternion gripTurnSeen, gripTurnWas, twistWas = Quaternion.identity;
        float handFade = 0.08f;
        bool gripKept;                                   // she held the handle when the clip changed
        bool turnedAxe;                                  // half a turn around the handle: the axe is the same, and a change of clip never spins it in her hand
        Vector3 slide, slideSpeed, dodgeWay;             // slide: the part of ahead that comes from a change of direction
        Vector3 carry, carrySpeed, hipsWere, hipsSpeed, aimedAt;                // carry: the hips go on as they went when an action cuts another
        float stretch = 1f;                   // stretch: real way of the action over the way of its clip
        int carryFrame;
        bool placed, backing;
        Vector3[][] strideL, strideR;                    // toes from the hips at some phases of each gait

        /// <summary>Goes up by one at each new pose; for tests and captures.</summary>
        public int DrawingCount { get; private set; }
        public bool ShowsContact { get; private set; }

        /// <summary>For tests: seconds of the clip on screen, the left palm to the handle in metres, and the feet that hold the floor.</summary>
        public float ClipSeconds { get; private set; }
        public float PalmGap { get { var p = Quaternion.Inverse(weapon.rotation) * (leftKnuckle.position - weapon.position); return new Vector2(p.x, p.z).magnitude; } }
        public float HipsHeight => hips.position.y - ground;                      // over the floor, jumps and launches included
        public float Ahead => ahead.magnitude;
        public bool Holds(bool left) => (left ? footL : footR).Holds;
        public Vector3 ToeAt(bool left) => (left ? footL : footR).Toe.position;

        // ---- setup ----

        public void Bind(IFightView view)
        {
            if (transform.parent == null) throw new InvalidOperationException($"{name}: the model must be a child of the body that FightDirector moves");
            player = GetComponent<ClipPlayer>();
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
            if (bones == null) Learn();

            sim = (FightSim)view;
            var data = sim.Data;                                  // contact times have one source: fight.json
            actions = new ClipMotion[FightData.ActionCount];
            for (int i = 0; i < actions.Length; i++)
            {
                actions[i].Clip = -1;
                var action = data.Action((ActionId)i, 1);
                var lines = action.Lines;
                actionMs[i] = action.DurationUs == ActionData.Endless ? -1f : action.DurationUs / 1000f;
                contactMs[i] = lines.Length > 0 && lines[0].ContactUs > 0 ? lines[0].ContactUs / 1000f : -1f;
            }
            runSpeed = data.HeroineSpeed; runStart = data.RunStartUs * 1e-6f;
            guard.Clip = start.Clip = stop.Clip = turnL.Clip = turnR.Clip = retreat.Clip = charge.Clip = fall.Clip = finale.Clip = -1;
            gaits = Array.Empty<ClipMotion>();
            foreach (var row in ClipTable.FromJson(table.text).linhas)
            {
                bool loop = row.acao == "guarda" || row.acao == "corrida" || row.acao == "pesado_carga";
                var m = Read(row, loop);
                if (m.Clip < 0) continue;
                switch (row.acao)
                {
                    case "guarda": guard = m; HipsOnFloor(m.Clip, 0f); standing = transform.InverseTransformPoint(hips.position).y; break;
                    case "corrida": Array.Resize(ref gaits, gaits.Length + 1); gaits[gaits.Length - 1] = m; break;
                    case "arrancada": start = WithPath(m, 0f, runSpeed, runStart); break;
                    case "freada": stop = WithPath(m, runSpeed, 0f, data.RunStopUs * 1e-6f); break;
                    case "curva_e": turnL = WithPath(m); break;
                    case "curva_d": turnR = WithPath(m); break;
                    case "esquiva_recuo": retreat = WithShape(m); break;
                    case "pesado_carga": charge = m; break;
                    case "queda": fall = m; break;
                    case "combo_fim": m.WayEnd = m.Start; m.Way = Vector3.zero; finale = m; break;          // her hips go where the clip takes them, as after any contact
                    default:
                        if (Enum.TryParse<ActionId>(row.acao, out var a)) actions[(int)a] = WithShape(m);
                        else Debug.LogWarning($"NPR Lab: clipes.json has an unknown action {row.acao}");
                        break;
                }
            }
            strideL = new Vector3[gaits.Length][]; strideR = new Vector3[gaits.Length][];
            for (int g = 0; g < gaits.Length; g++)
            {
                // the clip knows how fast it runs; the table is for clips that stay in place
                if (gaits[g].Way.z > 0.5f) gaits[g].Speed = gaits[g].Way.z / gaits[g].Exit;
                strideL[g] = new Vector3[Phases]; strideR[g] = new Vector3[Phases];
                for (int i = 0; i < Phases; i++) { HipsOnFloor(gaits[g].Clip, gaits[g].Exit * i / Phases); strideL[g][i] = FromHips(footL); strideR[g][i] = FromHips(footR); }
            }
            brakeEntry = stop.Clip >= 0 ? (stop.Travel(stop.Start + 0.05f).z - stop.From.z) / 0.05f : 0f;
            Unbind();
            fight = view;
            fight.ActionStarted += OnStarted; fight.FightReset += OnReset;
            Forget();
        }

        void Learn()
        {
            hips = Bone("Hips"); leftHand = Bone("LeftHand"); leftKnuckle = Bone("LeftHandMiddle1"); leftArm = Bone("LeftArm"); leftForeArm = Bone("LeftForeArm");
            bones = hips.GetComponentsInChildren<Transform>(true);
            bones = Array.FindAll(bones, t => t.GetComponent<Renderer>() == null && !HasRendererAbove(t));          // the axe hangs from a bone but is not one
            homeAt = Array.ConvertAll(bones, t => t.localPosition); homeTurn = Array.ConvertAll(bones, t => t.localRotation);
            inertia = new PoseInertia(bones);
            footL = new PlantedFoot(Bone("LeftUpLeg"), Bone("LeftLeg"), Bone("LeftFoot"), Bone("LeftToeBase"), transform);
            footR = new PlantedFoot(Bone("RightUpLeg"), Bone("RightLeg"), Bone("RightFoot"), Bone("RightToeBase"), transform);
        }

        bool HasRendererAbove(Transform t)
        {
            for (; t != null && t != hips; t = t.parent) if (t.GetComponent<Renderer>() != null || t.name == "Axe") return true;
            return false;
        }

        Transform Bone(string bone)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == Rig + bone) return t;
            throw new InvalidOperationException($"{name} has no bone {Rig + bone}");
        }

        ClipMotion Read(ClipTable.Row row, bool loop)
        {
            var m = new ClipMotion { Clip = -1 };
            for (int i = 0; i < player.clips.Length; i++) if (player.clips[i] != null && player.clips[i].name == row.clipe) m.Clip = i;
            if (m.Clip < 0) { Debug.Log($"NPR Lab: no clip {row.clipe} for {row.acao} yet; the guard stands in"); return m; }
            float length = player.clips[m.Clip].length;
            m.Loop = loop; m.OneHand = row.maos == 1; m.Speed = row.velocidade; m.Enter = row.entrada_ms * 0.001f;
            m.Start = loop ? 0f : Mathf.Min(row.inicio_ms * 0.001f, length); m.Contact = row.contato_ms < 0 ? -1f : Mathf.Clamp(row.contato_ms * 0.001f, m.Start + 0.001f, length);
            m.Exit = loop || row.saida_ms < 0 ? length : Mathf.Clamp(row.saida_ms * 0.001f, Mathf.Max(m.Start, m.Contact) + 0.001f, length);
            foreach (var e in row.entradas)
            {
                if (!Enum.TryParse<ActionId>(e.de, out var from)) { Debug.LogWarning($"NPR Lab: clipes.json has an unknown action {e.de}"); continue; }
                (m.EnterAfter ??= new float[FightData.ActionCount])[(int)from] = e.entrada_ms * 0.001f;
            }
            m.WayEnd = loop ? length : m.Contact > 0f ? m.Contact : m.Exit;
            m.From = HipsOnFloor(m.Clip, m.Start); m.ToeL = FromHips(footL); m.ToeR = FromHips(footR); m.Way = HipsOnFloor(m.Clip, loop ? length - 1e-4f : m.WayEnd) - m.From;
            return m;
        }

        /// <summary>The ramp is only for a clip that stays in place: see ClipMotion.Under.</summary>
        ClipMotion WithPath(ClipMotion m, float from = 0f, float to = 0f, float ramp = 0f)
        {
            if (m.Way.magnitude < 0.1f) { m.RampFrom = from; m.RampTo = to; m.RampTime = ramp; }
            int n = Mathf.Max(2, (int)((m.Exit - m.Start) * ClipMotion.PathRate + 1.5f));
            m.Path = new Vector3[n];
            for (int i = 0; i < n; i++) m.Path[i] = HipsOnFloor(m.Clip, Mathf.Min(m.Start + i / ClipMotion.PathRate, m.Exit)) + m.Under(Mathf.Min(m.Start + i / ClipMotion.PathRate, m.Exit));
            m.Way = m.Path[n - 1] - m.From;
            return m;
        }

        ClipMotion WithShape(ClipMotion m)
        {
            float far = m.Way.magnitude;
            if (far < 0.3f) return m;
            int n = Mathf.Max(2, (int)((m.WayEnd - m.Start) * ClipMotion.PathRate + 1.5f));
            m.Shape = new float[n];
            for (int i = 0; i < n; i++) m.Shape[i] = Vector3.Dot(HipsOnFloor(m.Clip, Mathf.Min(m.Start + i / ClipMotion.PathRate, m.WayEnd)) - m.From, m.Way) / (far * far);
            m.Shape[n - 1] = 1f;
            return m;
        }

        Vector3 FromHips(PlantedFoot foot) => transform.InverseTransformPoint(foot.Toe.position) - transform.InverseTransformPoint(hips.position);

        Vector3 HipsOnFloor(int clip, float seconds)
        {
            Home();
            player.Pose(clip, seconds);
            var p = transform.InverseTransformPoint(hips.position);
            return new Vector3(p.x, 0f, p.z);
        }

        void OnDestroy() => Unbind();

        void Unbind()
        {
            if (fight == null) return;
            fight.ActionStarted -= OnStarted; fight.FightReset -= OnReset;
            fight = null;
        }

        void OnReset(CombatEvent e) { started++; Forget(); }
        void OnStarted(CombatEvent e)
        {
            if (e.Source != id) return;
            started++;
            if (e.Action != ActionId.H_DODGE) return;
            dodgeWay = e.Point - fight.Get(id).Position; dodgeWay.y = 0f;      // known before she moves, and right also against the border
            backing = retreat.Clip >= 0 && Vector3.Dot(dodgeWay, Quaternion.AngleAxis(fight.Get(id).FacingDeg, Vector3.up) * Vector3.forward) < 0f;
        }

        /// <summary>The dodge has two clips: a dash forward and one that goes back with her eyes on the enemy.</summary>
        ref readonly ClipMotion Motion(ActionId action)
        {
            if (action == ActionId.H_DODGE && backing) return ref retreat;
            return ref actions[(int)action];
        }

        void Forget()
        {
            inertia.Forget(); footL.Forget(); footR.Forget();
            placed = braking = backing = charging = falling = ending = false; lag = speed = lean = 0f; slide = slideSpeed = carry = carrySpeed = hipsSpeed = Vector3.zero; carryFrame = 0; stretch = 1f; ahead = carried = offset = Vector3.zero; clock = 0f; now = guard; strike = false; shown = ActionId.H_IDLE; shownStart = -1;
        }

        // ---- every frame ----

        public void Present(float dt)
        {
            var v = fight.Get(id);
            float step = v.InHitstop ? 0f : dt;
            Follow(v, dt);
            bool restarted = started != shownStart;
            shownStart = started;
            // ActionMs moves in steps of 5 ms; her own clock fills them in, and never leaves them
            ms = restarted ? v.ActionMs : v.InHitstop ? Mathf.Clamp(ms, v.ActionMs, v.ActionMs + SimStepMs) : Mathf.Clamp(ms + dt * 1000f, v.ActionMs, v.ActionMs + SimStepMs);

            var before = now;
            var from = shown;
            begun = joined = blocked = false;
            bool charged = charging;
            ground = transform.position.y - v.Position.y;
            bool struck = strike || ending, dodged = strike && shown == ActionId.H_DODGE;
            float seconds = Choose(v, step, restarted);
            var handed = Vector3.zero;
            if (struck && (restarted && !ending || !strike && !ending)) { handed = offset - ahead; ahead = !strike && now.Clip == guard.Clip ? offset - moved : offset; }        // what the clip walked after its contact goes on from there
            if (restarted && strike) { carried = ahead; went = Vector3.zero; }
            if (charging)                                                      // the rest of the strike waits, and so does its way
            {
                if (!charged) { handed = offset - ahead; ahead = offset; }
                went += moved;
            }
            else if (strike)
            {
                var to = Reach(seconds);
                if (charged && !restarted) handed = to - ahead;
                ahead = to;
            }
            else if (now.Clip == guard.Clip || falling) ahead = Vector3.MoveTowards(ahead, Vector3.ClampMagnitude(ahead, RestAhead), step);
            if (!now.Loop || now.Clip == guard.Clip) slide = slideSpeed = Vector3.zero;                 // ahead keeps it, and each motion pays it back its own way
            transform.localRotation = Quaternion.AngleAxis(lag, Vector3.up) * Quaternion.AngleAxis(-lean, Vector3.forward);
            bool changed = begun || restarted && strike || now.Clip != before.Clip || now.Start != before.Start || now.Loop != before.Loop;
            if (changed) inertia.Reframe(Quaternion.Inverse(hips.parent.rotation) * parentWas, hips.parent.InverseTransformVector(handed));
            bool cut = changed && (strike ? !charged && (before.Loop || before.Path != null || dodged) : dodged);      // Carry takes the hips on
            if (changed)
            {
                const float after = 1f / 60f;                                  // how fast the new motion begins
                Home();
                if (now.Clip >= 0) player.Pose(now.Clip, seconds + after);
                turnedAxe = Quaternion.Angle(weaponWas, weapon.localRotation * HalfTurn) < Quaternion.Angle(weaponWas, weapon.localRotation);
                if (turnedAxe) weapon.localRotation *= HalfTurn;
                if (now.Clip >= 0) hips.position -= transform.TransformVector(now.Travel(seconds + after) - now.Under(seconds + after));
                float enter = now.Loop && !charging && before.Contact > 0f ? Mathf.Max(now.Enter, ExitMs * 0.001f) : now.Enter;
                float asked = restarted && now.EnterAfter != null ? now.EnterAfter[(int)from] : 0f;
                inertia.Start(asked > 0f ? asked : enter, asked <= 0f && strike && !charging ? contactMs[(int)shown] * 0.001f - ClearOfContact : 0f, after, !cut);
            }

            Home();
            ClipSeconds = seconds;
            if (now.Clip >= 0) player.Pose(now.Clip, seconds);
            if (turnedAxe) weapon.localRotation *= HalfTurn;
            // up there the height comes from FightSim: a jump in the clip would count twice
            if (v.Airborne) hips.position -= Vector3.up * Mathf.Max(0f, transform.InverseTransformPoint(hips.position).y - standing - MostOver);
            Vector3 toeL = transform.InverseTransformPoint(footL.Toe.position), toeR = transform.InverseTransformPoint(footR.Toe.position);         // before the travel comes out
            var under = now.Under(seconds);
            toeL += under; toeR += under;
            if (now.Clip >= 0) hips.position -= transform.TransformVector(now.Travel(seconds) - under);
            offset = hips.position - transform.position + ahead; offset.y = 0f;
            Vector3 warpL = Warp(footL, seconds), warpR = Warp(footR, seconds);
            Vector3 goalL = footL.Toe.position + ahead, goalR = footR.Toe.position + ahead;

            // where the left hand is on the handle in the clip
            var toWeapon = Quaternion.Inverse(weapon.rotation);
            Vector3 grip = toWeapon * (leftHand.position - weapon.position), knuckle = toWeapon * (leftKnuckle.position - weapon.position);
            var gripTurn = toWeapon * leftHand.rotation;
            bool holds = !now.OneHand && new Vector2(knuckle.x, knuckle.z).magnitude < 0.09f;

            if (changed) { gripWas = gripSeen; gripTurnWas = gripTurnSeen; gripKept = handHold > 0.5f; handFade = now.OneHand != before.OneHand ? HandOver : 0.08f; }
            inertia.Apply(step);
            float old = now.OneHand ? 1f : gripKept ? inertia.Left : 0f;       // each clip holds the handle its own way; a free hand lets go of where it held, and comes back straight to where it will hold
            grip = Vector3.Lerp(grip, gripWas, old); gripTurn = Quaternion.Slerp(gripTurn, gripTurnWas, old);
            hips.position += ahead;
            Carry(cut, step, dt);
            hips.position += carry; goalL += carry; goalR += carry;

            bool free = v.Airborne || now.Loop && speed > 1.5f && (blocked || now.Clip == guard.Clip), mixing = inertia.Settling && !joined, turning = slide.sqrMagnitude > 0.0025f;      // in a turn the body pivots over the foot
            float air = now.Loop && now.Clip != guard.Clip && !mixing && !turning ? 0f : 1f, hit = strike ? contactMs[(int)shown] : 0f;
            if (hit > 0f && ms < hit + SimStepMs) air = Mathf.Clamp01((hit - ms) / 20f);             // the feet are down when the blade arrives
            footL.Plant(toeL, goalL, seconds, step, changed, free, mixing, ground, !footR.Stepping, turning, warpL, air);
            footR.Plant(toeR, goalR, seconds, step, changed, free, mixing, ground, !footL.Stepping, turning, warpR, air);

            float handWas = handHold;
            handHold = Mathf.MoveTowards(handHold, holds ? 1f : 0f, step / handFade);
            if (handHold > 0f)
            {
                Vector3 goal = weapon.position + weapon.rotation * grip;
                var goalTurn = weapon.rotation * gripTurn;
                float hold = Mathf.SmoothStep(0f, 1f, handHold);
                var twist = goalTurn * Quaternion.Inverse(leftHand.rotation);
                if (handWas <= 0f || handWas >= 1f ? twist.w < 0f : Quaternion.Dot(twist, twistWas) < 0f) twist = new Quaternion(-twist.x, -twist.y, -twist.z, -twist.w);
                twistWas = twist;                                              // stays on the side it began: near half a turn the short way changes from frame to frame
                goalTurn = Part(twist, hold) * leftHand.rotation;
                var shoulder = leftArm.position;                               // around the shoulder: a straight way could pass through it, and the arm would whip
                TwoBones.Reach(leftArm, leftForeArm, leftHand, shoulder + Vector3.Slerp(leftHand.position - shoulder, goal - shoulder, hold), transform.right);
                leftHand.rotation = goalTurn;
            }
            hips.position -= ahead + carry;
            inertia.Record(step);
            hips.position += ahead + carry;
            weaponWas = weapon.localRotation;
            toWeapon = Quaternion.Inverse(weapon.rotation);
            gripSeen = toWeapon * (leftHand.position - weapon.position); gripTurnSeen = toWeapon * leftHand.rotation;
            parentWas = hips.parent.rotation; toeSeenL = footL.Toe.position - hips.position; toeSeenR = footR.Toe.position - hips.position;

            if (step > 0f || changed) DrawingCount++;
            float contact = contactMs[(int)v.Action];
            ShowsContact = strike && v.ActionMs >= contact && v.ActionMs < contact + 50f;
        }

        /// <summary>Real speed over the floor, and a turn of the body that takes a few frames where the simulation takes none.</summary>
        void Follow(in FighterView v, float dt)
        {
            if (!placed) { placed = true; place = v.Position; facing = v.FacingDeg; }
            turned = Mathf.DeltaAngle(facing, v.FacingDeg);
            facing = v.FacingDeg;
            lag = lagWhole = Mathf.DeltaAngle(0f, lag - turned);
            speedWas = speed; moved = v.Position - place; moved.y = 0f; place = v.Position;
            // FightSim moves the dodge any way without turning her: the body looks along the way, or along it backward, then comes back
            bool dash = v.Action == ActionId.H_DODGE && Motion(v.Action).Clip >= 0 && dodgeWay != Vector3.zero, gliding = false;
            float bend = 0f;
            aim = 0f;
            if (dash) { aim = Mathf.DeltaAngle(facing, Bearing(backing ? -dodgeWay : dodgeWay)); if (Mathf.Abs(aim) > SharpTurn) aim = 0f; }
            else if (v.Action == ActionId.H_RUN && now.Loop && now.Clip != guard.Clip && dt > 0f)
            {
                // FightSim changes direction at once. Her hips go on the old way and curve into the new one, and the body looks where the hips go
                float v0 = moved.magnitude / dt;
                if (Mathf.Abs(turned) <= SharpTurn) slideSpeed += (Quaternion.AngleAxis(-turned, Vector3.up) * Forward - Forward) * v0;
                var flow = Forward * v0 + slideSpeed;
                gliding = slideSpeed.sqrMagnitude > 0.01f && flow.sqrMagnitude > 1f;
                if (gliding) { aim = Mathf.DeltaAngle(facing, Bearing(flow)); bend = Mathf.DeltaAngle(lag, aim) / dt * flow.magnitude * Mathf.Deg2Rad / 9.8f * Mathf.Rad2Deg; }
            }
            if (!v.InHitstop)
            {
                lag = aim + Mathf.DeltaAngle(aim, lag) * Mathf.Exp(-dt * (dash || gliding || contactMs[(int)v.Action] > 0f ? StrikeTurnRate : TurnRate));
                lean = Mathf.Lerp(Mathf.Clamp(bend, -MostLean, MostLean), lean, Mathf.Exp(-dt * 12f));
            }
            if (dt <= 0f) return;
            pace = moved.magnitude / dt;
            speed = Mathf.Lerp(speed, pace, 1f - Mathf.Exp(-dt * 20f));
        }

        static float Bearing(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        /// <summary>Picks the motion of this frame and returns the seconds of its clip.</summary>
        float Choose(in FighterView v, float dt, bool restarted)
        {
            var was = shown;
            shown = v.Action;
            if (restarted) { ending &= shown == ActionId.H_IDLE; strike = !ending && Motion(v.Action).Clip >= 0; hold = finaleRefused = false; falling = v.Falling && fall.Clip >= 0; }
            charging = strike && v.Charging && charge.Clip >= 0;
            if (charging) return Cycle(charge, dt);
            if (strike && !ending && shown == ActionId.H_LIGHT_4 && finale.Clip >= 0 && ms >= contactMs[(int)shown] && now.Clip == actions[(int)shown].Clip && !finaleRefused)
            {
                if (sim.AttackAsked) finaleRefused = true;                     // the combo goes on: its own clip leads to the first strike again
                else { ending = true; now = finale; clock = finale.Start + (ms - contactMs[(int)shown]) * 0.001f - dt; }
            }
            if (ending)
            {
                clock += dt;
                if (clock < finale.Exit) return clock;
                ending = strike = false; hold = true; clock = 0f;
            }
            if (strike)
            {
                ref readonly var a = ref Motion(v.Action);
                float t = a.At(ms, contactMs[(int)v.Action], actionMs[(int)v.Action]);
                // where the clip goes on into the next strike, so does she for an instant: a buffered command comes a few ms after the exit
                float last = a.Contact > 0f ? Mathf.Min(a.Exit + Grace, player.clips[a.Clip].length) : a.Exit;
                bool missed = v.Action == ActionId.H_LAUNCH && !v.Airborne && ms > contactMs[(int)v.Action] + MissedMs;       // nobody to go up with: she stays on the floor
                if (t < last && !missed) { now = a; clock = t; return t; }
                strike = false; clock = 0f;                                    // the rest of the action goes back to the guard
                hold = true;
            }

            if (falling)
            {
                float t = fall.Start + ms * 0.001f;
                if (t < fall.Exit) { now = fall; clock = t; return t; }
                falling = false; hold = true;
            }

            if (v.Action == ActionId.H_RUN || v.Action == ActionId.E_MOVE)
            {
                braking = false;
                bool sharp = Mathf.Abs(turned) > SharpTurn && Mathf.Abs(lagWhole) > SharpTurn;      // out of a dodge the body may look there already
                if (sharp && speedWas > TurnSpeed && turnL.Clip >= 0 && turnR.Clip >= 0) Turn();
                else if ((restarted || sharp) && pace < StartSpeed && start.Clip >= 0) Begin(start);
                float left = dt;
                if (now.Path != null && now.Clip != stop.Clip)
                {
                    left = Shot(dt, Pace(now.Clip == start.Clip ? 1.6f : 1.75f));
                    if (left <= 0f) return clock;
                }
                int g = Gait();
                if (g >= 0) return Run(g, left, dt, 0.5f);
            }
            else if (!hold)
            {
                if (restarted) braking = was == ActionId.H_RUN && pace > StopSpeed && stop.Clip >= 0;
                if (braking)
                {
                    int g = now.Loop ? Gait() : -1;
                    if (g >= 0 && pace > brakeEntry) return Run(g, dt, dt, 0.3f);      // the last stretch of the run, until she is as slow as the clip
                    braking = false;
                    Begin(stop);
                    if (stop.RampTime > 0f) clock += stop.RampTime * Mathf.Clamp01(1f - pace / stop.RampFrom);      // from the instant of the clip that is as slow as she is
                }
                if (now.Path != null && now.Clip == stop.Clip && Shot(dt, 1f) <= 0f) return clock;
            }
            return Cycle(guard, dt);
        }

        /// <summary>
        /// Where the hips go in an action, from the body. FightSim moves her at one speed and as far as the target asks; the clip coils, then leaps.
        /// So the hips keep the shape of the clip over the real distance, and are on the body again at the contact.
        /// </summary>
        Vector3 Reach(float seconds)
        {
            float end = contactMs[(int)shown] > 0f ? contactMs[(int)shown] : actionMs[(int)shown], part = end > 0f ? Mathf.Clamp01(ms / end) : 1f, done = now.Done(seconds), gone = now.Gone(seconds);
            if (part < 1f || went == Vector3.zero) went += moved;
            var way = part > 0.02f ? went / part : Vector3.zero;
            stretch = now.Shape != null && contactMs[(int)shown] <= 0f && part > 0.02f ? Mathf.Clamp(way.magnitude / now.Way.magnitude, 0.5f, 1.5f) : 1f;
            return Vector3.ClampMagnitude(carried * (1f - done) + way * (gone - part) - transform.TransformVector(now.Way) * (gone - done), LongestAhead * 1.5f);
        }

        /// <summary>A dodge may be longer or shorter than its clip: the steps grow with it, so a foot that rests in the clip rests on the floor too.</summary>
        Vector3 Warp(PlantedFoot foot, float seconds)
        {
            if (!strike || stretch == 1f) return Vector3.zero;
            var way = transform.TransformVector(now.Way).normalized;
            return way * (Vector3.Dot(foot.Toe.position - hips.position, way) * (stretch - 1f) * Mathf.Clamp01((seconds - now.Start) / 0.08f));
        }

        /// <summary>
        /// FightSim changes the speed of the body at once. The hips go on for two frames as they went, then a spring brings them to where the new action has them,
        /// always before its contact.
        /// </summary>
        void Carry(bool cut, float step, float dt)
        {
            var target = hips.position; target.y = 0f;
            if (cut) carryFrame = 1;
            if (step > 0f)
            {
                if (carryFrame == 1) { carry = hipsWere + hipsSpeed * dt - target; carrySpeed = Vector3.zero; carryFrame = 2; }
                else if (carryFrame > 1 || carry != Vector3.zero)
                {
                    if (carryFrame == 2) { carrySpeed = hipsSpeed - (target - aimedAt) / dt; carryFrame = 0; }
                    float fade = Mathf.Exp(-CarryRate * dt);
                    var pull = carrySpeed + carry * CarryRate;
                    carry = (carry + pull * dt) * fade; carrySpeed = (carrySpeed - pull * (CarryRate * dt)) * fade;
                }
                carry = Vector3.ClampMagnitude(carry, 0.45f);
                float contact = strike ? contactMs[(int)shown] : 0f;
                if (contact > 0f) carry *= 1f - Mathf.SmoothStep(0f, 1f, (ms / contact - 0.5f) * 2f) ;
                if (carry.sqrMagnitude < 1e-7f && carrySpeed.sqrMagnitude < 1e-4f) carry = carrySpeed = Vector3.zero;
                hipsSpeed = (target + carry - hipsWere) / dt;
            }
            aimedAt = target; hipsWere = target + carry;
        }

        // ---- running: the feet hold the floor, so the clip decides where the hips are and its pace follows the body ----

        Vector3 Forward => Quaternion.AngleAxis(facing, Vector3.up) * Vector3.forward;

        void Begin(in ClipMotion m) { now = m; clock = m.Start; begun = true; }

        /// <summary>Both turns begin facing back and end facing forward. Exactly back, any side is right, so the feet choose.</summary>
        void Turn()
        {
            float rest = Mathf.DeltaAngle(180f, lagWhole);                     // the clip has the half turn in it; the root keeps what is missing or left over
            bool left = turned < 0f;
            if (Mathf.Abs(turned) > 170f) { var root = Quaternion.AngleAxis(facing + rest, Vector3.up); left = Apart(root, turnL.ToeL, turnL.ToeR) < Apart(root, turnR.ToeL, turnR.ToeR); }
            lag = rest;
            Begin(left ? turnL : turnR);
        }

        float Apart(Quaternion root, Vector3 toeL, Vector3 toeR) => (root * toeL - toeSeenL).sqrMagnitude + (root * toeR - toeSeenR).sqrMagnitude;

        /// <summary>Pace that ends the clip when the body of FightSim, still speeding up, gets where the clip ends.</summary>
        float Pace(float most)
        {
            float way = now.Path[now.Path.Length - 1].z - now.Travel(clock).z + Vector3.Dot(ahead, Forward), gain = runStart > 0f ? runSpeed / runStart : 0f, need;
            if (way <= 0f) return most;
            float v = Mathf.Min(pace, runSpeed), ramp = gain > 0f ? (runSpeed * runSpeed - v * v) / (2f * gain) : 0f;
            if (way < ramp) need = (Mathf.Sqrt(v * v + 2f * gain * way) - v) / gain;
            else need = (gain > 0f ? (runSpeed - v) / gain : 0f) + (way - ramp) / runSpeed;
            return Mathf.Clamp((now.Exit - clock) / Mathf.Max(need, 0.001f), 1f, most);
        }

        /// <summary>Start, stop and turn play once, inside the running or idle action. Returns the time left over after the end.</summary>
        float Shot(float dt, float rate)
        {
            float to = Mathf.Min(clock + dt * rate, now.Exit), left = clock + dt * rate >= now.Exit ? dt - (to - clock) / rate : 0f;
            Walk(Quaternion.AngleAxis(facing, Vector3.up) * (now.Travel(to) - now.Travel(clock)), dt > 0f ? 1f - left / dt : 0f);
            bool over = to >= now.Exit;
            clock = to;
            return over ? Mathf.Max(left, 1e-5f) : 0f;
        }

        /// <summary>The hips went this far in the clip while the body did this share of its step.</summary>
        void Walk(Vector3 way, float share) { way.y = 0f; ahead = Vector3.ClampMagnitude(ahead + way - moved * share, LongestAhead); }

        /// <summary>One gait, by distance and not by time. A little more or less than the body, until ahead is gone.</summary>
        float Run(int g, float left, float dt, float least)
        {
            ref readonly var m = ref gaits[g];
            if (!now.Loop || now.Clip != m.Clip)
            {
                bool after = now.Path != null && left < dt;                    // starts and turns end on the first instant of the run
                joined = after;
                clock = after ? 0f : Phase(g);
                now = m;
            }
            if (dt <= 0f) return clock;
            joined |= joinedLeft > 0f; joinedLeft = joined && joinedLeft <= 0f ? 0.2f : joinedLeft - dt;
            float share = left / dt, body = Vector3.Dot(moved, Forward) * share, lead = Vector3.Dot(ahead - slide, Forward);
            float way = body - Mathf.Clamp(lead * Mathf.Min(1f, dt * 8f), -0.3f * Mathf.Max(body, 0f), 0.3f * Mathf.Max(body, 0f)), along = way;
            // the glide: a spring that starts with the speed she loses and brings the hips back over the body
            float fade = Mathf.Exp(-GlideRate * left);
            var pull = slideSpeed + slide * GlideRate;
            var glide = (slide + pull * left) * fade - slide;
            slideSpeed = (slideSpeed - pull * (GlideRate * left)) * fade;
            if (glide.sqrMagnitude > 1e-10f) way = (Forward * way + glide).magnitude;
            float legs = Mathf.Clamp(way, least * m.Speed * left, 1.7f * m.Speed * left);      // held by the other fighter, the legs still run
            blocked = legs > way + 0.005f;
            var rest = ahead - slide + Forward * along - moved * share;
            rest -= (rest - Forward * Vector3.Dot(rest, Forward)) * (1f - Mathf.Exp(-dt * 4f));
            slide += glide;
            ahead = Vector3.ClampMagnitude(rest + slide, LongestAhead);
            clock = (clock + legs / m.Speed) % m.Exit;
            return clock;
        }

        /// <summary>Where in the stride her feet are now.</summary>
        float Phase(int g)
        {
            var root = Quaternion.AngleAxis(facing + lag, Vector3.up);
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < Phases; i++) { float off = Apart(root, strideL[g][i], strideR[g][i]); if (off < least) { least = off; best = i; } }
            return gaits[g].Exit * best / Phases;
        }

        /// <summary>The gait made for the closest speed; the current one keeps a margin, so they never flicker.</summary>
        int Gait()
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < gaits.Length; i++)
            {
                float off = Mathf.Abs(gaits[i].Speed - speed) - (now.Loop && now.Clip == gaits[i].Clip ? 0.4f : 0f);
                if (off < least) { least = off; best = i; }
            }
            return best;
        }

        float Cycle(in ClipMotion m, float dt)
        {
            if (!now.Loop || now.Clip != m.Clip) { now = m; clock = 0f; }
            else clock += dt;
            if (m.Clip >= 0 && clock >= m.Exit) clock %= m.Exit;
            return clock;
        }

        /// <summary>This share of a rotation, also when it is more than half a turn.</summary>
        static Quaternion Part(Quaternion q, float share)
        {
            var v = new Vector3(q.x, q.y, q.z);
            float s = v.magnitude;
            return s < 1e-5f ? Quaternion.identity : Quaternion.AngleAxis(2f * Mathf.Atan2(s, q.w) * Mathf.Rad2Deg * share, v / s);
        }

        /// <summary>Bones the clip does not key go back to a known place, so the corrections of the last frame never add up.</summary>
        void Home()
        {
            for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = homeAt[i]; bones[i].localRotation = homeTurn[i]; }
        }
    }
}
