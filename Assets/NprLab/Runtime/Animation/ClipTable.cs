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
            /// <summary>An ActionId, or for movement: guarda, corrida (one row per gait), arrancada, freada, curva_e, curva_d; esquiva_recuo: H_DODGE when she goes back;
            /// pesado_carga: loop while H_HEAVY is held; queda: the fall without a slam and its landing; combo_fim: H_LIGHT_4 from its contact on, when no other strike was asked for. In the air FightSim brings the height, so the clip has only what the hips do around it.</summary>
            public string acao;
            public string clipe;
            /// <summary>contato_ms -1: no contact, the clip is fitted to the length of the action, so it always plays whole. saida_ms: where she goes back to the guard; -1 is the end of the clip.</summary>
            public int inicio_ms, contato_ms = -1, saida_ms = -1;
            /// <summary>Time from the pose on screen to this motion.</summary>
            public int entrada_ms = 120;
            /// <summary>Another entrada_ms after certain actions, whose pose is far away.</summary>
            public Entry[] entradas = Array.Empty<Entry>();
            /// <summary>Gaits only: the speed over the floor the clip was made for, m/s.</summary>
            public float velocidade;
            /// <summary>Hands on the handle in this clip. 1: the left one is free and nothing pulls it, however close it passes. 2: it holds whenever the clip has it on the handle.</summary>
            public int maos = 2;
        }

        [Serializable]
        public sealed class Entry { public string de; public int entrada_ms; }

        public Row[] linhas = Array.Empty<Row>();

        public static ClipTable FromJson(string json) => JsonUtility.FromJson<ClipTable>(json);
    }

    /// <summary>A row ready to play: clip index, seconds, and the way the hips travel, which the game takes out because FightSim moves her.</summary>
    struct ClipMotion
    {
        public int Clip;                                 // -1: missing
        public float Start, Contact, Exit, Enter, Speed;
        public float[] EnterAfter;                       // by ActionId, seconds; 0: Enter. Null: always Enter
        public bool Loop, OneHand;
        public Vector3 From, Way;                        // hips on the floor plane at Start, and from there to the reference instant
        public float WayEnd;
        public Vector3[] Path;                           // starts, stops and turns only: the hips on the floor, 60 per second from Start
        public float[] Shape;                            // actions only: share of the way the hips really have done, 60 per second from Start
        public Vector3 ToeL, ToeR;                       // from the hips, at Start
        public const float PathRate = 60f;

        /// <summary>
        /// Clip seconds for a time of the action. The contact of the game always shows the contact of the clip; after it the clip runs at its own speed,
        /// past the exit too: there the first frames of the next strike are.
        /// </summary>
        public float At(float ms, float gameContactMs, float gameMs)
        {
            if (Contact < 0f || gameContactMs <= 0f) return gameMs > 0f ? Mathf.Lerp(Start, Exit, ms / gameMs) : Start + ms * 0.001f;
            float end = gameContactMs * 0.001f, t = ms * 0.001f, span = Contact - Start, rate = span / end, through = 2f * rate / (1f + rate);
            if (t < end) return Start + Ease(t / end, span, rate * end, through * end);
            float after = Exit - Contact;
            return t - end >= after ? Contact + t - end : Contact + Ease((t - end) / after, after, through * after, after);
        }

        /// <summary>From 0 to rise with these slopes, never backward for the slopes used here.</summary>
        static float Ease(float u, float rise, float from, float to)
        {
            from = Mathf.Min(from, 3f * rise); to = Mathf.Min(to, 3f * rise);
            return ((from + to - 2f * rise) * u + 3f * rise - 2f * from - to) * u * u + from * u;
        }

        /// <summary>Share of the way done, which ends at the contact.</summary>
        public float Done(float seconds) => WayEnd <= Start ? 1f : Loop ? seconds / WayEnd : Mathf.Clamp01((seconds - Start) / Mathf.Max(WayEnd - Start, 0.001f));

        /// <summary>Same as Done, but as the hips go in the clip: slow while she winds up, then all at once.</summary>
        public float Gone(float seconds)
        {
            if (Shape == null) return Done(seconds);
            float at = Mathf.Clamp((seconds - Start) * PathRate, 0f, Shape.Length - 1);
            int i = Mathf.Min((int)at, Shape.Length - 2);
            return Mathf.Lerp(Shape[i], Shape[i + 1], at - i);
        }

        /// <summary>
        /// Starts and stops may be baked in place, with the speed ramp of FightSim already taken out: this is the way that was taken out.
        /// Zero for a clip that walks by itself.
        /// </summary>
        public float RampFrom, RampTo, RampTime;
        public Vector3 Under(float seconds)
        {
            if (RampTime <= 0f) return Vector3.zero;
            float t = Mathf.Max(0f, seconds - Start), ramp = Mathf.Min(t, RampTime);
            return new Vector3(0f, 0f, RampFrom * ramp + (RampTo - RampFrom) * ramp * ramp / (2f * RampTime) + RampTo * (t - ramp));
        }

        /// <summary>Hips over the floor. Path has the ramp in it.</summary>
        public Vector3 Travel(float seconds)
        {
            if (Path == null) return From + Way * Done(seconds);
            float at = Mathf.Clamp((seconds - Start) * PathRate, 0f, Path.Length - 1);
            int i = Mathf.Min((int)at, Path.Length - 2);
            return Vector3.Lerp(Path[i], Path[i + 1], at - i);
        }
    }
}
