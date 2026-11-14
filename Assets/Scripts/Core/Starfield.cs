// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// The shared animated space background: gradient, nebula, three parallax star layers (slow, medium, fast)
    /// that drift and twinkle. SetSpeed() speeds the layers up during transit to suggest motion.
    /// </summary>
    public sealed class Starfield : MonoBehaviour
    {
        private const int Layers = 3;
        private const int TwinkleCount = 28;
        private const float TwinkleMinSize = 6f;
        private const float TwinkleMaxSize = 16f;
        private const float SpeedSharpness = 1.5f;
        private const float TileTexels = 512f;
        private static readonly float[] LayerScale = { 1f, 1.4f, 2f };
        private static readonly float[] LayerDrift = { 0.004f, 0.009f, 0.018f }; // uv per second at speed 1
        private static readonly float[] LayerAlpha = { 0.7f, 0.85f, 1f };

        private RectTransform rect;
        private RawImage nebula;
        private readonly RawImage[] layers = new RawImage[Layers];
        private readonly float[] offsets = new float[Layers];
        private Image[] twinkles;
        private float[] twinklePhase;
        private float[] twinkleSpeed;
        private float speed = 1f;
        private float targetSpeed = 1f;
        private float time;
        private Vector2 driftDirection = new Vector2(1f, 0.08f);

        /// <summary>Builds the layers under the given full-screen rect. Call once.</summary>
        public void Build(RectTransform root)
        {
            rect = root;
            UIKit.AddRaw(root, "Space Gradient", ProcTex.SpaceGradient, Color.white);
            nebula = UIKit.AddRaw(root, "Nebula", ProcTex.Nebula, Color.white);
            for (int i = 0; i < Layers; i++)
            {
                layers[i] = UIKit.AddRaw(root, "Stars " + i, ProcTex.StarLayer(i), new Color(1f, 1f, 1f, LayerAlpha[i]));
            }

            var rng = new System.Random(5);
            twinkles = new Image[TwinkleCount];
            twinklePhase = new float[TwinkleCount];
            twinkleSpeed = new float[TwinkleCount];
            for (int i = 0; i < TwinkleCount; i++)
            {
                var rt = UIKit.Rect("Twinkle", root);
                float size = Mathf.Lerp(TwinkleMinSize, TwinkleMaxSize, (float)rng.NextDouble());
                var anchor = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
                UIKit.PlaceCentered(rt, anchor, Vector2.zero, new Vector2(size, size));
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = ProcTex.GlowCircle;
                img.raycastTarget = false;
                img.color = rng.NextDouble() < 0.3 ? new Color(0.7f, 0.9f, 1f) : Color.white;
                twinkles[i] = img;
                twinklePhase[i] = (float)rng.NextDouble() * 10f;
                twinkleSpeed[i] = Mathf.Lerp(0.4f, 1.6f, (float)rng.NextDouble());
            }
        }

        /// <summary>Sets the parallax speed multiplier (1 = idle drift). Eases towards it unless instant.</summary>
        public void SetSpeed(float multiplier, bool instant = false)
        {
            targetSpeed = Mathf.Max(0f, multiplier);
            if (instant) speed = targetSpeed;
        }

        /// <summary>Direction the stars drift in (normalised). Default is right to left.</summary>
        public void SetDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f) driftDirection = direction.normalized;
        }

        /// <summary>Nebula opacity (0..1).</summary>
        public void SetNebulaAlpha(float alpha)
        {
            if (nebula != null) nebula.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }

        private void Update()
        {
            if (rect == null) return;
            float dt = Time.unscaledDeltaTime;
            time += dt;
            speed = Mathf.Lerp(speed, targetSpeed, 1f - Mathf.Exp(-SpeedSharpness * dt));

            var size = rect.rect.size;
            for (int i = 0; i < Layers; i++)
            {
                offsets[i] += LayerDrift[i] * speed * dt;
                if (offsets[i] > 1000f) offsets[i] -= 1000f;
                float tile = TileTexels * LayerScale[i];
                float w = size.x / tile;
                float h = size.y / tile;
                layers[i].uvRect = new Rect(offsets[i] * driftDirection.x, offsets[i] * driftDirection.y, w, h);
            }

            for (int i = 0; i < twinkles.Length; i++)
            {
                float a = 0.25f + 0.75f * (0.5f + 0.5f * Mathf.Sin((time + twinklePhase[i]) * twinkleSpeed[i] * Mathf.PI));
                var c = twinkles[i].color;
                c.a = a;
                twinkles[i].color = c;
            }
        }
    }
}
