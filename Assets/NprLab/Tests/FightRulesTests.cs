using System;
using System.Collections.Generic;
using System.Linq;
using NprLab.Combat;
using NUnit.Framework;
using UnityEngine;
using static NprLab.Combat.ActionId;

namespace NprLab.Tests
{
    /// <summary>Criteria of Docs/specs/D1-a-nucleo.md, with the amendment of 24/12/2026. The number in each name is the criterion.</summary>
    public sealed class FightRulesTests
    {
        const int StepMs = 5;                                                  // tolerance of the spec: one simulation step

        static bool IsLight(ActionId a) => a >= H_LIGHT_1 && a <= H_LIGHT_4;
        static ActionId After(ActionId light) => light == H_LIGHT_4 ? H_LIGHT_1 : light + 1;
        static int Contact(ActionId light) => (int)Row(light, "contato_ms");
        /// <summary>A cell of the first row of an action.</summary>
        static float Row(ActionId a, string column) => Ficha.Number(Ficha.Heroine.First(r => r["id"] == a.ToString())[column]);
        static int Duration(ActionId a) => Ficha.Heroine.Where(r => r["id"] == a.ToString())
            .Sum(r => Math.Max(0, (int)Ficha.Number(r["antecipacao_ms"])) + Math.Max(0, (int)Ficha.Number(r["ativo_ms"])) + (int)Ficha.Number(r["recuperacao_ms"]));

        // ---- 1: cancels ----

        /// <summary>Gives the command at every step of the origin, each time in a new fight, and compares what starts with table 2.</summary>
        [Test]
        public void C01_Cancels_open_when_the_table_says(
            [Values(H_IDLE, H_RUN, H_LIGHT_1, H_LIGHT_2, H_LIGHT_3, H_LIGHT_4, H_DODGE)] ActionId from, [Values("attack", "dodge", "run", "stop")] string command)
        {
            if (command == "run" && from == H_RUN || command == "stop" && from == H_IDLE) Assert.Pass("same action");
            var to = command == "dodge" ? H_DODGE : command == "run" ? H_RUN : command == "stop" ? H_IDLE : IsLight(from) ? After(from) : H_LIGHT_1;
            var press = command == "dodge" ? Bout.Dodge : command == "run" ? Bout.Run(Bout.Away) : command == "stop" ? Bout.Nothing : Bout.Attack;
            var stay = from == H_RUN ? Bout.Run(Bout.Away) : Bout.Nothing;
            int length = from == H_IDLE || from == H_RUN ? 100 : Duration(from), opens = Bout.Opens(from, to), first = -1, closedAgain = -1;

            for (int t = StepMs; t < length; t += StepMs)
            {
                var b = Bout.In(from).At(t, stay);
                int before = b.Starts.Count;
                b.Step(press);
                if (b.Starts.Count == before) { if (first >= 0) closedAgain = t; continue; }
                Assert.That(b.Action, Is.EqualTo(to), $"{command} at {t} ms of {from}");
                if (first < 0) first = t;
            }
            if (opens < 0) { Assert.That(first, Is.EqualTo(-1), $"{from} to {to} is not in the table"); return; }
            Assert.That(first, Is.EqualTo(Math.Max(opens, StepMs)).Within(StepMs), $"{from} to {to}");
            Assert.That(closedAgain, Is.EqualTo(-1), $"{from} to {to} closed again");
        }

        // ---- 2: contacts ----

        [TestCase(H_LIGHT_1, 170)]
        [TestCase(H_LIGHT_2, 110)]
        [TestCase(H_LIGHT_3, 160, 320)]
        [TestCase(H_LIGHT_4, 450, 500)]
        public void C02_Contacts_land_on_time(ActionId light, params int[] expected)
        {
            var hitstops = Ficha.Heroine.Where(r => r["id"] == light.ToString()).Select(r => (int)Ficha.Number(r["hitstop_ms"])).ToArray();
            var b = Bout.In(light, near: true);
            b.At(Duration(light) - StepMs);
            Assert.That(b.HitActionMs, Has.Count.EqualTo(expected.Length), string.Join(" ", b.HitActionMs));
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(b.HitActionMs[i], Is.EqualTo(expected[i]).Within(StepMs), $"hit {i + 1}");
                Assert.That(b.Hits[i].HitstopMs, Is.EqualTo(hitstops[i]), $"hitstop of hit {i + 1}");
            }
        }

        // ---- 3: buffer and priority ----

        static bool Follows(Bout b, ActionId next, int openMs)
        {
            int before = b.Starts.Count;
            for (int i = 0; i < 200 && b.Starts.Count == before && b.Her.ActionMs <= openMs; i++) b.Step();
            return b.Starts.Count > before && b.Action == next;
        }

        [TestCase(H_LIGHT_1, 200)]
        [TestCase(H_LIGHT_2, 200)]
        [TestCase(H_LIGHT_3, 200)]
        [TestCase(H_LIGHT_4, 350)]                                              // buffer_light_4
        public void C03_Buffer_keeps_an_attack_for(ActionId from, int limitMs)
        {
            Assert.That(limitMs, Is.EqualTo((int)Ficha.Param(from == H_LIGHT_4 ? "buffer_light_4" : "buffer")), "the test and the ficha disagree");
            int open = Bout.Opens(from, After(from));
            foreach (bool near in new[] { false, true })                       // near him, the hitstop falls inside the wait and must not count
            {
                if (near && open - limitMs - StepMs >= Contact(from)) continue;
                Assert.That(Follows(Bout.In(from, near).At(open - limitMs).Step(Bout.Attack), After(from), open), $"press {limitMs} ms before, near {near}");
                Assert.That(Follows(Bout.In(from, near).At(open - limitMs - StepMs).Step(Bout.Attack), After(from), open), Is.False, $"press {limitMs + StepMs} ms before, near {near}");
            }
        }

        [Test]
        public void C03_Buffer_waits_during_the_hitstop()
        {
            int buffer = (int)Ficha.Param("buffer"), hitstop = (int)Row(H_LIGHT_1, "hitstop_ms");
            var b = Bout.In(H_LIGHT_1, near: true).At(Bout.Opens(H_LIGHT_1, H_LIGHT_2) - buffer);
            long pressed = b.Sim.TimeMs;
            b.Step(Bout.Attack).Until(() => b.Action != H_LIGHT_1);
            Assert.That(b.Action, Is.EqualTo(H_LIGHT_2));
            Assert.That(b.Starts.Last().TimeMs - pressed, Is.EqualTo(buffer + hitstop).Within(StepMs), "the buffer on her clock plus the hitstop");
        }

        [Test]
        public void C03_Buffer_keeps_only_the_last_command()
        {
            var b = Bout.In(H_DODGE).At(150).Step(Bout.Attack).At(160).Step(Bout.Dodge);
            b.Until(() => b.Starts.Count > 0);
            Assert.That((b.Starts[0].Action, b.Starts.Count), Is.EqualTo((H_DODGE, 1)), "attack, then dodge");

            b = Bout.In(H_DODGE).At(160).Step(Bout.Dodge).At(170).Step(Bout.Attack);
            b.Until(() => b.Starts.Count > 0);
            Assert.That(b.Starts[0].Action, Is.EqualTo(H_LIGHT_1), "dodge, then attack");
            b.At(350);
            Assert.That(b.Starts, Has.Count.EqualTo(1), "the dodge was replaced");
        }

        [Test]
        public void C03_Dodge_beats_an_attack_of_the_same_step([Values(H_IDLE, H_RUN, H_LIGHT_1, H_LIGHT_4)] ActionId from)
        {
            var b = Bout.In(from).At(StepMs);
            b.Step(new FightInput { AttackDown = true, DodgeDown = true });
            Assert.That(b.Action, Is.EqualTo(H_DODGE));
            b.Until(() => b.Action != H_DODGE);
            Assert.That(b.Action, Is.EqualTo(H_IDLE), "the attack is dropped, not buffered");
        }

        // ---- 4: invulnerability ----

        [Test]
        public void C04_Dodge_is_invulnerable_for_250_ms([Values(0f, 90f, 180f, 270f)] float direction)
        {
            var b = Bout.Near();
            Assert.That(b.Her.Invulnerable, Is.False, "before");
            b.Step(new FightInput { DodgeDown = true, Move = Quaternion.Euler(0f, direction, 0f) * Vector3.forward });
            int last = -1;
            for (; b.Action == H_DODGE; b.Step())
            {
                Assert.That(b.Her.Invulnerable, Is.EqualTo(b.Her.ActionMs < 250), $"at {b.Her.ActionMs} ms");
                if (b.Her.Invulnerable) last = b.Her.ActionMs;
            }
            Assert.That(last + StepMs, Is.EqualTo(250));
            Assert.That(b.Her.Invulnerable, Is.False, "after");
        }

        [Test]
        public void C04_Nothing_else_in_the_slice_is_invulnerable([Values(H_IDLE, H_RUN, H_LIGHT_1, H_LIGHT_2, H_LIGHT_3, H_LIGHT_4)] ActionId action)
        {
            var b = Bout.In(action, near: action != H_RUN);
            for (int i = 0; i < 60; i++, b.Step()) Assert.That(b.Her.Invulnerable, Is.False, $"{b.Action} at {b.Her.ActionMs} ms");
        }

        // ---- dodge: never ends inside him ----

        [Test]
        public void Dodge_ends_outside_of_him([Values(1.7f, 2f, 2.3f, 2.6f, 3f, 3.4f, 4f)] float distance, [Values(0f, 15f, 30f, -30f, 90f, 180f)] float degrees)
        {
            float stop = Ficha.Param("parada_distancia"), usual = Row(H_DODGE, "avanco_m");
            var b = new Bout();
            if (distance < b.Distance) b.Until(() => b.Distance <= distance, Bout.Run(-Bout.Away));
            Vector3 from = b.Her.Position, his = b.Him.Position;
            var way = Quaternion.Euler(0f, degrees, 0f) * (his - from).normalized;
            b.Step(new FightInput { DodgeDown = true, Move = way });
            Assert.That(b.Action, Is.EqualTo(H_DODGE));
            b.Until(() => b.Her.ActionMs >= Duration(H_DODGE));
            var end = b.Her.Position;
            float length = Vector3.Distance(from, end);
            Assert.That(b.Distance, Is.GreaterThan(stop - 0.001f), "where it ends");
            Assert.That(length, Is.InRange(usual - 1.02f, usual + 1.02f), "length");
            if (Vector3.Distance(from + way * usual, his) > stop + 0.01f)
                Assert.That(Vector3.Distance(end, from + way * usual), Is.LessThan(0.001f), "nothing in the way: the dodge of the table");
            for (int i = 0; i < 100; i++) b.Step();
            Assert.That(Vector3.Distance(b.Her.Position, end), Is.LessThan(0.001f), "nothing moves her afterwards");
            Assert.That(Vector3.Distance(b.Him.Position, his), Is.LessThan(0.001f), "nor him");
        }

        // ---- 6: same fight at any frame rate ----

        [Test]
        public void C06_Same_seed_and_commands_give_the_same_fight([Values(1, 2, 3, 4, 5, 6, 7, 8)] int seed)
        {
            var at30 = Play(seed, 30);
            Assert.That(Play(seed, 30), Is.EqualTo(at30), "30 FPS twice");
            Assert.That(Play(seed, 60), Is.EqualTo(at30), "30 and 60 FPS");
            foreach (var a in new[] { "H_RUN", "H_DODGE", "H_LIGHT_1", "H_LIGHT_2", "H_LIGHT_3", "H_LIGHT_4", "reset" })
                Assert.That(at30.Any(l => l.Contains(a)), $"the fight never reached {a}");
            Assert.That(at30.Any(l => l.StartsWith("start Enemy") && !l.Contains("E_IDLE") && !l.Contains("E_HIT") && !l.Contains("E_MOVE")), Is.False, "the target attacked");
        }

        /// <summary>120 s with commands that change 30 times per second, whatever the frame rate.</summary>
        static List<string> Play(int seed, int fps)
        {
            var sim = new FightSim(Bout.Data, new TargetBrain(Bout.Data), seed) { EnemyCanDie = false };
            var log = new List<string>();
            Action<CombatEvent> Log(string kind) => e => log.Add($"{kind} {e.Source} {e.Target} {e.Action} {e.Hit} {e.Damage} {e.HitstopMs} {e.TimeMs} {e.Point.x:R} {e.Point.y:R} {e.Point.z:R}");
            sim.ActionStarted += Log("start"); sim.HitLanded += Log("hit"); sim.Died += Log("died"); sim.FightReset += Log("reset");
            var random = new System.Random(seed);
            var move = Vector3.zero;
            for (int f = 0; f < 120 * fps; f++)
            {
                var input = new FightInput();
                if (f % (fps / 30) == 0)
                {
                    if (random.Next(10) == 0) move = random.Next(3) == 0 ? Vector3.zero : Quaternion.Euler(0f, random.Next(360), 0f) * Vector3.forward;
                    input.AttackDown = random.Next(6) == 0; input.DodgeDown = random.Next(40) == 0; input.RestartDown = random.Next(900) == 0 || f == 60 * fps;
                }
                input.Move = move;
                sim.Advance((f + 1) * 1000000L / fps - f * 1000000L / fps, input);
            }
            return log;
        }

        // ---- 14: combo memory ----

        /// <summary>Leaves a light attack at this time by dodging, and attacks as soon as the dodge allows.</summary>
        static ActionId StrikeAfterDodge(ActionId light, int cutMs)
        {
            var b = Bout.In(light).At(cutMs).Step(Bout.Dodge).At(Bout.Opens(H_DODGE, H_LIGHT_1)).Step(Bout.Attack);
            return b.Action;
        }

        [Test]
        public void C14_A_dodge_keeps_the_next_strike([Values(H_LIGHT_1, H_LIGHT_2, H_LIGHT_3, H_LIGHT_4)] ActionId light)
        {
            int contact = Contact(light);
            Assert.That(StrikeAfterDodge(light, contact - StepMs), Is.EqualTo(light), "cut before the contact: the same strike");
            Assert.That(StrikeAfterDodge(light, contact), Is.EqualTo(After(light)), "cut on the contact");
            Assert.That(StrikeAfterDodge(light, contact + 50), Is.EqualTo(After(light)), "cut after the contact");
        }

        [Test]
        public void C14_Memory_ends_at_700_ms([Values(H_LIGHT_1, H_LIGHT_2, H_LIGHT_3)] ActionId light, [Values("run", "stop", "dodge")] string way)
        {
            Assert.That(Ficha.Param("combo_memoria"), Is.EqualTo(700f), "the test and the ficha disagree");
            Assert.That(Strike(695), Is.EqualTo(After(light)), "695 ms");
            Assert.That(Strike(700), Is.EqualTo(H_LIGHT_1), "700 ms");

            ActionId Strike(int waitMs)
            {
                var hold = way == "run" ? Bout.Run(Bout.Away) : Bout.Nothing;
                var b = Bout.In(light);
                if (way == "dodge") b.At(Contact(light)).Step(Bout.Dodge); else b.Until(() => !IsLight(b.Action), hold);
                long left = b.Starts[0].TimeMs;
                b.Until(() => b.Sim.TimeMs - left >= waitMs, hold);
                b.Step(new FightInput { AttackDown = true, Move = hold.Move });
                Assert.That(b.Starts.Last().TimeMs - left, Is.EqualTo(waitMs), "the strike starts at once");
                return b.Action;
            }
        }

        [Test]
        public void C14_Two_dodges_fit_and_do_not_restart_the_count()
        {
            var b = Bout.In(H_LIGHT_2).At(200).Step(Bout.Dodge).At(300).Step(Bout.Dodge).At(200).Step(Bout.Attack);
            Assert.That(b.Action, Is.EqualTo(H_LIGHT_3), "500 ms after leaving the strike");
            b = Bout.In(H_LIGHT_2).At(200).Step(Bout.Dodge).At(300).Step(Bout.Dodge).At(395).Step().Step(Bout.Attack);
            Assert.That(b.Action, Is.EqualTo(H_LIGHT_1), "700 ms after leaving it");
        }

        [Test]
        public void C14_A_restart_clears_the_memory()
        {
            var b = Bout.In(H_LIGHT_2).At(200).Step(Bout.Dodge).Step(new FightInput { RestartDown = true }).Step(Bout.Attack);
            Assert.That(b.Action, Is.EqualTo(H_LIGHT_1));
        }

        // ---- 15: the whole combo ----

        [Test]
        public void C15_Fastest_combo_is_6_hits_58_damage_2065_ms([Values(true, false)] bool near)
        {
            const int hits = 6, damage = 58, totalMs = 2065;
            var row = Ficha.Table("rota", "sequência").First(r => r["rota"] == "Base");
            Assert.That((Ficha.Number(row["acertos"]), Ficha.Number(row["dano"]), Ficha.Number(row["total_ms"])), Is.EqualTo(((float)hits, (float)damage, (float)totalMs)), "the test and the ficha disagree");
            var b = near ? Bout.Near() : new Bout();                           // 4 m: the start of the fight
            b.Until(() => b.Starts.Count(e => IsLight(e.Action)) == 5, Bout.Attack);      // pressed at every step, so each cancel is taken at once
            var strikes = b.Starts.Where(e => IsLight(e.Action)).ToArray();
            Assert.That(strikes.Select(e => e.Action), Is.EqualTo(new[] { H_LIGHT_1, H_LIGHT_2, H_LIGHT_3, H_LIGHT_4, H_LIGHT_1 }));
            Assert.That(b.Hits, Has.Count.EqualTo(hits));
            Assert.That(b.Hits.Sum(e => e.Damage), Is.EqualTo(damage));
            Assert.That(strikes[4].TimeMs - strikes[0].TimeMs, Is.EqualTo(totalMs).Within(10));
        }

        // ---- approach to the target ----

        /// <summary>The worst case of the ficha: she runs straight away between the clicks. Rows come from its table.</summary>
        [Test]
        public void Approach_reaches_him_when_she_runs_away([Values(400, 700, 1000)] int clickMs)
        {
            var rows = Ficha.Table("clique_a_cada_ms", "golpe").Where(r => r["clique_a_cada_ms"] == clickMs.ToString()).ToDictionary(r => r["golpe"]);
            var b = new Bout();
            b.Until(() => b.Distance < 2.8f, Bout.Run(-Bout.Away)).Step();      // the table counts from a strike that landed at avanco_destino
            var atStart = new List<(ActionId action, float distance)>(); var atContact = new List<float>(); float closest = 9f;
            b.Sim.ActionStarted += e => { if (IsLight(e.Action)) atStart.Add((e.Action, b.Distance)); };
            b.Sim.HitLanded += e => { if (e.Hit == 1) atContact.Add(b.Distance); };
            // she keeps clicking until the fifth strike: early in H_LIGHT_4 a click may be lost, and the ficha says the next one makes up for it
            for (int t = 0; t < clickMs * 5 + 1000; t += StepMs)
            {
                b.Step(new FightInput { AttackDown = t % clickMs == 0 && atStart.Count < 5, Move = (b.Her.Position - b.Him.Position).normalized });
                closest = Mathf.Min(closest, b.Distance);
            }
            Assert.That(atStart.Select(s => s.action), Is.EqualTo(new[] { H_LIGHT_1, H_LIGHT_2, H_LIGHT_3, H_LIGHT_4, H_LIGHT_1 }));
            Assert.That(atContact, Has.Count.EqualTo(5), "every main hit lands");
            for (int i = 1; i < 5; i++)                                        // the table assumes that a strike came before
            {
                var row = rows[atStart[i].action.ToString()];
                float start = Ficha.Number(row["distancia_m"]), contact = Ficha.Number(row["distancia_no_contato_m"]);
                // worst case: the table always counts from 1.8 m; after a closer strike its numbers are only the maximum
                bool asInTable = Mathf.Abs(atContact[i - 1] - Ficha.Param("avanco_destino")) < 0.02f;
                Assert.That(atStart[i].distance, Is.InRange(asInTable ? start - 0.1f : 0f, start + 0.1f), $"{atStart[i].action}: distance at the start");
                Assert.That(atContact[i], Is.InRange(asInTable ? contact - 0.05f : 0f, contact + 0.05f), $"{atStart[i].action}: distance at the contact");
            }
            Assert.That(closest, Is.GreaterThan(Ficha.Param("parada_distancia") - 0.001f), "never closer than parada_distancia");
        }

        [Test]
        public void Approach_stretches_up_to_6_m_and_not_beyond()
        {
            const float limit = 6f, fastest = 30f;
            Assert.That((Ficha.Param("avanco_limite"), Ficha.Param("avanco_vel_max")), Is.EqualTo((limit, fastest)), "the test and the ficha disagree");

            float stride = Ficha.Param("velocidade_heroina") * 0.005f;         // one step of running; letting go still moves her almost as much
            var inside = new Bout();
            inside.Until(() => inside.Distance > limit - 2f * stride, Bout.Run(Bout.Away)).Step();
            Assert.That(inside.Distance, Is.InRange(limit - 2f * stride, limit));
            inside.Step(Bout.Attack);
            float was = inside.Her.Position.x, top = 0f;
            while (inside.Her.ActionMs < Contact(H_LIGHT_1)) { inside.Step(); top = Mathf.Max(top, (was - inside.Her.Position.x) / 0.005f); was = inside.Her.Position.x; }
            Assert.That(inside.Hits, Has.Count.EqualTo(1));
            Assert.That(top, Is.LessThan(fastest + 0.05f));
            Assert.That(inside.Distance, Is.EqualTo(Ficha.Param("avanco_destino")).Within(0.01f), "at the contact");

            var outside = new Bout();
            outside.Until(() => outside.Distance > limit, Bout.Run(Bout.Away)).Step();
            float from = outside.Her.Position.x;
            outside.Step(Bout.Attack).At(300);
            Assert.That(outside.Hits, Is.Empty);
            Assert.That(from - outside.Her.Position.x, Is.EqualTo(Row(H_LIGHT_1, "avanco_m")).Within(0.01f), "only avanco_m of H_LIGHT_1");
        }

        [Test]
        public void Approach_from_close_goes_only_to_the_goal()
        {
            float goal = Ficha.Param("avanco_destino"), before = 0f;
            var b = new Bout();
            b.Until(() => b.Distance < 2.2f, Bout.Run(-Bout.Away)).Step();
            b.Step(Bout.Attack).Until(() => { bool landed = b.Hits.Count > 0; if (!landed) before = b.Distance; return landed; });
            Assert.That(b.Distance, Is.EqualTo(goal).Within(0.01f), "at the contact");
            Assert.That(before, Is.GreaterThan(goal + 0.001f), "one step earlier she is still on her way");

            b = new Bout();
            b.Until(() => b.Distance < goal, Bout.Run(-Bout.Away));
            float from = b.Her.Position.x;
            b.Step(Bout.Attack).Until(() => b.Hits.Count > 0);
            Assert.That(b.Her.Position.x, Is.EqualTo(from).Within(0.001f), "already closer: she stays");
        }
    }
}
