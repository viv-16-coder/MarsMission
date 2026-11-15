// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Act 4, landing site choice: a wide procedural Mars map with three pulsing markers. Selecting one opens a site card
    /// with bars for slope, rocks, sunlight, ice and science, the drive distance and a landing-risk gauge.
    /// </summary>
    public sealed class LandingScreen : GameScreen
    {
        private const float MarkerSize = 46f;
        private const float MarkerPulseSpeed = 1.1f;
        private const float MaxSlopeShown = 10f;
        private const float MaxRockShown = 25f;
        private const float MaxDistanceShown = 8f;

        private sealed class Marker
        {
            public SiteDef Site;
            public RectTransform Pulse;
            public Image Dot;
        }

        private Marker[] markers;
        private UITypewriter ticker;
        private UILabel siteName;
        private UILabel siteText;
        private UILabel distance;
        private UILabel riskNote;
        private UIBar slope, rocks, sunlight, ice, science, risk;
        private KitButton confirm;
        private CanvasGroup cardGroup;
        private string selectedId;
        private float time;

        public override ScreenId Id => ScreenId.Landing;

        public override void Build(RectTransform root)
        {
            var stage = C1Layout.Stage(root);
            var title = UIKit.Label(stage, "CHOOSE A LANDING SITE", Style.HeadingSize, Palette.Text, true, TextAnchor.MiddleLeft);
            UIKit.Anchor(title.Rect, C1Layout.Anchors(40f, 18f, 760f, 84f));
            ticker = UIKit.TypewriterLabel(stage, Style.SmallSize, Palette.Cyan, TextAnchor.MiddleLeft);
            UIKit.Anchor(ticker.Label.Rect, C1Layout.Anchors(700f, 18f, 1600f, 84f));

            BuildMap(stage);
            BuildCard(stage);
        }

        private void BuildMap(RectTransform stage)
        {
            var panel = C1Layout.Glass(stage, 40f, 104f, 1240f, 1040f).rectTransform;
            C1Layout.Caption(panel, "MARS  ·  tap a marker");
            var map = UIKit.Rect("Map", panel);
            UIKit.Stretch(map, 24f, 24f, 24f, 56f);
            var mask = map.gameObject.AddComponent<Image>();
            UIKit.MakeRounded(mask, ProcTex.RoundedFill, 14f);
            map.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var art = ProcTex.Override("mars_map");
            if (art != null) UIKit.AddImage(map, "Map Art", art, Color.white);
            else UIKit.AddRaw(map, "Surface", ProcTex.MarsSurface, Color.white);

            // Latitude and longitude grid for depth.
            for (int i = 1; i < 6; i++) GridLine(map, new Vector2(i / 6f, 0f), new Vector2(i / 6f, 1f), true);
            for (int i = 1; i < 4; i++) GridLine(map, new Vector2(0f, i / 4f), new Vector2(1f, i / 4f), false);
            UIKit.AddImage(map, "Shade", ProcTex.Vignette, new Color(0f, 0f, 0f, 0.55f));

            var sites = GameData.Sites;
            markers = new Marker[sites.Count];
            for (int i = 0; i < sites.Count; i++)
            {
                var site = sites[i];
                var rt = UIKit.Rect("Marker " + site.id, map);
                UIKit.PlaceCentered(rt, new Vector2(site.mapX, site.mapY), Vector2.zero, new Vector2(MarkerSize * 2.4f, MarkerSize * 2.4f));
                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                hit.raycastTarget = true;
                var pulse = UIKit.Rect("Pulse", rt);
                UIKit.PlaceCentered(pulse, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MarkerSize, MarkerSize));
                var pulseImg = pulse.gameObject.AddComponent<Image>();
                pulseImg.sprite = ProcTex.Ring;
                pulseImg.color = Palette.Cyan;
                pulseImg.raycastTarget = false;
                var dotRt = UIKit.Rect("Dot", rt);
                UIKit.PlaceCentered(dotRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f));
                var dot = dotRt.gameObject.AddComponent<Image>();
                dot.sprite = ProcTex.Circle;
                dot.color = Palette.Text;
                dot.raycastTarget = false;
                var scrim = UIKit.AddRounded(rt, "Label Scrim", Palette.WithAlpha(Palette.NightNavy, 0.8f), 8f);
                UIKit.Place(scrim.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(300f, 32f));
                scrim.rectTransform.pivot = new Vector2(0.5f, 1f);
                var label = UIKit.Label(scrim.rectTransform, ShortName(site.name), 18f, Palette.Text, true, TextAnchor.MiddleCenter);


                string id = site.id;
                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => Select(id));
                markers[i] = new Marker { Site = site, Pulse = pulse, Dot = dot };
            }
        }

        private static void GridLine(RectTransform map, Vector2 a, Vector2 b, bool vertical)
        {
            var rt = UIKit.Rect("Grid", map);
            rt.anchorMin = a;
            rt.anchorMax = b;
            rt.sizeDelta = vertical ? new Vector2(1.5f, 0f) : new Vector2(0f, 1.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.12f);
            img.raycastTarget = false;
        }

        private void BuildCard(RectTransform stage)
        {
            var panel = C1Layout.Glass(stage, 1264f, 104f, 1880f, 1040f).rectTransform;
            cardGroup = panel.gameObject.AddComponent<CanvasGroup>();
            C1Layout.Caption(panel, "SITE REPORT");
            siteName = UIKit.Label(panel, "Select a site", Style.BodySize + 4f, Palette.Text, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(siteName.Rect, 30f, 48f, 556f, 76f);
            siteText = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.MutedText, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(siteText.Rect, 30f, 124f, 556f, 56f);

            float y = 190f;
            slope = SiteBar(panel, "SLOPE (flatter is safer)", Palette.LoadGradient(), ref y);
            rocks = SiteBar(panel, "ROCK COVER (clearer is safer)", Palette.LoadGradient(), ref y);
            sunlight = SiteBar(panel, "SUNLIGHT (more solar power)", Palette.ResourceGradient(), ref y);
            ice = SiteBar(panel, "ICE ACCESS", Palette.CyanGradient(), ref y);
            science = SiteBar(panel, "SCIENCE VALUE", Palette.ResourceGradient(), ref y);
            distance = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.Text, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(distance.Rect, 30f, y, 556f, 30f);
            y += 44f;
            risk = SiteBar(panel, "LANDING RISK", Palette.LoadGradient(), ref y);
            risk.WarnAbove = 0.5f;
            riskNote = UIKit.Label(panel, string.Empty, 18f, Palette.MutedText, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(riskNote.Rect, 30f, y, 556f, 80f);
            UIKit.Tooltip(riskNote.Rect.gameObject, GameData.Text("learn.landing.body"));

            confirm = UIKit.Button(panel, "LAND HERE", ButtonStyle.Primary, Confirm);
            confirm.Label.Size = 32f;
            UIKit.Place((RectTransform)confirm.transform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(480f, 84f));
        }

        private static UIBar SiteBar(RectTransform panel, string label, Gradient gradient, ref float y)
        {
            var bar = UIKit.Bar(panel, label, gradient);
            bar.WarnBelow = 0f;
            C1Layout.TopLeft((RectTransform)bar.transform, 30f, y, 556f, Style.BarHeight);
            y += Style.BarHeight + 20f;
            return bar;
        }

        public override void OnShow()
        {
            if (string.IsNullOrEmpty(GameState.rocketId)) DevMenu.PrepareFor(ScreenId.Landing);
            selectedId = null;
            confirm.Interactable = false;
            siteName.Text = "Select a site";
            siteText.Text = "Tap one of the three pulsing markers on the map.";
            distance.Text = string.Empty;
            riskNote.Text = string.Empty;
            slope.SetInstant(0f, 1f); rocks.SetInstant(0f, 1f); sunlight.SetInstant(0f, 1f);
            ice.SetInstant(0f, 1f); science.SetInstant(0f, 1f); risk.SetInstant(0f, 1f);
            ticker.Play(GameData.Text("landing.choose"));
            var starfield = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (starfield != null) starfield.SetSpeed(1f);
        }

        private void Select(string id)
        {
            var site = GameData.FindSite(id);
            if (site == null) return;
            selectedId = id;
            AudioSynth.NotifyUserGesture();
            AudioSynth.Play(Sfx.UiClick);
            siteName.Text = site.name;
            siteText.Text = string.IsNullOrEmpty(site.text) ? "Game-balance placeholder site." : site.text;
            if (site.hasCoordinates) siteText.Text += "  ·  " + site.lat.ToString("0.0000") + " N, " + site.lon.ToString("0.0000") + " E";
            slope.SetValue(site.slopeDeg, MaxSlopeShown);
            rocks.SetValue(site.rockPct, MaxRockShown);
            sunlight.SetValue(site.sunlight, 1f);
            ice.SetValue(site.iceAccess, 1f);
            science.SetValue(site.science, 1f);
            float r = GameRules.LandingRisk(site.slopeDeg, site.rockPct);
            risk.SetValue(r, 1f);
            distance.Text = "Drive to science target: " + site.distanceToTargetKm.ToString("0.#") + " km  (" +
                            (Balance.DriveBasePower + Balance.DrivePowerPerKm * site.distanceToTargetKm).ToString("0.#") + " power)";
            riskNote.Text = "Slope " + site.slopeDeg.ToString("0.#") + " deg, rocks " + site.rockPct.ToString("0") + "%. Risk " +
                            Mathf.RoundToInt(r * 100f) + "% would cut solar output by " +
                            Mathf.RoundToInt(GameRules.LandingDamage(r) * 100f) + "%. There is no perfect site: safer ground often means less science.";
            confirm.Interactable = true;
            Tween.To(0.6f, 1f, 0.3f, Ease.OutCubic, a => { if (cardGroup != null) cardGroup.alpha = a; });
        }

        private void Confirm()
        {
            if (selectedId == null) return;
            GameRules.ApplySite(selectedId);
            AudioSynth.Play(Sfx.Whoosh);
            Go(ScreenNames.Descent);
        }

        public override void Tick(float dt)
        {
            time += dt;
            if (markers == null) return;
            for (int i = 0; i < markers.Length; i++)
            {
                var m = markers[i];
                bool selected = m.Site.id == selectedId;
                float phase = (time * MarkerPulseSpeed + i * 0.33f) % 1f;
                float size = MarkerSize * (0.5f + 1.6f * phase);
                m.Pulse.sizeDelta = new Vector2(size, size);
                var c = selected ? Palette.Amber : Palette.Cyan;
                m.Pulse.GetComponent<Image>().color = Palette.WithAlpha(c, 1f - phase);
                m.Dot.color = selected ? Palette.Amber : Palette.Text;
            }
        }

        private static string ShortName(string name)
        {
            int cut = name.IndexOf(" (", System.StringComparison.Ordinal);
            return cut > 0 ? name.Substring(0, cut) : name;
        }
    }
}
