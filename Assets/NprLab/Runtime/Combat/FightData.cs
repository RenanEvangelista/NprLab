using System;
using System.Collections.Generic;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>fight.json turned into lookup tables. All allocation happens here, before the fight; bad data throws here too.</summary>
    public sealed class FightData
    {
        public const int ActionCount = (int)ActionId.E_DEATH + 1;
        const int Phases = 2;
        const string RemovedAction = "E_BREAK";            // cut from the demo; its row may still be in the file

        readonly ActionData[] actions = new ActionData[ActionCount * Phases];
        readonly long[] cancelUs = new long[ActionCount * ActionCount];
        readonly ActionId[] nextLight = new ActionId[ActionCount];
        readonly Dictionary<string, float> system = new Dictionary<string, float>();

        readonly long launchCooldownUs, cometCooldownUs;
        public readonly int HeroineHealth, EnemyHealth, EnergyMax, UltCost;
        public readonly long BufferUs, BufferLight4Us, AimLockUs, ComboMemoryUs, TargetRefillMs, RunStartUs, RunStopUs;
        /// <summary>How much longer or shorter than avanco_m a dodge may get so that it does not end inside him.</summary>
        public readonly float DodgeAdjust;
        public readonly long HeavyChargeUs, HeavyHoldUs, HeroineFallUs, AirDodgeUs, SlamDescentUs, LaunchImmunityUs;
        /// <summary>E_LAUNCHED: how long he rises, and when he starts to fall and to get up, from the start of the action.</summary>
        public readonly long RiseUs, DropAtUs, GetUpAtUs;
        /// <summary>H_COMET: when the axe is back in her hand, from the start of the action.</summary>
        public readonly long CometCatchUs;
        public readonly float LaunchHeight, HitHeight, HitHeightUlt, HitHeightComet;
        public readonly float HeroineSpeed, EnemySpeed, EnemyTurnSpeed, FloorHalfX, FloorHalfZ, FloorCenterZ, StopDistance, StartDistance, ApproachLimit, ApproachGoal, ApproachMaxSpeed;

        public static FightData FromJson(string json) => new FightData(JsonUtility.FromJson<FightFile>(json));

        public FightData(FightFile file)
        {
            if (file?.heroina == null || file.inimigo == null || file.cancelamentos == null || file.sistema == null)
                throw new FormatException("fight.json: missing table");
            foreach (var s in file.sistema)
                if (!system.TryAdd(s.parametro, s.valor)) throw new FormatException($"fight.json: '{s.parametro}' appears twice in 'sistema'");

            HeroineHealth = (int)Param("vida_heroina"); EnemyHealth = (int)Param("vida_inimigo");
            BufferUs = Us(Param("buffer")); BufferLight4Us = Us(Param("buffer_light_4")); AimLockUs = Us(Param("inimigo_giro_trava"));
            HeroineSpeed = Param("velocidade_heroina"); EnemySpeed = Param("velocidade_inimigo"); EnemyTurnSpeed = Param("inimigo_giro_vel");
            FloorHalfX = Param("piso_x") / 2f; FloorHalfZ = Param("piso_z") / 2f; FloorCenterZ = Param("piso_centro_z");
            StopDistance = Param("parada_distancia"); StartDistance = Param("alvo_distancia_inicial");
            ApproachLimit = Param("avanco_limite"); ApproachGoal = Param("avanco_destino"); ApproachMaxSpeed = Param("avanco_vel_max");
            EnergyMax = (int)Param("energia_max"); UltCost = (int)Param("energia_custo_ult");
            launchCooldownUs = Us(Param("recarga_launch")); cometCooldownUs = Us(Param("recarga_comet")); CometCatchUs = Us(Param("comet_apanha"));
            HeavyChargeUs = Us(Param("heavy_carga_min")); HeavyHoldUs = Us(Param("heavy_segura_max"));
            HeroineFallUs = Us(Param("queda_duracao")); AirDodgeUs = Us(Param("esquiva_ar_descida")); SlamDescentUs = Us(Param("slam_descida"));
            RiseUs = Us(Param("launched_sobe")); DropAtUs = RiseUs + Us(Param("launched_suspenso")); GetUpAtUs = DropAtUs + Us(Param("launched_cai"));
            LaunchImmunityUs = Us(Param("lancamento_imunidade")); LaunchHeight = Param("launched_altura");
            HitHeight = Param("altura_acerto_max"); HitHeightUlt = Param("altura_acerto_ult"); HitHeightComet = Param("altura_acerto_comet");
            ComboMemoryUs = Us(Param("combo_memoria")); TargetRefillMs = (long)Param("alvo_recarga");

            RunStartUs = Us(ParamOr("corrida_arranque_ms", 0f)); RunStopUs = Us(ParamOr("corrida_freada_ms", 0f)); DodgeAdjust = ParamOr("esquiva_ajuste_max", 1f);

            float heroineArc = Param("arco_heroina") / 2f, enemyArc = Param("arco_inimigo") / 2f, areaArc = Param("arco_e_area") / 2f;
            foreach (var row in file.heroina)
            {
                var id = Parse(row.id);
                for (int phase = 1; phase <= Phases; phase++) AddLine(Slot(id, phase), row, heroineArc);
            }
            foreach (var row in file.inimigo)
            {
                if (row.id == RemovedAction) continue;
                var id = Parse(row.id);
                for (int phase = 1; phase <= Phases; phase++)
                {
                    if (row.fase > 0 && row.fase != phase) continue;
                    var action = Slot(id, phase);
                    AddLine(action, row, id == ActionId.E_AREA ? areaArc : enemyArc);
                    if (row.distancia_uso_m >= 0f) action.UseDistance = row.distancia_uso_m;
                    if (row.espera_ms >= 0) action.WaitMs = row.espera_ms;
                }
            }
            for (int i = 0; i < actions.Length; i++)
                if (actions[i] == null) throw new FormatException($"fight.json: no row for {(ActionId)(i / Phases)}, phase {i % Phases + 1}");

            if (GetUpAtUs + Us(Param("launched_levanta")) != Action(ActionId.E_LAUNCHED, 1).DurationUs)
                throw new FormatException("fight.json: the launched_* stages do not add up to E_LAUNCHED");

            for (int i = 0; i < cancelUs.Length; i++) cancelUs[i] = -1;
            for (int i = 0; i < ActionCount; i++) nextLight[i] = (ActionId)i;
            foreach (var c in file.cancelamentos)
            {
                if (c.a_partir_ms < 0) continue;                      // H_DEATH: destination "-1", cancels into nothing
                ActionId from = Parse(c.id_origem), to = Parse(c.id_destino);
                cancelUs[(int)from * ActionCount + (int)to] = Us(c.a_partir_ms);
                if (to >= ActionId.H_LIGHT_1 && to <= ActionId.H_LIGHT_4) nextLight[(int)from] = to;
            }
        }

        public ActionData Action(ActionId id, int phase) => actions[(int)id * Phases + phase - 1];

        /// <summary>When a cancel opens, in microseconds from the start of the origin; -1 when the pair is not in the table.</summary>
        public long CancelUs(ActionId from, ActionId to) => cancelUs[(int)from * ActionCount + (int)to];

        /// <summary>Time from the start of a skill until it may start again; 0 for everything else.</summary>
        public long CooldownUs(ActionId skill) => skill == ActionId.H_LAUNCH ? launchCooldownUs : skill == ActionId.H_COMET ? cometCooldownUs : 0;

        /// <summary>The light attack that follows an action; the action itself when there is none.</summary>
        public ActionId NextLight(ActionId from) => nextLight[(int)from];

        /// <summary>A value of table 5 by its name in the ficha. Throws when it is absent or n/a.</summary>
        public float Param(string name) => system.TryGetValue(name, out float v) && v >= 0f ? v
            : throw new FormatException($"fight.json: 'sistema' has no value for '{name}'");

        /// <summary>For values the file may not have yet.</summary>
        float ParamOr(string name, float otherwise) => system.TryGetValue(name, out float v) && v >= 0f ? v : otherwise;

        ActionData Slot(ActionId id, int phase) => actions[(int)id * Phases + phase - 1] ??= new ActionData();

        static void AddLine(ActionData action, FightFile.ActionRow row, float halfArc)
        {
            if (row.recuperacao_ms < 0) return;                       // continuous state
            int count = action.Lines.Length;
            if (count > 0 && row.golpe != count + 1) throw new FormatException($"fight.json: strikes of {row.id} are out of order");
            long start = count == 0 ? 0 : action.Lines[count - 1].EndUs;
            long active = start + Us(Math.Max(row.antecipacao_ms, 0)), activeEnd = active + Us(Math.Max(row.ativo_ms, 0));
            var line = new ActionLine
            {
                Hit = Math.Max(row.golpe, 0), Damage = Math.Max(row.dano, 0), Energy = row.energia,
                StartUs = start, ActiveUs = active, ActiveEndUs = activeEnd, EndUs = activeEnd + Us(row.recuperacao_ms),
                ContactUs = row.contato_ms < 0 ? -1 : start + Us(row.contato_ms),
                InvulnerableEndUs = start + Us(Math.Max(row.invulneravel_ms, 0)), HitstopUs = Us(Math.Max(row.hitstop_ms, 0)),
                Reach = Math.Max(row.alcance_m, 0f), Advance = Math.Max(row.avanco_m, 0f), Push = Math.Max(row.empurrao_m, 0f), HalfArc = halfArc
            };
            if (line.Strikes && (line.ContactUs < active || line.ContactUs >= activeEnd))
                throw new FormatException($"fight.json: contact of {row.id} is outside its active window");
            Array.Resize(ref action.Lines, count + 1);
            action.Lines[count] = line;
            action.DurationUs = line.EndUs;
            if (line.Strikes) action.ArmorEndUs = activeEnd;
        }

        static long Us(float ms) => (long)Math.Round(ms) * 1000L;

        static ActionId Parse(string id) =>
            Enum.TryParse(id, false, out ActionId a) && Enum.IsDefined(typeof(ActionId), a) ? a
                : throw new FormatException($"fight.json: unknown action '{id}'");
    }
}
