// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// The Observation Deck: a free-look view of deep space about three screens wide and two high. Pan by dragging
    /// or with the arrow keys, zoom with the wheel or the + and - buttons, click an object for a verified fact card,
    /// track it, take photos, and catch meteoroid streaks. Everything changes with journey progress.
    /// </summary>
    public sealed class WindowsView
    {
        private const float SkyW = 5760f, SkyH = 2160f, ViewW = 1920f, ViewH = 1080f, HeaderH = 96f;
        private const int Meteors = 4;

        private sealed class SkyObject
        {
            public string Id, Name; public Vector2 Pos; public float Size; public RectTransform Root; public UILabel Label;
        }

        public bool IsOpen { get; private set; }

        private RectTransform parent, sky, frame, card, flash, reticle;
        private readonly RectTransform[] starLayers = new RectTransform[5];
        private readonly RawImage[] starImages = new RawImage[5];
        private readonly RectTransform[] meteors = new RectTransform[Meteors];
        private readonly float[] meteorLife = new float[Meteors];
        private readonly Vector2[] meteorVel = new Vector2[Meteors];
        private readonly System.Collections.Generic.List<SkyObject> objects = new System.Collections.Generic.List<SkyObject>();
        private readonly bool[] photographed = new bool[8];
        private GameObject root;
        private UILabel compass, counters, cardTitle, cardBody;
        private Image flashImage;
        private Vector2 pan, panTarget, dragLast;
        private float zoom = 1f, zoomTarget = 1f, time, nextMeteor, flashT;
        private bool labels = true, frameOn = true, dragging;
        private SkyObject selected, tracked;
        private int meteorsSeen;
        private string compassShown, countersShown;

        public void Build(RectTransform stage) => parent = stage;

        public void Toggle(float progress) { if (IsOpen) Close(); else Open(progress); }

        public void Open(float progress)
        {
            Close();
            IsOpen = true;
            progress = Mathf.Clamp01(progress);
            var r = UIKit.Stretch(UIKit.Rect("Observation Deck", parent));
            root = r.gameObject;
            var bg = root.AddComponent<Image>();
            bg.color = Palette.NightNavy;
            bg.raycastTarget = true;
            root.AddComponent<RectMask2D>();
            var drag = root.AddComponent<ClickCatcher>();
            drag.OnDown = p => { dragging = true; dragLast = p; tracked = null; };
            drag.OnDragTo = p => { panTarget -= (p - dragLast) / zoom; dragLast = p; pan = panTarget = ClampPan(panTarget); };
            drag.OnUp = () => dragging = false;

            sky = UIKit.Rect("Sky", r);
            UIKit.PlaceCentered(sky, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SkyW, SkyH));
            var nebula = UIKit.AddRaw(sky, "Nebula", ProcTex.Nebula, new Color(0.55f, 0.6f, 1f, 0.35f));
            nebula.uvRect = new Rect(0f, 0f, 2f, 1f);
            Color[] tints = { new Color(1f, 1f, 1f, 0.9f), new Color(0.75f, 0.85f, 1f, 0.8f), new Color(1f, 0.85f, 0.65f, 0.7f), new Color(0.8f, 0.9f, 1f, 0.55f), new Color(1f, 1f, 1f, 0.45f) };
            int layerCount = GameSettings.Quality == GameSettings.QualityLow ? 3 : 5;
            for (int i = 0; i < starLayers.Length; i++)
            {
                if (i >= layerCount) { starLayers[i] = null; starImages[i] = null; continue; }
                var img = UIKit.AddRaw(sky, "Stars " + i, ProcTex.StarLayer(i % 3), tints[i]);
                img.uvRect = new Rect(i * 0.37f, i * 0.21f, 5f + i, 2f + i * 0.4f);
                img.rectTransform.offsetMin = new Vector2(-400f, -200f);
                img.rectTransform.offsetMax = new Vector2(400f, 200f);
                starLayers[i] = img.rectTransform; starImages[i] = img;
            }

            objects.Clear();
            // The Sun, behind a filter so it is easy on the eyes.
            var sun = Add("sun", "The Sun", new Vector2(-2100f, 520f), 190f);
            Glow(sun.Root, 900f, new Color(1f, 0.8f, 0.5f, 0.18f)); Glow(sun.Root, 420f, new Color(1f, 0.85f, 0.6f, 0.35f));
            Disc(sun.Root, 190f, new Color(1f, 0.88f, 0.66f));
            // Earth and the Moon shrink as the journey goes on.
            float earthSize = Mathf.Lerp(460f, 26f, Mathf.Pow(progress, 0.6f));
            var earth = Add("earth", "Earth", new Vector2(-760f, -180f), earthSize);
            Glow(earth.Root, earthSize * 1.5f, new Color(0.4f, 0.65f, 1f, 0.25f));
            var ep = SceneryKit.Planet(earth.Root, PlanetKind.Earth, earthSize, 0.012f);
            UIKit.PlaceCentered(ep, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(earthSize, earthSize));
            if (progress < 0.65f)
            {
                float moonSize = Mathf.Max(8f, earthSize * 0.27f);
                var moon = Add("moon", "The Moon", new Vector2(-760f + earthSize * 1.5f + 60f, -60f), moonSize);
                Disc(moon.Root, moonSize, new Color(0.72f, 0.72f, 0.76f));
                Disc(moon.Root, moonSize * 0.3f, new Color(0.5f, 0.5f, 0.56f), new Vector2(-moonSize * 0.15f, moonSize * 0.12f));
                Disc(moon.Root, moonSize * 0.2f, new Color(0.52f, 0.52f, 0.58f), new Vector2(moonSize * 0.18f, -moonSize * 0.15f));
                Disc(moon.Root, moonSize, new Color(0f, 0f, 0.05f, 0.35f), new Vector2(moonSize * 0.18f, 0f));
            }
            if (progress < 0.35f)
            {
                var sats = Add("punch", "Small satellites", new Vector2(-760f - earthSize * 0.9f - 120f, 160f), 120f);
                for (int i = 0; i < 4; i++)
                {
                    var s = UIKit.Rect("Satellite", sats.Root);
                    UIKit.PlaceCentered(s, new Vector2(0.5f, 0.5f), new Vector2((i % 2) * 70f - 35f, (i / 2) * 50f - 25f), new Vector2(14f, 10f));
                    s.gameObject.AddComponent<Image>().color = Palette.Beige;
                    var wing = UIKit.Rect("Wing", s);
                    UIKit.PlaceCentered(wing, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 4f));
                    wing.gameObject.AddComponent<Image>().color = Palette.CoolBlue;
                }
            }
            // Mars grows from a dot into a disc with caps; its moons appear near arrival.
            float marsSize = Mathf.Lerp(14f, 520f, progress * progress);
            var mars = Add("mars", "Mars", new Vector2(1500f, 140f), marsSize);
            Glow(mars.Root, marsSize * 1.5f + 30f, new Color(0.9f, 0.45f, 0.25f, 0.25f));
            if (marsSize > 40f)
            {
                var mp = SceneryKit.Planet(mars.Root, PlanetKind.Mars, marsSize, 0.008f);
                UIKit.PlaceCentered(mp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(marsSize, marsSize));
            }
            else Disc(mars.Root, marsSize, Palette.MarsOrange);
            if (progress > 0.7f)
            {
                var ph = Add("phobos", "Phobos and Deimos", new Vector2(1500f + marsSize * 0.8f + 80f, 300f), 30f);
                Disc(ph.Root, 16f, new Color(0.6f, 0.52f, 0.46f), new Vector2(-14f, 0f));
                Disc(ph.Root, 10f, new Color(0.66f, 0.6f, 0.54f), new Vector2(22f, 14f));
            }
            var far = Add("stars", "Deep space", new Vector2(300f, 620f), 60f);
            Glow(far.Root, 160f, new Color(0.7f, 0.75f, 1f, 0.25f)); Disc(far.Root, 8f, Color.white);

            for (int i = 0; i < Meteors; i++)
            {
                var m = UIKit.Rect("Meteoroid Streak", sky);
                UIKit.PlaceCentered(m, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 44f));
                var hit = m.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f); hit.raycastTarget = true;
                int index = i;
                m.gameObject.AddComponent<ClickCatcher>().OnDown = _ => CatchMeteor(index);
                var trail = UIKit.AddImage(m, "Trail", ProcTex.GlowCircle, new Color(1f, 0.9f, 0.75f, 0.9f));
                UIKit.Stretch(trail.rectTransform, 0f, 16f, 0f, 16f);
                var head = UIKit.Rect("Head", m);
                UIKit.PlaceCentered(head, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(12f, 12f));
                var hi = head.gameObject.AddComponent<Image>(); hi.sprite = ProcTex.Circle; hi.color = Color.white; hi.raycastTarget = false;
                m.gameObject.SetActive(false);
                meteors[i] = m; meteorLife[i] = 0f;
            }

            // Window frame (can be hidden).
            frame = UIKit.Stretch(UIKit.Rect("Window Frame", r));
            Color metal = new Color(0.2f, 0.22f, 0.3f);
            Bar(frame, 0f, 0f, ViewW, 34f, metal); Bar(frame, 0f, ViewH - HeaderH - 26f, ViewW, 26f, metal);
            Bar(frame, 0f, 0f, 34f, ViewH, metal); Bar(frame, ViewW - 34f, 0f, 34f, ViewH, metal);
            Bar(frame, 632f, 0f, 14f, ViewH, metal); Bar(frame, 1274f, 0f, 14f, ViewH, metal);
            Bar(frame, 0f, 32f, ViewW, 3f, new Color(1f, 0.9f, 0.75f, 0.35f));
            for (int i = 0; i < 12; i++) Draw.Shape(frame, "Rivet", ProcTex.Circle, 60f + i * 160f, 12f, 10f, 10f, new Color(0.5f, 0.52f, 0.6f));

            reticle = Draw.Shape(r, "Track Ring", ProcTex.Ring, 0f, 0f, 120f, 120f, Palette.WithAlpha(Palette.Cyan, 0.7f)).rectTransform;
            reticle.pivot = new Vector2(0.5f, 0.5f);
            reticle.gameObject.SetActive(false);

            // Header strip.
            var header = Draw.Box(r, "Header", 0f, ViewH - HeaderH, ViewW, HeaderH, Palette.PanelOpaque, 0f);
            header.raycastTarget = true;
            Draw.Text(header.transform, "OBSERVATION DECK", 32f, 18f, 420f, 60f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            compass = Draw.Text(header.transform, string.Empty, 440f, 18f, 400f, 60f, 20f, Palette.Cyan, true, TextAnchor.MiddleLeft);
            float x = 860f;
            HeaderButton(header.transform, "Labels (L)", ref x, 170f, () => { labels = !labels; ApplyLabels(); });
            HeaderButton(header.transform, "Frame", ref x, 110f, () => { frameOn = !frameOn; frame.gameObject.SetActive(frameOn); });
            HeaderButton(header.transform, "-", ref x, 60f, () => zoomTarget = Mathf.Max(1f, zoomTarget - 0.5f));
            HeaderButton(header.transform, "+", ref x, 60f, () => zoomTarget = Mathf.Min(3f, zoomTarget + 0.5f));
            HeaderButton(header.transform, "Photo", ref x, 120f, Capture, ButtonStyle.Primary);
            HeaderButton(header.transform, "Close", ref x, 120f, Close);

            counters = Draw.Text(r, string.Empty, 1240f, 50f, 640f, 40f, 20f, Palette.Beige, true, TextAnchor.MiddleRight);
            var help = Draw.Box(r, "Hint Scrim", 500f, 44f, 720f, 44f, Palette.WithAlpha(Palette.NightNavy, 0.8f), 10f);
            Draw.Text(help.transform, "Drag or use arrows to look. Click a streak to catch it.", 16f, 0f, 688f, 44f, 20f, Palette.MutedText, false);

            // Fact card: only shown while an object is selected, so there is no empty panel.
            var c = UIKit.Panel(r, new Vector4(0f, 0f, 0f, 0f), Palette.WithAlpha(Palette.PanelOpaque, 0.96f), Palette.CyanBorder);
            card = c.rectTransform;
            card.pivot = Vector2.zero;
            card.anchoredPosition = new Vector2(50f, 110f);
            card.sizeDelta = new Vector2(860f, 300f);
            cardTitle = Draw.Text(card, string.Empty, 28f, 232f, 560f, 48f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            cardBody = Draw.Text(card, string.Empty, 28f, 24f, 804f, 200f, 20f, Palette.Text, false, TextAnchor.UpperLeft);
            cardBody.AutoSize();
            var track = UIKit.Button(card, "Track", ButtonStyle.Primary, () => { tracked = selected; });
            UIKit.Place((RectTransform)track.transform, new Vector2(1f, 1f), new Vector2(-150f, -18f), new Vector2(130f, 52f));
            track.Label.Size = 20f;
            var hide = UIKit.Button(card, "Hide", ButtonStyle.Secondary, () => { selected = null; tracked = null; card.gameObject.SetActive(false); });
            UIKit.Place((RectTransform)hide.transform, new Vector2(1f, 1f), new Vector2(-24f, -18f), new Vector2(116f, 52f));
            hide.Label.Size = 20f;
            card.gameObject.SetActive(false);

            flash = UIKit.Stretch(UIKit.Rect("Shutter Flash", r));
            flashImage = flash.gameObject.AddComponent<Image>();
            flashImage.color = new Color(1f, 1f, 1f, 0f);
            flashImage.raycastTarget = false;

            selected = null; tracked = null;
            pan = panTarget = new Vector2(progress < 0.5f ? -760f : 1500f, 0f);
            zoom = zoomTarget = 1f;
            nextMeteor = 2.5f; time = 0f;
            ApplyLabels();
            ApplyView();
        }

        private SkyObject Add(string id, string name, Vector2 pos, float size)
        {
            var rt = UIKit.Rect(name, sky);
            float hitSize = Mathf.Max(90f, size);
            UIKit.PlaceCentered(rt, new Vector2(0.5f, 0.5f), pos, new Vector2(hitSize, hitSize));
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f); hit.raycastTarget = true;
            var o = new SkyObject { Id = id, Name = name, Pos = pos, Size = size, Root = rt };
            rt.gameObject.AddComponent<ClickCatcher>().OnDown = _ => Select(o);
            var scrim = UIKit.AddRounded(rt, "Name Scrim", Palette.WithAlpha(Palette.NightNavy, 0.8f), 8f);
            UIKit.PlaceCentered(scrim.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -Mathf.Max(0f, (size - hitSize) * 0.5f) - 26f), new Vector2(name.Length * 12.5f + 28f, 32f));
            o.Label = UIKit.Label(scrim.rectTransform, name, 20f, Palette.Text, true, TextAnchor.MiddleCenter);
            objects.Add(o);
            return o;
        }

        private static void Disc(RectTransform parent, float size, Color color, Vector2 offset = default)
        {
            var rt = UIKit.Rect("Disc", parent);
            UIKit.PlaceCentered(rt, new Vector2(0.5f, 0.5f), offset, new Vector2(size, size));
            rt.SetAsFirstSibling();
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ProcTex.LargeCircle; img.color = color; img.raycastTarget = false;
            rt.SetSiblingIndex(Mathf.Max(0, parent.childCount - 2));
        }

        private static void Glow(RectTransform parent, float size, Color color)
        {
            var rt = UIKit.Rect("Glow", parent);
            UIKit.PlaceCentered(rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            rt.SetAsFirstSibling();
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ProcTex.GlowCircle; img.color = color; img.raycastTarget = false;
        }

        private static void Bar(Transform parent, float x, float y, float w, float h, Color color)
        {
            var img = Draw.Box(parent, "Frame Bar", x, y, w, h, color, 0f);
            img.sprite = null;
        }

        private static void HeaderButton(Transform header, string text, ref float x, float width, System.Action onClick, ButtonStyle style = ButtonStyle.Secondary)
        {
            var b = UIKit.Button(header, text, style, onClick);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, 18f); rt.sizeDelta = new Vector2(width, 60f);
            b.Label.Size = 20f;
            x += width + 10f;
        }

        private void ApplyLabels()
        {
            for (int i = 0; i < objects.Count; i++) objects[i].Label.Rect.parent.gameObject.SetActive(labels);
        }

        private void Select(SkyObject o)
        {
            selected = o;
            var fact = CampaignLibrary.Find(o.Id);
            cardTitle.Text = fact != null ? fact.title : o.Name;
            cardBody.Text = fact != null ? fact.body + "\nSource: " + fact.source : o.Name;
            card.gameObject.SetActive(true);
            AudioSynth.Play(Sfx.UiClick);
        }

        private void Capture()
        {
            CampaignState.photos++;
            int index = selected != null ? objects.IndexOf(selected) : -1;
            if (index >= 0 && index < photographed.Length && !photographed[index]) { photographed[index] = true; CampaignState.observationPoints += 2; }
            flashT = GameSettings.ReduceMotion ? 0.12f : 0.2f;
            AudioSynth.Play(Sfx.UiClick, 1f, 1.5f);
        }

        private void CatchMeteor(int i)
        {
            if (meteorLife[i] <= 0f) return;
            meteorLife[i] = 0f;
            meteors[i].gameObject.SetActive(false);
            meteorsSeen++;
            CampaignState.observationPoints++;
            AudioSynth.Play(Sfx.Success, 0.5f, 1.4f);
        }

        private Vector2 ClampPan(Vector2 p)
        {
            float halfW = Mathf.Max(0f, (SkyW - ViewW / zoom) * 0.5f), halfH = Mathf.Max(0f, (SkyH - ViewH / zoom) * 0.5f);
            return new Vector2(Mathf.Clamp(p.x, -halfW, halfW), Mathf.Clamp(p.y, -halfH, halfH));
        }

        private void ApplyView()
        {
            sky.localScale = new Vector3(zoom, zoom, 1f);
            sky.anchoredPosition = -pan * zoom;
            float motion = GameSettings.Motion;
            for (int i = 0; i < starLayers.Length; i++)
            {
                if (starLayers[i] == null) continue;
                // Far layers slide less than near ones: parallax.
                starLayers[i].anchoredPosition = pan * (0.06f * (starLayers.Length - i)) * motion;
                var c = starImages[i].color;
                c.a = 0.45f + 0.45f * Mathf.Abs(Mathf.Sin(time * (0.2f + i * 0.07f) + i * 1.7f)) * (1f - i * 0.1f);
                starImages[i].color = c;
            }
        }

        public void Close()
        {
            if (root != null) Object.Destroy(root);
            root = null; IsOpen = false; objects.Clear(); selected = null; tracked = null;
        }

        public void Tick(float dt)
        {
            if (!IsOpen || root == null) return;
            time += dt;
            if (InputShim.Pressed(GameKey.Labels)) { labels = !labels; ApplyLabels(); }
            if (InputShim.Pressed(GameKey.ZoomIn)) zoomTarget = Mathf.Min(3f, zoomTarget + 0.5f);
            if (InputShim.Pressed(GameKey.ZoomOut)) zoomTarget = Mathf.Max(1f, zoomTarget - 0.5f);
            float scroll = InputShim.Scroll;
            if (Mathf.Abs(scroll) > 0.01f) zoomTarget = Mathf.Clamp(zoomTarget + scroll * 0.25f, 1f, 3f);
            float h = InputShim.Horizontal, v = InputShim.Vertical;
            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f) { panTarget += new Vector2(h, v) * (900f / zoom) * dt; tracked = null; }
            if (tracked != null) panTarget = tracked.Pos;
            zoom = Mathf.Lerp(zoom, zoomTarget, 1f - Mathf.Exp(-6f * dt));
            panTarget = ClampPan(panTarget);
            if (!dragging) pan = Vector2.Lerp(pan, panTarget, 1f - Mathf.Exp(-7f * dt));
            ApplyView();

            // Meteoroid streaks: short, bright, and worth a point if you click one before it fades.
            nextMeteor -= dt;
            if (nextMeteor <= 0f)
            {
                nextMeteor = Random.Range(3f, 6.5f) / Mathf.Max(0.4f, GameSettings.Density);
                for (int i = 0; i < Meteors; i++)
                {
                    if (meteorLife[i] > 0f) continue;
                    meteorLife[i] = 1.6f;
                    float angle = Random.Range(-35f, -10f) * (Random.value < 0.5f ? 1f : -1f) + (Random.value < 0.5f ? 0f : 180f);
                    meteorVel[i] = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * Random.Range(260f, 420f);
                    meteors[i].anchoredPosition = pan + new Vector2(Random.Range(-600f, 600f), Random.Range(-250f, 300f)) / zoom;
                    meteors[i].localEulerAngles = new Vector3(0f, 0f, angle);
                    meteors[i].gameObject.SetActive(true);
                    break;
                }
            }
            for (int i = 0; i < Meteors; i++)
            {
                if (meteorLife[i] <= 0f) continue;
                meteorLife[i] -= dt;
                meteors[i].anchoredPosition += meteorVel[i] * dt;
                float a = Mathf.Clamp01(meteorLife[i] / 0.6f);
                meteors[i].localScale = new Vector3(0.6f + 0.4f * a, a, 1f);
                if (meteorLife[i] <= 0f) meteors[i].gameObject.SetActive(false);
            }

            if (flashT > 0f)
            {
                flashT -= dt;
                flashImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(flashT / 0.2f) * (GameSettings.ReduceMotion ? 0.15f : 0.38f));
            }

            bool ring = tracked != null || selected != null;
            if (reticle.gameObject.activeSelf != ring) reticle.gameObject.SetActive(ring);
            if (ring)
            {
                var o = tracked ?? selected;
                float size = Mathf.Max(110f, o.Size * zoom + 40f);
                reticle.sizeDelta = new Vector2(size, size);
                reticle.anchoredPosition = new Vector2(ViewW * 0.5f, ViewH * 0.5f) + (o.Pos - pan) * zoom;
            }

            // Compass: where the big three are, in plain words.
            SkyObject mars = null, earth = null;
            for (int i = 0; i < objects.Count; i++) { if (objects[i].Id == "mars") mars = objects[i]; else if (objects[i].Id == "earth") earth = objects[i]; }
            string text = (mars != null ? "Mars " + Side(mars.Pos.x) : string.Empty) + "  ·  " + (earth != null ? "Earth " + Side(earth.Pos.x) : string.Empty) + "  ·  Sun " + Side(-2100f);
            if (text != compassShown) { compassShown = text; compass.Text = text; }
            string count = "Photos " + CampaignState.photos + "  ·  Meteors caught " + meteorsSeen + "  ·  Zoom " + zoom.ToString("0.0") + "x";
            if (count != countersShown) { countersShown = count; counters.Text = count; }
        }

        private string Side(float x)
        {
            float d = x - pan.x;
            float half = ViewW * 0.5f / zoom;
            return Mathf.Abs(d) < half ? "in view" : d > 0f ? "to your right" : "to your left";
        }
    }
}
