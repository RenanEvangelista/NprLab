using System;

namespace NprLab.Combat
{
    /// <summary>Mirror of Data/Combat/fight.json. Field names are the column names of Docs/combat/ficha.md; -1 means n/a.</summary>
    [Serializable]
    public sealed class FightFile
    {
        public HeroineRow[] heroina;
        public CancelRow[] cancelamentos;
        public EnemyRow[] inimigo;
        public SystemRow[] sistema;

        [Serializable]
        public class ActionRow
        {
            public string id;
            public int golpe, antecipacao_ms, ativo_ms, recuperacao_ms, contato_ms, dano, energia, hitstop_ms, invulneravel_ms;
            public float alcance_m, avanco_m, empurrao_m;
        }

        [Serializable]
        public sealed class HeroineRow : ActionRow { public string comando; }

        [Serializable]
        public sealed class EnemyRow : ActionRow
        {
            public string sinal_visual, sinal_sonoro;
            public int fase, sinal_ate_ativo_ms, espera_ms;
            public float distancia_uso_m;
        }

        [Serializable]
        public sealed class CancelRow { public string id_origem, id_destino; public int a_partir_ms; }

        [Serializable]
        public sealed class SystemRow { public string parametro, unidade, regra; public float valor; }
    }
}
