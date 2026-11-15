// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Title: nebula and starfield, a large slowly rotating Mars on the right, a small Earth bottom-left,
    /// a glowing title with a sweeping cyan underline, the three main buttons and the footer.
    /// </summary>
    public sealed class TitleScreen : GameScreen
    {
        private const float MarsDiameter = 740f;
        private const float MarsSpin = 0.006f;
        private const float EarthDiameter = 150f;
        private const float EarthSpin = 0.02f;
        private const float TitleBlockX = 150f;
        private const float TitleBlockY = 200f;
        private const float TitleWidth = 1150f;
        private const float UnderlineWidth = 780f;
        private const float UnderlineSweepWidth = 180f;
        private const float UnderlineSweepSeconds = 2.6f;
        private const float TitleGlowPulseSpeed = 0.35f;
        private const float IntroSeconds = 0.8f;
        private const float ButtonStagger = 0.12f;
        private const float ButtonSlide = 60f;
        private const float MoteRate = 2.5f;
        private const float MarsBobAmplitude = 8f;
        private const float MarsBobSpeed = 0.25f;

        private RectTransform titleBlock;
        private CanvasGroup titleGroup;
        private Image titleGlow;
        private RectTransform underlineSweep;
        private RectTransform mars;
        private Vector2 marsRest;
        private readonly RectTransform[] buttons = new RectTransform[3];
        private readonly CanvasGroup[] buttonGroups = new CanvasGroup[3];
        private readonly Vector2[] buttonRest = new Vector2[3];
        private RectTransform moteLayer;
        private KitButton difficultyButton;
        private KitButton teamButton;
        private ParticleEmitter motes;
        private TweenHandle glowPulse;
        private float time;

        public override ScreenId Id => ScreenId.Title;

        public override void Build(RectTransform root)
        {
            moteLayer = UIKit.Stretch(UIKit.Rect("Motes", root));

            mars = SceneryKit.Planet(root, PlanetKind.Mars, MarsDiameter, MarsSpin);
            UIKit.PlaceCentered(mars, new Vector2(1f, 0.5f), new Vector2(-470f, -20f), new Vector2(MarsDiameter, MarsDiameter));
            marsRest = mars.anchoredPosition;

            var earth = SceneryKit.Planet(root, PlanetKind.Earth, EarthDiameter, EarthSpin);
            UIKit.PlaceCentered(earth, new Vector2(0f, 0f), new Vector2(100f, 100f), new Vector2(EarthDiameter, EarthDiameter));

            BuildTitleBlock(root);
            BuildButtons(root);

            var footer = UIKit.Label(root, GameData.Text("title.footer"), Style.SmallSize, Palette.MutedText, false, TextAnchor.LowerCenter);
            UIKit.Stretch(footer.Rect, 0f, Style.Gutter, 0f, 0f);
        }

        private void BuildTitleBlock(RectTransform root)
        {
            titleBlock = UIKit.Rect("Title Block", root);
            UIKit.Place(titleBlock, new Vector2(0f, 0.5f), new Vector2(TitleBlockX, TitleBlockY), new Vector2(TitleWidth, 300f));
            titleGroup = titleBlock.gameObject.AddComponent<CanvasGroup>();

            var glowRt = UIKit.Rect("Title Glow", titleBlock);
            UIKit.Place(glowRt, new Vector2(0f, 1f), new Vector2(-120f, 80f), new Vector2(1100f, 300f));
            titleGlow = glowRt.gameObject.AddComponent<Image>();
            titleGlow.sprite = ProcTex.GlowCircle;
            titleGlow.color = Palette.WithAlpha(Palette.Cyan, 0.16f);
            titleGlow.raycastTarget = false;

            var title = UIKit.Label(titleBlock, GameData.Text("title.name"), Style.TitleSize, Palette.Text, true, TextAnchor.UpperLeft);
            UIKit.Place(title.Rect, new Vector2(0f, 1f), Vector2.zero, new Vector2(TitleWidth, 90f));

            var underline = UIKit.Rect("Underline", titleBlock);
            UIKit.Place(underline, new Vector2(0f, 1f), new Vector2(0f, -100f), new Vector2(UnderlineWidth, 2f));
            var line = underline.gameObject.AddComponent<Image>();
            line.color = Palette.WithAlpha(Palette.Cyan, 0.25f);
            line.raycastTarget = false;
            underline.gameObject.AddComponent<RectMask2D>();

            underlineSweep = UIKit.Rect("Sweep", underline);
            underlineSweep.anchorMin = new Vector2(0f, 0f);
            underlineSweep.anchorMax = new Vector2(0f, 1f);
            underlineSweep.pivot = new Vector2(0f, 0.5f);
            underlineSweep.sizeDelta = new Vector2(UnderlineSweepWidth, 0f);
            var sweep = underlineSweep.gameObject.AddComponent<Image>();
            sweep.color = Palette.Cyan;
            sweep.raycastTarget = false;

            var tagline = UIKit.Label(titleBlock, GameData.Text("title.tagline"), Style.BodySize, Palette.MutedText, false, TextAnchor.UpperLeft);
            UIKit.Place(tagline.Rect, new Vector2(0f, 1f), new Vector2(0f, -124f), new Vector2(760f, 140f));
        }

        private void BuildButtons(RectTransform root)
        {
            string[] keys = { "title.start", "title.judge", "title.sources" };
            ButtonStyle[] styles = { ButtonStyle.Primary, ButtonStyle.Secondary, ButtonStyle.Secondary };
            System.Action[] actions = { StartMission, StartJudgeMode, OpenSources };
            for (int i = 0; i < buttons.Length; i++)
            {
                var b = UIKit.Button(root, GameData.Text(keys[i]), styles[i], actions[i]);
                var rt = (RectTransform)b.transform;
                UIKit.Place(rt, new Vector2(0f, 0.5f), new Vector2(TitleBlockX, -40f - i * (Style.ButtonHeight + Style.Spacing)),
                    new Vector2(Style.ButtonWidth, Style.ButtonHeight));
                buttons[i] = rt;
                buttonGroups[i] = b.GetComponent<CanvasGroup>();
                buttonRest[i] = rt.anchoredPosition;
            }

            float settingsY = -40f - buttons.Length * (Style.ButtonHeight + Style.Spacing) + 8f;
            float half = (Style.ButtonWidth - Style.Spacing) * 0.5f;
            difficultyButton = UIKit.Button(root, string.Empty, ButtonStyle.Ghost, CycleDifficulty);
            UIKit.Place((RectTransform)difficultyButton.transform, new Vector2(0f, 0.5f), new Vector2(TitleBlockX, settingsY), new Vector2(half, 56f));
            difficultyButton.Label.Size = 18f;
            UIKit.Tooltip(difficultyButton.gameObject, "Easy: budget 120, slower leak, no dust storm. Normal: budget 100. Hard: budget 85, faster leak, earlier and stronger dust storm.");
            teamButton = UIKit.Button(root, string.Empty, ButtonStyle.Ghost, ToggleTeam);
            UIKit.Place((RectTransform)teamButton.transform, new Vector2(0f, 0.5f), new Vector2(TitleBlockX + half + Style.Spacing, settingsY), new Vector2(half, 56f));
            teamButton.Label.Size = 18f;
            UIKit.Tooltip(teamButton.gameObject, "Up to four players share one ship. Each role has its own goal; every goal met adds 2.5 points.");
        }

        public override void OnShow()
        {
            time = 0f;
            RefreshSettings();
            var starfield = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (starfield != null)
            {
                starfield.SetSpeed(1f, true);
                starfield.SetNebulaAlpha(1f);
            }

            // Intro: title fades in, buttons slide in one after another.
            titleGroup.alpha = 0f;
            Tween.To(0f, 1f, IntroSeconds, Ease.OutCubic, a => titleGroup.alpha = a);
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttonGroups[index].alpha = 0f;
                buttons[index].anchoredPosition = buttonRest[index] - new Vector2(ButtonSlide, 0f);
                Tween.Delay(IntroSeconds * 0.4f + ButtonStagger * index, () =>
                    Tween.To(0f, 1f, IntroSeconds * 0.7f, Ease.OutBack, t =>
                    {
                        buttons[index].anchoredPosition = buttonRest[index] - new Vector2(ButtonSlide * (1f - t), 0f);
                        buttonGroups[index].alpha = Mathf.Clamp01(t);
                    }));
            }

            glowPulse = Tween.Pulse(titleGlow, TitleGlowPulseSpeed, 0.45f);
            motes = Particles.StartEmitter(ParticlePreset.Glow, moteLayer, Vector2.zero, MoteRate);
            motes.Area = new Vector2(Style.ReferenceWidth * 0.5f, Style.ReferenceHeight * 0.5f);
        }

        public override void OnHide()
        {
            glowPulse?.Kill();
            glowPulse = null;
            motes?.Stop();
            motes = null;
            Particles.StopAll(moteLayer);
        }

        public override void Tick(float dt)
        {
            time += dt;
            float sweepT = (time % UnderlineSweepSeconds) / UnderlineSweepSeconds;
            underlineSweep.anchoredPosition = new Vector2(Mathf.Lerp(-UnderlineSweepWidth, UnderlineWidth, sweepT), 0f);
            mars.anchoredPosition = marsRest + new Vector2(0f, Mathf.Sin(time * MarsBobSpeed * Mathf.PI * 2f) * MarsBobAmplitude);
        }

        private static void StartMission()
        {
            GameState.ResetAll();
            Go(ScreenId.DesignRoom);
        }

        private static void StartJudgeMode()
        {
            GameState.LoadPreset("balanced");
            GameState.judgeMode = true;
            Go(ScreenId.Takeoff);
        }

        private static void OpenSources()
        {
            SourcesScreen.ReturnTo = ScreenId.Title;
            Go(ScreenId.Sources);
        }

        private void CycleDifficulty()
        {
            GameState.difficulty = (GameRules.Difficulty() + 1) % Balance.DifficultyNames.Length;
            RefreshSettings();
        }

        private void ToggleTeam()
        {
            GameState.teamMode = !GameState.teamMode;
            RefreshSettings();
        }

        private void RefreshSettings()
        {
            int d = GameRules.Difficulty();
            difficultyButton.Text = "Difficulty: " + Balance.DifficultyNames[d];
            teamButton.Text = GameState.teamMode ? "Team Mode: ON (4 roles)" : "Team Mode: off";
            teamButton.Label.Color = GameState.teamMode ? Palette.Cyan : Palette.MutedText;
        }
    }
}
