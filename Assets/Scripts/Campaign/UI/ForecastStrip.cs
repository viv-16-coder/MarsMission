// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// A compact weather forecast row (about 560 x 84): per sol a small shape icon, a text code, severity pips
    /// and the confidence. Meaning never depends on colour alone (shape + code + pips).
    /// </summary>
    public sealed class ForecastStrip
    {
        private const int MaxDays = 6;
        private const float CellWidth = 92f;
        private const float CellHeight = 84f;

        private sealed class Cell
        {
            public GameObject Root;
            public Image Icon;
            public readonly Image[] Bars = new Image[3];
            public readonly Image[] Pips = new Image[3];
            public UILabel Code, Conf;
        }

        private readonly Cell[] cells = new Cell[MaxDays];
        private readonly WeatherDay[] buffer = new WeatherDay[MaxDays];
        private int lastSol = -1, lastCount = -1;

        /// <summary>Builds the strip at the parent's top-left corner.</summary>
        public void Build(RectTransform parent)
        {
            var row = UIKit.Rect("Forecast Strip", parent);
            UIKit.Place(row, new Vector2(0f, 1f), Vector2.zero, new Vector2(CellWidth * MaxDays, CellHeight));
            for (int i = 0; i < MaxDays; i++)
            {
                var c = new Cell();
                var rt = UIKit.Rect("Day", row);
                UIKit.Place(rt, new Vector2(0f, 1f), new Vector2(i * CellWidth, 0f), new Vector2(CellWidth - 6f, CellHeight));
                c.Root = rt.gameObject;
                var bg = rt.gameObject.AddComponent<Image>();
                bg.color = Palette.WithAlpha(Palette.NightNavy, 0.75f);
                bg.raycastTarget = false;
                UIKit.MakeRounded(bg, ProcTex.RoundedFill, 8f);
                UIKit.AddBorder(rt, Palette.PanelBorder, 8f);

                // Icon: a disc (sun, dust haze) or a triangle (cold); sandstorms show three wind bars instead.
                var iconRt = UIKit.Rect("Icon", rt);
                UIKit.Place(iconRt, new Vector2(0f, 1f), new Vector2(8f, -6f), new Vector2(20f, 20f));
                c.Icon = iconRt.gameObject.AddComponent<Image>();
                c.Icon.raycastTarget = false;
                for (int b = 0; b < 3; b++)
                {
                    var bar = UIKit.Rect("Wind", rt);
                    UIKit.Place(bar, new Vector2(0f, 1f), new Vector2(8f + b * 3f, -8f - b * 6f), new Vector2(20f - b * 4f, 3f));
                    c.Bars[b] = bar.gameObject.AddComponent<Image>();
                    c.Bars[b].raycastTarget = false;
                }
                for (int p = 0; p < 3; p++)
                {
                    var pip = UIKit.Rect("Pip", rt);
                    UIKit.Place(pip, new Vector2(1f, 1f), new Vector2(-8f - (2 - p) * 13f, -10f), new Vector2(10f, 10f));
                    c.Pips[p] = pip.gameObject.AddComponent<Image>();
                    c.Pips[p].sprite = ProcTex.Circle;
                    c.Pips[p].raycastTarget = false;
                }
                c.Code = UIKit.Label(rt, "SUN", 18f, Palette.Text, true, TextAnchor.MiddleCenter);
                UIKit.Place(c.Code.Rect, new Vector2(0f, 1f), new Vector2(0f, -30f), new Vector2(CellWidth - 6f, 24f));
                c.Conf = UIKit.Label(rt, "S2 90%", 18f, Palette.MutedText, false, TextAnchor.MiddleCenter);
                UIKit.Place(c.Conf.Rect, new Vector2(0f, 1f), new Vector2(0f, -56f), new Vector2(CellWidth - 6f, 24f));
                cells[i] = c;
            }
        }

        /// <summary>Updates the strip from the colony's forecast (cheap: only rebuilds text when the sol changes).</summary>
        public void Refresh(ColonySim sim)
        {
            if (sim == null || cells[0] == null) return;
            int n = sim.Forecast(buffer);
            if (sim.sol == lastSol && n == lastCount) return;
            lastSol = sim.sol;
            lastCount = n;
            for (int i = 0; i < MaxDays; i++)
            {
                var c = cells[i];
                bool on = i < n;
                if (c.Root.activeSelf != on) c.Root.SetActive(on);
                if (!on) continue;
                var d = buffer[i];
                Color tint = WeatherSystem.Tint(d.kind);
                bool wind = d.kind == WeatherKind.Sandstorm;
                c.Icon.enabled = !wind;
                c.Icon.sprite = d.kind == WeatherKind.ExtremeCold ? ProcTex.Triangle : d.kind == WeatherKind.DustStorm ? ProcTex.GlowCircle : ProcTex.Circle;
                c.Icon.color = tint;
                for (int b = 0; b < 3; b++) { c.Bars[b].enabled = wind; c.Bars[b].color = tint; }
                for (int p = 0; p < 3; p++)
                {
                    c.Pips[p].enabled = d.kind != WeatherKind.Sunny;
                    c.Pips[p].color = p < d.severity ? tint : Palette.WithAlpha(Palette.MutedText, 0.3f);
                }
                c.Code.Text = WeatherSystem.Code(d.kind);
                c.Code.Color = tint;
                c.Conf.Text = "S" + d.sol + " " + Mathf.RoundToInt(d.confidence * 100f) + "%";
            }
        }

        /// <summary>Forces the next Refresh to rebuild (call after a new colony starts).</summary>
        public void Invalidate() { lastSol = -1; lastCount = -1; }
    }
}
