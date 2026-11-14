// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Act 4b, about 7 s: the capsule enters with a glowing heat shield, the parachute deploys, and it touches down
    /// in a puff of dust. A result line then explains the landing risk before the Mars Base opens.
    /// </summary>
    public sealed class DescentCinematic : GameScreen
    {
        private const float EntrySeconds = 2.6f;
        private const float ChuteSeconds = 3.2f;
        private const float TouchdownTime = EntrySeconds + ChuteSeconds;
        private const float ResultHoldSeconds = 4.5f;
        private const float GroundHeight = 210f;
        private const float StartHeight = 1150f;
        private const float ChuteHeight = 560f;
        private const float CapsuleSize = 110f;

        private static readonly Color SkyTop = new Color(0.36f, 0.2f, 0.16f);
        private static readonly Color SkyHorizon = new Color(0.86f, 0.6f, 0.42f);
        private static readonly Color Ground = new Color(0.42f, 0.17f, 0.11f);

        private RectTransform fx;
        private RectTransform capsule;
        private RectTransform chute;
        private Image heatGlow;
        private UITypewriter caption;
        private KitButton next;
        private ParticleEmitter flame;
        private float time;
        private bool chuteOpen;
        private bool landed;
        private bool left;

        public override ScreenId Id => ScreenId.Descent;
        public override bool ShowStarfield => false;

        public override void Build(RectTransform root)
        {
            UIKit.AddRaw(root, "Mars Sky", ProcTex.GradientVertical(256, SkyTop, SkyHorizon), Color.white);
            var sun = UIKit.Rect("Sun", root);
            UIKit.PlaceCentered(sun, new Vector2(0.78f, 0.62f), Vector2.zero, new Vector2(260f, 260f));
            var sunImg = sun.gameObject.AddComponent<Image>();
            sunImg.sprite = ProcTex.GlowCircle;
            sunImg.color = new Color(1f, 0.95f, 0.85f, 0.9f);
            sunImg.raycastTarget = false;

            float[] hillX = { -760f, -260f, 300f, 800f };
            float[] hillSize = { 620f, 460f, 540f, 700f };
            for (int i = 0; i < hillX.Length; i++)
            {
                var hill = UIKit.Rect("Hill", root);
                UIKit.PlaceCentered(hill, new Vector2(0.5f, 0f), new Vector2(hillX[i], GroundHeight - hillSize[i] * 0.3f), new Vector2(hillSize[i] * 1.7f, hillSize[i]));
                var img = hill.gameObject.AddComponent<Image>();
                img.sprite = ProcTex.LargeCircle;
                img.color = Color.Lerp(Ground, SkyHorizon, 0.25f + 0.1f * i);
                img.raycastTarget = false;
            }
            var ground = UIKit.Rect("Ground", root);
            ground.anchorMin = Vector2.zero;
            ground.anchorMax = new Vector2(1f, 0f);
            ground.pivot = new Vector2(0.5f, 0f);
            ground.sizeDelta = new Vector2(0f, GroundHeight);
            var groundImg = ground.gameObject.AddComponent<RawImage>();
            groundImg.texture = ProcTex.GradientVertical(64, Ground, Ground * 0.55f);
            groundImg.raycastTarget = false;

            fx = UIKit.Stretch(UIKit.Rect("FX", root));

            capsule = UIKit.Rect("Capsule", root);
            capsule.anchorMin = capsule.anchorMax = new Vector2(0.5f, 0f);
            capsule.sizeDelta = new Vector2(CapsuleSize, CapsuleSize);
            var glowRt = UIKit.Rect("Heat Glow", capsule);
            UIKit.PlaceCentered(glowRt, new Vector2(0.5f, 0.1f), Vector2.zero, new Vector2(CapsuleSize * 3.2f, CapsuleSize * 3.2f));
            heatGlow = glowRt.gameObject.AddComponent<Image>();
            heatGlow.sprite = ProcTex.GlowCircle;
            heatGlow.color = Palette.Amber;
            heatGlow.raycastTarget = false;

            chute = UIKit.Rect("Parachute", capsule);
            UIKit.Place(chute, new Vector2(0.5f, 1f), new Vector2(0f, 150f), new Vector2(300f, 180f));
            chute.pivot = new Vector2(0.5f, 0f);
            var canopyMask = UIKit.Rect("Canopy Clip", chute);
            UIKit.Stretch(canopyMask, 0f, 60f, 0f, 0f);
            canopyMask.gameObject.AddComponent<RectMask2D>();
            var canopy = UIKit.Rect("Canopy", canopyMask);
            UIKit.Place(canopy, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(300f, 240f));
            var canopyImg = canopy.gameObject.AddComponent<Image>();
            canopyImg.sprite = ProcTex.LargeCircle;
            canopyImg.color = new Color(0.95f, 0.93f, 0.9f);
            canopyImg.raycastTarget = false;
            for (int i = -1; i <= 1; i++)
            {
                var line = UIKit.Rect("Line", chute);
                UIKit.Place(line, new Vector2(0.5f, 0f), new Vector2(i * 50f, -150f), new Vector2(2f, 215f));
                line.pivot = new Vector2(0.5f, 0f);
                line.localRotation = Quaternion.Euler(0f, 0f, -i * 25f);
                var img = line.gameObject.AddComponent<Image>();
                img.color = new Color(1f, 1f, 1f, 0.7f);
                img.raycastTarget = false;
            }

            var shell = UIKit.AddImage(capsule, "Shell", ProcTex.Triangle, new Color(0.86f, 0.9f, 0.96f));
            shell.rectTransform.offsetMin = new Vector2(0f, 20f);
            var shield = UIKit.Rect("Heat Shield", capsule);
            UIKit.Place(shield, new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(CapsuleSize * 1.1f, 26f));
            var shieldImg = shield.gameObject.AddComponent<Image>();
            shieldImg.color = Palette.Rust;
            shieldImg.raycastTarget = false;
            UIKit.MakeRounded(shieldImg, ProcTex.RoundedFill, 12f);

            var stage = C1Layout.Stage(root);
            var panel = C1Layout.Glass(stage, 360f, 40f, 1560f, 190f);
            caption = UIKit.TypewriterLabel(panel.rectTransform, Style.BodySize, Palette.Text, TextAnchor.MiddleCenter);
            UIKit.Stretch(caption.Label.Rect, 30f, 10f, 30f, 10f);
            next = UIKit.Button(stage, "Open Mars Base", ButtonStyle.Primary, Leave);
            UIKit.Place((RectTransform)next.transform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(420f, 80f));
        }

        public override void OnShow()
        {
            if (string.IsNullOrEmpty(GameState.siteId)) DevMenu.PrepareFor(ScreenId.Descent);
            time = 0f;
            chuteOpen = false;
            landed = false;
            left = false;
            chute.localScale = new Vector3(0.1f, 0f, 1f);
            next.gameObject.SetActive(false);
            capsule.anchoredPosition = new Vector2(-260f, StartHeight);
            capsule.localRotation = Quaternion.Euler(0f, 0f, -20f);
            caption.Play(GameData.Text("descent.sequence"), 14f);
            flame = Particles.StartEmitter(ParticlePreset.EngineFlame, fx, Vector2.zero, 70f, 110f);
            AudioSynth.Play(Sfx.Liftoff, 0.7f);
        }

        public override void OnHide()
        {
            flame?.Stop();
            flame = null;
            Particles.StopAll(fx);
        }

        public override void Tick(float dt)
        {
            time += dt;
            if (!landed)
            {
                float x, y;
                if (time < EntrySeconds)
                {
                    float t = time / EntrySeconds;
                    x = Mathf.Lerp(-260f, -40f, t);
                    y = Mathf.Lerp(StartHeight, ChuteHeight + GroundHeight, Tween.Evaluate(Ease.InOutSine, t));
                    heatGlow.color = Palette.WithAlpha(Color.Lerp(Palette.Amber, Palette.Danger, 0.5f + 0.5f * Mathf.Sin(time * 30f)), 0.9f);
                    ShakeEvery(dt);
                }
                else
                {
                    if (!chuteOpen) OpenChute();
                    float t = Mathf.Clamp01((time - EntrySeconds) / ChuteSeconds);
                    x = Mathf.Lerp(-40f, 0f, t) + Mathf.Sin(time * 2.2f) * 18f * (1f - t);
                    y = Mathf.Lerp(ChuteHeight + GroundHeight, GroundHeight + 6f, Tween.Evaluate(Ease.OutCubic, t));
                    capsule.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 2.2f) * 6f * (1f - t));
                    heatGlow.color = Palette.WithAlpha(Palette.Amber, Mathf.Max(0f, 0.9f - (time - EntrySeconds) * 2f));
                }
                capsule.anchoredPosition = new Vector2(x, y);
                if (flame != null) flame.Position = fx.InverseTransformPoint(capsule.position);
                if (time >= TouchdownTime) Touchdown();
            }
            else if (!left && time >= TouchdownTime + ResultHoldSeconds && GameState.judgeMode)
            {
                Leave();
            }
        }

        private float shakeTimer;

        private void ShakeEvery(float dt)
        {
            shakeTimer -= dt;
            if (shakeTimer > 0f) return;
            shakeTimer = 0.3f;
            ShakeScreen(9f, 0.32f);
        }

        private void OpenChute()
        {
            chuteOpen = true;
            flame?.Stop();
            flame = null;
            AudioSynth.Play(Sfx.Whoosh);
            Tween.To(0f, 1f, 0.5f, Ease.OutBack, s => chute.localScale = new Vector3(Mathf.Max(0.1f, s), s, 1f));
        }

        private void Touchdown()
        {
            landed = true;
            capsule.localRotation = Quaternion.identity;
            Vector2 p = fx.InverseTransformPoint(capsule.position);
            Particles.Emit(ParticlePreset.Dust, fx, p + new Vector2(-40f, -40f), 22, 160f);
            Particles.Emit(ParticlePreset.Dust, fx, p + new Vector2(40f, -40f), 22, 20f);
            ShakeScreen(16f, 0.5f);
            AudioSynth.Play(Sfx.Success, 0.8f);
            Tween.To(1f, 0f, 0.8f, Ease.InOutSine, s => chute.localScale = new Vector3(1f, s, 1f));

            var site = GameRules.Site();
            string line = GameData.Text("landing.result")
                .Replace("{R}", Mathf.RoundToInt(GameState.landingRisk * 100f).ToString())
                .Replace("{S}", site != null ? site.slopeDeg.ToString("0.#") : "?")
                .Replace("{K}", site != null ? site.rockPct.ToString("0") : "?")
                .Replace("{D}", Mathf.RoundToInt(GameState.landingDamage * 100f).ToString());
            caption.Play(line, 60f);
            next.gameObject.SetActive(true);
            var rt = (RectTransform)next.transform;
            Tween.To(0f, 1f, 0.4f, Ease.OutBack, s => rt.localScale = new Vector3(s, s, 1f));
        }

        private void Leave()
        {
            if (left) return;
            left = true;
            Go(ScreenNames.Base);
        }
    }
}
