// AI-assisted: Claude Code
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// The procedural ship schematic in the Design Room, drawn from rounded rectangles and circles.
    /// Every choice is visible: shield plates thicken, tanks grow, solar panels unfold, the antenna dish enlarges,
    /// food modules and spare crates appear, instruments dock into bays, and the rocket stage matches the capacity.
    /// </summary>
    internal sealed class DesignShipSchematic
    {
        private const float Sharpness = 9f;
        private const float BobAmplitude = 6f;
        private const float BobSpeed = 0.35f;
        private const float HullWidth = 150f;
        private const float HullHeight = 190f;
        private const float HullBottom = -35f;
        private const float PodSize = 36f;
        private const float MaxRocketHeight = 110f;
        private const float MaxRocketCapacity = 140f;
        private const float GhostRocketHeight = 80f;

        private static readonly float[] ShieldWidth = { 0f, 10f, 20f, 30f };
        private static readonly float[] WingWidth = { 0f, 70f, 115f, 160f };
        private static readonly float[] TankHeight = { 0f, 40f, 70f, 100f };
        private static readonly float[] DishSize = { 0f, 36f, 52f, 72f };
        private static readonly Vector2[] FoodSpots = { new Vector2(-42f, 0f), new Vector2(0f, 0f), new Vector2(42f, 0f) };
        private static readonly Vector2[] SpareSpots = { new Vector2(-104f, -64f), new Vector2(104f, -64f), new Vector2(-104f, -92f) };
        private static readonly float[] PodX = { -46f, 0f, 46f };
        private const float PodY = 108f;

        private static readonly Color HullColor = new Color(0.78f, 0.72f, 0.64f);
        private static readonly Color ShieldColor = new Color(0.46f, 0.45f, 0.48f);
        private static readonly Color WingColor = new Color(0.17f, 0.22f, 0.34f);
        private static readonly Color TankColor = new Color(0.74f, 0.5f, 0.3f);
        private static readonly Color RocketColor = new Color(0.5f, 0.47f, 0.46f);
        private static readonly Color WindowColor = new Color(0.42f, 0.66f, 0.7f);
        private static readonly Color FoodColor = new Color(0.45f, 0.62f, 0.46f);
        private static readonly Color SpareColor = new Color(0.8f, 0.62f, 0.36f);

        private sealed class Piece
        {
            public RectTransform Rt;
            public Image Img;
            public CanvasGroup Group;
            public Vector2 TargetSize;
            public float TargetAlpha = 1f;
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private RectTransform ship;
        private Piece rocket, shieldL, shieldR, wingL, wingR, tankL, tankR, mast, dish;
        private readonly Piece[] food = new Piece[3];
        private readonly Piece[] spares = new Piece[3];
        private readonly Piece[] pods = new Piece[Balance.MaxInstruments];
        private readonly UILabel[] podLabels = new UILabel[Balance.MaxInstruments];
        private float time;

        /// <summary>Builds the ship centred in the given area.</summary>
        public void Build(RectTransform area)
        {
            ship = UIKit.Rect("Ship Schematic", area);
            UIKit.PlaceCentered(ship, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), Vector2.zero);

            rocket = Add("Rocket Stage", RocketColor, new Vector2(0.5f, 1f), new Vector2(0f, -145f), 18f);
            tankL = Add("Fuel Tank L", TankColor, new Vector2(0.5f, 1f), new Vector2(-40f, HullBottom - 3f), 22f);
            tankR = Add("Fuel Tank R", TankColor, new Vector2(0.5f, 1f), new Vector2(40f, HullBottom - 3f), 22f);
            wingL = Add("Solar Wing L", WingColor, new Vector2(1f, 0.5f), new Vector2(-HullWidth * 0.5f - 36f, 95f), 4f);
            wingR = Add("Solar Wing R", WingColor, new Vector2(0f, 0.5f), new Vector2(HullWidth * 0.5f + 36f, 95f), 4f);
            UIKit.AddBorder(wingL.Rt, Palette.WithAlpha(WindowColor, 0.7f), 4f);
            UIKit.AddBorder(wingR.Rt, Palette.WithAlpha(WindowColor, 0.7f), 4f);
            shieldL = Add("Shield L", ShieldColor, new Vector2(1f, 0f), new Vector2(-HullWidth * 0.5f - 2f, HullBottom + 10f), 6f);
            shieldR = Add("Shield R", ShieldColor, new Vector2(0f, 0f), new Vector2(HullWidth * 0.5f + 2f, HullBottom + 10f), 6f);

            var hull = Add("Hull", HullColor, new Vector2(0.5f, 0f), new Vector2(0f, HullBottom), 30f);
            hull.TargetSize = hull.Rt.sizeDelta = new Vector2(HullWidth, HullHeight);
            var stripe = Add("Hull Stripe", Palette.Rust, new Vector2(0.5f, 0f), new Vector2(0f, HullBottom + 30f), 2f);
            stripe.TargetSize = stripe.Rt.sizeDelta = new Vector2(HullWidth, 8f);

            mast = Add("Antenna Mast", RocketColor, new Vector2(0.5f, 0f), new Vector2(0f, HullBottom + HullHeight), 2f);
            dish = Add("Antenna Dish", HullColor, new Vector2(0.5f, 0f), new Vector2(0f, HullBottom + HullHeight + 18f), 0f, ProcTex.Circle);

            var window = Add("Window", WindowColor, new Vector2(0.5f, 0.5f), new Vector2(0f, 58f), 0f, ProcTex.Circle);
            window.TargetSize = window.Rt.sizeDelta = new Vector2(34f, 34f);

            for (int i = 0; i < food.Length; i++)
            {
                food[i] = Add("Food Module", FoodColor, new Vector2(0.5f, 0.5f), FoodSpots[i], 6f);
            }
            for (int i = 0; i < spares.Length; i++)
            {
                spares[i] = Add("Spare Crate", SpareColor, new Vector2(0.5f, 0.5f), SpareSpots[i], 4f);
            }
            for (int i = 0; i < pods.Length; i++)
            {
                var bay = UIKit.Rect("Instrument Bay", ship);
                UIKit.PlaceCentered(bay, new Vector2(0.5f, 0.5f), new Vector2(PodX[i], PodY), new Vector2(PodSize + 4f, PodSize + 4f));
                UIKit.AddBorder(bay, Palette.WithAlpha(Palette.MutedText, 0.8f), 6f);
                pods[i] = Add("Instrument Pod", Palette.Cyan, new Vector2(0.5f, 0.5f), new Vector2(PodX[i], PodY), 6f);
                podLabels[i] = UIKit.Label(pods[i].Rt, string.Empty, 14f, Palette.SpaceNavy, true, TextAnchor.MiddleCenter);
            }
        }

        private Piece Add(string name, Color color, Vector2 pivot, Vector2 position, float radius, Sprite sprite = null)
        {
            var rt = UIKit.Rect(name, ship);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null) img.sprite = sprite;
            else UIKit.MakeRounded(img, ProcTex.RoundedFill, Mathf.Max(1f, radius));
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var piece = new Piece { Rt = rt, Img = img, Group = group };
            pieces.Add(piece);
            return piece;
        }

        /// <summary>Recomputes every part's target size from GameState; Tick animates towards it.</summary>
        public void Refresh()
        {
            var r = GameRules.Rocket();
            float rocketH = r != null ? MaxRocketHeight * r.capacity / MaxRocketCapacity : GhostRocketHeight;
            rocket.TargetSize = new Vector2(120f, rocketH);
            rocket.TargetAlpha = r != null ? 1f : 0.2f;

            Set(shieldL, ShieldWidth, GameState.shieldingLevel, w => new Vector2(w, HullHeight - 20f));
            Set(shieldR, ShieldWidth, GameState.shieldingLevel, w => new Vector2(w, HullHeight - 20f));
            Set(wingL, WingWidth, GameState.solarLevel, w => new Vector2(w, 44f));
            Set(wingR, WingWidth, GameState.solarLevel, w => new Vector2(w, 44f));
            Set(tankL, TankHeight, GameState.fuelLevel, h => new Vector2(56f, h));
            Set(tankR, TankHeight, GameState.fuelLevel, h => new Vector2(56f, h));
            Set(dish, DishSize, GameState.antennaLevel, d => new Vector2(d, d));
            mast.TargetSize = new Vector2(8f, GameState.antennaLevel > 0 ? 22f : 0f);
            mast.TargetAlpha = GameState.antennaLevel > 0 ? 1f : 0f;

            for (int i = 0; i < food.Length; i++) Toggle(food[i], i < GameState.foodLevel, new Vector2(30f, 30f));
            for (int i = 0; i < spares.Length; i++) Toggle(spares[i], i < GameState.sparesLevel, new Vector2(22f, 22f));

            var ids = GameState.instrumentIds;
            for (int i = 0; i < pods.Length; i++)
            {
                bool on = i < ids.Count;
                Toggle(pods[i], on, new Vector2(PodSize, PodSize));
                if (!on) continue;
                InstrumentLook(ids[i], out var color, out var code);
                pods[i].Img.color = color;
                podLabels[i].Text = code;
            }
        }

        private static void Set(Piece p, float[] sizes, int level, System.Func<float, Vector2> toSize)
        {
            float s = sizes[Mathf.Clamp(level, 0, sizes.Length - 1)];
            p.TargetSize = toSize(s);
            p.TargetAlpha = s > 0f ? 1f : 0f;
        }

        private static void Toggle(Piece p, bool on, Vector2 size)
        {
            p.TargetSize = on ? size : Vector2.zero;
            p.TargetAlpha = on ? 1f : 0f;
        }

        /// <summary>Colour and two-letter code for an instrument pod.</summary>
        public static void InstrumentLook(string id, out Color color, out string code)
        {
            switch (id)
            {
                case "drill": color = Palette.Amber; code = "DR"; break;
                case "spec": color = Palette.Cyan; code = "SP"; break;
                case "weather": color = Palette.Success; code = "WX"; break;
                case "radar": color = Palette.MarsOrange; code = "GR"; break;
                case "cam": color = Palette.Text; code = "MC"; break;
                default:
                    color = Palette.MutedText;
                    code = string.IsNullOrEmpty(id) ? "?" : id.Substring(0, Mathf.Min(2, id.Length)).ToUpperInvariant();
                    break;
            }
        }

        /// <summary>Animates parts towards their targets and gently bobs the ship.</summary>
        public void Tick(float dt)
        {
            if (ship == null) return;
            time += dt;
            float k = 1f - Mathf.Exp(-Sharpness * dt);
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                if (p.TargetSize == Vector2.zero && p.Rt.sizeDelta == Vector2.zero && p.Group.alpha <= 0f) continue;
                p.Rt.sizeDelta = Vector2.Lerp(p.Rt.sizeDelta, p.TargetSize, k);
                p.Group.alpha = Mathf.Lerp(p.Group.alpha, p.TargetAlpha, k);
            }
            ship.anchoredPosition = new Vector2(0f, -10f + Mathf.Sin(time * BobSpeed * Mathf.PI * 2f) * BobAmplitude);
        }
    }
}
