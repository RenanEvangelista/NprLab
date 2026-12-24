using System;
using System.Collections.Generic;
using System.Linq;
using NprLab.Combat;
using NUnit.Framework;
using UnityEngine;
using static NprLab.Combat.ActionId;

namespace NprLab.Tests
{
    /// <summary>The whole kit: Docs/specs/D1-a3-kit-completo.md. Expected values come from the ficha.</summary>
    public sealed class KitRulesTests
    {
        const int StepMs = 5;

        static int[] Contacts(ActionId a)
        {
            int start = 0;
            var contacts = new List<int>();
            foreach (var r in Ficha.Heroine.Where(r => r["id"] == a.ToString()))
            {
                contacts.Add(start + (int)Ficha.Number(r["contato_ms"]));
                start += (int)(Ficha.Number(r["antecipacao_ms"]) + Ficha.Number(r["ativo_ms"]) + Ficha.Number(r["recuperacao_ms"]));
            }
            return contacts.ToArray();
        }

        static bool IsLight(ActionId a) => a >= H_LIGHT_1 && a <= H_LIGHT_4;

        /// <summary>The button of an action, when she is in another one.</summary>
        static FightInput Press(ActionId to, ActionId from) => new FightInput
        {
            HeavyDown = to == H_HEAVY || to == H_CYCLONE || to == H_SLAM && from != H_AIR_2, LaunchDown = to == H_LAUNCH, CometDown = to == H_COMET, UltDown = to == H_ULT, DodgeDown = to == H_DODGE,
            AttackDown = IsLight(to) || to == H_AIR_1 || to == H_AIR_2 || to == H_SLAM && from == H_AIR_2
        };

        /// <summary>Plays the actions one after the other, each at the first instant it may start.</summary>
        static Bout Play(Bout b, params ActionId[] actions)
        {
            foreach (var a in actions)
            {
                b.Until(() => b.Sim.CanCancel(a)).Step(Press(a, b.Action));
                Assert.That(b.Action, Is.EqualTo(a));
            }
            return b;
        }

        static Bout Full() { var b = Bout.Near(); b.Sim.FillEnergy(); return b; }

        // ---- 1: times ----

        [Test]
        public void K01_Contacts_land_on_time([Values(H_HEAVY, H_CYCLONE, H_COMET, H_LAUNCH, H_AIR_1, H_AIR_2, H_SLAM, H_ULT)] ActionId action)
        {
            var before = action == H_CYCLONE ? new[] { H_LIGHT_1 } : action == H_AIR_1 ? new[] { H_LAUNCH } : action == H_AIR_2 ? new[] { H_LAUNCH, H_AIR_1 } : action == H_SLAM ? new[] { H_LAUNCH, H_AIR_1, H_AIR_2 } : Array.Empty<ActionId>();
            var b = Play(Play(Full(), before), action);
            int from = b.Hits.Count;
            var contacts = Contacts(action);
            b.At(contacts.Last() + StepMs);
            Assert.That(b.HitActionMs.Skip(from), Is.EqualTo(contacts));
        }

        [Test]
        public void K01_Cancels_open_when_the_table_says(
            [Values(H_LIGHT_1, H_LIGHT_2, H_LIGHT_3, H_LIGHT_4, H_HEAVY, H_CYCLONE, H_COMET)] ActionId from, [Values(H_HEAVY, H_CYCLONE, H_LAUNCH, H_COMET, H_ULT, H_DODGE)] ActionId to)
        {
            if (from == to) Assert.Pass("same action");
            int opens = Bout.Opens(from, to), length = Contacts(from).Last() + 100, first = -1;
            for (int t = StepMs; t < length && first < 0; t += StepMs)
            {
                var b = from == H_CYCLONE ? Play(Bout.In(H_LIGHT_1), H_CYCLONE) : from == H_HEAVY || from == H_COMET ? Play(Bout.Far(), from) : Bout.In(from);
                b.Sim.FillEnergy();
                b.At(t).Step(Press(to, from));
                if (b.Action == to) first = t;
            }
            Assert.That(first, opens < 0 || opens >= length ? Is.EqualTo(-1) : Is.EqualTo(Math.Max(opens, StepMs)).Within(StepMs));
        }

        // ---- 3: routes, with commands up to 100 ms early ----

        [Test]
        public void K03_Routes_work_with_early_commands([Values("Martelo", "Moinho", "Cometa", "Mergulho", "Subida", "Tempestade")] string route, [Values(30, 60)] int fps)
        {
            var row = Ficha.Table("rota", "sequência").First(r => r["rota"] == route);
            var actions = Sequence(row["sequência"]);
            var ideal = new List<long>();
            var plan = Full();
            for (int i = 0; i < actions.Length; i++)
            {
                plan.Until(() => plan.Sim.CanCancel(actions[i]));
                ideal.Add(plan.Sim.TimeMs);
                plan.Step(Press(actions[i], plan.Action));
            }
            long zero = ideal[0];
            plan.Until(() => plan.Her.ActionMs > 0 && Enumerable.Range((int)H_LIGHT_1, 4).Any(a => plan.Sim.CanCancel((ActionId)a)));
            Assert.That(plan.Sim.TimeMs - zero, Is.EqualTo((long)Ficha.Number(row["total_ms"])).Within(StepMs * actions.Length), "total_ms");

            var random = new System.Random(3);
            for (int run = 0; run < 20; run++)
            {
                var b = Full();
                var press = ideal.Select((t, i) => i == 0 ? 0 : Math.Max(0, t - zero - (run == 0 ? 0 : run == 1 ? 100 : random.Next(101)))).ToArray();
                int next = 0;
                for (int f = 0; f < 7 * fps; f++)
                {
                    long now = f * 1000000L / fps;
                    var input = new FightInput();
                    if (next < press.Length && press[next] * 1000 <= now) { input = Press(actions[next], next == 0 ? H_IDLE : actions[next - 1]); next++; }
                    b.Sim.Advance((f + 1) * 1000000L / fps - now, input);
                }
                Assert.That(b.Starts.Select(e => e.Action).Where(a => a != H_IDLE), Is.EqualTo(actions), $"run {run}");
                Assert.That((b.Hits.Count, b.Hits.Sum(e => e.Damage)), Is.EqualTo(((int)Ficha.Number(row["acertos"]), (int)Ficha.Number(row["dano"]))), $"run {run}");
            }
        }

        static ActionId[] Sequence(string text) => text.Split(',').Select(p => p.Trim().Replace("leve ", "")).Select(p =>
            p == "pesado" ? H_HEAVY : p == "ciclone" ? H_CYCLONE : p == "cometa" ? H_COMET : p == "lançador" ? H_LAUNCH : p == "aéreo 1" ? H_AIR_1 : p == "aéreo 2" ? H_AIR_2
            : p == "descida" ? H_SLAM : p == "explosão" ? H_ULT : H_LIGHT_1 + (int.Parse(p) - 1)).ToArray();

        // ---- 4: nothing gets stuck ----

        [Test]
        public void K04_Random_commands_never_leave_her_in_the_air_or_without_the_axe()
        {
            int caught = (int)Ficha.Param("comet_apanha"), thrown = (int)Ficha.Number(Ficha.Heroine.First(r => r["id"] == "H_COMET")["antecipacao_ms"]);
            for (int seed = 0; seed < 1000; seed++)
            {
                var random = new System.Random(seed);
                var b = new Bout();
                bool held = false;
                for (int i = 0; i < 1000; i++)
                {
                    if (random.Next(60) == 0) held = !held;
                    int c = random.Next(110);
                    if (c == 20 && random.Next(4) == 0) b.Sim.FillEnergy();
                    b.Step(new FightInput { AttackDown = c < 8, HeavyDown = c == 8 || c == 9, HeavyHeld = held, LaunchDown = c > 9 && c < 13, CometDown = c > 12 && c < 16, DodgeDown = c == 16, UltDown = c == 17 });
                    var her = b.Her;
                    bool away = her.Action == H_COMET && her.ActionMs >= thrown && her.ActionMs < caught;
                    if (her.AxeOut != away || !her.Airborne && her.Position.y != 0f || her.Energy < 0) Assert.Fail($"seed {seed}, step {i}: {her.Action} at {her.ActionMs} ms, axe out {her.AxeOut}, height {her.Position.y}, energy {her.Energy}");
                }
                b.Until(() => b.Action == H_IDLE && !b.Her.Airborne && !b.Him.Airborne && !b.Her.AxeOut);
            }
        }

        // ---- commands ----

        [Test]
        public void Heavy_is_the_cyclone_only_in_the_first_three_strikes()
        {
            foreach (var light in new[] { H_LIGHT_1, H_LIGHT_2, H_LIGHT_3, H_LIGHT_4 })
            {
                var b = Bout.In(light).At(Bout.Opens(light, light == H_LIGHT_4 ? H_HEAVY : H_CYCLONE) - 50).Step(new FightInput { HeavyDown = true });
                b.Until(() => b.Action != light);
                Assert.That(b.Action, Is.EqualTo(light == H_LIGHT_4 ? H_HEAVY : H_CYCLONE), light.ToString());
            }
            Assert.That(Bout.Far().Step(new FightInput { HeavyDown = true }).Action, Is.EqualTo(H_HEAVY));
        }

        [Test]
        public void Ultimate_needs_all_the_energy()
        {
            var b = Bout.Near();
            var refused = new List<ActionId>();
            b.Sim.CommandRefused += e => refused.Add(e.Action);
            b.Step(new FightInput { UltDown = true });
            Assert.That((b.Action, refused.Single()), Is.EqualTo((H_IDLE, H_ULT)));
            b.Sim.FillEnergy();
            b.Step(new FightInput { UltDown = true });
            Assert.That((b.Action, b.Her.Energy), Is.EqualTo((H_ULT, 0)));
        }

        // ---- cooldowns ----

        [Test]
        public void Cooldown_counts_from_the_contact_in_fight_time([Values(H_LAUNCH, H_COMET)] ActionId skill)
        {
            int full = (int)Ficha.Param(skill == H_LAUNCH ? "recarga_launch" : "recarga_comet"), buffer = (int)Ficha.Param("buffer"), contact = Contacts(skill)[0];
            var b = Play(Bout.Near(), skill);
            b.At(contact - StepMs);
            Assert.That(b.Sim.CooldownMs(skill), Is.Zero, "before the contact");
            b.Step();
            Assert.That(b.Sim.CooldownMs(skill), Is.EqualTo(full));
            long from = b.Sim.TimeMs;
            int refused = 0;
            b.Sim.CommandRefused += e => refused++;
            b.Until(() => b.Sim.TimeMs - from >= full - buffer - StepMs).Step(Press(skill, b.Action));
            Assert.That((refused, b.Action), Is.EqualTo((1, H_IDLE)), "too early: refused");
            b.Step(Press(skill, b.Action));
            Assert.That(refused, Is.EqualTo(1), "within the buffer: it waits");
            b.Until(() => b.Action == skill);
            Assert.That(b.Starts.Last().TimeMs - from, Is.EqualTo(full).Within(StepMs));
        }

        [Test]
        public void A_skill_cut_before_the_contact_costs_nothing([Values(H_LAUNCH, H_COMET)] ActionId skill)
        {
            var b = Play(Bout.Near(), skill).At(Contacts(skill)[0] - 2 * StepMs).Step(Bout.Dodge);
            Assert.That((b.Action, b.Sim.CooldownMs(skill)), Is.EqualTo((H_DODGE, 0)));
        }

        // ---- comet ----

        [TestCase(300, 1)]
        [TestCase(500, 2)]
        public void A_dodge_brings_the_axe_back_at_once(int atMs, int hits)
        {
            var b = Play(Bout.Near(), H_COMET).At(atMs);
            Assert.That(b.Her.AxeOut);
            b.Step(Bout.Dodge);
            Assert.That((b.Action, b.Her.AxeOut), Is.EqualTo((H_DODGE, false)));
            for (int i = 0; i < 200; i++) b.Step();
            Assert.That(b.Hits, Has.Count.EqualTo(hits), "the missing contacts are lost");
        }

        // ---- combo memory ----

        [TestCase(H_LIGHT_3, H_LIGHT_1, H_LIGHT_2, H_COMET)]
        [TestCase(H_LIGHT_3, H_LIGHT_1, H_LIGHT_2, H_LAUNCH, H_AIR_1, H_AIR_2, H_SLAM)]
        [TestCase(H_LIGHT_4, H_LIGHT_1, H_CYCLONE)]
        [TestCase(H_LIGHT_4, H_LIGHT_1, H_CYCLONE, H_COMET)]
        [TestCase(H_LIGHT_1, H_COMET)]
        [TestCase(H_LIGHT_1, H_LIGHT_1, H_LIGHT_2, H_ULT)]
        public void The_combo_goes_on_after_a_skill(object next, params object[] actions)
        {
            var b = Play(Full(), actions.Cast<ActionId>().ToArray());
            var last = b.Action;
            b.Until(() => b.Action != last).Step().Step(Bout.Attack);
            Assert.That(b.Action, Is.EqualTo((ActionId)next));
        }
    }
}
