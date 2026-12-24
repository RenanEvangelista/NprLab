using System.Text;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Two health bars, her energy, the two skills, the key list, the combo counter, the result and the F1 panel, on one uGUI canvas built here.
    /// A bar or a text is touched only when what it shows changes, with strings made beforehand: a frame of the fight allocates nothing. Only the F1 panel builds strings.
    /// </summary>
    public sealed class FightHud : MonoBehaviour, IFightPresenter
    {
        const float DesignHeight = 720f, ComboSeconds = 1.5f, HelpSeconds = 10f, RefusedSeconds = 0.3f, BarWidth = 420f, EnergyWidth = 252f, SkillWidth = 122f;
        static readonly Color Ink = new Color(0.06f, 0.04f, 0.12f, 0.85f), HeroineColor = new Color(0.93f, 0.22f, 0.66f), EnemyColor = new Color(1f, 0.62f, 0.2f),
            LowEnergy = new Color(0.25f, 0.62f, 0.82f), FullEnergy = new Color(1f, 0.95f, 0.75f), Waiting = new Color(0.42f, 0.36f, 0.6f), Ready = new Color(0.93f, 0.22f, 0.66f), Refused = new Color(1f, 0.25f, 0.2f);
        static readonly ActionId[] Watched = { ActionId.H_DODGE, ActionId.H_ULT, ActionId.H_HEAVY, ActionId.H_CYCLONE, ActionId.H_LAUNCH, ActionId.H_COMET, ActionId.H_AIR_1, ActionId.H_AIR_2, ActionId.H_SLAM,
            ActionId.H_LIGHT_1, ActionId.H_LIGHT_2, ActionId.H_LIGHT_3, ActionId.H_LIGHT_4, ActionId.H_RUN };

        const string Keys = "Clique golpe   ·   Clique direito pesado   ·   E lançador   ·   Q cometa   ·   R ultimate   ·   Espaço esquiva";
        const string ShortKeys = "Clique golpe   ·   Clique direito pesado (segure para carregar)   ·   E lançador   ·   Espaço esquiva";
        const string HelpKeys = "WASD correr   ·   Mouse câmera   ·   F4 encher energia   ·   F5 reiniciar   ·   Esc cursor   ·   F1 painel   ·   F2 impacto da câmera   ·   F3 efeitos";
        const string Won = "Venceu\n<size=22>F5 para lutar de novo</size>", Lost = "Perdeu\n<size=22>F5 para tentar de novo</size>";

        [Tooltip("Needed only for the F1 panel and the help line.")] public FightDirector director;

        /// <summary>A colored strip that changes only when its length or color does.</summary>
        sealed class Strip
        {
            readonly UnityEngine.UI.Image image;
            readonly float length;
            float shown = -1f;

            public Strip(UnityEngine.UI.Image image) { this.image = image; length = image.rectTransform.sizeDelta.x; }

            public void Show(float amount, Color color)
            {
                amount = Mathf.Clamp01(amount);
                if (amount != shown) { shown = amount; image.rectTransform.sizeDelta = new Vector2(length * amount, image.rectTransform.sizeDelta.y); }
                if (image.color != color) image.color = color;
            }
        }

        sealed class Skill
        {
            public ActionId Action;
            public string Name;
            public Strip Bar;
            public UnityEngine.UI.Text Label;
            public GameObject Flash;
            public float SinceRefused = RefusedSeconds;
            public int Seconds = -1;
        }

        readonly string[] numbers = new string[1000];                        // ready-made, so a hit creates no garbage
        readonly StringBuilder text = new StringBuilder(512);

        FightSim sim;
        Font font;
        Canvas canvas;
        Strip heroineBar, enemyBar, energyBar;
        Skill launch, comet;
        GameObject energyFlash, help, counter, banner, panel;
        UnityEngine.UI.Text comboText, lastText, totalText, bannerText, panelText;
        FightState shownState;
        float sinceHit, sinceRefused = RefusedSeconds, played;
        int combo, comboDamage, strikeDamage;
        ActionId strike;

        public void Bind(IFightView fight)
        {
            sim = (FightSim)fight;
            for (int i = 0; i < numbers.Length; i++) numbers[i] = i.ToString();
            Build();
            sim.HitLanded += OnHit;
            sim.CommandRefused += OnRefused;
            sim.FightReset += OnReset;
        }

        void OnEnable() { if (canvas != null) canvas.enabled = true; }
        void OnDisable() { if (canvas != null) canvas.enabled = false; }

        void OnDestroy()
        {
            if (sim == null) return;
            sim.HitLanded -= OnHit;
            sim.CommandRefused -= OnRefused;
            sim.FightReset -= OnReset;
        }

        void OnReset(CombatEvent e) { combo = 0; }

        void OnRefused(CombatEvent e)
        {
            if (e.Action == launch.Action) launch.SinceRefused = 0f;
            else if (comet != null && e.Action == comet.Action) comet.SinceRefused = 0f;
            else sinceRefused = 0f;
        }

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

        // ---- every frame ----

        public void Present(float dt)
        {
            FighterView heroine = sim.Get(FighterId.Heroine), enemy = sim.Get(FighterId.Enemy);
            sinceHit += dt; sinceRefused += dt; played += dt;
            if (sinceHit > ComboSeconds) combo = 0;

            heroineBar.Show(heroine.Health / (float)sim.Data.HeroineHealth, HeroineColor);
            enemyBar.Show(enemy.Health / (float)sim.Data.EnemyHealth, EnemyColor);
            energyBar.Show(heroine.Energy / (float)sim.Data.EnergyMax, heroine.Energy >= sim.Data.UltCost ? FullEnergy : LowEnergy);
            Show(energyFlash, sinceRefused < RefusedSeconds);
            Refresh(launch, dt); if (comet != null) Refresh(comet, dt);

            bool debug = director != null && director.Commands.DebugPanel;
            Show(help, played < HelpSeconds || debug || director != null && director.Commands.ShowKeys);
            Show(counter, combo > 0);
            Show(banner, sim.State != FightState.Fighting);
            if (shownState != sim.State) { shownState = sim.State; bannerText.text = shownState == FightState.Won ? Won : Lost; }
            Show(panel, debug);
            if (debug) WritePanel(heroine, enemy);
        }

        static void Show(GameObject part, bool on) { if (part.activeSelf != on) part.SetActive(on); }

        void Refresh(Skill skill, float dt)
        {
            skill.SinceRefused += dt;
            Show(skill.Flash, skill.SinceRefused < RefusedSeconds);
            int left = sim.CooldownMs(skill.Action), seconds = (left + 999) / 1000;
            skill.Bar.Show(left == 0 ? 1f : 1f - left * 1000f / sim.Data.CooldownUs(skill.Action), left == 0 ? Ready : Waiting);
            if (seconds == skill.Seconds) return;
            skill.Seconds = seconds;
            skill.Label.text = seconds == 0 ? skill.Name : Number(seconds);
        }

        void WritePanel(in FighterView heroine, in FighterView enemy)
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
                if (wait == 0) text.Append(' ').Append(a.ToString(), 2, a.ToString().Length - 2);
                else if (wait > 0 && wait < soonest) { soonest = wait; next = a; }
            }
            if (soonest < int.MaxValue) text.Append("\npróximo: ").Append(next.ToString()).Append(" em ").Append(soonest).Append(" ms");
            panelText.text = text.ToString();
        }

        void Line(in FighterView v)
        {
            text.Append(v.Action.ToString()).Append("  ").Append(v.ActionMs).Append(" ms  vida ").Append(v.Health);
            if (v.Action < ActionId.E_IDLE) text.Append("  energia ").Append(v.Energy);
            if (v.Airborne) text.Append("  altura ").Append(v.Position.y.ToString("0.0"));
            if (v.Charging) text.Append("  carga");
            if (v.AxeOut) text.Append("  machado fora");
            if (v.InHitstop) text.Append("  hitstop");
            if (v.Invulnerable) text.Append("  invulnerável");
            text.Append('\n');
        }

        // ---- the canvas, once ----

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("HudCanvas");
            root.transform.SetParent(transform, false);
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.enabled = isActiveAndEnabled;
            var scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(DesignHeight * 16f / 9f, DesignHeight);
            scaler.matchWidthOrHeight = 1f;                                  // everything follows the height of the window
            var all = root.transform;
            Vector2 left = new Vector2(0f, 1f), right = new Vector2(1f, 1f), bottom = new Vector2(0.5f, 0f), middle = new Vector2(0.5f, 0.5f), top = new Vector2(0.5f, 1f);

            heroineBar = Bar(all, "HeroineHealth", left, 24f, 20f, BarWidth, 16f);
            enemyBar = Bar(all, "EnemyHealth", right, 24f, 20f, BarWidth, 16f);
            Label(Box(all, "HeroineName", left, 21f, 39f, 78f, 24f, Ink), "Heroína", 16, TextAnchor.MiddleCenter);
            Label(Box(all, "EnemyName", right, 21f, 39f, 78f, 24f, Ink), "Inimigo", 16, TextAnchor.MiddleCenter);

            energyFlash = Box(all, "EnergyRefused", left, 18f, 64f, EnergyWidth + 12f, 21f, Refused).gameObject;
            energyBar = Bar(all, "Energy", left, 24f, 70f, EnergyWidth, 9f);
            Box(all, "EnergyMark", left, 24f + EnergyWidth * sim.Data.UltCost / sim.Data.EnergyMax - 2f, 65f, 2f, 19f, Color.white);
            if (!sim.ShortKit) Label(Box(all, "EnergyKey", left, 24f + EnergyWidth + 8f, 63f, 104f, 23f, Ink), "R ultimate", 13, TextAnchor.MiddleCenter);

            launch = MakeSkill(all, ActionId.H_LAUNCH, "E lançador", 24f);
            if (!sim.ShortKit) comet = MakeSkill(all, ActionId.H_COMET, "Q cometa", 24f + SkillWidth + 12f);

            Label(Box(all, "Keys", bottom, 0f, 6f, 740f, 23f, Ink), sim.ShortKit ? ShortKeys : Keys, 13, TextAnchor.MiddleCenter);
            var helpBox = Box(all, "Help", bottom, 0f, 32f, 900f, 23f, Ink);
            Label(helpBox, HelpKeys, 13, TextAnchor.MiddleCenter);
            help = helpBox.gameObject;

            var box = Box(all, "Combo", right, 24f, 90f, 180f, 116f, Ink);
            counter = box.gameObject;
            comboText = Label(Area(box, "Hits", left, 4f, 4f, 94f, 54f), "", 44, TextAnchor.LowerRight);
            Label(Area(box, "HitsCaption", left, 104f, 24f, 70f, 26f), "acertos", 16, TextAnchor.LowerLeft);
            Label(Area(box, "LastCaption", left, 10f, 58f, 110f, 24f), "último golpe", 16, TextAnchor.MiddleLeft);
            lastText = Label(Area(box, "Last", right, 10f, 58f, 60f, 24f), "", 16, TextAnchor.MiddleRight);
            Label(Area(box, "TotalCaption", left, 10f, 84f, 120f, 24f), "dano do combo", 16, TextAnchor.MiddleLeft);
            totalText = Label(Area(box, "Total", right, 10f, 84f, 60f, 24f), "", 16, TextAnchor.MiddleRight);

            box = Box(all, "Result", middle, 0f, 0f, 4000f, 140f, Ink);
            banner = box.gameObject;
            bannerText = Label(box, "", 56, TextAnchor.MiddleCenter);

            box = Box(all, "Debug", top, 0f, 4f, 372f, 100f, Ink);           // between the health bars, above every head
            panel = box.gameObject;
            panelText = Label(Area(box, "Lines", left, 8f, 4f, 360f, 92f), "", 12, TextAnchor.UpperLeft);

            energyFlash.SetActive(false); help.SetActive(false); counter.SetActive(false); banner.SetActive(false); panel.SetActive(false);
        }

        Skill MakeSkill(Transform parent, ActionId action, string name, float x)
        {
            var flash = Box(parent, name + " refused", left: x - 6f);
            var skill = new Skill { Action = action, Name = name, Flash = flash, Bar = Bar(parent, name, new Vector2(0f, 1f), x, 94f, SkillWidth, 20f) };
            skill.Label = Label(Area(parent, name + " label", new Vector2(0f, 1f), x, 94f, SkillWidth, 20f), "", 13, TextAnchor.MiddleCenter);
            flash.SetActive(false);
            return skill;
        }

        GameObject Box(Transform parent, string name, float left) => Box(parent, name, new Vector2(0f, 1f), left, 88f, SkillWidth + 12f, 32f, Refused).gameObject;

        static Strip Bar(Transform parent, string name, Vector2 corner, float x, float y, float width, float height)
        {
            Box(parent, name + "Back", corner, x - 3f, y - 3f, width + 6f, height + 6f, Ink);
            return new Strip(Box(parent, name, corner, x, y, width, height, Color.white).GetComponent<UnityEngine.UI.Image>());
        }

        static RectTransform Box(Transform parent, string name, Vector2 corner, float x, float y, float width, float height, Color color)
        {
            var rect = Area(parent, name, corner, x, y, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color; image.raycastTarget = false;
            return rect;
        }

        /// <summary>x and y are the distances from this corner or edge of the parent, inward.</summary>
        static RectTransform Area(Transform parent, string name, Vector2 corner, float x, float y, float width, float height)
        {
            var rect = new GameObject(name).AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(corner.x > 0.5f ? -x : x, corner.y > 0.5f ? -y : y);
            return rect;
        }

        /// <summary>Text over the whole area.</summary>
        UnityEngine.UI.Text Label(RectTransform area, string content, int size, TextAnchor alignment)
        {
            var rect = new GameObject("Text").AddComponent<RectTransform>();
            rect.SetParent(area, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            label.font = font; label.fontSize = size; label.alignment = alignment; label.color = Color.white; label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow; label.verticalOverflow = VerticalWrapMode.Overflow;
            label.text = content;
            return label;
        }
    }
}
