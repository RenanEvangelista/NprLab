using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// clipes.json: which clip each action plays and where its contact is. All times are ms of the clip; the contact of the game comes from fight.json.
    /// One long clip may serve many actions. Any row or clip may be missing.
    /// </summary>
    [Serializable]
    public sealed class ClipTable
    {
        [Serializable]
        public sealed class Row
        {
            /// <summary>An ActionId, or for movement: guarda, corrida (one row per gait), arrancada, freada, curva_e, curva_d.</summary>
            public string acao;
            public string clipe;
            /// <summary>contato_ms -1: no contact, the clip runs at its own speed. saida_ms: where she goes back to the guard; -1 is the end of the clip.</summary>
            public int inicio_ms, contato_ms = -1, saida_ms = -1;
            /// <summary>Time from the pose on screen to this motion.</summary>
            public int entrada_ms = 120;
            /// <summary>Gaits only: the speed over the floor the clip was made for, m/s.</summary>
            public float velocidade;
        }

        public Row[] linhas = Array.Empty<Row>();

        public static ClipTable FromJson(string json) => JsonUtility.FromJson<ClipTable>(json);
    }

    /// <summary>A row ready to play: clip index, seconds, and the way the hips travel, which the game takes out because FightSim moves her.</summary>
    struct ClipMotion
    {
        public int Clip;                                 // -1: missing
        public float Start, Contact, Exit, Enter, Speed;
        public bool Loop;
        public Vector3 From, Way;                        // hips on the floor plane at Start, and from there to the reference instant
        public float WayEnd;

        /// <summary>Clip seconds for a time of the action. The contact of the game always shows the contact of the clip; after it the clip runs at its own speed.</summary>
        public float At(float ms, float gameContactMs)
        {
            if (Contact < 0f || gameContactMs <= 0f) return Mathf.Min(Start + ms * 0.001f, Exit);
            float end = gameContactMs * 0.001f, t = ms * 0.001f, span = Contact - Start, rate = span / end, through = 2f * rate / (1f + rate);
            if (t < end) return Start + Ease(t / end, span, rate * end, through * end);
            float after = Exit - Contact;
            return t - end >= after ? Exit : Contact + Ease((t - end) / after, after, through * after, after);
        }

        /// <summary>From 0 to rise with these slopes, never backward for the slopes used here.</summary>
        static float Ease(float u, float rise, float from, float to)
        {
            from = Mathf.Min(from, 3f * rise); to = Mathf.Min(to, 3f * rise);
            return ((from + to - 2f * rise) * u + 3f * rise - 2f * from - to) * u * u + from * u;
        }

        public Vector3 Travel(float seconds) => From + Way * (Loop ? seconds / WayEnd : Mathf.Clamp01((seconds - Start) / Mathf.Max(WayEnd - Start, 0.001f)));
    }
}
