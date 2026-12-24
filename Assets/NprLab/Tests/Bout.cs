using System;
using System.Collections.Generic;
using System.IO;
using NprLab.Combat;
using UnityEngine;

namespace NprLab.Tests
{
    /// <summary>One fight against the practice target, driven step by step through the public interface only.</summary>
    sealed class Bout
    {
        public static readonly FightInput Attack = new FightInput { AttackDown = true }, Dodge = new FightInput { DodgeDown = true }, Nothing = default;
        public static readonly Vector3 Away = Vector3.right;                    // he starts on the -x side

        static FightData data;
        public static FightData Data => data ??= FightData.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "NprLab/Data/Combat/fight.json")));

        public readonly FightSim Sim = new FightSim(Data, new TargetBrain(Data), 1) { EnemyCanDie = false };
        public readonly List<CombatEvent> Starts = new List<CombatEvent>(), Hits = new List<CombatEvent>();
        /// <summary>Her ActionMs at each hit, same order as Hits.</summary>
        public readonly List<int> HitActionMs = new List<int>();

        public Bout()
        {
            Sim.ActionStarted += e => { if (e.Source == FighterId.Heroine) Starts.Add(e); };
            Sim.HitLanded += e => { Hits.Add(e); HitActionMs.Add(Her.ActionMs); };
        }

        public FighterView Her => Sim.Get(FighterId.Heroine);
        public FighterView Him => Sim.Get(FighterId.Enemy);
        public float Distance => Vector3.Distance(Her.Position, Him.Position);
        public ActionId Action => Her.Action;

        public Bout Step(FightInput input = default) { Sim.Step(input); return this; }

        public Bout Until(Func<bool> done, FightInput input = default)
        {
            for (int i = 0; i < 4000; i++) { if (done()) return this; Sim.Step(input); }
            throw new TimeoutException($"20 s without reaching the state; she is in {Action} at {Her.ActionMs} ms, {Distance:0.00} m away");
        }

        /// <summary>Waits inside the current action until this time of her clock, with any hitstop over.</summary>
        public Bout At(int actionMs, FightInput input = default)
        {
            var action = Action; int count = Starts.Count;
            return Until(() =>
            {
                if (Starts.Count != count) throw new InvalidOperationException($"{action} was left before {actionMs} ms");
                return Her.ActionMs >= actionMs && !Her.InHitstop;
            }, input);
        }

        /// <summary>At the far border, beyond the reach of the approach: nothing lands and no hitstop appears.</summary>
        public static Bout Far()
        {
            var b = new Bout();
            b.Until(() => b.Her.Position.x >= 5.999f, Run(Away)).Step();
            return b.Forget();
        }

        /// <summary>Standing close to him.</summary>
        public static Bout Near()
        {
            var b = new Bout();
            b.Until(() => b.Distance < Ficha.Param("parada_distancia") + 0.1f, Run(-Away)).Step();
            return b.Forget();
        }

        /// <summary>Far away and just inside an action of the slice, reached by pressing each strike late, when any row would allow it.</summary>
        public static Bout In(ActionId action, bool near = false)
        {
            var b = near ? Near() : Far();
            if (action == ActionId.H_IDLE) return b;
            if (action == ActionId.H_RUN) return b.Step(Run(Away)).Forget();
            if (action == ActionId.H_DODGE) return b.Step(Dodge).Forget();
            for (var a = ActionId.H_LIGHT_1; a <= action; a++)
            {
                if (a > ActionId.H_LIGHT_1) b.At(Opens(a - 1, a));
                b.Step(Attack);
                if (b.Action != a) throw new InvalidOperationException($"expected {a}, she is in {b.Action}");
            }
            return b.Forget();
        }

        /// <summary>a_partir_ms of table 2, or -1.</summary>
        public static int Opens(ActionId from, ActionId to)
        {
            cancels ??= ReadCancels();
            return cancels.TryGetValue((from.ToString(), to.ToString()), out int ms) ? ms : -1;
        }
        static Dictionary<(string, string), int> cancels;
        static Dictionary<(string, string), int> ReadCancels()
        {
            var d = new Dictionary<(string, string), int>();
            foreach (var r in Ficha.Cancels) d.Add((r["id_origem"], r["id_destino"]), (int)Ficha.Number(r["a_partir_ms"]));
            return d;
        }

        public static FightInput Run(Vector3 direction) => new FightInput { Move = direction };

        Bout Forget() { Starts.Clear(); Hits.Clear(); HitActionMs.Clear(); return this; }
    }
}
