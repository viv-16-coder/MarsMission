// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// The colony resource dashboard: a full-screen glass overlay with tabs (Overview, Water, Food, Power,
    /// Weather, Colony). Cyan and blue for data, warm orange for actions, red only for critical alerts.
    /// Content refreshes about four times a second from the ColonySim.
    /// </summary>
    public static class ColonyDashboard
    {
        private const float RefreshSeconds = 0.25f;
        private const float BodySize = 20f;
        private const float SmallSize = 18f;
        private const int TabCount = 6;
        private static readonly string[] TabNames = { "Overview", "Water", "Food", "Power", "Weather", "Colony" };
        private static readonly string[] ResourceNames = { "Oxygen", "Water", "Food", "Power" };
        private static readonly string[] FlowNames = { "Ice site", "Drill", "Purifier", "Storage", "Habitat and\ngreenhouse", "Wastewater", "Recycler" };

        /// <summary>True while the dashboard is on screen.</summary>
        public static bool IsOpen;
        /// <summary>When true (default) the Colony screen should pause the world while the dashboard is open.</summary>
        public static bool PauseWorld = true;

        private static GameObject root;
        private static RectTransform panel;
        private static ColonySim sim;
        private static int tab;
        private static float timer, flowTime;
        private static readonly GameObject[] pages = new GameObject[TabCount];
        private static readonly KitButton[] tabButtons = new KitButton[TabCount];
        private static UILabel clock;
        private static KitButton worldButton;

        // Overview
        private static readonly UILabel[,] supply = new UILabel[4, 5];
        private static UIBar foodBar, waterBar;
        private static UILabel milestoneLabel, overviewAdvice, stocksLabel;
        private static readonly UILabel[] alertLabels = new UILabel[5];
        private static ForecastStrip strip;
        private static readonly WeatherDay[] forecast = new WeatherDay[8];
        // Water
        private static readonly UILabel[] waterStats = new UILabel[8];
        private static readonly UILabel[] flowValues = new UILabel[7];
        private static UILabel waterSite;
        private static RectTransform flowDot;
        // Food
        private static UILabel foodLine, foodStatus;
        private static KitButton cropButton;
        private static int cropChoice = 1;
        private static readonly UILabel[] plotTitle = new UILabel[8];
        private static readonly UILabel[] plotState = new UILabel[8];
        private static readonly UILabel[] plotFactors = new UILabel[8];
        private static readonly RectTransform[] plotFill = new RectTransform[8];
        private static readonly Image[] plotFillImage = new Image[8];
        private static readonly KitButton[] plotButton = new KitButton[8];
        // Power
        private static readonly UILabel[] powerStats = new UILabel[8];
        private static readonly UILabel[] loadValue = new UILabel[9];
        private static readonly UILabel[] loadState = new UILabel[9];
        private static readonly KitButton[] loadButton = new KitButton[9];
        // Weather
        private static UILabel weatherNow, weatherEffects, weatherAdvice;
        private static readonly UILabel[] forecastRows = new UILabel[6];
        private static readonly UILabel[] forecastNotes = new UILabel[6];
        // Colony
        private static readonly UILabel[] buildName = new UILabel[8];
        private static readonly UILabel[] buildCost = new UILabel[8];
        private static readonly KitButton[] buildButton = new KitButton[8];
        private static UILabel materialsLabel, surveyHint;
        private static KitButton shelterButton;
        private static readonly UILabel[] siteName = new UILabel[4];
        private static readonly UILabel[] siteDetail = new UILabel[4];
        private static readonly KitButton[] siteButton = new KitButton[4];

        /// <summary>Clears cached objects (Play mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            root = null; panel = null; sim = null; IsOpen = false; PauseWorld = true; strip = null; tab = 0; cropChoice = 1;
        }

        /// <summary>Opens the dashboard on a layer (a full-screen RectTransform), showing the given tab.</summary>
        public static void Open(RectTransform layer, ColonySim colony, int startTab = 0)
        {
            if (layer == null || colony == null) return;
            if (root == null || root.transform.parent != layer) Build(layer);
            sim = colony;
            if (strip != null) strip.Invalidate();
            IsOpen = true;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            SelectTab(Mathf.Clamp(startTab, 0, TabCount - 1));
            var group = root.GetComponent<CanvasGroup>();
            Tween.To(0f, 1f, 0.25f, Ease.OutCubic, a => { if (group != null) group.alpha = a; });
            Tween.To(0.96f, 1f, 0.4f, Ease.OutBack, s => { if (panel != null) panel.localScale = new Vector3(s, s, 1f); });
        }

        /// <summary>Closes the dashboard.</summary>
        public static void Close()
        {
            IsOpen = false;
            if (root != null) root.SetActive(false);
        }

        /// <summary>Opens the dashboard if closed, closes it if open.</summary>
        public static void Toggle(RectTransform layer, ColonySim colony)
        {
            if (IsOpen) Close(); else Open(layer, colony, tab);
        }

        /// <summary>Call every frame while the Colony screen is current.</summary>
        public static void Tick(float dt)
        {
            if (!IsOpen || root == null || sim == null) return;
            flowTime += dt;
            if (tab == 1 && flowDot != null)
            {
                float t = (flowTime * 0.18f) % 1f;
                flowDot.anchoredPosition = new Vector2(24f + t * (6f * 238f + 200f), -196f);
            }
            timer -= dt;
            if (timer > 0f) return;
            timer = RefreshSeconds;
            Refresh();
        }

        // ---------------- Small builders ----------------

        private static UILabel L(Transform parent, string text, float x, float y, float w, float h, float size, Color color,
            bool bold = false, TextAnchor align = TextAnchor.UpperLeft)
        {
            var label = UIKit.Label(parent, text, size, color, bold, align);
            C1Layout.TopLeft(label.Rect, x, y, w, h);
            return label;
        }

        private static KitButton B(Transform parent, string text, ButtonStyle style, float x, float y, float w, float h, Action onClick)
        {
            var b = UIKit.Button(parent, text, style, onClick);
            C1Layout.TopLeft((RectTransform)b.transform, x, y, w, h);
            b.Label.Size = BodySize;
            return b;
        }

        private static RectTransform Box(Transform parent, string caption, float x, float y, float w, float h)
        {
            var rt = UIKit.Rect("Box " + caption, parent);
            C1Layout.TopLeft(rt, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Palette.WithAlpha(Palette.NightNavy, 0.55f);
            img.raycastTarget = false;
            UIKit.MakeRounded(img, ProcTex.RoundedFill, 8f);
            UIKit.AddBorder(rt, Palette.PanelBorder, 8f);
            if (!string.IsNullOrEmpty(caption)) L(rt, caption, 24f, 16f, w - 48f, 26f, SmallSize, Palette.Beige, true);
            return rt;
        }

        private static string F1(float v) => v.ToString("0.0");
        private static string Signed(float v) => (v >= 0f ? "+" : "") + v.ToString("0.0");
        private static void Say(bool ok)
        {
            if (!ok && sim != null && !string.IsNullOrEmpty(sim.LastError)) UIKit.Toast(sim.LastError);
            AudioSynth.Play(ok ? Sfx.UiClick : Sfx.Fail, ok ? 1f : 0.5f);
            timer = 0f;
        }

        // ---------------- Build ----------------

        private static void Build(RectTransform layer)
        {
            var rootRt = UIKit.Stretch(UIKit.Rect("Colony Dashboard", layer));
            root = rootRt.gameObject;
            root.AddComponent<CanvasGroup>();
            var dim = root.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.NightNavy, 0.8f);
            dim.raycastTarget = true;

            var stage = C1Layout.Stage(rootRt);
            var bg = UIKit.Panel(stage, C1Layout.Anchors(80f, 70f, 1840f, 1010f), Palette.WithAlpha(Palette.PanelOpaque, 0.96f), Palette.CyanBorder);
            panel = bg.rectTransform;

            L(panel, "COLONY DASHBOARD", 32f, 22f, 520f, 40f, Style.Heading2Size, Palette.Text, true);
            clock = L(panel, string.Empty, 560f, 28f, 560f, 30f, BodySize, Palette.MutedText);
            worldButton = B(panel, string.Empty, ButtonStyle.Ghost, 1130f, 18f, 400f, 56f, () =>
            {
                PauseWorld = !PauseWorld;
                timer = 0f;
            });
            B(panel, "Close", ButtonStyle.Secondary, 1546f, 18f, 182f, 56f, Close);

            for (int i = 0; i < TabCount; i++)
            {
                int index = i;
                tabButtons[i] = B(panel, TabNames[i], ButtonStyle.Secondary, 32f + i * 284f, 92f, 272f, 56f, () => SelectTab(index));
                var page = UIKit.Stretch(UIKit.Rect("Page " + TabNames[i], panel));
                pages[i] = page.gameObject;
            }
            BuildOverview(pages[0].transform);
            BuildWater(pages[1].transform);
            BuildFood(pages[2].transform);
            BuildPower(pages[3].transform);
            BuildWeather(pages[4].transform);
            BuildColony(pages[5].transform);
            root.SetActive(false);
        }

        private static void SelectTab(int index)
        {
            tab = index;
            for (int i = 0; i < TabCount; i++)
            {
                pages[i].SetActive(i == index);
                bool on = i == index;
                tabButtons[i].Fill.color = on ? Palette.WithAlpha(Palette.CoolBlue, 0.45f) : Palette.Panel;
                tabButtons[i].Border.color = on ? Palette.Cyan : Palette.CyanBorder;
                tabButtons[i].Label.Color = on ? Palette.Text : Palette.MutedText;
            }
            timer = 0f;
        }

        private static void BuildOverview(Transform p)
        {
            var box = Box(p, "SUPPLY, PER SOL", 32f, 168f, 1000f, 330f);
            string[] heads = { "Stock", "Made", "Used", "Net", "Lasts" };
            float[] xs = { 190f, 400f, 540f, 680f, 820f };
            float[] ws = { 200f, 130f, 130f, 130f, 160f };
            for (int c = 0; c < 5; c++) L(box, heads[c], xs[c], 56f, ws[c], 26f, SmallSize, Palette.MutedText, true);
            for (int r = 0; r < 4; r++)
            {
                float y = 100f + r * 54f;
                L(box, ResourceNames[r], 24f, y, 160f, 30f, 22f, Palette.Text, true);
                for (int c = 0; c < 5; c++) supply[r, c] = L(box, "0", xs[c], y, ws[c], 30f, 22f, Palette.Text);
            }

            var self = Box(p, "SELF-SUFFICIENCY (MADE / USED)", 1048f, 168f, 680f, 330f);
            foodBar = UIKit.Bar(self, "Food", Palette.ResourceGradient());
            C1Layout.TopLeft((RectTransform)foodBar.transform, 24f, 60f, 632f, Style.BarHeight);
            foodBar.Suffix = "%"; foodBar.WarnBelow = 0f;
            waterBar = UIKit.Bar(self, "Water", Palette.ResourceGradient());
            C1Layout.TopLeft((RectTransform)waterBar.transform, 24f, 150f, 632f, Style.BarHeight);
            waterBar.Suffix = "%"; waterBar.WarnBelow = 0f;
            milestoneLabel = L(self, string.Empty, 24f, 240f, 632f, 80f, SmallSize, Palette.MutedText);

            var fc = Box(p, "FORECAST (SOL, CONFIDENCE)", 32f, 514f, 1000f, 226f);
            var stripHolder = UIKit.Rect("Strip", fc);
            C1Layout.TopLeft(stripHolder, 24f, 52f, 560f, 84f);
            strip = new ForecastStrip();
            strip.Build(stripHolder);
            overviewAdvice = L(fc, string.Empty, 24f, 150f, 952f, 64f, BodySize, Palette.Text);

            var st = Box(p, "STOCKS AND MATERIALS", 32f, 756f, 1000f, 154f);
            stocksLabel = L(st, string.Empty, 24f, 52f, 952f, 90f, BodySize, Palette.Text);

            var al = Box(p, "ALERTS (NEWEST FIRST)", 1048f, 514f, 680f, 396f);
            for (int i = 0; i < alertLabels.Length; i++)
                alertLabels[i] = L(al, string.Empty, 24f, 50f + i * 68f, 632f, 64f, SmallSize, Palette.Text);
        }

        private static void BuildWater(Transform p)
        {
            var box = Box(p, "WATER STOCKS AND RATES", 32f, 168f, 640f, 440f);
            string[] names = { "Ice stock", "Clean water", "Wastewater", "Ice extraction per sol", "Purifier yield", "Recycling recovery", "Filter wear", "Spare filters" };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 56f + i * 46f;
                L(box, names[i], 24f, y, 360f, 30f, BodySize, Palette.MutedText);
                waterStats[i] = L(box, "0", 390f, y, 226f, 30f, BodySize, Palette.Text, true, TextAnchor.UpperRight);
            }

            var info = Box(p, "HOW THE WATER LOOP WORKS", 688f, 168f, 1040f, 440f);
            L(info, "1. *Survey* the data map to find ice (Colony tab).\n" +
                    "2. Build an *ice drill* at the chosen site.\n" +
                    "3. A *purifier* melts and filters ice into water.\n" +
                    "4. Tanks store it for the crew and the greenhouse.\n" +
                    "5. A *recycler* turns wastewater back into water.\n\n" +
                    "Better recycling means less drilling and less waste.",
                24f, 56f, 992f, 250f, BodySize, Palette.Text);
            waterSite = L(info, string.Empty, 24f, 330f, 992f, 90f, BodySize, Palette.Beige);

            var flow = Box(p, "FLOW", 32f, 624f, 1696f, 286f);
            for (int i = 0; i < 7; i++)
            {
                var node = Box(flow, string.Empty, 24f + i * 238f, 60f, 200f, 120f);
                L(node, FlowNames[i], 8f, 10f, 184f, 56f, SmallSize, Palette.Cyan, true, TextAnchor.UpperCenter);
                flowValues[i] = L(node, "0", 8f, 80f, 184f, 28f, BodySize, Palette.Text, true, TextAnchor.UpperCenter);
                if (i < 6) L(flow, ">", 24f + i * 238f + 204f, 104f, 30f, 30f, 22f, Palette.MutedText, true, TextAnchor.UpperCenter);
            }
            L(flow, "Recycled water flows back into storage. The moving dot follows one drop round the loop.", 24f, 226f, 1640f, 30f, SmallSize, Palette.MutedText);
            flowDot = UIKit.Rect("Drop", flow);
            UIKit.Place(flowDot, new Vector2(0f, 1f), new Vector2(24f, -196f), new Vector2(14f, 14f));
            var dot = flowDot.gameObject.AddComponent<Image>();
            dot.sprite = ProcTex.Circle;
            dot.color = Palette.Cyan;
            dot.raycastTarget = false;
        }

        private static void BuildFood(Transform p)
        {
            var box = Box(p, "FOOD", 32f, 168f, 1696f, 124f);
            foodLine = L(box, string.Empty, 24f, 48f, 1648f, 66f, BodySize, Palette.Text);

            cropButton = B(p, string.Empty, ButtonStyle.Secondary, 32f, 304f, 440f, 60f, () =>
            {
                cropChoice = (cropChoice + 1) % ColonyBalance.CropNames.Length;
                AudioSynth.Play(Sfx.UiClick);
                timer = 0f;
            });
            B(p, "Harvest ready plots", ButtonStyle.Primary, 488f, 304f, 340f, 60f, () =>
            {
                float gained = sim.HarvestReady();
                if (gained > 0f) { UIKit.Toast("Harvest: +" + F1(gained) + " food."); AudioSynth.Play(Sfx.Success); timer = 0f; }
                else Say(false);
            });
            B(p, "Process soil", ButtonStyle.Secondary, 844f, 304f, 260f, 60f, () => Say(sim.ProcessSoil()));
            foodStatus = L(p, string.Empty, 1124f, 310f, 604f, 52f, SmallSize, Palette.MutedText);

            for (int i = 0; i < 8; i++)
            {
                int index = i;
                var card = Box(p, string.Empty, 32f + (i % 4) * 428f, 380f + (i / 4) * 266f, 412f, 250f);
                plotTitle[i] = L(card, "Plot " + (i + 1), 18f, 16f, 378f, 28f, BodySize, Palette.Text, true);
                plotState[i] = L(card, string.Empty, 18f, 48f, 378f, 26f, SmallSize, Palette.MutedText);
                var track = UIKit.Rect("Track", card);
                C1Layout.TopLeft(track, 16f, 84f, 380f, 14f);
                var trackImg = track.gameObject.AddComponent<Image>();
                trackImg.color = Palette.BarTrack;
                trackImg.raycastTarget = false;
                var fill = UIKit.Rect("Fill", track);
                fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0f, 1f);
                fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
                plotFillImage[i] = fill.gameObject.AddComponent<Image>();
                plotFillImage[i].raycastTarget = false;
                plotFill[i] = fill;
                plotFactors[i] = L(card, string.Empty, 16f, 110f, 380f, 56f, SmallSize, Palette.MutedText);
                plotButton[i] = B(card, "Plant", ButtonStyle.Secondary, 16f, 180f, 380f, 54f, () => PlotClicked(index));
            }
        }

        private static void PlotClicked(int i)
        {
            if (sim == null) return;
            var plot = sim.plots[i];
            if (plot.Ready)
            {
                float gained = sim.HarvestReady();
                if (gained > 0f) { UIKit.Toast("Harvest: +" + F1(gained) + " food."); AudioSynth.Play(Sfx.Success); }
                timer = 0f;
            }
            else if (!plot.Planted) Say(sim.Plant(i, cropChoice));
        }

        private static void BuildPower(Transform p)
        {
            var box = Box(p, "POWER BALANCE", 32f, 168f, 620f, 742f);
            string[] names = { "Solar output per sol", "Weather multiplier", "Average panel dust", "Lost to dust", "Panels placed", "Battery", "Total demand per sol", "Net per sol" };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 60f + i * 52f;
                L(box, names[i], 24f, y, 330f, 30f, BodySize, Palette.MutedText);
                powerStats[i] = L(box, "0", 360f, y, 236f, 30f, BodySize, Palette.Text, true, TextAnchor.UpperRight);
            }
            L(box, "Output = base x weather x (1 - 0.6 x dust) x health. *Clean* panels after storms. In a storm, *shed* loads you can live without.",
                24f, 500f, 572f, 200f, BodySize, Palette.Text);

            var loads = Box(p, "CONSUMERS AND LOAD SHEDDING", 668f, 168f, 1060f, 742f);
            for (int i = 0; i < 9; i++)
            {
                int index = i;
                float y = 56f + i * 74f;
                L(loads, ColonyBalance.LoadNames[i], 24f, y + 14f, 400f, 30f, BodySize, Palette.Text);
                loadValue[i] = L(loads, "0", 430f, y + 14f, 190f, 30f, BodySize, Palette.Text, true, TextAnchor.UpperRight);
                loadState[i] = L(loads, "ON", 650f, y + 14f, 150f, 30f, BodySize, Palette.Success, true);
                if (i == 0)
                {
                    L(loads, "essential", 820f, y + 14f, 216f, 30f, BodySize, Palette.MutedText, false, TextAnchor.UpperCenter);
                }
                else
                {
                    loadButton[i] = B(loads, "Shed load", ButtonStyle.Secondary, 820f, y, 216f, 58f, () =>
                    {
                        var load = (ColonyLoad)index;
                        sim.SetShed(load, !sim.shed[index]);
                        Say(true);
                    });
                }
            }
        }

        private static void BuildWeather(Transform p)
        {
            var box = Box(p, "CONDITIONS NOW", 32f, 168f, 700f, 742f);
            weatherNow = L(box, string.Empty, 24f, 54f, 652f, 80f, Style.Heading2Size, Palette.Beige, true);
            weatherEffects = L(box, string.Empty, 24f, 150f, 652f, 300f, 22f, Palette.Text);
            weatherAdvice = L(box, string.Empty, 24f, 470f, 652f, 250f, BodySize, Palette.Text);

            var fc = Box(p, "FORECAST", 748f, 168f, 980f, 742f);
            for (int i = 0; i < 6; i++)
            {
                float y = 56f + i * 100f;
                forecastRows[i] = L(fc, string.Empty, 24f, y, 932f, 30f, 22f, Palette.Text, true);
                forecastNotes[i] = L(fc, string.Empty, 24f, y + 34f, 932f, 56f, SmallSize, Palette.MutedText);
            }
            L(fc, "A forecast can be wrong: the further ahead, the lower the confidence.", 24f, 692f, 932f, 30f, SmallSize, Palette.MutedText);
        }

        private static void BuildColony(Transform p)
        {
            var box = Box(p, "BUILDINGS AND UPGRADES", 32f, 168f, 1060f, 742f);
            for (int i = 0; i < 8; i++)
            {
                int index = i;
                float y = 50f + i * 85f;
                buildName[i] = L(box, ColonyBalance.BuildingNames[i], 24f, y, 760f, 30f, 22f, Palette.Text, true);
                buildCost[i] = L(box, string.Empty, 24f, y + 34f, 760f, 28f, SmallSize, Palette.MutedText);
                buildButton[i] = B(box, "Build", ButtonStyle.Primary, 800f, y + 4f, 236f, 60f, () =>
                {
                    bool ok = sim.Build((ColonyBuilding)index);
                    if (ok) UIKit.Toast(ColonyBalance.BuildingNames[index] + ": construction started.");
                    Say(ok);
                });
            }

            var mat = Box(p, "MATERIALS AND DATA", 1108f, 168f, 620f, 250f);
            materialsLabel = L(mat, string.Empty, 24f, 52f, 572f, 110f, BodySize, Palette.Text);
            shelterButton = B(mat, string.Empty, ButtonStyle.Secondary, 24f, 172f, 572f, 60f, () =>
            {
                sim.shelter = !sim.shelter;
                UIKit.Toast(sim.shelter ? "Sheltering in place: lower consumption, no outdoor tasks." : "Shelter lifted. Outdoor tasks resume.");
                Say(true);
            });

            var survey = Box(p, "ICE SURVEY (DATA MAP)", 1108f, 434f, 620f, 476f);
            surveyHint = L(survey, string.Empty, 24f, 48f, 572f, 30f, SmallSize, Palette.MutedText);
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                float y = 86f + i * 96f;
                siteName[i] = L(survey, string.Empty, 24f, y, 400f, 28f, BodySize, Palette.Text, true);
                siteDetail[i] = L(survey, string.Empty, 24f, y + 30f, 400f, 54f, SmallSize, Palette.MutedText);
                siteButton[i] = B(survey, "Choose", ButtonStyle.Primary, 436f, y + 6f, 160f, 56f, () =>
                {
                    bool ok = sim.ChooseIceSite(index);
                    if (ok) AudioSynth.Play(Sfx.Success);
                    Say(ok);
                });
            }
        }

        // ---------------- Refresh ----------------

        private static void Refresh()
        {
            var today = sim.Today;
            clock.Text = "Sol " + sim.sol + " of " + ColonyBalance.TotalSols + "  ·  " + (sim.IsDay ? "day" : "night") + "  ·  " + WeatherSystem.Describe(today);
            worldButton.Text = PauseWorld ? "World: paused while open" : "World: keeps running";
            switch (tab)
            {
                case 0: RefreshOverview(); break;
                case 1: RefreshWater(); break;
                case 2: RefreshFood(); break;
                case 3: RefreshPower(); break;
                case 4: RefreshWeather(); break;
                default: RefreshColony(); break;
            }
        }

        private static void RefreshOverview()
        {
            for (int r = 0; r < 4; r++)
            {
                var res = (ColonyResource)r;
                float made = sim.Production(res), used = sim.Consumption(res), net = made - used, days = sim.DaysOfSupply(res);
                supply[r, 0].Text = Mathf.RoundToInt(sim.Stock(res)) + " / " + Mathf.RoundToInt(sim.Cap(res));
                supply[r, 1].Text = "+" + F1(made);
                supply[r, 2].Text = "-" + F1(used);
                supply[r, 3].Text = Signed(net);
                supply[r, 3].Color = net >= 0f ? Palette.Success : Palette.Amber;
                supply[r, 4].Text = days >= 99f ? "steady" : F1(days) + " sols";
                supply[r, 4].Color = days < 2f ? Palette.Danger : days < 5f ? Palette.Amber : Palette.Text;
            }
            foodBar.SetValue(sim.SelfSufficiency(ColonyResource.Food) * 100f, 100f);
            waterBar.SetValue(sim.SelfSufficiency(ColonyResource.Water) * 100f, 100f);
            int m = CampaignState.milestones.Count;
            milestoneLabel.Text = m == 0 ? "Milestones: none yet. First goals: find water, then a first harvest."
                : "Milestones (" + m + "): " + string.Join(", ", CampaignState.milestones);

            strip.Refresh(sim);
            int n = sim.Forecast(forecast);
            string advice = WeatherSystem.Advice(sim.Today, 0);
            for (int k = 0; k < n; k++)
            {
                if (forecast[k].kind == WeatherKind.Sunny || forecast[k].kind == sim.Today.kind) continue;
                advice = WeatherSystem.Advice(forecast[k], k + 1);
                break;
            }
            overviewAdvice.Text = advice;

            stocksLabel.Text = "Ice " + Mathf.RoundToInt(sim.ice) + "   Wastewater " + Mathf.RoundToInt(sim.wastewater) +
                               "   Regolith " + Mathf.RoundToInt(sim.regolith) + "   Spare parts " + Mathf.RoundToInt(sim.parts) + "\n" +
                               "Filters " + Mathf.RoundToInt(sim.filters) + "   Seeds " + Mathf.RoundToInt(sim.seeds) +
                               "   Soil " + Mathf.RoundToInt(sim.soil) + "   Data points " + Mathf.RoundToInt(sim.dataPoints);

            int count = sim.RecentAlerts.Count;
            for (int i = 0; i < alertLabels.Length; i++)
            {
                int src = count - 1 - i;
                if (src < 0) { alertLabels[i].Text = i == 0 ? "No alerts. All systems nominal." : string.Empty; alertLabels[i].Color = Palette.MutedText; continue; }
                int pr = sim.RecentAlertPriorities[src];
                alertLabels[i].Text = (pr >= 2 ? "[!!] " : pr == 1 ? "[!] " : "[i] ") + sim.RecentAlerts[src];
                alertLabels[i].Color = pr >= 2 ? Palette.Danger : pr == 1 ? Palette.Amber : Palette.Text;
            }
        }

        private static void RefreshWater()
        {
            waterStats[0].Text = F1(sim.ice);
            waterStats[1].Text = Mathf.RoundToInt(sim.water) + " / " + Mathf.RoundToInt(sim.WaterCap);
            waterStats[2].Text = F1(sim.wastewater);
            waterStats[3].Text = F1(sim.DrillRate);
            waterStats[4].Text = Mathf.RoundToInt(sim.PurifierYield * 100f) + "%";
            waterStats[5].Text = Mathf.RoundToInt(sim.RecyclerRated * 100f) + "%";
            waterStats[6].Text = Mathf.RoundToInt(Mathf.Clamp01(sim.filterWear) * 100f) + "%";
            waterStats[7].Text = Mathf.RoundToInt(sim.filters).ToString();

            if (!sim.surveyDone) waterSite.Text = "No ice site yet. Open the *Colony* tab and run the ice survey.";
            else
            {
                var s = sim.sites[sim.chosenSite];
                waterSite.Text = "Site: " + s.name + ", richness " + Mathf.RoundToInt(s.richness) + ", depth " + s.depthM + " m, " + s.distanceKm + " km away.\n" +
                                 "Net water: " + Signed(sim.Net(ColonyResource.Water)) + " per sol.";
            }

            flowValues[0].Text = sim.surveyDone ? "rich " + Mathf.RoundToInt(sim.sites[sim.chosenSite].richness) : "not found";
            flowValues[1].Text = sim.Level(ColonyBuilding.Drill) > 0 ? "+" + F1(sim.DrillRate) + " ice" : "not built";
            flowValues[2].Text = sim.Level(ColonyBuilding.Purifier) > 0 ? "x" + sim.PurifierYield.ToString("0.00") : "not built";
            flowValues[3].Text = Mathf.RoundToInt(sim.water).ToString();
            flowValues[4].Text = "-" + F1(sim.Consumption(ColonyResource.Water));
            flowValues[5].Text = F1(sim.wastewater);
            flowValues[6].Text = Mathf.RoundToInt(sim.RecyclerRated * 100f) + "%";
        }

        private static void RefreshFood()
        {
            int next = sim.NextHarvestPlot;
            string nextText = next < 0 ? "nothing planted" : sim.plots[next].Ready ? "plot " + (next + 1) + " is ready now"
                : "plot " + (next + 1) + " in " + F1(sim.SolsToHarvest(next)) + " sols";
            int types = sim.CropDiversity;
            foodLine.Text = "Stored " + Mathf.RoundToInt(sim.food) + " / " + Mathf.RoundToInt(sim.FoodCap) +
                            "   Eaten " + F1(sim.Consumption(ColonyResource.Food)) + " per sol" +
                            "   Growing +" + F1(sim.Production(ColonyResource.Food)) + " per sol" +
                            "   Next harvest: " + nextText + "\n" +
                            "Seeds " + Mathf.RoundToInt(sim.seeds) + "   Soil " + Mathf.RoundToInt(sim.soil) +
                            "   Regolith " + Mathf.RoundToInt(sim.regolith) +
                            "   Crop types " + types + (types >= 2 ? " (diversity bonus +10%)" : " (2 or more gives +10%)");
            cropButton.Text = "Crop: " + ColonyBalance.CropNames[cropChoice] + " (" + ColonyBalance.CropGrowthSols[cropChoice] + " sols)";
            foodStatus.Text = ColonyBalance.CropNames[cropChoice] + ": " + ColonyBalance.CropNotes[cropChoice] + ". Yield " +
                              ColonyBalance.CropYield[cropChoice] + ", water " + ColonyBalance.CropWater[cropChoice] + " per sol.";

            int available = sim.PlotsAvailable;
            for (int i = 0; i < 8; i++)
            {
                var plot = sim.plots[i];
                var b = plotButton[i];
                if (i >= available)
                {
                    plotTitle[i].Text = "Plot " + (i + 1);
                    plotState[i].Text = "Locked: needs greenhouse module " + (i / ColonyBalance.PlotsPerModule + 1);
                    plotState[i].Color = Palette.MutedText;
                    plotFactors[i].Text = string.Empty;
                    SetFill(i, 0f, Palette.MutedText);
                    b.Text = "Build on Colony tab";
                    b.Interactable = false;
                    continue;
                }
                if (!plot.Planted)
                {
                    plotTitle[i].Text = "Plot " + (i + 1) + ": empty";
                    plotState[i].Text = "Needs 1 seed and 1 soil";
                    plotState[i].Color = Palette.MutedText;
                    plotFactors[i].Text = string.Empty;
                    SetFill(i, 0f, Palette.MutedText);
                    b.Text = "Plant " + ColonyBalance.CropNames[cropChoice];
                    b.Interactable = true;
                    continue;
                }
                int stress = plot.Stress;
                Color tint = stress == 0 ? Palette.Success : stress == 1 ? Palette.Cyan : stress == 2 ? Palette.Amber : Palette.Danger;
                plotTitle[i].Text = "Plot " + (i + 1) + ": " + ColonyBalance.CropNames[plot.crop];
                plotState[i].Text = ColonySim.StageNames[plot.Stage] + "  ·  " + ColonySim.StressNames[stress] + "  ·  health " + Mathf.RoundToInt(plot.health * 100f) + "%";
                plotState[i].Color = tint;
                plotFactors[i].Text = "Water " + plot.fWater.ToString("0.0") + "  Energy " + plot.fEnergy.ToString("0.0") + "  Light " + plot.fLight.ToString("0.0") +
                                      "\nTemp " + plot.fTemp.ToString("0.0") + "  Soil " + plot.fSoil.ToString("0.0");
                SetFill(i, plot.growth, tint);
                b.Text = plot.Ready ? "Harvest" : "Growing " + Mathf.RoundToInt(plot.growth * 100f) + "%";
                b.Interactable = plot.Ready;
            }
        }

        private static void SetFill(int i, float fraction, Color color)
        {
            plotFill[i].anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            plotFillImage[i].color = color;
        }

        private static void RefreshPower()
        {
            float solar = sim.SolarOutputPerSol, demand = sim.Consumption(ColonyResource.Power);
            powerStats[0].Text = F1(solar);
            powerStats[1].Text = "x" + WeatherSystem.Solar(sim.Today).ToString("0.00");
            powerStats[2].Text = Mathf.RoundToInt(sim.AverageDust * 100f) + "%";
            powerStats[3].Text = Mathf.RoundToInt(sim.AverageDust * ColonyBalance.DustLoss * 100f) + "%";
            powerStats[4].Text = sim.PanelsPlaced + " of " + sim.panelsAvailable;
            powerStats[5].Text = Mathf.RoundToInt(sim.battery) + " / " + Mathf.RoundToInt(sim.BatteryCap);
            powerStats[6].Text = F1(demand);
            powerStats[7].Text = Signed(solar - demand);
            powerStats[7].Color = solar >= demand ? Palette.Success : Palette.Amber;

            for (int i = 0; i < 9; i++)
            {
                var load = (ColonyLoad)i;
                bool off = sim.shed[i];
                float d = sim.LoadDemand(load);
                loadValue[i].Text = F1(d) + " per sol";
                bool idle = !off && d <= 0f;
                loadState[i].Text = off ? "SHED" : idle ? "IDLE" : sim.loadOn[i] ? "ON" : "NO POWER";
                loadState[i].Color = off ? Palette.Amber : idle ? Palette.MutedText : sim.loadOn[i] ? Palette.Success : Palette.Danger;
                if (loadButton[i] != null) loadButton[i].Text = off ? "Restore" : "Shed load";
            }
        }

        private static void RefreshWeather()
        {
            var today = sim.Today;
            weatherNow.Text = "Sol " + sim.sol + ": " + WeatherSystem.Describe(today);
            weatherNow.Color = WeatherSystem.Tint(today.kind);
            weatherEffects.Text = WeatherSystem.EffectsText(today);
            weatherAdvice.Text = WeatherSystem.Advice(today, 0) + "\n\nVisibility shrinks the area you can see outside. Dust on the panels stays until you *clean* it.";
            int n = sim.Forecast(forecast);
            for (int i = 0; i < 6; i++)
            {
                if (i >= n)
                {
                    forecastRows[i].Text = i == n ? "Beyond forecast range. A *Weather Station* instrument sees further." : string.Empty;
                    forecastRows[i].Color = Palette.MutedText;
                    forecastNotes[i].Text = string.Empty;
                    continue;
                }
                var d = forecast[i];
                forecastRows[i].Text = "Sol " + d.sol + "  [" + WeatherSystem.Code(d.kind) + "]  " + WeatherSystem.Describe(d) +
                                       "  ·  confidence " + Mathf.RoundToInt(d.confidence * 100f) + "%";
                forecastRows[i].Color = WeatherSystem.Tint(d.kind);
                forecastNotes[i].Text = d.kind == WeatherKind.Sunny
                    ? "Solar x" + WeatherSystem.Solar(d).ToString("0.00") + ". Good for outdoor work."
                    : "Solar x" + WeatherSystem.Solar(d).ToString("0.00") + ", oxygen use x" + WeatherSystem.OxygenUse(d).ToString("0.00") +
                      ", energy use x" + WeatherSystem.EnergyUse(d).ToString("0.00") + ".";
            }
        }

        private static void RefreshColony()
        {
            for (int i = 0; i < 8; i++)
            {
                var b = (ColonyBuilding)i;
                int level = sim.Level(b), max = sim.MaxLevel(b);
                buildName[i].Text = ColonyBalance.BuildingNames[i] + "   L" + level + " of " + max;
                var button = buildButton[i];
                if (sim.IsBuilding(b))
                {
                    buildCost[i].Text = "Under construction: " + F1(sim.BuildSolsLeft(b)) + " sols left.";
                    button.Text = "Building";
                    button.Interactable = false;
                }
                else if (level >= max)
                {
                    buildCost[i].Text = ColonyBalance.BuildingNotes[i];
                    button.Text = "Top level";
                    button.Interactable = false;
                }
                else
                {
                    buildCost[i].Text = "Cost: " + sim.CostText(b) + ".";
                    button.Text = level == 0 ? "Build" : "Upgrade";
                    button.Interactable = sim.CanAfford(b);
                }
            }
            materialsLabel.Text = "Spare parts " + Mathf.RoundToInt(sim.parts) + "   Regolith " + Mathf.RoundToInt(sim.regolith) + "\n" +
                                  "Filters " + Mathf.RoundToInt(sim.filters) + "   Data points " + Mathf.RoundToInt(sim.dataPoints) + "\n" +
                                  "Battery " + Mathf.RoundToInt(sim.battery) + " / " + Mathf.RoundToInt(sim.BatteryCap);
            shelterButton.Text = sim.shelter ? "Shelter-in-place: ON (tap to lift)" : "Shelter in place (cuts consumption)";

            surveyHint.Text = sim.surveyDone ? "Site chosen. The drill can be built now." : "Pick one deposit. Low confidence = rough estimate.";
            for (int i = 0; i < 4; i++)
            {
                bool has = sim.sites != null && i < sim.sites.Length;
                siteButton[i].gameObject.SetActive(has && !sim.surveyDone);
                if (!has) { siteName[i].Text = string.Empty; siteDetail[i].Text = string.Empty; continue; }
                var s = sim.sites[i];
                bool chosen = sim.chosenSite == i;
                siteName[i].Text = s.name + (chosen ? "  (chosen)" : string.Empty);
                siteName[i].Color = chosen ? Palette.Success : Palette.Text;
                siteDetail[i].Text = (chosen ? "richness " + Mathf.RoundToInt(s.richness) : "richness ~" + Mathf.RoundToInt(s.shownRichness)) +
                                     ", depth " + s.depthM + " m\n" + s.distanceKm + " km, confidence " + Mathf.RoundToInt(s.confidence * 100f) + "%";
            }
        }
    }
}
