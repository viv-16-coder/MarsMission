// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// S6 thruster landing: a 2D side-view descent under real Mars gravity (3.71 m/s2, NASA Mars Fact Sheet).
    /// Every other number is game-scale. A heavier ship has less thrust margin; wind, slope and rocks make it harder.
    /// </summary>
    public sealed class LanderGameScreen : GameScreen
    {
        // ----- Physics (game-scale except gravity) -----
        private const float Gravity = Balance.MarsGravity;
        private const float StartAltitude = 600f;
        private const float StartVerticalSpeed = -35f;
        private const float StartHorizontalSpeed = 8f;
        private const float SideAcceleration = 2f;
        private const float WindMax = 1.2f;
        private const float GustExtra = 1.0f;
        private const float GustSeconds = 1.5f;
        private const float FuelBase = 20f;
        private const float FuelPerTransitFuel = 0.4f;
        /// <summary>Fuel units per second at full throttle (game-scale; see the decision note in the report).</summary>
        private const float BurnPerSecond = 0.6f;
        private const float CrashVertical = 6f, SteepSlopeDeg = 8f;
        // Per-difficulty values (set in OnShow). Hard keeps the original, tighter numbers.
        private float SafeVertical = 4f, SafeHorizontal = 3f, startAltitude = 450f, startVertical = -18f, startHorizontal = 3f;
        private const float AssistFallLimit = 12f, AssistFallAltitude = 100f;
        private const float CoachInterval = 1.5f;
        private const float HardLandingPowerFactor = 0.85f;
        private const float BaseZoneHalfWidth = 60f, MinZoneHalfWidth = 22f;
        private const float AssistGain = 0.8f, AssistMax = 1.5f;
        private const float MaxDt = 0.05f;

        // ----- View -----
        private const float GroundY = 170f;
        private const float CenterX = 960f;
        private const float FarScale = 1.25f, NearScale = 3.2f;
        private const float ReadoutInterval = 0.1f;
        private const float GaugeWidth = 320f;
        private const float GaugeMaxSpeed = 40f;
        private const float HBarMaxSpeed = 10f;
        private const float RadarRangeM = 400f;
        private const int RidgeLayers = 3, RidgePeaks = 10, RockCount = 9;

        private static readonly Color SkyTop = new Color32(0xB5, 0x60, 0x3F, 0xFF);
        private static readonly Color SkyHorizon = new Color32(0xE8, 0xB9, 0x8A, 0xFF);
        private static readonly Color HullColor = new Color(0.78f, 0.72f, 0.64f);
        private static readonly Color HullShadow = new Color(0.5f, 0.45f, 0.42f);
        private static readonly Color GroundColor = new Color(0.36f, 0.17f, 0.12f);

        private const string HintText = "Thrust: W, Up or Space.  Sides: A / D or arrows.  Esc: auto-land.";

        private enum Phase { Intro, Flying, Done }

        private RectTransform stage, world, lander, flame, flameCore, puffLeft, puffRight;
        private RectTransform zoneStrip, zoneLeft, zoneRight, zoneLabel;
        private readonly RectTransform[][] ridges = new RectTransform[RidgeLayers][];
        private readonly float[][] ridgeX = new float[RidgeLayers][];
        private readonly RectTransform[] rocks = new RectTransform[RockCount];
        private readonly float[] rockX = new float[RockCount];
        private UILabel altLabel, vLabel, hLabel, windLabel, kLabel, hint, zoneLabelText;
        private RectTransform vMarker, hMarker, windArrow, radarDot, radarZone;
        private UIBar fuelBar;
        private KitButton assistButton;
        private RectTransform card;
        private CanvasGroup cardGroup;
        private UILabel cardTitle, cardBody;
        private KitButton cardButton;

        private Phase phase;
        private float x, alt, vx, vy, fuel, fuelMax, thrustK, zoneHalf, windScale, windDir, wind;
        private float time, gustTimer, nextGust, readoutTimer, viewScale, camX, flicker;
        private bool assist, thrusting;
        private int outcome;

        public override ScreenId Id => ScreenId.LanderGame;
        public override bool ShowStarfield => false;

        public override void Build(RectTransform root)
        {
            UIKit.AddRaw(root, "Sky", ProcTex.GradientVertical(256, SkyTop, SkyHorizon), Color.white);
            stage = C1Layout.Stage(root);
            world = UIKit.Stretch(UIKit.Rect("World", stage));

            var sun = Img(world, "Sun Glow", ProcTex.GlowCircle, Palette.WithAlpha(Palette.Beige, 0.55f), new Vector2(300f, 900f), new Vector2(520f, 520f));
            sun.SetAsFirstSibling();

            Color[] ridgeColors =
            {
                new Color(0.74f, 0.47f, 0.36f), new Color(0.6f, 0.33f, 0.24f), new Color(0.47f, 0.24f, 0.17f)
            };
            for (int l = 0; l < RidgeLayers; l++)
            {
                ridges[l] = new RectTransform[RidgePeaks];
                ridgeX[l] = new float[RidgePeaks];
                for (int i = 0; i < RidgePeaks; i++)
                {
                    float w = 420f + 90f * ((i * 7 + l * 3) % 5) - l * 60f;
                    float h = 300f - l * 70f + 40f * ((i * 5 + l) % 4);
                    ridgeX[l][i] = -500f + i * 330f + 60f * ((i * 3 + l * 2) % 3);
                    ridges[l][i] = Img(world, "Ridge", ProcTex.Triangle, ridgeColors[l], new Vector2(ridgeX[l][i], GroundY - 10f), new Vector2(w, h));
                    ridges[l][i].pivot = new Vector2(0.5f, 0f);
                }
            }

            var ground = UIKit.Rect("Ground", world);
            UIKit.Place(ground, Vector2.zero, new Vector2(-3000f, -400f), new Vector2(8000f, GroundY + 400f));
            var groundImg = ground.gameObject.AddComponent<Image>();
            groundImg.color = GroundColor;
            groundImg.raycastTarget = false;
            var crust = UIKit.Rect("Ground Light Edge", world);
            UIKit.Place(crust, Vector2.zero, new Vector2(-3000f, GroundY - 6f), new Vector2(8000f, 6f));
            var crustImg = crust.gameObject.AddComponent<Image>();
            crustImg.color = new Color(0.62f, 0.33f, 0.22f);
            crustImg.raycastTarget = false;

            for (int i = 0; i < RockCount; i++)
            {
                rockX[i] = -420f + i * 105f + 30f * (i % 3);
                float size = 16f + 9f * (i % 4);
                rocks[i] = Img(world, "Rock", ProcTex.Circle, new Color(0.26f, 0.12f, 0.09f), Vector2.zero, new Vector2(size * 1.5f, size));
            }

            zoneStrip = Img(world, "Landing Zone", null, Palette.WithAlpha(Palette.MarsOrange, 0.9f), Vector2.zero, new Vector2(100f, 8f));
            zoneLeft = Img(world, "Zone Post L", null, Palette.Amber, Vector2.zero, new Vector2(6f, 46f));
            zoneRight = Img(world, "Zone Post R", null, Palette.Amber, Vector2.zero, new Vector2(6f, 46f));
            zoneLeft.pivot = zoneRight.pivot = new Vector2(0.5f, 0f);
            zoneGlow = Img(world, "Zone Glow", ProcTex.GlowCircle, Palette.WithAlpha(Palette.Amber, 0.3f), Vector2.zero, new Vector2(200f, 90f));
            chevronL = Img(world, "Zone Chevron", ProcTex.Triangle, Palette.Amber, Vector2.zero, new Vector2(30f, 24f));
            chevronR = Img(world, "Zone Chevron", ProcTex.Triangle, Palette.Amber, Vector2.zero, new Vector2(30f, 24f));
            chevronL.localEulerAngles = chevronR.localEulerAngles = new Vector3(0f, 0f, 180f);
            for (int i = 0; i < guideDots.Length; i++)
                guideDots[i] = Img(world, "Guide Dot", ProcTex.Circle, Palette.WithAlpha(Palette.Beige, 0.5f), Vector2.zero, new Vector2(8f, 8f));
            var zl = UIKit.Label(world, "LANDING ZONE", Style.SmallSize, Palette.Beige, true, TextAnchor.MiddleCenter);
            zoneLabel = zl.Rect;
            zoneLabelText = zl;
            UIKit.PlaceCentered(zoneLabel, Vector2.zero, Vector2.zero, new Vector2(460f, 30f));

            BuildLander();
            BuildHud();
            BuildControls();
            BuildCard();
        }

        private static RectTransform Img(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var rt = UIKit.Rect(name, parent);
            UIKit.PlaceCentered(rt, Vector2.zero, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static RectTransform Part(Transform parent, string name, Color color, Vector2 pos, Vector2 size, float radius, float rotation = 0f)
        {
            var rt = UIKit.Rect(name, parent);
            UIKit.PlaceCentered(rt, new Vector2(0.5f, 0f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            UIKit.MakeRounded(img, ProcTex.RoundedFill, radius);
            rt.localEulerAngles = new Vector3(0f, 0f, rotation);
            return rt;
        }

        private void BuildLander()
        {
            lander = UIKit.Rect("Lander", world);
            UIKit.Place(lander, Vector2.zero, Vector2.zero, new Vector2(10f, 10f));
            lander.pivot = new Vector2(0.5f, 0f);

            flame = Img(lander, "Flame", ProcTex.Triangle, Palette.WithAlpha(Palette.MarsOrange, 0.9f), Vector2.zero, new Vector2(34f, 90f));
            flame.anchorMin = flame.anchorMax = new Vector2(0.5f, 0f);
            flame.pivot = new Vector2(0.5f, 0f);
            flame.localEulerAngles = new Vector3(0f, 0f, 180f);
            flame.anchoredPosition = new Vector2(0f, 22f);
            flameCore = Img(flame, "Core", ProcTex.Triangle, Palette.WithAlpha(Palette.Beige, 0.95f), Vector2.zero, new Vector2(14f, 50f));
            flameCore.anchorMin = flameCore.anchorMax = new Vector2(0.5f, 0f);
            flameCore.pivot = new Vector2(0.5f, 0f);
            flameCore.anchoredPosition = Vector2.zero;

            Part(lander, "Leg L", HullShadow, new Vector2(-44f, 22f), new Vector2(8f, 52f), 3f, -32f);
            Part(lander, "Leg R", HullShadow, new Vector2(44f, 22f), new Vector2(8f, 52f), 3f, 32f);
            Part(lander, "Foot L", HullColor, new Vector2(-58f, 3f), new Vector2(30f, 7f), 3f);
            Part(lander, "Foot R", HullColor, new Vector2(58f, 3f), new Vector2(30f, 7f), 3f);
            Part(lander, "Nozzle", HullShadow, new Vector2(0f, 30f), new Vector2(26f, 18f), 4f);
            Part(lander, "Body", HullColor, new Vector2(0f, 62f), new Vector2(96f, 50f), 12f);
            Part(lander, "Body Shade", Palette.WithAlpha(HullShadow, 0.55f), new Vector2(14f, 52f), new Vector2(66f, 26f), 8f);
            Part(lander, "Stripe", Palette.Rust, new Vector2(0f, 44f), new Vector2(96f, 6f), 2f);
            Part(lander, "Cabin", HullColor, new Vector2(0f, 98f), new Vector2(54f, 30f), 12f);
            Part(lander, "Tank L", Palette.BurntOrange, new Vector2(-56f, 62f), new Vector2(20f, 36f), 9f);
            Part(lander, "Tank R", Palette.BurntOrange, new Vector2(56f, 62f), new Vector2(20f, 36f), 9f);
            Part(lander, "Boom", HullShadow, new Vector2(34f, 118f), new Vector2(4f, 34f), 2f, -20f);
            var dish = Img(lander, "Dish", ProcTex.Circle, HullColor, Vector2.zero, new Vector2(22f, 22f));
            dish.anchorMin = dish.anchorMax = new Vector2(0.5f, 0f);
            dish.anchoredPosition = new Vector2(42f, 136f);
            var window = Img(lander, "Window", ProcTex.Circle, new Color(0.42f, 0.66f, 0.7f), Vector2.zero, new Vector2(18f, 18f));
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0f);
            window.anchoredPosition = new Vector2(0f, 98f);

            puffLeft = Img(lander, "Side Puff L", ProcTex.GlowCircle, Palette.WithAlpha(Palette.Beige, 0.8f), Vector2.zero, new Vector2(46f, 22f));
            puffLeft.anchorMin = puffLeft.anchorMax = new Vector2(0.5f, 0f);
            puffLeft.anchoredPosition = new Vector2(-84f, 64f);
            puffRight = Img(lander, "Side Puff R", ProcTex.GlowCircle, Palette.WithAlpha(Palette.Beige, 0.8f), Vector2.zero, new Vector2(46f, 22f));
            puffRight.anchorMin = puffRight.anchorMax = new Vector2(0.5f, 0f);
            puffRight.anchoredPosition = new Vector2(84f, 64f);
        }

        private void BuildHud()
        {
            var hud = C1Layout.Glass(stage, 40f, 120f, 440f, 640f).rectTransform;
            C1Layout.Caption(hud, "DESCENT");
            altLabel = HudLabel(hud, 46f, Style.Heading2Size, Palette.Text, true);
            vLabel = HudLabel(hud, 92f, 24f, Palette.Text, true);

            var gauge = UIKit.Rect("V Gauge", hud);
            C1Layout.TopLeft(gauge, 24f, 134f, GaugeWidth, 26f);
            float safeEnd = GaugeFraction(SafeVertical), hardEnd = GaugeFraction(CrashVertical);
            Segment(gauge, 0f, safeEnd, Palette.Success);
            Segment(gauge, safeEnd, hardEnd, Palette.Amber);
            Segment(gauge, hardEnd, 1f, Palette.Danger);
            vMarker = Marker(gauge);

            hLabel = HudLabel(hud, 172f, 22f, Palette.Text, true);
            var hBar = UIKit.Rect("H Bar", hud);
            C1Layout.TopLeft(hBar, 24f, 210f, GaugeWidth, 22f);
            Segment(hBar, 0f, 1f, Palette.BarTrack);
            float safeHalf = SafeHorizontal / HBarMaxSpeed * 0.5f;
            Segment(hBar, 0.5f - safeHalf, 0.5f + safeHalf, Palette.Success);
            hMarker = Marker(hBar);

            fuelBar = UIKit.Bar(hud, "LANDING FUEL", Palette.ResourceGradient());
            C1Layout.TopLeft((RectTransform)fuelBar.transform, 24f, 250f, GaugeWidth, Style.BarHeight);

            windLabel = HudLabel(hud, 330f, Style.SmallSize, Palette.Text, false);
            windArrow = UIKit.Rect("Wind Arrow", hud);
            C1Layout.TopLeft(windArrow, 20f, 366f, 40f, 28f);
            windArrow.pivot = new Vector2(0.5f, 0.5f);
            windArrow.anchoredPosition = new Vector2(190f, -384f);
            var arrowImg = windArrow.gameObject.AddComponent<Image>();
            arrowImg.sprite = ProcTex.Triangle;
            arrowImg.color = Palette.Cyan;
            arrowImg.raycastTarget = false;

            kLabel = HudLabel(hud, 420f, Style.MinSize, Palette.MutedText, false);
            kLabel.Rect.sizeDelta = new Vector2(360f, 84f);
            kLabel.Align = TextAnchor.UpperLeft;

            var radar = C1Layout.Glass(stage, 1480f, 120f, 1880f, 380f).rectTransform;
            C1Layout.Caption(radar, "TERRAIN RADAR");
            var radarGround = UIKit.Rect("Radar Ground", radar);
            UIKit.Place(radarGround, Vector2.zero, new Vector2(20f, 30f), new Vector2(360f, 3f));
            var rg = radarGround.gameObject.AddComponent<Image>();
            rg.color = Palette.Cyan;
            rg.raycastTarget = false;
            radarZone = UIKit.Rect("Radar Zone", radar);
            UIKit.PlaceCentered(radarZone, Vector2.zero, new Vector2(200f, 31f), new Vector2(40f, 9f));
            var rz = radarZone.gameObject.AddComponent<Image>();
            rz.color = Palette.MarsOrange;
            rz.raycastTarget = false;
            radarDot = UIKit.Rect("Radar Lander", radar);
            UIKit.PlaceCentered(radarDot, Vector2.zero, new Vector2(200f, 200f), new Vector2(14f, 14f));
            var rd = radarDot.gameObject.AddComponent<Image>();
            rd.sprite = ProcTex.Circle;
            rd.color = Palette.Beige;
            rd.raycastTarget = false;
        }

        private static UILabel HudLabel(RectTransform hud, float y, float size, Color color, bool bold)
        {
            var label = UIKit.Label(hud, string.Empty, size, color, bold, TextAnchor.MiddleLeft);
            C1Layout.TopLeft(label.Rect, 24f, y, 352f, size + 12f);
            label.AutoSize();
            return label;
        }

        private static void Segment(RectTransform bar, float from, float to, Color color)
        {
            var rt = UIKit.Rect("Segment", bar);
            rt.anchorMin = new Vector2(from, 0f);
            rt.anchorMax = new Vector2(to, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static RectTransform Marker(RectTransform bar)
        {
            var rt = UIKit.Rect("Marker", bar);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(8f, 16f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Palette.Beige;
            img.raycastTarget = false;
            return rt;
        }

        private static float GaugeFraction(float speed) => Mathf.Sqrt(Mathf.Clamp01(speed / GaugeMaxSpeed));

        private void BuildControls()
        {
            var hintBack = UIKit.AddRounded(stage, "Hint Scrim", Palette.WithAlpha(Palette.NightNavy, 0.78f), 10f);
            UIKit.Anchor(hintBack.rectTransform, C1Layout.Anchors(440f, 1000f, 1230f, 1056f));
            hint = UIKit.Label(hintBack.rectTransform, HintText, 20f, Palette.Beige, false, TextAnchor.MiddleCenter);
            UIKit.Stretch(hint.Rect, 16f, 4f, 16f, 4f);
            hint.AutoSize();

            holdButtons[0] = HoldButton("LEFT (A)", GameKey.Left, 1250f);
            holdButtons[1] = HoldButton("THRUST (W)", GameKey.Thrust, 1464f);
            holdButtons[2] = HoldButton("RIGHT (D)", GameKey.Right, 1678f);

            var coachBack = UIKit.AddRounded(stage, "Coach Scrim", Palette.WithAlpha(Palette.NightNavy, 0.85f), 12f);
            UIKit.Anchor(coachBack.rectTransform, C1Layout.Anchors(520f, 120f, 1400f, 184f));
            coachBox = coachBack.rectTransform;
            coach = UIKit.Label(coachBox, string.Empty, 26f, Palette.Beige, true, TextAnchor.MiddleCenter);
            UIKit.Stretch(coach.Rect, 20f, 4f, 20f, 4f);
            coach.AutoSize();

            assistButton = UIKit.Button(stage, string.Empty, ButtonStyle.Secondary, () => { assist = !assist; RefreshAssist(); });
            UIKit.Anchor((RectTransform)assistButton.transform, C1Layout.Anchors(40f, 986f, 420f, 1056f));
            assistButton.Label.Size = Style.SmallSize;
            UIKit.Tooltip(assistButton.gameObject, "Stabilise assist damps sideways speed automatically.");
        }

        private KitButton HoldButton(string text, GameKey key, float left)
        {
            var b = UIKit.Button(stage, text, ButtonStyle.Secondary, null);
            UIKit.Anchor((RectTransform)b.transform, C1Layout.Anchors(left, 960f, left + 204f, 1056f));
            b.Label.Size = 22f;
            var trigger = b.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerDown, () => InputShim.SetVirtual(key, true));
            AddTrigger(trigger, EventTriggerType.PointerUp, () => InputShim.SetVirtual(key, false));
            AddTrigger(trigger, EventTriggerType.PointerExit, () => InputShim.SetVirtual(key, false));
            return b;
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, System.Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        private void BuildCard()
        {
            var bg = UIKit.Panel(stage, C1Layout.Anchors(520f, 250f, 1400f, 760f), Palette.WithAlpha(Palette.PanelOpaque, 0.94f), Palette.CyanBorder);
            card = bg.rectTransform;
            cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            cardTitle = UIKit.Label(card, string.Empty, Style.HeadingSize, Palette.Text, true, TextAnchor.UpperLeft);
            UIKit.Stretch(cardTitle.Rect, 40f, 0f, 40f, 30f);
            cardBody = UIKit.Label(card, string.Empty, 22f, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(cardBody.Rect, 40f, 116f, 40f, 100f);
            cardBody.AutoSize();
            // Three large picture tiles for the intro: thrust, steer, touch down.
            introTiles = UIKit.Rect("Intro Tiles", card);
            C1Layout.TopLeft(introTiles, 40f, 92f, 800f, 120f);
            string[] words = { "THRUST", "STEER", "LAND SOFT" };
            Color[] colors = { Palette.MarsOrange, Palette.Cyan, Palette.Success };
            for (int i = 0; i < 3; i++)
            {
                var tile = UIKit.AddRounded(introTiles, "Tile", Palette.WithAlpha(Palette.NightNavy, 0.9f), 12f).rectTransform;
                C1Layout.TopLeft(tile, i * 270f, 0f, 256f, 120f);
                var icon = UIKit.Rect("Icon", tile);
                UIKit.PlaceCentered(icon, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(52f, 52f));
                var img = icon.gameObject.AddComponent<Image>();
                img.sprite = i == 2 ? ProcTex.Circle : ProcTex.Triangle; img.color = colors[i]; img.raycastTarget = false;
                if (i == 1) icon.localEulerAngles = new Vector3(0f, 0f, 90f);
                if (i == 0) demoIcon = icon;
                var word = UIKit.Label(tile, (i + 1) + ". " + words[i], 22f, colors[i], true, TextAnchor.LowerCenter);
                UIKit.Stretch(word.Rect, 16f, 16f, 16f, 16f);
            }
            cardButton = UIKit.Button(card, "Start descent", ButtonStyle.Primary, OnCardButton);
            UIKit.Place((RectTransform)cardButton.transform, new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(420f, 76f));
        }

        private RectTransform introTiles, demoIcon, coachBox, zoneGlow, chevronL, chevronR;
        private readonly RectTransform[] guideDots = new RectTransform[8];
        private UILabel coach;
        private KitButton[] holdButtons = new KitButton[3];
        private static readonly GameKey[] HoldKeys = { GameKey.Left, GameKey.Thrust, GameKey.Right };

        private void SetIntroTiles(bool on)
        {
            introTiles.gameObject.SetActive(on);
            UIKit.Stretch(cardBody.Rect, 40f, 116f, 40f, on ? 226f : 100f);
        }

        public override void OnShow()
        {
            SetIntroTiles(true);
            phase = Phase.Intro;
            outcome = 0;
            autoLanded = false;
            fuelMax = 0f;
            PauseMenu.SkipRequested -= OnSkip;
            PauseMenu.SkipRequested += OnSkip;
            time = 0f; readoutTimer = 0f; gustTimer = 0f; nextGust = 5f; wind = 0f;
            int difficultyNow = GameRules.Difficulty();
            bool easy = difficultyNow == Balance.DifficultyEasy, hard = difficultyNow == Balance.DifficultyHard;
            startAltitude = hard ? StartAltitude : easy ? 450f : 500f;
            startVertical = hard ? StartVerticalSpeed : easy ? -18f : -24f;
            startHorizontal = hard ? StartHorizontalSpeed : easy ? 3f : 5f;
            SafeVertical = hard ? 3f : easy ? 4f : 3.5f;
            SafeHorizontal = hard ? 2f : easy ? 3f : 2.5f;
            retryUsed = hard;
            ResetFlight();
            windDir = Random.value < 0.5f ? -1f : 1f;

            int difficulty = GameRules.Difficulty();
            float massRatio = GameState.capacity > 0 ? GameState.massUsed / GameState.capacity : 0.8f;
            thrustK = Mathf.Clamp(2.4f - 0.9f * massRatio, 1.3f, 2.4f);
            fuelMax = FuelBase + FuelPerTransitFuel * Mathf.Max(0f, GameState.fuelLeft);
            fuel = fuelMax;

            var site = GameRules.Site();
            float slope = site != null ? site.slopeDeg : 3f;
            float rock = site != null ? site.rockPct : 10f;
            float shrink = 1f - 0.35f * Mathf.Clamp01(slope / 10f) - 0.35f * Mathf.Clamp01(rock / 25f);
            float difficultyZone = difficulty == Balance.DifficultyEasy ? 1.6f : difficulty == Balance.DifficultyHard ? 0.8f : 1.3f;
            zoneHalf = Mathf.Max(MinZoneHalfWidth, BaseZoneHalfWidth * shrink * difficultyZone);
            float difficultyWind = difficulty == Balance.DifficultyEasy ? 0.7f : difficulty == Balance.DifficultyHard ? 1.3f : 1f;
            windScale = Mathf.Max(0.2f, CampaignState.landingWindScale) * difficultyWind;
            assist = true;
            RefreshAssist();

            viewScale = FarScale;
            camX = 0f;
            hint.Text = HintText;
            fuelBar.SetInstant(fuel, fuelMax);
            kLabel.Text = "Thrust margin x" + thrustK.ToString("0.00") + "\n(heavier ship = less margin)";

            cardTitle.Text = "HOW TO LAND";
            cardBody.Text =
                "1. Hold *THRUST* to slow your fall.\n" +
                "2. Press *LEFT* or *RIGHT* to line up with the yellow zone.\n" +
                "3. Touch down gently: *green* means safe (" + SafeVertical.ToString("0.#") + " m/s or less).\n\n" +
                "Why this matters: Mars gravity is *3.71 m/s2* (NASA Mars Fact Sheet). A heavier ship brakes more slowly.";
            cardButton.Text = "Start descent";
            ShowCard(true);
            UpdateView(0f);
            UpdateReadouts();
        }

        /// <summary>Puts the lander back at the top of the descent (first attempt and the backup attempt).</summary>
        private void ResetFlight()
        {
            x = Random.Range(-60f, 60f);
            alt = startAltitude;
            vy = startVertical;
            vx = Random.Range(-startHorizontal, startHorizontal);
            fuel = fuelMax > 0f ? fuelMax : fuel;
            outcome = 0;
            coachTimer = 0f;
        }

        private void OnSkip()
        {
            if (ScreenManager.Instance == null || ScreenManager.Instance.Current != this || phase == Phase.Done) return;
            // Auto-land for judges: a safe but unremarkable touchdown with a low quality score.
            ShowCard(false);
            phase = Phase.Flying;
            x = 0f; vx = 0f; vy = -SafeVertical * 0.9f; alt = 0.01f;
            autoLanded = true;
        }

        private bool retryUsed, autoLanded;
        private float coachTimer;
        private string coachShown;

        public override void OnHide()
        {
            PauseMenu.SkipRequested -= OnSkip;
            InputShim.SetVirtual(GameKey.Left, false);
            InputShim.SetVirtual(GameKey.Right, false);
            InputShim.SetVirtual(GameKey.Thrust, false);
            Particles.StopAll(world);
        }

        private void RefreshAssist() => assistButton.Text = assist ? "Stabilise assist: ON" : "Stabilise assist: off";

        private void ShowCard(bool show)
        {
            card.gameObject.SetActive(show);
            if (!show) return;
            card.SetAsLastSibling();
            cardGroup.alpha = 0f;
            Tween.To(0f, 1f, 0.35f, Ease.OutCubic, a => { if (cardGroup != null) cardGroup.alpha = a; });
            Tween.To(0.94f, 1f, 0.45f, Ease.OutBack, s => { if (card != null) card.localScale = new Vector3(s, s, 1f); });
        }

        private void OnCardButton()
        {
            if (phase == Phase.Intro)
            {
                phase = Phase.Flying;
                ShowCard(false);
                AudioSynth.Play(Sfx.Whoosh, 0.6f);
                return;
            }
            if (phase != Phase.Done) return;
            if (outcome == 3 && !retryUsed)
            {
                // Backup attempt: one free retry on Easy and Normal.
                retryUsed = true;
                ResetFlight();
                phase = Phase.Flying;
                ShowCard(false);
                return;
            }
            if (outcome == 3) Go(ScreenId.CampaignDebrief);
            else Go(ScreenId.Base);
        }

        public override void Tick(float dt)
        {
            if (PauseMenu.IsOpen || AlertManager.ModalOpen) return;
            dt = Mathf.Min(dt, MaxDt);
            // A short slow-motion beat over the last 10 m (skipped under Reduce motion).
            if (phase == Phase.Flying && alt < 10f && !GameSettings.ReduceMotion) dt *= 0.55f;
            time += dt;
            if (phase == Phase.Flying) Simulate(dt);
            else thrusting = false;
            UpdateView(dt);
            readoutTimer -= dt;
            if (readoutTimer <= 0f)
            {
                readoutTimer = ReadoutInterval;
                UpdateReadouts();
            }
        }

        private void Simulate(float dt)
        {
            // Wind: a slow swell plus occasional gusts, scaled by the forecast at the site.
            float swell = Mathf.Clamp01(0.4f + 0.35f * Mathf.Sin(time * 0.4f) + 0.25f * Mathf.Sin(time * 1.13f + 1f));
            nextGust -= dt;
            if (nextGust <= 0f)
            {
                gustTimer = GustSeconds;
                nextGust = Random.Range(6f, 10f);
            }
            float gust = 0f;
            if (gustTimer > 0f)
            {
                gustTimer -= dt;
                gust = GustExtra * Mathf.Sin(Mathf.Clamp01(gustTimer / GustSeconds) * Mathf.PI);
            }
            wind = windDir * (WindMax * swell + gust) * windScale;

            thrusting = fuel > 0f && InputShim.Held(GameKey.Thrust);
            float side = InputShim.Horizontal;
            float ay = (thrusting ? Gravity * thrustK : 0f) - Gravity;
            float ax = side * SideAcceleration + wind;
            if (assist)
            {
                ax -= Mathf.Clamp(vx * AssistGain, -AssistMax, AssistMax);
                // Gently limits the fall speed near the ground.
                if (alt < AssistFallAltitude && vy < -AssistFallLimit) ay += Mathf.Min(6f, (-vy - AssistFallLimit) * 1.5f);
            }
            if (thrusting) fuel = Mathf.Max(0f, fuel - BurnPerSecond * dt);

            vy += ay * dt;
            vx += ax * dt;
            alt += vy * dt;
            x += vx * dt;
            if (alt > startAltitude + 100f) { alt = startAltitude + 100f; vy = Mathf.Min(vy, 0f); }
            if (alt <= 0f) Touchdown();
        }

        private void Touchdown()
        {
            alt = 0f;
            float vs = Mathf.Abs(vy), hs = Mathf.Abs(vx);
            bool inZone = Mathf.Abs(x) <= zoneHalf;
            var site = GameRules.Site();
            bool steep = site != null && site.slopeDeg > SteepSlopeDeg;
            bool crash = vs > CrashVertical || (!inZone && steep);
            bool safe = !crash && vs <= SafeVertical && hs <= SafeHorizontal && inZone;
            outcome = crash ? 3 : safe ? 1 : 2;
            phase = Phase.Done;
            thrusting = false;

            if (autoLanded) outcome = 1;
            float quality = autoLanded ? 0.3f : outcome == 1 ? Mathf.Clamp(1f - 0.4f * (vs / SafeVertical) - 0.2f * (hs / SafeHorizontal), 0.4f, 1f)
                : outcome == 2 ? 0.3f : 0f;
            CampaignState.landingOutcome = outcome;
            CampaignState.landingVSpeed = vs;
            CampaignState.landingHSpeed = hs;
            CampaignState.landingQuality = quality;
            CampaignState.ScoreTask(quality);
            vx = 0f; vy = 0f;

            Vector2 foot = new Vector2(lander.anchoredPosition.x, GroundY + 6f);
            Particles.Emit(ParticlePreset.Dust, world, foot, outcome == 1 ? 24 : 40, 90f);
            Particles.Emit(ParticlePreset.Dust, world, foot + new Vector2(-50f, 0f), 12, 150f);
            Particles.Emit(ParticlePreset.Dust, world, foot + new Vector2(50f, 0f), 12, 30f);

            string speeds = "Fall speed *" + vs.ToString("0.0") + " m/s*. Drift *" + hs.ToString("0.0") + " m/s*. " +
                            (inZone ? "On target." : "*Off* the landing zone.");
            SetIntroTiles(false);
            if (outcome == 1)
            {
                AudioSynth.Play(Sfx.Success);
                ShakeScreen(6f * GameSettings.Motion, 0.3f);
                cardTitle.Text = autoLanded ? "AUTO-LANDING" : "SOFT LANDING";
                cardBody.Text = speeds + "\n\n" + (autoLanded ? "The autopilot landed for you. It is safe, but it scores *less* than flying it yourself."
                    : "Well flown: every system is *intact*. You slowed down in time and stayed over the zone.");
                cardButton.Text = "Continue to base";
            }
            else if (outcome == 2)
            {
                GameState.solarEfficiency *= HardLandingPowerFactor;
                GameState.landingDamage = Mathf.Max(GameState.landingDamage, 1f - HardLandingPowerFactor);
                AudioSynth.Play(Sfx.Fail, 0.7f);
                ShakeScreen(18f * GameSettings.Motion, 0.45f);
                Particles.Emit(ParticlePreset.Sparks, world, foot + new Vector2(0f, 30f), 14, 90f);
                cardTitle.Text = "HARD LANDING";
                cardBody.Text = speeds + "\n\n" + (vs > SafeVertical ? "You touched down *" + (vs - SafeVertical).ToString("0.0") + " m/s too fast*: the ship took damage. "
                    : !inZone ? "You landed *outside* the zone: the ship took damage. " : "You were *drifting* sideways too fast: the ship took damage. ") +
                    "Solar power on the surface is down *15%*.";
                cardButton.Text = "Continue to base";
            }
            else
            {
                if (retryUsed) GameRules.LoseMission("crashed on landing");
                AudioSynth.Play(Sfx.Fail);
                ShakeScreen(30f * GameSettings.Motion, 0.6f);
                Particles.Emit(ParticlePreset.Sparks, world, foot + new Vector2(0f, 30f), 30, 90f);
                cardTitle.Text = "CRASH";
                cardBody.Text = speeds + "\n\n" + (vs > CrashVertical
                    ? "Above *6 m/s* the lander cannot survive."
                    : "The lander came down *off the zone* on a steep slope and tipped over.") +
                    (retryUsed ? " The review board will study why." : "\n\nYou have one *backup attempt*. Hold THRUST earlier this time.");
                cardButton.Text = retryUsed ? "See the debrief" : "Backup attempt";
            }
            ShowCard(true);
        }

        private void UpdateView(float dt)
        {
            float zoom = 1f - Mathf.Clamp01((alt - 30f) / 300f);
            float targetScale = Mathf.Lerp(FarScale, NearScale, zoom);
            float k = dt > 0f ? 1f - Mathf.Exp(-4f * dt) : 1f;
            viewScale = Mathf.Lerp(viewScale, targetScale, k);
            camX = Mathf.Lerp(camX, x * Mathf.Lerp(0.5f, 0.9f, zoom), k);
            float s = viewScale;

            float landerScale = Mathf.Lerp(0.5f, 1.15f, (s - FarScale) / (NearScale - FarScale));
            lander.anchoredPosition = new Vector2(CenterX + (x - camX) * s, GroundY + alt * s);
            lander.localScale = new Vector3(landerScale, landerScale, 1f);
            float tilt = Mathf.Clamp(-vx * 1.2f, -12f, 12f) * (phase == Phase.Done ? 0f : 1f);
            if (outcome == 3) tilt = 38f;
            lander.localEulerAngles = new Vector3(0f, 0f, tilt);

            flicker = 0.85f + 0.15f * Mathf.Sin(time * 47f) * Mathf.Sin(time * 31f);
            float flameLevel = thrusting ? flicker : 0f;
            flame.localScale = new Vector3(flameLevel > 0f ? 1f : 0f, flameLevel, 1f);
            float side = phase == Phase.Flying ? InputShim.Horizontal : 0f;
            puffLeft.localScale = side > 0f ? Vector3.one * flicker : Vector3.zero;
            puffRight.localScale = side < 0f ? Vector3.one * flicker : Vector3.zero;
            if (thrusting && alt < 40f && Time.frameCount % 4 == 0)
                Particles.Emit(ParticlePreset.Dust, world, new Vector2(lander.anchoredPosition.x, GroundY + 4f), 2, Time.frameCount % 8 == 0 ? 20f : 160f);

            float zoneX = CenterX - camX * s;
            zoneStrip.anchoredPosition = new Vector2(zoneX, GroundY);
            zoneStrip.sizeDelta = new Vector2(zoneHalf * 2f * s, 8f);
            zoneLeft.anchoredPosition = new Vector2(zoneX - zoneHalf * s, GroundY);
            zoneRight.anchoredPosition = new Vector2(zoneX + zoneHalf * s, GroundY);
            zoneLabel.anchoredPosition = new Vector2(zoneX, GroundY - 34f);
            zoneGlow.anchoredPosition = new Vector2(zoneX, GroundY + 6f);
            zoneGlow.sizeDelta = new Vector2(zoneHalf * 2.6f * s, 90f);
            float bobY = GroundY + 70f + Mathf.Sin(time * 3f) * 8f * GameSettings.Motion;
            chevronL.anchoredPosition = new Vector2(zoneX - zoneHalf * s * 0.5f, bobY);
            chevronR.anchoredPosition = new Vector2(zoneX + zoneHalf * s * 0.5f, bobY);
            bool flying = phase == Phase.Flying;
            for (int i = 0; i < guideDots.Length; i++)
            {
                // A dotted ghost path from the lander down to the middle of the zone.
                float t = (i + 1f) / (guideDots.Length + 1f);
                guideDots[i].gameObject.SetActive(flying && alt > 12f);
                guideDots[i].anchoredPosition = new Vector2(Mathf.Lerp(lander.anchoredPosition.x, zoneX, t * t), Mathf.Lerp(lander.anchoredPosition.y, GroundY + 8f, t));
            }
            for (int i = 0; i < holdButtons.Length; i++)
                if (holdButtons[i] != null) holdButtons[i].Fill.color = InputShim.Held(HoldKeys[i]) ? Palette.WithAlpha(Palette.MarsOrange, 0.9f) : Palette.Panel;
            if (demoIcon != null && introTiles.gameObject.activeInHierarchy)
                demoIcon.anchoredPosition = new Vector2(0f, -40f + Mathf.Sin(time * 2.5f) * 8f);
            coachBox.gameObject.SetActive(flying);
            coachTimer -= dt;
            if (flying && coachTimer <= 0f)
            {
                float fall = -vy;
                string line = fuel <= 0f ? "Fuel is empty. Steer with LEFT and RIGHT."
                    : fall > 14f ? "Too fast! Hold THRUST"
                    : Mathf.Abs(x) > zoneHalf && vx * x >= 0f ? (x > 0f ? "Zone is to your left: press LEFT" : "Zone is to your right: press RIGHT")
                    : Mathf.Abs(vx) > SafeHorizontal ? (vx > 0f ? "Drifting right: press LEFT" : "Drifting left: press RIGHT")
                    : alt < 12f && fall <= SafeVertical ? "Cut the engine, land softly"
                    : alt < 80f && fall <= SafeVertical + 2f ? "Almost there: ease off"
                    : fall > SafeVertical && alt < 150f ? "Slow down: hold THRUST"
                    : "Good. Line up with the yellow zone";
                if (line != coachShown) { coachShown = line; coach.Text = line; coachTimer = CoachInterval; }
            }

            for (int i = 0; i < RockCount; i++)
            {
                float rx = rockX[i];
                if (Mathf.Abs(rx) < zoneHalf + 14f) rx += Mathf.Sign(rx == 0f ? 1f : rx) * (zoneHalf + 30f);
                rocks[i].anchoredPosition = new Vector2(CenterX + (rx - camX) * s, GroundY + 2f);
                float rs = s / NearScale + 0.4f;
                rocks[i].localScale = new Vector3(rs, rs, 1f);
            }
            float motion = GameSettings.Motion;
            for (int l = 0; l < RidgeLayers; l++)
            {
                float parallax = (0.12f + 0.14f * l) * motion;
                float rise = 1f + (s - FarScale) * (0.05f + 0.05f * l);
                for (int i = 0; i < RidgePeaks; i++)
                {
                    ridges[l][i].anchoredPosition = new Vector2(ridgeX[l][i] - camX * s * parallax, GroundY - 10f);
                    ridges[l][i].localScale = new Vector3(rise, rise, 1f);
                }
            }
        }

        private void UpdateReadouts()
        {
            float vs = Mathf.Abs(vy), hs = Mathf.Abs(vx);
            altLabel.Text = "ALT " + Mathf.Max(0f, alt).ToString("0") + " m";
            string zoneWord = vs <= SafeVertical ? "SAFE" : vs <= CrashVertical ? "HARD" : "TOO FAST";
            vLabel.Text = "Falling " + vs.ToString("0") + " m/s  " + zoneWord;
            vLabel.Color = vs <= SafeVertical ? Palette.Success : vs <= CrashVertical ? Palette.Amber : Palette.Danger;
            vMarker.anchoredPosition = new Vector2(GaugeFraction(vs) * GaugeWidth, 0f);
            hLabel.Text = hs <= 0.3f ? "Drift: steady" : vx > 0f ? "Drift right: press LEFT" : "Drift left: press RIGHT";
            float off = Mathf.Abs(x) - zoneHalf;
            string zoneText = off <= 0f ? "LANDING ZONE: on target" : "LANDING ZONE: " + off.ToString("0") + " m " + (x > 0f ? "left" : "right");
            if (zoneLabelText != null && zoneLabelText.Text != zoneText) zoneLabelText.Text = zoneText;
            hLabel.Color = hs <= SafeHorizontal ? Palette.Text : Palette.Amber;
            hMarker.anchoredPosition = new Vector2((0.5f + Mathf.Clamp(vx / HBarMaxSpeed, -1f, 1f) * 0.5f) * GaugeWidth, 0f);
            fuelBar.SetValue(fuel, fuelMax);
            windLabel.Text = "Wind " + Mathf.Abs(wind).ToString("0.0") + " m/s2 " + (wind < 0f ? "to the left" : "to the right");
            windArrow.localEulerAngles = new Vector3(0f, 0f, wind < 0f ? 90f : -90f);
            float arrow = 0.5f + Mathf.Clamp01(Mathf.Abs(wind) / 2.2f);
            windArrow.localScale = new Vector3(arrow, arrow, 1f);

            radarDot.anchoredPosition = new Vector2(200f + Mathf.Clamp(x / RadarRangeM, -1f, 1f) * 180f,
                34f + Mathf.Clamp01(alt / (startAltitude + 100f)) * 170f);
            radarZone.sizeDelta = new Vector2(Mathf.Max(10f, zoneHalf * 2f / RadarRangeM * 180f), 9f);
            if (fuel <= 0f && phase == Phase.Flying) hint.Text = "Landing fuel is *empty*. Side thrusters still work.";
        }
    }
}
