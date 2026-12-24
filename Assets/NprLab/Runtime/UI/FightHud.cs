using System.Text;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Two health bars, the key list, the combo counter, the result and the F1 panel. Text is cached; only the F1 panel builds strings.</summary>
    public sealed class FightHud : MonoBehaviour, IFightPresenter
    {
        const float DesignHeight = 720f, ComboSeconds = 1.5f, KeysSeconds = 10f;
        static readonly Color Ink = new Color(0.06f, 0.04f, 0.12f, 0.85f), HeroineColor = new Color(0.93f, 0.22f, 0.66f), EnemyColor = new Color(1f, 0.62f, 0.2f);
        static readonly ActionId[] Watched = { ActionId.H_DODGE, ActionId.H_LIGHT_1, ActionId.H_LIGHT_2, ActionId.H_LIGHT_3, ActionId.H_LIGHT_4, ActionId.H_RUN };

        [Tooltip("Needed only for the F1 panel.")] public FightDirector director;

        readonly GUIContent heroineName = new GUIContent("Heroína"), enemyName = new GUIContent("Inimigo");
        readonly GUIContent keys = new GUIContent("WASD correr   ·   Mouse câmera   ·   Clique atacar   ·   Espaço esquivar   ·   R reiniciar   ·   Esc cursor   ·   F1 painel   ·   F2 impacto da câmera");
        readonly GUIContent won = new GUIContent("Venceu\n<size=22>R para lutar de novo</size>"), lost = new GUIContent("Perdeu\n<size=22>R para tentar de novo</size>");
        readonly GUIContent comboCaption = new GUIContent("acertos"), lastCaption = new GUIContent("último golpe"), totalCaption = new GUIContent("dano do combo");
        readonly GUIContent comboText = new GUIContent(), lastText = new GUIContent(), totalText = new GUIContent();
        readonly string[] numbers = new string[1000];                        // ready-made, so a hit creates no garbage
        readonly GUIContent panel = new GUIContent();
        readonly StringBuilder text = new StringBuilder(512);

        FightSim sim;
        FighterView heroine, enemy;
        GUIStyle label, right, title, big, small, line;
        float sinceHit, played;
        int combo, comboDamage, strikeDamage;
        ActionId strike;
        bool showPanel, showKeys;

        void Awake()
        {
            useGUILayout = false;                                            // no layout pass, no layout garbage
            for (int i = 0; i < numbers.Length; i++) numbers[i] = i.ToString();
        }

        public void Bind(IFightView fight)
        {
            sim = (FightSim)fight;
            sim.HitLanded += OnHit;
            sim.FightReset += OnReset;
            heroine = sim.Get(FighterId.Heroine); enemy = sim.Get(FighterId.Enemy);
        }

        void OnDestroy()
        {
            if (sim == null) return;
            sim.HitLanded -= OnHit;
            sim.FightReset -= OnReset;
        }

        void OnReset(CombatEvent e) { combo = 0; }

        void OnHit(CombatEvent e)
        {
            if (e.Target == FighterId.Heroine) { combo = 0; return; }
            if (combo == 0) comboDamage = 0;
            if (e.Hit <= 1 || e.Action != strike) strikeDamage = 0;          // the contacts of one attack add up
            strike = e.Action; strikeDamage += e.Damage;
            combo++; comboDamage += e.Damage; sinceHit = 0f;
            comboText.text = Number(combo); lastText.text = Number(strikeDamage); totalText.text = Number(comboDamage);
        }

        string Number(int n) => n < numbers.Length ? numbers[n] : n.ToString();

        public void Present(float dt)
        {
            heroine = sim.Get(FighterId.Heroine); enemy = sim.Get(FighterId.Enemy);
            sinceHit += dt;
            if (sinceHit > ComboSeconds) combo = 0;
            showPanel = director != null && director.Commands.DebugPanel;
            played += dt;
            showKeys = played < KeysSeconds || showPanel || director != null && director.Commands.ShowKeys;
            if (showPanel) WritePanel();
        }

        void WritePanel()
        {
            text.Clear();
            Line(heroine); Line(enemy);
            var gap = enemy.Position - heroine.Position;
            gap.y = 0f;
            text.Append("distância ").Append(gap.magnitude.ToString("0.00")).Append(" m   tempo ").Append(sim.TimeMs).Append(" ms");
            if (sim.EnemyCanAct) text.Append("   inimigo pode agir");
            text.Append("\nabertas:");
            int soonest = int.MaxValue;
            var next = ActionId.H_IDLE;
            foreach (var a in Watched)
            {
                int wait = sim.CancelInMs(a);
                if (wait == 0) text.Append(' ').Append(a.ToString());
                else if (wait > 0 && wait < soonest) { soonest = wait; next = a; }
            }
            if (soonest < int.MaxValue) text.Append("\npróximo: ").Append(next.ToString()).Append(" em ").Append(soonest).Append(" ms");
            panel.text = text.ToString();
        }

        void Line(in FighterView v)
        {
            text.Append(v.Action.ToString()).Append("  ").Append(v.ActionMs).Append(" ms  vida ").Append(v.Health);
            if (v.InHitstop) text.Append("  hitstop");
            if (v.Invulnerable) text.Append("  invulnerável");
            text.Append('\n');
        }

        void OnGUI()
        {
            if (sim == null || Event.current.type != EventType.Repaint) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = false, richText = true };
                label.normal.textColor = Color.white;
                right = new GUIStyle(label) { alignment = TextAnchor.UpperRight };
                small = new GUIStyle(label) { fontSize = 13 };
                line = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
                big = new GUIStyle(right) { fontSize = 44 };
                title = new GUIStyle(label) { fontSize = 56, alignment = TextAnchor.MiddleCenter };
            }
            float scale = Screen.height / DesignHeight, width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            float bar = Mathf.Min(420f, width * 0.4f);
            Bar(new Rect(24f, 20f, bar, 16f), heroine.Health / (float)sim.Data.HeroineHealth, HeroineColor, false);
            Bar(new Rect(width - 24f - bar, 20f, bar, 16f), enemy.Health / (float)sim.Data.EnemyHealth, EnemyColor, true);
            Fill(new Rect(21f, 39f, 78f, 24f), Ink); Fill(new Rect(width - 99f, 39f, 78f, 24f), Ink);
            Text(new Rect(28f, 40f, bar, 24f), heroineName, label);
            Text(new Rect(width - 28f - bar, 40f, bar, 24f), enemyName, right);

            if (showKeys)
            {
                var foot = new Rect(0f, DesignHeight - 24f, width, 24f);
                Fill(foot, Ink);
                Text(foot, keys, line);
            }

            if (combo > 0)
            {
                Fill(new Rect(width - 204f, 90f, 180f, 116f), Ink);
                Text(new Rect(width - 194f, 90f, 84f, 56f), comboText, big);
                Text(new Rect(width - 104f, 116f, 70f, 24f), comboCaption, right);
                Text(new Rect(width - 194f, 146f, 110f, 24f), lastCaption, label);
                Text(new Rect(width - 104f, 146f, 70f, 24f), lastText, right);
                Text(new Rect(width - 194f, 172f, 120f, 24f), totalCaption, label);
                Text(new Rect(width - 104f, 172f, 70f, 24f), totalText, right);
            }

            if (sim.State != FightState.Fighting)
            {
                var banner = new Rect(0f, DesignHeight * 0.5f - 70f, width, 140f);
                Fill(banner, Ink);
                Text(banner, sim.State == FightState.Won ? won : lost, title);
            }
            if (!showPanel) return;
            float free = width - 2f * (bar + 34f);                           // between the health bars, above every head
            Fill(new Rect((width - free) * 0.5f, 4f, free, 90f), Ink);
            Text(new Rect((width - free) * 0.5f + 8f, 6f, free - 12f, 86f), panel, small);
        }

        static void Text(Rect r, GUIContent content, GUIStyle style) => style.Draw(r, content, false, false, false, false);

        static void Bar(Rect r, float amount, Color color, bool fromRight)
        {
            Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), Ink);
            float w = r.width * Mathf.Clamp01(amount);
            Fill(new Rect(fromRight ? r.xMax - w : r.x, r.y, w, r.height), color);
        }

        static void Fill(Rect r, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
