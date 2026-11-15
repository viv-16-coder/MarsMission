// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Title: nebula and starfield, a large slowly rotating Mars on the right, a small Earth bottom-left,
    /// a softly glowing title with a sweeping warm underline, the mode buttons (Quick Mission, Full Campaign,
    /// Campaign Showcase, Judge Mode), Settings, Sources, Library and the footer.
    /// </summary>
    public sealed class TitleScreen : GameScreen
    {
        private const float MarsDiameter = 740f;
        private const float MarsSpin = 0.006f;
        private const float EarthDiameter = 150f;
        private const float EarthSpin = 0.02f;
        private const float TitleBlockX = 150f;
        private const float TitleBlockY = 260f;
        private const float MainButtonWidth = 520f;
        private const float MainButtonHeight = 68f;
        private const float MainButtonGap = 12f;
        private const float FirstButtonY = 100f;
        private const float SmallRowHeight = 52f;
        private const float SettingsRowHeight = 48f;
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
        private readonly System.Collections.Generic.List<RectTransform> buttons = new System.Collections.Generic.List<RectTransform>();
        private readonly System.Collections.Generic.List<CanvasGroup> buttonGroups = new System.Collections.Generic.List<CanvasGroup>();
        private readonly System.Collections.Generic.List<Vector2> buttonRest = new System.Collections.Generic.List<Vector2>();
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
            titleGlow.color = Palette.WithAlpha(Palette.MarsOrange, 0.12f);
            titleGlow.raycastTarget = false;

            var title = UIKit.Label(titleBlock, GameData.Text("title.name"), Style.TitleSize, Palette.Text, true, TextAnchor.UpperLeft);
            UIKit.Place(title.Rect, new Vector2(0f, 1f), Vector2.zero, new Vector2(TitleWidth, 90f));

            var underline = UIKit.Rect("Underline", titleBlock);
            UIKit.Place(underline, new Vector2(0f, 1f), new Vector2(0f, -100f), new Vector2(UnderlineWidth, 2f));
            var line = underline.gameObject.AddComponent<Image>();
            line.color = Palette.WithAlpha(Palette.Sand, 0.3f);
            line.raycastTarget = false;
            underline.gameObject.AddComponent<RectMask2D>();

            underlineSweep = UIKit.Rect("Sweep", underline);
            underlineSweep.anchorMin = new Vector2(0f, 0f);
            underlineSweep.anchorMax = new Vector2(0f, 1f);
            underlineSweep.pivot = new Vector2(0f, 0.5f);
            underlineSweep.sizeDelta = new Vector2(UnderlineSweepWidth, 0f);
            var sweep = underlineSweep.gameObject.AddComponent<Image>();
            sweep.color = Palette.MarsOrange;
            sweep.raycastTarget = false;

            var tagline = UIKit.Label(titleBlock, GameData.Text("title.tagline"), Style.BodySize, Palette.MutedText, false, TextAnchor.UpperLeft);
            UIKit.Place(tagline.Rect, new Vector2(0f, 1f), new Vector2(0f, -124f), new Vector2(800f, 170f));
        }

        private void BuildButtons(RectTransform root)
        {
            buttons.Clear(); buttonGroups.Clear(); buttonRest.Clear();
            float y = FirstButtonY;
            AddMain(root, "title.start", ButtonStyle.Secondary, StartMission, ref y);
            if (Balance.CampaignEnabled)
            {
                AddMain(root, "title.campaign", ButtonStyle.Primary, CampaignState.StartCampaign, ref y);
                AddMain(root, "title.showcase", ButtonStyle.Secondary, CampaignState.StartShowcase, ref y);
            }
            AddMain(root, "title.judge", ButtonStyle.Secondary, StartJudgeMode, ref y);

            // A row of three smaller buttons: Settings, Data and Sources, Mission Library.
            float rowY = y + (MainButtonHeight - SmallRowHeight) * 0.5f - 4f;
            float gap = MainButtonGap;
            float settingsW = 140f, libraryW = 150f;
            float sourcesW = MainButtonWidth - settingsW - libraryW - gap * 2f;
            AddSmall(root, "title.settings", SettingsPanel.Open, TitleBlockX, rowY, settingsW, SmallRowHeight);
            AddSmall(root, "title.sources", OpenSources, TitleBlockX + settingsW + gap, rowY, sourcesW, SmallRowHeight);
            var library = AddSmall(root, "title.library", OpenLibrary, TitleBlockX + settingsW + sourcesW + gap * 2f, rowY, libraryW, SmallRowHeight);
            UIKit.Tooltip(library.gameObject, "Mission Library: real missions and the facts used in the game.");

            float settingsY = rowY - SmallRowHeight * 0.5f - gap - SettingsRowHeight * 0.5f;
            float half = (MainButtonWidth - gap) * 0.5f;
            difficultyButton = AddSmall(root, null, CycleDifficulty, TitleBlockX, settingsY, half, SettingsRowHeight);
            difficultyButton.Label.Color = Palette.MutedText;
            UIKit.Tooltip(difficultyButton.gameObject, "Easy: budget 120, slower leak, no dust storm. Normal: budget 100. Hard: budget 85, faster leak, earlier and stronger dust storm.");
            teamButton = AddSmall(root, null, ToggleTeam, TitleBlockX + half + gap, settingsY, half, SettingsRowHeight);
            UIKit.Tooltip(teamButton.gameObject, "Up to four players share one ship. Each role has its own goal; every goal met adds 2.5 points.");

            var hint = UIKit.Label(root, GameData.Text("title.hint"), Style.MinSize, Palette.MutedText, false, TextAnchor.MiddleLeft);
            UIKit.Place(hint.Rect, new Vector2(0f, 0.5f), new Vector2(TitleBlockX, settingsY - SettingsRowHeight * 0.5f - 22f), new Vector2(MainButtonWidth + 200f, 28f));
        }

        private void AddMain(RectTransform root, string key, ButtonStyle style, System.Action action, ref float y)
        {
            var b = UIKit.Button(root, GameData.Text(key), style, action);
            b.Label.Size = 22f;
            var rt = (RectTransform)b.transform;
            UIKit.Place(rt, new Vector2(0f, 0.5f), new Vector2(TitleBlockX, y), new Vector2(MainButtonWidth, MainButtonHeight));
            buttons.Add(rt);
            buttonGroups.Add(b.GetComponent<CanvasGroup>());
            buttonRest.Add(rt.anchoredPosition);
            y -= MainButtonHeight + MainButtonGap;
        }

        private static KitButton AddSmall(RectTransform root, string key, System.Action action, float x, float y, float width, float height)
        {
            var b = UIKit.Button(root, key != null ? GameData.Text(key) : string.Empty, ButtonStyle.Ghost, action);
            UIKit.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(x, y), new Vector2(width, height));
            b.Label.Size = Style.MinSize;
            UIKit.Stretch(b.Label.Rect, 8f, 4f, 8f, 4f);
            return b;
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
            for (int i = 0; i < buttons.Count; i++)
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

        private static void OpenLibrary()
        {
            if (ScreenManager.Instance != null) ScreenManager.Instance.Show(ScreenId.Library);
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
            teamButton.Text = GameState.teamMode ? "Team Mode: ON" : "Team Mode: off";
            teamButton.Label.Color = GameState.teamMode ? Palette.Sand : Palette.MutedText;
        }
    }
}
