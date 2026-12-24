using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Shows a fighter with whole clips baked on a mixamorig skeleton, a new pose every frame. It owns no rules: the time comes from ActionMs, so hitstop holds the pose.
    /// On top of the clip: the pose on screen flows into the next motion, planted feet stay on the floor and the left hand stays on the handle.
    /// Lives on the model, which must be a child of the body the FightDirector moves. No allocation after Bind.
    /// </summary>
    [RequireComponent(typeof(ClipPlayer))]
    public sealed class ClipFighter : MonoBehaviour, IFightPresenter
    {
        public FighterId id;
        [Tooltip("clipes.json: which clip each action plays and where its contact is.")] public TextAsset table;
        [Tooltip("The bone that carries the weapon; its Y axis is the handle.")] public Transform weapon;

        const string Rig = "mixamorig:";
        const float SimStepMs = 5f, TurnRate = 14f, StrikeTurnRate = 26f, ExitMs = 220f, StopSpeed = 2f, SharpTurn = 100f;

        ClipPlayer player;
        IFightView fight;
        Transform hips, leftHand, leftKnuckle, leftArm, leftForeArm;
        Transform[] bones;
        Vector3[] homeAt;
        Quaternion[] homeTurn;
        PoseInertia inertia;
        PlantedFoot footL, footR;

        ClipMotion[] actions, gaits;
        readonly float[] contactMs = new float[FightData.ActionCount];
        ClipMotion guard, start, stop, turnL, turnR, now;

        int started, shownStart = -1;
        ActionId shown;
        bool strike, hold;
        float ms, clock, speed, facing, lag, handHold, turned;
        Vector3 place;
        bool placed;

        /// <summary>Goes up by one at each new pose; for tests and captures.</summary>
        public int DrawingCount { get; private set; }
        public bool ShowsContact { get; private set; }

        /// <summary>For tests: seconds of the clip on screen, the left palm to the handle in metres, and the feet that hold the floor.</summary>
        public float ClipSeconds { get; private set; }
        public float PalmGap { get { var p = Quaternion.Inverse(weapon.rotation) * (leftKnuckle.position - weapon.position); return new Vector2(p.x, p.z).magnitude; } }
        public bool Holds(bool left) => (left ? footL : footR).Holds;
        public Vector3 ToeAt(bool left) => (left ? footL : footR).Toe.position;

        // ---- setup ----

        public void Bind(IFightView view)
        {
            if (transform.parent == null) throw new InvalidOperationException($"{name}: the model must be a child of the body that FightDirector moves");
            player = GetComponent<ClipPlayer>();
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
            if (bones == null) Learn();

            var data = ((FightSim)view).Data;                                  // contact times have one source: fight.json
            actions = new ClipMotion[FightData.ActionCount];
            for (int i = 0; i < actions.Length; i++)
            {
                actions[i].Clip = -1;
                var lines = data.Action((ActionId)i, 1).Lines;
                contactMs[i] = lines.Length > 0 && lines[0].ContactUs > 0 ? lines[0].ContactUs / 1000f : -1f;
            }
            guard.Clip = start.Clip = stop.Clip = turnL.Clip = turnR.Clip = -1;
            gaits = Array.Empty<ClipMotion>();
            foreach (var row in ClipTable.FromJson(table.text).linhas)
            {
                bool loop = row.acao == "guarda" || row.acao == "corrida";
                var m = Read(row, loop);
                if (m.Clip < 0) continue;
                switch (row.acao)
                {
                    case "guarda": guard = m; break;
                    case "corrida": Array.Resize(ref gaits, gaits.Length + 1); gaits[gaits.Length - 1] = m; break;
                    case "arrancada": start = m; break;
                    case "freada": stop = m; break;
                    case "curva_e": turnL = m; break;
                    case "curva_d": turnR = m; break;
                    default:
                        if (Enum.TryParse<ActionId>(row.acao, out var a)) actions[(int)a] = m;
                        else Debug.LogWarning($"NPR Lab: clipes.json has an unknown action {row.acao}");
                        break;
                }
            }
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
            m.Loop = loop; m.Speed = row.velocidade; m.Enter = row.entrada_ms * 0.001f;
            m.Start = loop ? 0f : Mathf.Min(row.inicio_ms * 0.001f, length); m.Contact = row.contato_ms < 0 ? -1f : Mathf.Clamp(row.contato_ms * 0.001f, m.Start + 0.001f, length);
            m.Exit = loop || row.saida_ms < 0 ? length : Mathf.Clamp(row.saida_ms * 0.001f, Mathf.Max(m.Start, m.Contact) + 0.001f, length);
            m.WayEnd = loop ? length : m.Contact > 0f ? m.Contact : m.Exit;
            m.From = HipsOnFloor(m.Clip, m.Start); m.Way = HipsOnFloor(m.Clip, loop ? length - 1e-4f : m.WayEnd) - m.From;
            return m;
        }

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
        void OnStarted(CombatEvent e) { if (e.Source == id) started++; }

        void Forget()
        {
            inertia.Forget(); footL.Forget(); footR.Forget();
            placed = false; lag = speed = 0f; clock = 0f; now = guard; strike = false; shown = ActionId.H_IDLE; shownStart = -1;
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
            float seconds = Choose(v, step, restarted);
            bool changed = restarted && strike || now.Clip != before.Clip || now.Start != before.Start || now.Loop != before.Loop;
            if (changed) inertia.Start(now.Loop && before.Contact > 0f ? Mathf.Max(now.Enter, ExitMs * 0.001f) : now.Enter);

            Home();
            ClipSeconds = seconds;
            if (now.Clip >= 0) player.Pose(now.Clip, seconds);
            Vector3 toeL = transform.InverseTransformPoint(footL.Toe.position), toeR = transform.InverseTransformPoint(footR.Toe.position);         // before the travel comes out
            if (now.Clip >= 0) hips.position -= transform.TransformVector(now.Travel(seconds));

            // where the left hand is on the handle in the clip
            var toWeapon = Quaternion.Inverse(weapon.rotation);
            Vector3 grip = toWeapon * (leftHand.position - weapon.position), knuckle = toWeapon * (leftKnuckle.position - weapon.position);
            var gripTurn = toWeapon * leftHand.rotation;
            bool holds = new Vector2(knuckle.x, knuckle.z).magnitude < 0.09f;

            inertia.Apply(step);
            transform.localRotation = Quaternion.AngleAxis(lag, Vector3.up);

            bool free = now.Loop && speed > 1.5f;                              // running feet follow the clip, whose speed already matches the floor
            float floor = transform.position.y;
            footL.Plant(toeL, seconds, step, changed, free, floor, !footR.Stepping);
            footR.Plant(toeR, seconds, step, changed, free, floor, !footL.Stepping);

            handHold = Mathf.MoveTowards(handHold, holds ? 1f : 0f, step / 0.08f);
            if (handHold > 0f)
            {
                Vector3 goal = weapon.position + weapon.rotation * grip;
                var goalTurn = weapon.rotation * gripTurn;
                goalTurn = Quaternion.Slerp(leftHand.rotation, goalTurn, handHold);
                TwoBones.Reach(leftArm, leftForeArm, leftHand, Vector3.Lerp(leftHand.position, goal, handHold), transform.right);
                leftHand.rotation = goalTurn;
            }
            inertia.Record(step);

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
            lag = Mathf.DeltaAngle(0f, lag - turned);
            if (!v.InHitstop) lag *= Mathf.Exp(-dt * (contactMs[(int)v.Action] > 0f ? StrikeTurnRate : TurnRate));
            if (dt <= 0f) return;
            speed = Mathf.Lerp(speed, (v.Position - place).magnitude / dt, 1f - Mathf.Exp(-dt * 20f));
            place = v.Position;
        }

        /// <summary>Picks the motion of this frame and returns the seconds of its clip.</summary>
        float Choose(in FighterView v, float dt, bool restarted)
        {
            var was = shown;
            shown = v.Action;
            if (restarted) { strike = actions[(int)v.Action].Clip >= 0; hold = false; }
            if (strike)
            {
                ref readonly var a = ref actions[(int)v.Action];
                float t = a.At(ms, contactMs[(int)v.Action]);
                if (t < a.Exit) { now = a; clock = t; return t; }
                strike = false; clock = 0f;                                    // the rest of the action goes back to the guard
                hold = true;
            }

            if (v.Action == ActionId.H_RUN || v.Action == ActionId.E_MOVE)
            {
                if (restarted && start.Clip >= 0) { now = start; clock = start.Start; return clock; }
                if (Mathf.Abs(turned) > SharpTurn && !restarted)
                {
                    var turn = turned < 0f ? turnL : turnR;                    // the clip begins facing back and ends facing forward
                    if (turn.Clip >= 0) { now = turn; clock = turn.Start; lag = 0f; return clock; }
                }
                if (OneShot(dt)) return clock;
                int g = Gait();
                if (g >= 0) return Cycle(gaits[g], dt * Mathf.Clamp(speed / Mathf.Max(gaits[g].Speed, 0.1f), 0.5f, 1.6f));
            }
            else if (!hold)
            {
                if (restarted && was == ActionId.H_RUN && speed > StopSpeed && stop.Clip >= 0) { now = stop; clock = stop.Start; return clock; }
                if (OneShot(dt)) return clock;
            }
            return Cycle(guard, dt);
        }

        /// <summary>Start, stop and turn play once, inside the running or idle action.</summary>
        bool OneShot(float dt)
        {
            if (now.Loop || now.Contact > 0f || now.Clip < 0) return false;
            if (now.Clip != start.Clip && now.Clip != stop.Clip && now.Clip != turnL.Clip && now.Clip != turnR.Clip) return false;
            clock += dt;
            return clock < now.Exit;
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

        /// <summary>Bones the clip does not key go back to a known place, so the corrections of the last frame never add up.</summary>
        void Home()
        {
            for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = homeAt[i]; bones[i].localRotation = homeTurn[i]; }
        }
    }
}
