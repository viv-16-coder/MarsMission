// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Mars Base and Colony (S7): a walkable surface about five screens wide, 20 sols with time controls, weather
    /// visuals, a sol planner at dawn, the four core tasks, and the colony economy run by <see cref="ColonySim"/>.
    /// </summary>
    public sealed class ColonyScreen : GameScreen
    {
        private const float WorldW = 9600f, Ground = 190f, SolSeconds = 45f, ShowcaseSolSeconds = 14f;
        private const float XLander = 500f, XHab = 1400f, XLab = 1750f, XSolar = 2500f, XShed = 3800f, XDish = 4400f, XGreen = 5100f,
            XWater = 5900f, XGarage = 6700f, XPit = 7500f, XDrill = 8500f, XOutcrop = 9200f;
        private static readonly string[] Hints =
        {
            "Sol 1: walk right to the *Solar Field* and place your panels.", "Sol 2: align the *Comms Dish* and send data home.",
            "Sol 3: take the rover from the *Garage* and collect a sample.", "Sol 4: carry the sample to the *Lab* and analyse it.",
            "Sol 5: open the dashboard (*Tab*), Colony tab, and choose an ice site.", "Sol 6: build the *Ice Drill* and the *Purifier* (Water Plant).",
            "Sol 7: build the *Greenhouse*, then plant crops from the Food tab.", "Sol 8: check your panels for dust and *clean* them."
        };

        private WalkWorld world;
        private ColonySim sim;
        private RectTransform stage, hud, planner, far, mid;
        private RawImage sky;
        private Image nightTint, haze, alertBar;
        private readonly RectTransform[] streaks = new RectTransform[10];
        private UILabel solLabel, weatherLabel, hintLabel, alertLabel, plannerTitle, plannerBody, speedLabel;
        private readonly Image[] stockFill = new Image[4];
        private readonly UILabel[] stockValue = new UILabel[4];
        private readonly Image[] panelImg = new Image[ColonyBalance.MaxPanels];
        private readonly Image[] panelDust = new Image[ColonyBalance.MaxPanels];
        private readonly Interactable[] panelItem = new Interactable[ColonyBalance.MaxPanels];
        private Interactable garage, lab, greenhouse, water, drill, dish, pit;
        private Image greenhouseDome, drillRig, waterTank;
        private RectTransform dishHead, rover;
        private readonly ForecastStrip forecast = new ForecastStrip();
        private readonly WeatherDay[] forecastBuffer = new WeatherDay[6];
        private float speed = 1f, uiTimer, alertTimer, time, replyTimer;
        private bool ended, hasSample;
        private string lastHint;

        public override ScreenId Id => ScreenId.Colony;
        public override bool ShowStarfield => false;

        public override void Build(RectTransform root)
        {
            sky = UIKit.AddRaw(root, "Mars Sky", Draw.GradientTex(new Color32(0xB5, 0x60, 0x3F, 0xFF), new Color32(0xE8, 0xB9, 0x8A, 0xFF)), Color.white);
            stage = C1Layout.Stage(root);
            far = Draw.Node(stage, "Far Mountains", 0f, 0f, 4000f, 1080f);
            mid = Draw.Node(stage, "Mid Ridges", 0f, 0f, 6000f, 1080f);
            Draw.Shape(stage, "Sun", ProcTex.GlowCircle, 1300f, 700f, 320f, 320f, new Color(1f, 0.95f, 0.85f, 0.6f)).transform.SetAsFirstSibling();
            for (int i = 0; i < 12; i++)
                Draw.Shape(far, "Mountain", ProcTex.Triangle, i * 340f - 100f, Ground + 60f, 620f, 240f + (i * 53 % 120), new Color(0.62f, 0.38f, 0.3f, 0.75f));
            for (int i = 0; i < 16; i++)
                Draw.Shape(mid, "Ridge", ProcTex.Circle, i * 390f - 150f, Ground - 150f, 700f, 330f + (i * 37 % 90), new Color(0.5f, 0.26f, 0.18f, 0.95f));

            world = new WalkWorld { JumpGravity = 900f, JumpSpeed = 620f };
            world.Build(stage, WorldW);
            world.Viewport.GetComponent<Image>().raycastTarget = true;
            world.Footstep = v => { AudioSynth.Play(Sfx.UiHover, 0.3f, 0.4f); Particles.Emit(ParticlePreset.Dust, world.Props, world.Pos, 3); };
            Draw.Gradient(world.Back, "Ground", 0f, 0f, WorldW, Ground, new Color(0.62f, 0.33f, 0.2f), new Color(0.34f, 0.16f, 0.1f));
            Draw.Box(world.Back, "Ground Rim Light", 0f, Ground - 3f, WorldW, 3f, new Color(1f, 0.82f, 0.6f, 0.45f), 0f);
            for (int i = 0; i < 60; i++)
            {
                float rx = (i * 163.7f) % WorldW, s = 18f + (i * 29 % 40);
                Draw.Shape(world.Back, "Rock", ProcTex.Circle, rx, Ground - s * 0.35f, s * 1.5f, s, new Color(0.3f, 0.15f, 0.1f));
            }
            world.AddFloor(Ground, 0f, WorldW);
            BuildSites();
            for (int i = 0; i < 8; i++)
                Draw.Shape(world.Front, "Foreground Rock", ProcTex.Circle, i * 1250f + 300f, -60f, 260f, 150f, new Color(0.12f, 0.06f, 0.05f, 0.95f));

            nightTint = UIKit.AddImage(stage, "Night Grade", null, new Color(0.04f, 0.1f, 0.2f, 0f));
            haze = UIKit.AddImage(stage, "Weather Haze", null, new Color(0.7f, 0.45f, 0.25f, 0f));
            for (int i = 0; i < streaks.Length; i++)
                streaks[i] = Draw.Box(stage, "Dust Streak", 0f, 150f + i * 86f, 420f, 5f, new Color(0.9f, 0.7f, 0.5f, 0.22f), 2f).rectTransform;
            BuildHud();
        }

        private Interactable Site(string label, float x, float w, float h, Color color, System.Action<Interactable> use, string sign, float hold = 0f)
        {
            Draw.Shape(world.Props, "Contact Shadow", ProcTex.Circle, x - w * 0.6f, Ground - 14f, w * 1.2f, 28f, new Color(0f, 0f, 0f, 0.3f));
            var body = Draw.Box(world.Props, sign, x - w * 0.5f, Ground, w, h, color, 16f);
            Draw.Box(body.transform, "Rim Light", 4f, h - 6f, w - 8f, 3f, new Color(1f, 0.9f, 0.75f, 0.5f), 1f);
            var plate = Draw.Box(world.Props, "Sign", x - 150f, Ground + h + 26f, 300f, 38f, Palette.WithAlpha(Palette.NightNavy, 0.85f), 8f);
            Draw.Text(plate.transform, sign, 0f, 0f, 300f, 38f, 20f, Palette.Beige, true);
            var it = world.AddItem(sign, label, x, Ground, use, hold);
            it.Radius = Mathf.Max(140f, w * 0.6f);
            it.Visual = body.rectTransform;
            return it;
        }

        private void BuildSites()
        {
            Color metal = new Color(0.72f, 0.68f, 0.62f), dark = new Color(0.3f, 0.3f, 0.38f);
            Site("Lander: mission log", XLander, 220f, 150f, metal, _ => UIKit.Toast("Lander secured. Landing quality: " + Mathf.RoundToInt(CampaignState.landingQuality * 100f) + "%."), "LANDER");
            Draw.Box(world.Props, "Lander Leg", XLander - 140f, Ground, 12f, 70f, dark, 3f);
            Draw.Box(world.Props, "Lander Leg", XLander + 128f, Ground, 12f, 70f, dark, 3f);
            Site("Habitat: open dashboard", XHab, 420f, 230f, new Color(0.8f, 0.76f, 0.68f), _ => OpenDash(0), "HABITAT");
            Draw.Box(world.Props, "Airlock", XHab + 150f, Ground, 70f, 130f, dark, 20f);
            lab = Site("Lab: analyse sample", XLab, 180f, 170f, new Color(0.6f, 0.66f, 0.72f), OnLab, "LAB");
            for (int i = 0; i < ColonyBalance.MaxPanels; i++)
            {
                int index = i;
                float x = XSolar + i * 180f;
                Draw.Box(world.Props, "Panel Post", x - 5f, Ground, 10f, 80f, dark, 2f);
                Draw.Box(world.Props, "Panel Slot", x - 70f, Ground + 76f, 140f, 8f, Palette.WithAlpha(Palette.Cyan, 0.4f), 2f);
                panelImg[i] = Draw.Box(world.Props, "Solar Panel", x - 75f, Ground + 80f, 150f, 70f, new Color(0.13f, 0.2f, 0.4f), 4f);
                Draw.Box(panelImg[i].transform, "Cell Line", 50f, 0f, 2f, 70f, Palette.WithAlpha(Palette.Cyan, 0.5f), 1f);
                Draw.Box(panelImg[i].transform, "Cell Line", 100f, 0f, 2f, 70f, Palette.WithAlpha(Palette.Cyan, 0.5f), 1f);
                Draw.Box(panelImg[i].transform, "Glint", 6f, 60f, 138f, 3f, new Color(1f, 1f, 1f, 0.45f), 1f);
                panelDust[i] = Draw.Box(panelImg[i].transform, "Dust Coat", 0f, 0f, 150f, 70f, new Color(0.75f, 0.5f, 0.32f, 0f), 4f);
                panelImg[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 8f);
                panelItem[i] = world.AddItem("panel" + i, "Solar panel", x, Ground, _ => OnPanel(index));
                panelItem[i].Radius = 85f;
            }
            var field = Draw.Box(world.Props, "Sign", XSolar + 300f, Ground + 190f, 300f, 38f, Palette.WithAlpha(Palette.NightNavy, 0.85f), 8f);
            Draw.Text(field.transform, "SOLAR FIELD", 0f, 0f, 300f, 38f, 20f, Palette.Beige, true);
            Site("Power shed: power tab", XShed, 200f, 150f, dark, _ => OpenDash(3), "POWER SHED");
            dish = Site("Comms dish: align and send", XDish, 60f, 150f, dark, OnDish, "COMMS DISH");
            dishHead = Draw.Node(world.Props, "Dish Head", XDish, Ground + 160f, 0f, 0f);
            Draw.Shape(dishHead, "Dish", ProcTex.Circle, -90f, -20f, 180f, 70f, Palette.Beige);
            Draw.Box(dishHead, "Feed Horn", -3f, 30f, 6f, 60f, Palette.Sand, 2f);
            greenhouse = Site("Greenhouse", XGreen, 380f, 170f, new Color(0.5f, 0.74f, 0.62f, 0.55f), OnGreenhouse, "GREENHOUSE");
            greenhouseDome = greenhouse.Visual.GetComponent<Image>();
            water = Site("Water plant", XWater, 240f, 190f, new Color(0.42f, 0.6f, 0.76f), OnWater, "WATER PLANT");
            waterTank = water.Visual.GetComponent<Image>();
            garage = Site("Rover: drive to the outcrop and sample", XGarage, 300f, 140f, dark, OnRover, "ROVER GARAGE");
            rover = SceneryKit.Rover(world.Props, 200f, Palette.Sand);
            rover.anchorMin = rover.anchorMax = Vector2.zero; rover.pivot = new Vector2(0.5f, 0f);
            rover.anchoredPosition = new Vector2(XGarage + 260f, Ground);
            pit = Site("Regolith pit: dig", XPit, 320f, 26f, new Color(0.4f, 0.2f, 0.13f), OnPit, "REGOLITH PIT", 1.5f);
            drill = Site("Ice drill site", XDrill, 90f, 250f, new Color(0.55f, 0.55f, 0.6f), OnDrill, "ICE DRILL SITE");
            drillRig = drill.Visual.GetComponent<Image>();
            Site("Sample outcrop: survey", XOutcrop, 260f, 90f, new Color(0.45f, 0.24f, 0.2f), _ =>
            {
                sim.AddData(2f); UIKit.Toast("Outcrop surveyed: *+2* data points. Use the rover to drill a sample.");
            }, "OUTCROP", 1.5f);
        }

        private void BuildHud()
        {
            hud = UIKit.Stretch(UIKit.Rect("Colony HUD", stage));
            var top = C1Layout.Glass(hud, 24f, 20f, 820f, 220f).rectTransform;
            top.GetComponent<Image>().raycastTarget = false;
            solLabel = Draw.Text(top, string.Empty, 24f, 142f, 420f, 40f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            weatherLabel = Draw.Text(top, string.Empty, 440f, 142f, 336f, 40f, 20f, Palette.Cyan, true, TextAnchor.MiddleRight);
            string[] names = { "OXYGEN", "WATER", "FOOD", "BATTERY" };
            for (int i = 0; i < 4; i++)
            {
                float x = 24f + i * 190f;
                Draw.Text(top, names[i], x, 108f, 110f, 28f, 18f, Palette.MutedText, true, TextAnchor.MiddleLeft);
                stockValue[i] = Draw.Text(top, "0", x + 100f, 108f, 70f, 28f, 18f, Palette.Text, true, TextAnchor.MiddleRight);
                var track = Draw.Box(top, "Track", x, 88f, 170f, 14f, Palette.BarTrack, 5f);
                stockFill[i] = Draw.Box(track.transform, "Fill", 0f, 0f, 170f, 14f, Palette.Success, 5f);
            }
            hintLabel = Draw.Text(top, string.Empty, 24f, 10f, 750f, 70f, 20f, Palette.Text, false, TextAnchor.UpperLeft);

            var fc = C1Layout.Glass(hud, 840f, 20f, 1440f, 124f).rectTransform;
            fc.GetComponent<Image>().raycastTarget = false;
            forecast.Build(fc);

            alertBar = Draw.Box(hud, "Alert", 460f, 800f, 1000f, 56f, Palette.WithAlpha(Palette.NightNavy, 0.92f), 12f);
            UIKit.AddBorder(alertBar.transform, Palette.Amber, 12f);
            alertLabel = Draw.Text(alertBar.transform, string.Empty, 16f, 0f, 968f, 56f, 20f, Palette.Text, true);
            alertBar.gameObject.SetActive(false);

            var bar = C1Layout.Glass(hud, 24f, 968f, 1000f, 1056f).rectTransform;
            string[] labels = { "Pause", "1x", "3x", "10x" };
            float[] speeds = { 0f, 1f, 3f, 10f };
            for (int i = 0; i < 4; i++)
            {
                float s = speeds[i];
                var b = UIKit.Button(bar, labels[i], ButtonStyle.Secondary, () => SetSpeed(s));
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(16f + i * 130f, 0f), new Vector2(120f, 60f));
                ((RectTransform)b.transform).pivot = new Vector2(0f, 0.5f);
                b.Label.Size = 20f;
            }
            speedLabel = Draw.Text(bar, string.Empty, 540f, 14f, 150f, 60f, 20f, Palette.Cyan, true);
            var dash = UIKit.Button(bar, "Dashboard (Tab)", ButtonStyle.Primary, () => OpenDash(0));
            UIKit.Place((RectTransform)dash.transform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(270f, 60f));
            dash.Label.Size = 20f;
            ShipScreen.BuildTouch(hud, world);

            var p = UIKit.Panel(hud, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.WithAlpha(Palette.PanelOpaque, 0.96f), Palette.CyanBorder);
            planner = p.rectTransform;
            planner.sizeDelta = new Vector2(1040f, 520f);
            UIKit.AddRounded(planner, "Solid Backing", Palette.PanelOpaque, Style.PanelRadius).transform.SetAsFirstSibling();
            plannerTitle = Draw.Text(planner, string.Empty, 44f, 430f, 950f, 56f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            plannerBody = Draw.Text(planner, string.Empty, 44f, 120f, 950f, 300f, 22f, Palette.Text, false, TextAnchor.UpperLeft);
            var go = UIKit.Button(planner, "Start the sol", ButtonStyle.Primary, () => { planner.gameObject.SetActive(false); if (speed <= 0f) SetSpeed(1f); });
            UIKit.Place((RectTransform)go.transform, new Vector2(1f, 0f), new Vector2(-44f, 32f), new Vector2(300f, 70f));
            planner.gameObject.SetActive(false);
        }

        public override void OnShow()
        {
            ended = false; hasSample = false; time = 0f; replyTimer = 0f;
            sim = ColonySim.StartNew();
            sim.Alert += OnAlert;
            sim.SolStarted += OnSol;
            sim.Milestone += m => { UIKit.Toast("Milestone: *" + m + "*", 3.5f); AudioSynth.Play(Sfx.Success); };
            PauseMenu.SkipRequested -= OnSkip;
            PauseMenu.SkipRequested += OnSkip;
            HelpPanel.ShowMeRequested -= OnShowMe;
            HelpPanel.ShowMeRequested += OnShowMe;
            world.ClearInventory();
            world.SpawnActor(SuitKind.Eva, XLander + 200f, 0);
            if (CampaignState.showcase)
            {
                for (int i = 0; i < sim.panelsAvailable; i++) sim.PlacePanel(i);
                if (sim.Build(ColonyBuilding.Greenhouse)) { }
            }
            SetSpeed(1f);
            forecast.Invalidate();
            RefreshVisuals();
            OnSol(sim.sol);
        }

        public override void OnHide()
        {
            PauseMenu.SkipRequested -= OnSkip;
            HelpPanel.ShowMeRequested -= OnShowMe;
            ColonyDashboard.Close();
            MiniGame.Close();
            AlertManager.ClearBanner(null);
            Particles.StopAll(world.Props);
        }

        private void SetSpeed(float s)
        {
            speed = s;
            speedLabel.Text = s <= 0f ? "PAUSED" : "TIME " + s.ToString("0") + "x";
        }

        private void OpenDash(int tab) => ColonyDashboard.Open(stage, sim, tab);

        private void OnAlert(string text, int priority)
        {
            RouteAlert(text, priority);
            return;
#pragma warning disable CS0162

            alertLabel.Text = (priority >= 2 ? "CRITICAL: " : priority == 1 ? "WARNING: " : "INFO: ") + text;
            alertLabel.Color = priority >= 2 ? Palette.Danger : priority == 1 ? Palette.Amber : Palette.Text;
            alertBar.gameObject.SetActive(true);
            alertTimer = 6f;
            if (priority >= 1)
            {
                if (speed > 1f) SetSpeed(1f);
                AudioSynth.Play(priority >= 2 ? Sfx.Alarm : Sfx.RadioBlip, 0.5f);
            }
        }

#pragma warning restore CS0162
        /// <summary>Turns colony events into the right kind of message: popup, toast or banner.</summary>
        private void RouteAlert(string text, int priority)
        {
            if (speed > 1f && priority >= 1) SetSpeed(1f);
            if (text.Contains("has arrived"))
            {
                var today = sim.Today;
                int days = 1;
                while (sim.sol + days <= ColonyBalance.TotalSols && sim.weather.Truth(sim.sol + days).kind == today.kind) days++;
                AlertManager.Modal("weather" + sim.sol, today.severity >= 2 ? AlertSeverity.Critical : AlertSeverity.Warning,
                    WeatherSystem.Describe(today) + " has begun",
                    "Expected to last about *" + days + (days == 1 ? " sol" : " sols") + "*. " + WeatherSystem.EffectsText(today) + "\n" + WeatherSystem.Advice(today, 0),
                    () => OpenDash(4), () => OpenDash(3), "Shed loads", 5f);
            }
            else if (text.Contains("harvest-ready"))
                AlertManager.Modal("harvest", AlertSeverity.Info, "Harvest ready", text + "\nWalk to the *Greenhouse* and press E to harvest.",
                    () => Guide(greenhouse), null, "Fix it", SolSeconds);
            else if (text.Contains("is ready (level"))
                AlertManager.Modal("built" + text, AlertSeverity.Info, "Construction complete", text, () => OpenDash(5), null, "Fix it", 5f);
            else if (text.Contains("Storm damage"))
                AlertManager.Modal("damage", AlertSeverity.Warning, "Solar panel damaged", text + "\nWalk to the Solar Field and replace it.",
                    () => Guide(panelItem[0]), null, "Fix it", SolSeconds);
            else if (priority >= 2)
                AlertManager.Modal("zero" + text, AlertSeverity.Critical, "Supply at zero", text.Replace("CRITICAL: ", string.Empty) +
                    "\nIf it is still at zero after *one sol*, the mission fails.", () => OpenDash(0), null, "Fix it", SolSeconds);
            else AlertManager.Toast(text, priority >= 1 ? AlertSeverity.Warning : AlertSeverity.Info, text.StartsWith("FORECAST") ? "forecast" : null);
        }

        /// <summary>"Show me": marks a place with the pulsing ring and tells the player where it is.</summary>
        private void Guide(Interactable target)
        {
            if (target == null) return;
            ColonyDashboard.Close();
            target.IsTarget = true;
            guided = target;
            AlertManager.Toast("Follow the orange ring: it is to your " + (target.Pos.x > world.Pos.x ? "right" : "left") + ".", AlertSeverity.Info);
        }

        private Interactable guided;

        private void OnShowMe(string topic)
        {
            if (ScreenManager.Instance == null || ScreenManager.Instance.Current != this) return;
            switch (topic)
            {
                case "Water": if (!sim.surveyDone) OpenDash(5); else Guide(sim.Level(ColonyBuilding.Drill) == 0 ? drill : water); break;
                case "Food": Guide(sim.Level(ColonyBuilding.Greenhouse) == 0 ? greenhouse : pit); break;
                case "Oxygen": OpenDash(0); break;
                case "Power": Guide(panelItem[0]); break;
                case "Samples": Guide(hasSample ? lab : garage); break;
                case "Weather": OpenDash(4); break;
                default: AlertManager.Toast("That happens earlier in the mission. Here, follow the hint at the top left.", AlertSeverity.Info); break;
            }
        }

        private void OnSol(int sol)
        {
            if (sim == null || sim.finished || sim.lost) return;
            int n = sim.Forecast(forecastBuffer);
            string advice = string.Empty;
            for (int i = 0; i < n; i++)
            {
                if (forecastBuffer[i].kind == WeatherKind.Sunny) continue;
                advice = WeatherSystem.Advice(forecastBuffer[i], forecastBuffer[i].sol - sol);
                break;
            }
            if (advice.Length == 0) advice = "Clear skies ahead. A good time to build, drive and charge.";
            plannerTitle.Text = "Sol " + sol + " of " + ColonyBalance.TotalSols + ": dawn briefing";
            plannerBody.Text = "Today: *" + WeatherSystem.Describe(sim.Today) + "*.\n" + advice + "\n\n" +
                "Days of supply: oxygen *" + Days(ColonyResource.Oxygen) + "*, water *" + Days(ColonyResource.Water) + "*, food *" + Days(ColonyResource.Food) + "*.\n" +
                (sol <= Hints.Length ? Hints[sol - 1] : "Open colony: keep power, water and food ahead of the weather.");
            if (!CampaignState.showcase)
            {
                planner.gameObject.SetActive(true);
                planner.SetAsLastSibling();
                if (speed > 1f) SetSpeed(1f);
            }
            forecast.Invalidate();
        }

        private string Days(ColonyResource r)
        {
            float d = sim.DaysOfSupply(r);
            return d > 99f ? "99+" : d.ToString("0");
        }

        private void OnSkip()
        {
            if (ScreenManager.Instance == null || ScreenManager.Instance.Current != this || sim == null) return;
            MiniGame.Skip();
            planner.gameObject.SetActive(false);
            sim.Advance(1.001f - sim.solFraction);
        }

        // ---------- Site actions ----------

        private bool Outdoor()
        {
            if (!sim.OutdoorBlocked) return true;
            UIKit.Toast("Shelter-in-place is on. Outdoor work is halted.");
            return false;
        }

        private void OnPanel(int i)
        {
            if (!Outdoor()) return;
            var p = sim.panels[i];
            if (!p.placed)
            {
                if (sim.PlacePanel(i)) { AudioSynth.Play(Sfx.Success, 0.5f); UIKit.Toast("Solar panel deployed."); }
                else UIKit.Toast(sim.LastError);
            }
            else if (p.health < 0.7f)
            {
                UIKit.Toast(sim.ReplacePanel(i) ? "Damaged panel replaced with a spare part." : sim.LastError);
            }
            else if (p.dust > 0.08f)
            {
                MiniGame.Open(stage, MiniKind.Brush, "Clean the solar panel", "Dust blocks sunlight. This panel has lost *" +
                    Mathf.RoundToInt(p.dust * ColonyBalance.DustLoss * 100f) + "%* of its output.", a =>
                {
                    UIKit.Toast(sim.CleanPanel(i) ? "Panel clean: output restored." : sim.LastError);
                    RefreshVisuals();
                });
            }
            else UIKit.Toast("This panel is clean and healthy.");
            RefreshVisuals();
        }

        private void OnDish(Interactable it)
        {
            if (!Outdoor()) return;
            MiniGame.Open(stage, MiniKind.Peak, "Align the comms dish", "Find the signal peak, then your data is sent to Earth.", a =>
            {
                CampaignState.ScoreTask(a);
                sim.AlignDish(a);
                float sent = sim.SendData();
                if (sent <= 0f) { UIKit.Toast("Dish aligned at " + Mathf.RoundToInt(a * 100f) + "%. " + sim.LastError); return; }
                float delay = GameRules.SignalDelayMinutes(GameState.distanceMillionKm);
                UIKit.Toast(GameData.Text("base.transmitting").Replace("{X}", delay.ToString("0.0")), 3f);
                replyTimer = Mathf.Clamp(GameRules.CompressedDelaySeconds(delay), 3f, 9f);
            });
        }

        private void OnRover(Interactable it)
        {
            if (!Outdoor()) return;
            if (!sim.RoverAvailable) { UIKit.Toast("The rover is switched off (load shedding)."); return; }
            if (hasSample) { UIKit.Toast("Take the sample you have to the Lab first."); return; }
            bool drillTool = GameState.instrumentIds.Contains("drill");
            MiniGame.Open(stage, MiniKind.Timing, drillTool ? "Rover drill: depth and speed" : "Rover camera: frame the outcrop",
                "You drive to the outcrop (" + GameState.distanceToTargetKm.ToString("0") + " km) and collect a sample. Dust storms slow the rover.", a =>
            {
                CampaignState.ScoreTask(a);
                sim.Advance(0.06f / Mathf.Max(0.5f, WeatherSystem.RoverSpeed(sim.Today)));
                if (!sim.AddSample(a)) { UIKit.Toast(sim.LastError); return; }
                hasSample = true;
                world.Give("Sample", Palette.MarsOrange);
                world.Actor.SetCarry(true, Palette.MarsOrange);
                UIKit.Toast("Sample " + GameState.samples + " collected. Carry it to the *Lab*.");
            });
        }

        private void OnLab(Interactable it)
        {
            if (!world.Take("Sample")) { UIKit.Toast("Bring a sample from the rover first."); return; }
            hasSample = false;
            world.Actor.SetCarry(false, Palette.MarsOrange);
            float clarity = GameState.instrumentIds.Contains("spec") ? 0.95f : GameState.instrumentIds.Contains("radar") ? 0.7f : 0.4f;
            MiniGame.Open(stage, MiniKind.Spectrum, "Lab analysis", "Match the spectrum peaks to identify the mineral.", a =>
            {
                CampaignState.ScoreTask(a);
                sim.AddData(4f + 8f * a);
                UIKit.Toast(a > 0.5f ? "Mineral identified: *+" + (4f + 8f * a).ToString("0") + "* data points." : "Uncertain match: a few data points only.");
            }, clarity);
        }

        private void OnGreenhouse(Interactable it)
        {
            if (sim.Level(ColonyBuilding.Greenhouse) == 0 && !sim.IsBuilding(ColonyBuilding.Greenhouse))
            {
                UIKit.Toast(sim.Build(ColonyBuilding.Greenhouse) ? "Greenhouse under construction." : sim.LastError + " Cost: " + sim.CostText(ColonyBuilding.Greenhouse));
                return;
            }
            float food = sim.HarvestReady();
            if (food > 0f)
            {
                AudioSynth.Play(Sfx.Success);
                Particles.Emit(ParticlePreset.Glow, world.Props, new Vector2(XGreen, Ground + 120f), 14);
                UIKit.Toast("Harvest! *+" + food.ToString("0") + "* food.");
                return;
            }
            OpenDash(2);
        }

        private void OnWater(Interactable it)
        {
            if (sim.Level(ColonyBuilding.Purifier) == 0 && !sim.IsBuilding(ColonyBuilding.Purifier))
            {
                UIKit.Toast(sim.Build(ColonyBuilding.Purifier) ? "Purifier under construction." : sim.LastError + " Cost: " + sim.CostText(ColonyBuilding.Purifier));
                return;
            }
            OpenDash(1);
        }

        private void OnDrill(Interactable it)
        {
            if (!Outdoor()) return;
            if (!sim.surveyDone) { UIKit.Toast("Choose an ice site first (Colony tab)."); OpenDash(5); return; }
            if (sim.Level(ColonyBuilding.Drill) == 0 && !sim.IsBuilding(ColonyBuilding.Drill))
            {
                UIKit.Toast(sim.Build(ColonyBuilding.Drill) ? "Ice drill under construction." : sim.LastError + " Cost: " + sim.CostText(ColonyBuilding.Drill));
                return;
            }
            OpenDash(1);
        }

        private void OnPit(Interactable it)
        {
            if (!Outdoor()) return;
            float got = sim.CollectRegolith(3f);
            Particles.Emit(ParticlePreset.Dust, world.Props, new Vector2(XPit, Ground + 20f), 10);
            UIKit.Toast(got > 0f ? "Collected *" + got.ToString("0") + "* regolith. Process it into soil on the Food tab." : "Regolith store is full.");
        }

        // ---------- Tick ----------

        public override void Tick(float dt)
        {
            if (PauseMenu.IsOpen || sim == null || ended) return;
            dt = Mathf.Min(dt, 0.05f);
            float alertSlow = AlertManager.ModalOpen ? 1f / 3f : 1f;
            AlertManager.Supply("m.oxygen", "Oxygen", sim.Stock(ColonyResource.Oxygen) / sim.Cap(ColonyResource.Oxygen), "Keep life support powered. Open the dashboard to see how to make more.", () => OpenDash(0));
            AlertManager.Supply("m.water", "Water", sim.Stock(ColonyResource.Water) / sim.Cap(ColonyResource.Water), "Open the Water tab to see how to make more: find ice, drill, purify, recycle.", () => OpenDash(1));
            AlertManager.Supply("m.food", "Food", sim.Stock(ColonyResource.Food) / sim.Cap(ColonyResource.Food), "Open the Food tab: build a greenhouse, plant crops and harvest.", () => OpenDash(2));
            AlertManager.Supply("m.power", "Power", sim.Stock(ColonyResource.Power) / Mathf.Max(1f, sim.Cap(ColonyResource.Power)), "Clean dusty panels and switch off loads on the Power tab.", () => OpenDash(3));
            time += dt;
            MiniGame.Tick(dt);
            ColonyDashboard.Tick(dt);
            if (InputShim.Pressed(GameKey.Dashboard) && !MiniGame.IsOpen) ColonyDashboard.Toggle(stage, sim);
            bool overlay = MiniGame.IsOpen || ColonyDashboard.IsOpen || planner.gameObject.activeSelf || AlertManager.ModalOpen;
            // The dashboard is a full overlay: hide the HUD and world under it so nothing shows through.
            if (hud.gameObject.activeSelf == ColonyDashboard.IsOpen)
            {
                hud.gameObject.SetActive(!ColonyDashboard.IsOpen);
                world.World.gameObject.SetActive(!ColonyDashboard.IsOpen);
            }
            world.InputEnabled = !overlay;
            var today = sim.Today;
            world.SpeedFactor = (today.kind == WeatherKind.Sandstorm ? 0.8f : 1f) * (hasSample ? 0.65f : 1f);
            world.Tick(dt);
            if (today.kind == WeatherKind.Sandstorm && today.severity >= 2 && world.Actor.Pose == AstroPose.Idle) world.Actor.Pose = AstroPose.Shield;

            bool paused = MiniGame.IsOpen || planner.gameObject.activeSelf || (ColonyDashboard.IsOpen && ColonyDashboard.PauseWorld);
            if (!paused && speed > 0f)
                sim.Advance(dt * speed * alertSlow / (CampaignState.showcase ? ShowcaseSolSeconds : SolSeconds));

            if (replyTimer > 0f)
            {
                replyTimer -= dt;
                if (replyTimer <= 0f) { UIKit.Toast(GameData.Text("base.reply"), 3f); AudioSynth.Play(Sfx.RadioBlip); }
            }
            if (alertTimer > 0f)
            {
                alertTimer -= dt;
                if (alertTimer <= 0f) alertBar.gameObject.SetActive(false);
            }

            // Parallax and weather (world layers only; the HUD sits above all of this).
            float cam = world.CameraX - 960f;
            float motion = GameSettings.Motion;
            far.anchoredPosition = new Vector2(-cam * 0.12f * motion, 0f);
            mid.anchoredPosition = new Vector2(-cam * 0.3f * motion, 0f);
            float daylight = Mathf.Clamp01(Mathf.Min((sim.solFraction - 0.15f) / 0.12f, (0.85f - sim.solFraction) / 0.12f));
            float vis = sim.Visibility;
            var tint = WeatherSystem.Tint(today.kind);
            nightTint.color = new Color(0.03f, 0.08f, 0.18f, (1f - daylight) * 0.62f);
            float hazeA = today.kind == WeatherKind.Sunny ? 0f : today.kind == WeatherKind.ExtremeCold ? 0.14f : Mathf.Clamp01(1f - vis) * 0.75f + 0.08f;
            haze.color = Color.Lerp(haze.color, new Color(tint.r, tint.g, tint.b, hazeA), dt * 1.5f);
            bool windy = today.kind == WeatherKind.Sandstorm || today.kind == WeatherKind.DustStorm;
            for (int i = 0; i < streaks.Length; i++)
            {
                bool on = windy && (!GameSettings.ReduceMotion || i % 3 == 0) && GameSettings.Quality != GameSettings.QualityLow;
                if (streaks[i].gameObject.activeSelf != on) streaks[i].gameObject.SetActive(on);
                if (on) streaks[i].anchoredPosition = new Vector2(((time * (500f + i * 70f) + i * 337f) % 2600f) - 500f, 150f + i * 86f);
            }
            dishHead.localEulerAngles = new Vector3(0f, 0f, -20f + Mathf.Sin(time * 0.2f) * 4f + (windy ? Mathf.Sin(time * 6f) * 2f : 0f));

            uiTimer -= dt;
            if (uiTimer <= 0f) { uiTimer = 0.25f; RefreshHud(); RefreshVisuals(); }

            if (sim.finished || sim.lost) End();
        }

        private void RefreshHud()
        {
            int hour = Mathf.FloorToInt(sim.solFraction * 24f);
            string s = "SOL " + sim.sol + " OF " + ColonyBalance.TotalSols + "  " + hour.ToString("00") + ":00";
            if (solLabel.Text != s) solLabel.Text = s;
            string w = WeatherSystem.Describe(sim.Today) + (sim.shelter ? " (sheltering)" : string.Empty);
            if (weatherLabel.Text != w) weatherLabel.Text = w;
            SetStock(0, ColonyResource.Oxygen); SetStock(1, ColonyResource.Water); SetStock(2, ColonyResource.Food); SetStock(3, ColonyResource.Power);
            string hint = sim.sol <= Hints.Length ? Hints[sim.sol - 1] : "Samples: " + GameState.samples + " of " + Balance.MaxSamples +
                "  ·  data points: " + Mathf.RoundToInt(sim.dataPoints) + "  ·  panels: " + sim.PanelsPlaced + ", dust " + Mathf.RoundToInt(sim.AverageDust * 100f) + "%";
            if (hint != lastHint) { lastHint = hint; hintLabel.Text = hint; }
            forecast.Refresh(sim);
            var today = sim.Today;
            if (today.kind != WeatherKind.Sunny) AlertManager.Banner("weather", WeatherSystem.Describe(today) + " in progress. " + WeatherSystem.Advice(today, 0),
                today.severity >= 2 ? AlertSeverity.Critical : AlertSeverity.Warning);
            else AlertManager.ClearBanner("weather");
            for (int i = 0; i < sim.panelsAvailable; i++)
                if (sim.panels[i].placed && sim.panels[i].dust > 0.7f)
                {
                    AlertManager.Modal("dust70", AlertSeverity.Warning, "Panels are very dusty", "Dust is above *70%* on a solar panel and is blocking sunlight.\nWalk to the Solar Field and clean it.",
                        () => Guide(panelItem[0]), null, "Fix it", SolSeconds * 2f);
                    break;
                }
        }

        private void SetStock(int i, ColonyResource r)
        {
            float f = Mathf.Clamp01(sim.Stock(r) / Mathf.Max(1f, sim.Cap(r)));
            stockFill[i].rectTransform.sizeDelta = new Vector2(170f * f, 14f);
            stockFill[i].color = f < 0.15f ? Palette.Danger : f < 0.35f ? Palette.Amber : Palette.Success;
            string v = Mathf.RoundToInt(sim.Stock(r)).ToString();
            if (stockValue[i].Text != v) stockValue[i].Text = v;
        }

        private void RefreshVisuals()
        {
            for (int i = 0; i < ColonyBalance.MaxPanels; i++)
            {
                var p = sim.panels[i];
                bool available = i < sim.panelsAvailable;
                panelItem[i].Enabled = available;
                panelImg[i].enabled = p.placed;
                panelImg[i].color = p.health < 0.7f ? new Color(0.3f, 0.2f, 0.2f) : new Color(0.13f, 0.2f, 0.4f);
                panelDust[i].color = new Color(0.75f, 0.5f, 0.32f, p.placed ? Mathf.Clamp01(p.dust) * 0.85f : 0f);
                panelItem[i].Label = !p.placed ? "Deploy solar panel" : p.health < 0.7f ? "Replace damaged panel (1 part)" : p.dust > 0.08f ? "Clean panel (dust " + Mathf.RoundToInt(p.dust * 100f) + "%)" : "Solar panel";
                panelItem[i].IsTarget = available && (!p.placed || p.dust > 0.3f || p.health < 0.7f);
            }
            greenhouseDome.color = sim.Level(ColonyBuilding.Greenhouse) > 0 ? new Color(0.5f, 0.8f, 0.64f, 0.75f) : new Color(0.5f, 0.6f, 0.6f, 0.3f);
            waterTank.color = sim.Level(ColonyBuilding.Purifier) > 0 ? new Color(0.42f, 0.66f, 0.84f) : new Color(0.4f, 0.45f, 0.5f, 0.4f);
            drillRig.color = sim.Level(ColonyBuilding.Drill) > 0 ? new Color(0.75f, 0.75f, 0.8f) : new Color(0.5f, 0.5f, 0.55f, 0.35f);
            greenhouse.Label = sim.Level(ColonyBuilding.Greenhouse) == 0 ? "Build greenhouse" : sim.NextHarvestPlot >= 0 && sim.plots[sim.NextHarvestPlot].Ready ? "Harvest crops" : "Greenhouse: plant and check";
            water.Label = sim.Level(ColonyBuilding.Purifier) == 0 ? "Build purifier" : "Water plant: status";
            drill.Label = !sim.surveyDone ? "Ice site: survey first" : sim.Level(ColonyBuilding.Drill) == 0 ? "Build ice drill" : "Ice drill: status";
            greenhouse.IsTarget = sim.NextHarvestPlot >= 0 && sim.plots[sim.NextHarvestPlot].Ready;
            lab.IsTarget = hasSample;
        }

        private void End()
        {
            ended = true;
            ColonyDashboard.Close();
            MiniGame.Close();
            sim.WriteSummary();
            if (sim.lost) GameRules.LoseMission(sim.lostReason);
            Go(ScreenId.Debrief);
        }
    }
}
