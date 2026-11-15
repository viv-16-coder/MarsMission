// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Act 2a, about 10 s: dusk launch pad with gantry, 3-2-1 countdown with beeps, liftoff with engine flame,
    /// dust and camera shake, a porthole where the astronaut waves goodbye while Earth shrinks, then fade to space.
    /// </summary>
    public sealed class TakeoffCinematic : GameScreen
    {
        // Timeline (seconds).
        private const float CountdownStart = 0.8f;
        private const float CountdownStep = 1f;
        private const float LiftoffTime = CountdownStart + 3f * CountdownStep;
        private const float PortholeTime = LiftoffTime + 1.2f;
        private const float SkyFadeStart = LiftoffTime + 1f;
        private const float SkyFadeEnd = LiftoffTime + 5f;
        private const float EndTime = 9.8f;

        private const float GroundHeight = 150f;
        private const float ShipHeight = 320f;
        private const float AscentHeight = 1500f;
        private const float AscentSeconds = 5.5f;
        private const float AscentPower = 2.4f;
        private const float FlameRate = 90f;
        private const float ShakeInterval = 0.3f;
        private const float ShakeStart = 16f;
        private const float ShakeSeconds = 3.5f;
        private const float PortholeSize = 380f;
        private const float EarthStartSize = 520f;
        private const float EarthEndSize = 120f;
        private const float GantryOffset = -170f;

        private static readonly Color Silhouette = new Color(0.05f, 0.06f, 0.1f);
        private static readonly Color DuskTop = new Color(0.07f, 0.1f, 0.24f);
        private static readonly Color DuskHorizon = new Color(0.93f, 0.48f, 0.3f);

        private RectTransform world;
        private RectTransform fx;
        private CanvasGroup skyGroup;
        private ShipRig ship;
        private RectTransform porthole;
        private RectTransform earth;
        private UILabel countdown;
        private UITypewriter caption;
        private Image beacon;
        private ParticleEmitter flame;
        private TweenHandle beaconPulse;
        private float time;
        private float lastShake;
        private int countdownShown;
        private bool lifted;
        private bool portholeShown;
        private bool finished;

        public override ScreenId Id => ScreenId.Takeoff;

        public override void Build(RectTransform root)
        {
            world = UIKit.Stretch(UIKit.Rect("World", root));
            BuildSky(world);
            BuildPad(world);

            fx = UIKit.Stretch(UIKit.Rect("FX", world));
            BuildShip();

            var stage = C1Layout.Stage(root);
            BuildPorthole(stage);

            countdown = UIKit.Label(stage, string.Empty, 180f, Palette.Text, true, TextAnchor.MiddleCenter);
            UIKit.PlaceCentered(countdown.Rect, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(900f, 240f));

            var captionPanel = C1Layout.Glass(stage, 460f, 960f, 1460f, 1040f);
            caption = UIKit.TypewriterLabel(captionPanel.rectTransform, Style.BodySize, Palette.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(caption.Label.Rect, Style.Padding, 4f, Style.Padding, 4f);

            var skip = UIKit.Button(stage, "Skip", ButtonStyle.Ghost, Finish);
            skip.Label.Size = Style.SmallSize;
            UIKit.Place((RectTransform)skip.transform, new Vector2(1f, 0f), new Vector2(-Style.Spacing, 80f), new Vector2(110f, 48f));
        }

        private void BuildSky(RectTransform parent)
        {
            var sky = UIKit.Stretch(UIKit.Rect("Dusk Sky", parent));
            skyGroup = sky.gameObject.AddComponent<CanvasGroup>();
            skyGroup.blocksRaycasts = false;
            UIKit.AddRaw(sky, "Gradient", ProcTex.GradientVertical(256, DuskTop, DuskHorizon), Color.white);
            var sun = UIKit.Rect("Sun Glow", sky);
            UIKit.PlaceCentered(sun, new Vector2(0.72f, 0f), new Vector2(0f, GroundHeight + 40f), new Vector2(700f, 500f));
            var sunImg = sun.gameObject.AddComponent<Image>();
            sunImg.sprite = ProcTex.GlowCircle;
            sunImg.color = Palette.WithAlpha(Palette.Amber, 0.55f);
            sunImg.raycastTarget = false;
        }

        private void BuildPad(RectTransform parent)
        {
            var bottom = new Vector2(0.5f, 0f);
            // Distant hills.
            float[] hillX = { -700f, -300f, 250f, 720f };
            float[] hillSize = { 520f, 380f, 460f, 600f };
            for (int i = 0; i < hillX.Length; i++)
            {
                var hill = UIKit.Rect("Hill", parent);
                UIKit.PlaceCentered(hill, bottom, new Vector2(hillX[i], GroundHeight - hillSize[i] * 0.36f), new Vector2(hillSize[i] * 1.6f, hillSize[i]));
                var img = hill.gameObject.AddComponent<Image>();
                img.sprite = ProcTex.Circle;
                img.color = new Color(0.1f, 0.09f, 0.15f);
                img.raycastTarget = false;
            }
            var ground = UIKit.Rect("Ground", parent);
            ground.anchorMin = Vector2.zero;
            ground.anchorMax = new Vector2(1f, 0f);
            ground.pivot = new Vector2(0.5f, 0f);
            ground.sizeDelta = new Vector2(0f, GroundHeight);
            var groundImg = ground.gameObject.AddComponent<Image>();
            groundImg.color = Silhouette;
            groundImg.raycastTarget = false;

            Block(parent, "Pad", bottom, new Vector2(0f, GroundHeight - 6f), new Vector2(360f, 26f));
            Block(parent, "Flame Trench", bottom, new Vector2(0f, GroundHeight - 30f), new Vector2(120f, 30f));

            // Gantry tower with cross braces and an access arm.
            const float towerHeight = 470f;
            Block(parent, "Gantry", bottom, new Vector2(GantryOffset, GroundHeight), new Vector2(46f, towerHeight));
            for (int i = 0; i < 7; i++)
            {
                var brace = Block(parent, "Brace", bottom, new Vector2(GantryOffset, GroundHeight + 40f + i * 62f), new Vector2(6f, 80f));
                brace.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 38f : -38f);
            }
            Block(parent, "Access Arm", bottom, new Vector2(GantryOffset + 70f, GroundHeight + towerHeight * 0.62f), new Vector2(110f, 12f));

            var light = UIKit.Rect("Beacon", parent);
            UIKit.PlaceCentered(light, bottom, new Vector2(GantryOffset, GroundHeight + towerHeight + 10f), new Vector2(26f, 26f));
            beacon = light.gameObject.AddComponent<Image>();
            beacon.sprite = ProcTex.GlowCircle;
            beacon.color = Palette.Danger;
            beacon.raycastTarget = false;
        }

        private static RectTransform Block(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = UIKit.Rect(name, parent);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Silhouette;
            img.raycastTarget = false;
            return rt;
        }

        private void BuildPorthole(RectTransform root)
        {
            porthole = UIKit.Rect("Porthole", root);
            UIKit.PlaceCentered(porthole, new Vector2(1f, 0.5f), new Vector2(-300f, 60f), new Vector2(PortholeSize, PortholeSize));
            var glow = UIKit.AddImage(porthole, "Glow", ProcTex.GlowCircle, Palette.WithAlpha(Palette.Cyan, 0.35f));
            UIKit.Stretch(glow.rectTransform, -70f, -70f, -70f, -70f);

            var window = UIKit.AddImage(porthole, "Window", ProcTex.LargeCircle, Color.white);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            UIKit.AddRaw(window.rectTransform, "Space", ProcTex.SpaceGradient, Color.white);
            UIKit.AddRaw(window.rectTransform, "Stars", ProcTex.StarLayer(1), Color.white).uvRect = new Rect(0f, 0f, 0.8f, 0.8f);

            earth = SceneryKit.Planet(window.rectTransform, PlanetKind.Earth, EarthStartSize, 0.02f);
            earth.anchorMin = earth.anchorMax = new Vector2(0.5f, 0f);
            var astronaut = SceneryKit.Astronaut(window.rectTransform, 200f);
            UIKit.PlaceCentered(astronaut.Root, new Vector2(0.5f, 0.5f), new Vector2(-30f, 50f), astronaut.Root.sizeDelta);

            UIKit.AddImage(porthole, "Frame", ProcTex.Ring, Palette.WithAlpha(Palette.Cyan, 0.9f));
            var label = UIKit.Label(porthole, "CREW CABIN", Style.SmallSize, Palette.Cyan, true, TextAnchor.UpperCenter);
            UIKit.Place(label.Rect, new Vector2(0.5f, 0f), new Vector2(0f, -40f), new Vector2(300f, 30f));
        }

        public override void OnShow()
        {
            if (string.IsNullOrEmpty(GameState.rocketId))
            {
                Debug.LogWarning("[MarsMission] Takeoff opened without a ship design; loading the 'balanced' preset.");
                GameState.LoadPreset("balanced");
            }
            time = 0f;
            lastShake = 0f;
            countdownShown = 0;
            lifted = false;
            portholeShown = false;
            finished = false;

            skyGroup.alpha = 1f;
            if (shipClass != GameState.rocketId) BuildShip();
            ship.Root.anchoredPosition = new Vector2(0f, GroundHeight + 20f);
            ship.Root.localEulerAngles = Vector3.zero;
            for (int i = 0; i < flameLayers.Length; i++) if (flameLayers[i] != null) flameLayers[i].sizeDelta = new Vector2(flameLayers[i].sizeDelta.x, 0f);
            porthole.localScale = Vector3.zero;
            earth.localScale = Vector3.one;
            earth.anchoredPosition = new Vector2(0f, -EarthStartSize * 0.25f);
            countdown.Text = string.Empty;

            var starfield = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (starfield != null) starfield.SetSpeed(0.5f, true);

            beaconPulse = Tween.Pulse(beacon, 1.2f, 0.15f);
            var rocket = GameRules.Rocket();
            var window = GameData.FindWindow(GameState.windowId);
            caption.Play((rocket != null ? rocket.name : "Rocket") + " on the pad. " +
                         (window != null ? window.name + ": " + window.distanceMillionKm.ToString("0") + " million km to Mars." : "Launch sequence started."));
        }

        public override void OnHide()
        {
            flame?.Stop();
            flame = null;
            beaconPulse?.Kill();
            beaconPulse = null;
            Particles.StopAll(fx);
        }

        public override void Tick(float dt)
        {
            if (finished) return;
            time += dt;

            // Countdown 3-2-1 with beeps.
            int step = time < CountdownStart ? 0 : Mathf.Min(4, 1 + Mathf.FloorToInt((time - CountdownStart) / CountdownStep));
            if (step != countdownShown)
            {
                countdownShown = step;
                ShowCountdown(step);
            }

            if (!lifted && time >= LiftoffTime) Liftoff();
            if (lifted) Ascend(time - LiftoffTime);

            if (!portholeShown && time >= PortholeTime)
            {
                portholeShown = true;
                Tween.To(0f, 1f, 0.6f, Ease.OutBack, s => porthole.localScale = new Vector3(s, s, 1f));
            }
            if (portholeShown)
            {
                float t = Mathf.Clamp01((time - PortholeTime) / (EndTime - PortholeTime));
                float scale = Mathf.Lerp(1f, EarthEndSize / EarthStartSize, Tween.Evaluate(Ease.InOutSine, t));
                earth.localScale = new Vector3(scale, scale, 1f);
                earth.anchoredPosition = new Vector2(0f, Mathf.Lerp(-EarthStartSize * 0.25f, 10f, t));
            }

            skyGroup.alpha = 1f - Mathf.Clamp01((time - SkyFadeStart) / (SkyFadeEnd - SkyFadeStart));
            if (time >= EndTime) Finish();
        }

        private void ShowCountdown(int step)
        {
            if (step == 0) return;
            string text = step == 4 ? "LIFTOFF" : (4 - step).ToString();
            countdown.Text = text;
            countdown.Color = step == 4 ? Palette.Amber : Palette.Text;
            if (step < 4) AudioSynth.Play(Sfx.Countdown);
            var rt = countdown.Rect;
            Tween.To(1.6f, 1f, 0.45f, Ease.OutBack, s => rt.localScale = new Vector3(s, s, 1f));
            Tween.To(1f, 0f, 0.9f, Ease.InOutSine, a => countdown.SetAlpha(a));
        }

        /// <summary>(Re)builds the rocket for the chosen launch vehicle, with a three-layer flame as separate children.</summary>
        private void BuildShip()
        {
            if (ship != null && ship.Root != null) Object.Destroy(ship.Root.gameObject);
            shipClass = GameState.rocketId;
            ship = SceneryKit.Ship(world, ShipHeight);
            ship.Root.anchorMin = ship.Root.anchorMax = new Vector2(0.5f, 0f);
            ship.Root.SetSiblingIndex(fx.GetSiblingIndex() + 1);
            Color[] colors = { new Color(0.75f, 0.45f, 1f, 0.35f), new Color(0.45f, 0.7f, 1f, 0.7f), new Color(1f, 1f, 1f, 0.95f) };
            float[] widths = { 150f, 90f, 44f };
            for (int i = 0; i < 3; i++)
            {
                var rt = UIKit.Rect("Flame Layer", ship.Root);
                UIKit.Place(rt, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(widths[i], 10f));
                rt.pivot = new Vector2(0.5f, 1f);
                rt.SetAsFirstSibling();
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = ProcTex.GlowCircle; img.color = colors[i]; img.raycastTarget = false;
                flameLayers[i] = rt;
            }
        }

        private readonly RectTransform[] flameLayers = new RectTransform[3];
        private string shipClass;

        private void Liftoff()
        {
            lifted = true;
            AudioSynth.Play(Sfx.Liftoff);
            flame = Particles.StartEmitter(ParticlePreset.EngineFlame, fx, EnginePoint(), FlameRate, -90f);
            Vector2 pad = PadPoint();
            Particles.Emit(ParticlePreset.Dust, fx, pad + new Vector2(-120f, 0f), 18, 160f);
            Particles.Emit(ParticlePreset.Dust, fx, pad + new Vector2(120f, 0f), 18, 20f);
            ShakeScreen(ShakeStart * GameSettings.Motion, 0.5f);
            caption.Play("Liftoff. Leaving Earth.", UITypewriter.DefaultCharsPerSecond, false);
        }

        private void Ascend(float t)
        {
            float rise = AscentHeight * Mathf.Pow(Mathf.Clamp01(t / AscentSeconds), AscentPower);
            ship.Root.anchoredPosition = new Vector2(0f, GroundHeight + 20f + rise);
            // Gentle sway (at most 2 degrees; none under Reduce motion). Uniform scale only: the body is never stretched.
            ship.Root.localEulerAngles = new Vector3(0f, 0f, GameSettings.ReduceMotion ? 0f : Mathf.Sin(t * 1.7f) * 2f * Mathf.Clamp01(t));
            float[] lengths = { 520f, 380f, 240f };
            for (int i = 0; i < flameLayers.Length; i++)
            {
                if (flameLayers[i] == null) continue;
                float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(time * 14f, i * 3.1f);
                flameLayers[i].sizeDelta = new Vector2(flameLayers[i].sizeDelta.x, lengths[i] * flicker * Mathf.Clamp01(t * 3f));
            }
            if (flame != null) flame.Position = EnginePoint();

            if (t < ShakeSeconds && time - lastShake >= ShakeInterval)
            {
                lastShake = time;
                float strength = ShakeStart * (1f - t / ShakeSeconds);
                ShakeScreen(strength * GameSettings.Motion, ShakeInterval + 0.05f);
                if (t < 1.5f) Particles.Emit(ParticlePreset.Dust, fx, PadPoint(), 4, 90f);
            }

            var starfield = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (starfield != null) starfield.SetSpeed(1f + 5f * Mathf.Clamp01(t / AscentSeconds));
        }

        private Vector2 EnginePoint() => fx.InverseTransformPoint(ship.Engine.position);

        private Vector2 PadPoint()
        {
            var r = fx.rect;
            return new Vector2(0f, r.yMin + GroundHeight);
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            flame?.Stop();
            Go(ScreenNames.Transit);
        }
    }
}
