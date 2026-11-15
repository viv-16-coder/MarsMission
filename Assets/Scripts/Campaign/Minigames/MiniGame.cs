// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>The small task games used in transit and on Mars.</summary>
    public enum MiniKind { Peak, Sliders, Switches, Timing, Brush, Spectrum }

    /// <summary>
    /// One overlay that hosts every task minigame. Each game reports an accuracy from 0 to 1 when it ends.
    /// Keyboard, mouse and touch all work: every control also exists as an on-screen button.
    /// </summary>
    public static class MiniGame
    {
        private const float W = 1100f, H = 720f, AreaW = 1000f, AreaH = 380f;

        public static bool IsOpen { get; private set; }

        private static GameObject root;
        private static RectTransform area;
        private static UILabel info, timerLabel;
        private static MiniKind kind;
        private static Action<float> onDone;
        private static float time, limit, valueA, valueB, peak, lockFill, noiseSeed, clarity;
        private static int round, cleared, answer;
        private static float accuracySum;
        private static RectTransform needle, marker, target, tolRing, dish;
        private static Image meterFill, lockBar, bandFill;
        private static readonly bool[] switches = new bool[6];
        private static readonly float[] loads = { 18f, 12f, 22f, 9f, 15f, 14f };
        private static readonly string[] loadNames = { "Heaters", "Lab bench", "Comms", "Lights", "Galley", "Pumps" };
        private static KitButton[] switchButtons;
        private static Image[] cells;
        private static string cachedInfo;

        /// <summary>Opens a minigame on a layer (normally the screen's stage). clarity01 sharpens the Spectrum game.</summary>
        public static void Open(RectTransform layer, MiniKind k, string title, string why, Action<float> done, float clarity01 = 0.6f, float seconds = 0f)
        {
            Close();
            kind = k; onDone = done; time = 0f; limit = seconds; round = 0; accuracySum = 0f; cleared = 0; lockFill = 0f;
            clarity = Mathf.Clamp01(clarity01);
            noiseSeed = UnityEngine.Random.value * 100f;
            valueA = 0.5f; valueB = 0.5f; peak = UnityEngine.Random.Range(0.15f, 0.85f);
            if (Mathf.Abs(peak - 0.5f) < 0.12f) peak = 0.78f;
            IsOpen = true;

            var r = UIKit.Stretch(UIKit.Rect("Minigame", layer));
            root = r.gameObject;
            var dim = root.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.NightNavy, 0.72f);
            dim.raycastTarget = true;
            var panel = UIKit.Panel(r, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.WithAlpha(Palette.PanelOpaque, 0.96f), Palette.CyanBorder).rectTransform;
            panel.sizeDelta = new Vector2(W, H);
            Draw.Text(panel, title, 50f, H - 84f, 700f, 52f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            timerLabel = Draw.Text(panel, string.Empty, W - 300f, H - 84f, 250f, 52f, Style.BodySize, Palette.Amber, true, TextAnchor.MiddleRight);
            Draw.Text(panel, why, 50f, H - 150f, AreaW, 60f, Style.SmallSize, Palette.MutedText, false, TextAnchor.UpperLeft);
            area = Draw.Node(panel, "Area", 50f, 130f, AreaW, AreaH);
            var areaBg = area.gameObject.AddComponent<Image>();
            areaBg.color = Palette.WithAlpha(Palette.NightNavy, 0.85f); areaBg.raycastTarget = false;
            UIKit.MakeRounded(areaBg, ProcTex.RoundedFill, 12f);
            info = Draw.Text(panel, string.Empty, 50f, 30f, 620f, 80f, Style.SmallSize, Palette.Text, false, TextAnchor.MiddleLeft);
            cachedInfo = null;

            switch (k)
            {
                case MiniKind.Peak: BuildPeak(panel); break;
                case MiniKind.Sliders: BuildSliders(panel); break;
                case MiniKind.Switches: BuildSwitches(panel); break;
                case MiniKind.Timing: BuildTiming(panel); break;
                case MiniKind.Brush: BuildBrush(panel); break;
                default: BuildSpectrum(panel); break;
            }
            panel.localScale = new Vector3(0.94f, 0.94f, 1f);
            Tween.To(0.94f, 1f, 0.3f, Ease.OutBack, s => { if (panel != null) panel.localScale = new Vector3(s, s, 1f); });
        }

        /// <summary>Closes without reporting a result.</summary>
        public static void Close()
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null; IsOpen = false; switchButtons = null; cells = null;
        }

        /// <summary>Ends the current game as if skipped, with a middling result.</summary>
        public static void Skip() { if (IsOpen) Finish(0.6f); }

        private static void Finish(float accuracy)
        {
            var cb = onDone;
            Close();
            AudioSynth.Play(accuracy >= 0.5f ? Sfx.Success : Sfx.Fail, 0.7f);
            cb?.Invoke(Mathf.Clamp01(accuracy));
        }

        private static KitButton Btn(Transform parent, string text, ButtonStyle style, float x, float y, float w, Action onClick)
        {
            var b = UIKit.Button(parent, text, style, onClick);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, 68f);
            b.Label.Size = 22f;
            return b;
        }

        private static void Hold(Transform parent, string text, GameKey key, float x, float y)
        {
            var b = Btn(parent, text, ButtonStyle.Secondary, x, y, 84f, null);
            b.gameObject.AddComponent<HoldButton>().Key = key;
        }

        private static void SetInfo(string s) { if (s != cachedInfo) { cachedInfo = s; info.Text = s; } }

        // ---------- Peak: rotate to the strongest signal ----------

        private static void BuildPeak(RectTransform panel)
        {
            var track = Draw.Box(area, "Meter Track", 60f, 60f, 880f, 44f, Palette.BarTrack, 10f);
            meterFill = Draw.Box(track.transform, "Meter", 0f, 0f, 10f, 44f, Palette.Cyan, 10f);
            for (int i = 1; i < 10; i++) Draw.Box(track.transform, "Tick", i * 88f, 0f, 2f, 44f, Palette.WithAlpha(Palette.NightNavy, 0.7f), 1f);
            Draw.Text(area, "SIGNAL STRENGTH", 60f, 110f, 400f, 30f, 20f, Palette.Cyan, true, TextAnchor.MiddleLeft);
            dish = Draw.Node(area, "Dish", 500f, 190f, 0f, 0f);
            Draw.Box(area, "Mast", 494f, 150f, 12f, 60f, new Color(0.5f, 0.52f, 0.6f), 3f);
            var d = Draw.Shape(dish, "Dish Bowl", ProcTex.Circle, -70f, 0f, 140f, 60f, Palette.Beige);
            d.rectTransform.pivot = new Vector2(0.5f, 0f);
            Draw.Box(dish, "Feed", -3f, 40f, 6f, 70f, Palette.Sand, 2f);
            Hold(panel, "<", GameKey.Left, 690f, 36f);
            Hold(panel, ">", GameKey.Right, 784f, 36f);
            Btn(panel, "Lock", ButtonStyle.Primary, 880f, 36f, 170f, () => Finish(Signal()));
            SetInfo("Turn with *A / D* or the arrow buttons.\nLock when the signal *peaks*.");
        }

        private static float Signal() => Mathf.Clamp01(1f - Mathf.Abs(valueA - peak) * 3.2f);

        // ---------- Sliders: hold the marker inside a shrinking ring ----------

        private static void BuildSliders(RectTransform panel)
        {
            limit = limit > 0f ? limit : 30f;
            for (int i = 1; i < 10; i++) Draw.Box(area, "Grid", i * 100f, 0f, 1f, AreaH, Palette.WithAlpha(Palette.Cyan, 0.12f), 1f);
            for (int i = 1; i < 4; i++) Draw.Box(area, "Grid", 0f, i * 95f, AreaW, 1f, Palette.WithAlpha(Palette.Cyan, 0.12f), 1f);
            target = Draw.Node(area, "Target", 0f, 0f, 0f, 0f);
            tolRing = Draw.Shape(target, "Tolerance", ProcTex.Ring, -90f, -90f, 180f, 180f, Palette.WithAlpha(Palette.Sand, 0.9f)).rectTransform;
            tolRing.pivot = new Vector2(0.5f, 0.5f); tolRing.anchoredPosition = Vector2.zero;
            Draw.Shape(target, "Target Dot", ProcTex.Circle, -5f, -5f, 10f, 10f, Palette.Sand);
            marker = Draw.Node(area, "Marker", 0f, 0f, 0f, 0f);
            Draw.Shape(marker, "Ship Marker", ProcTex.Triangle, -16f, -16f, 32f, 32f, Palette.Cyan);
            var bar = Draw.Box(panel, "Lock Track", 690f, 96f, 360f, 16f, Palette.BarTrack, 6f);
            lockBar = Draw.Box(bar.transform, "Lock", 0f, 0f, 4f, 16f, Palette.Success, 6f);
            Hold(panel, "<", GameKey.Left, 690f, 20f); Hold(panel, ">", GameKey.Right, 780f, 20f);
            Hold(panel, "^", GameKey.Up, 876f, 20f); Hold(panel, "v", GameKey.Down, 966f, 20f);
            SetInfo("Steer the marker with *W A S D* or the arrows.\nStay inside the ring until the lock bar fills.");
        }

        // ---------- Switches: bring the total load into the safe band ----------

        private static void BuildSwitches(RectTransform panel)
        {
            switchButtons = new KitButton[6];
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                switches[i] = true;
                switchButtons[i] = Btn(area, string.Empty, ButtonStyle.Secondary, 40f + (i % 3) * 315f, 250f - (i / 3) * 88f, 295f, () =>
                {
                    switches[index] = !switches[index];
                    AudioSynth.Play(Sfx.UiClick);
                    RefreshSwitches();
                });
                switchButtons[i].Label.Size = 20f;
            }
            var track = Draw.Box(area, "Load Track", 60f, 50f, 880f, 36f, Palette.BarTrack, 8f);
            bandFill = Draw.Box(track.transform, "Safe Band", 880f * 0.5f, 0f, 880f * 0.2f, 36f, Palette.WithAlpha(Palette.Success, 0.35f), 4f);
            meterFill = Draw.Box(track.transform, "Load", 0f, 8f, 10f, 20f, Palette.Cyan, 6f);
            Draw.Text(area, "TOTAL LOAD (green band = safe)", 60f, 92f, 600f, 30f, 20f, Palette.Cyan, true, TextAnchor.MiddleLeft);
            Btn(panel, "Confirm", ButtonStyle.Primary, 880f, 36f, 170f, () =>
            {
                float t = TotalLoad() / 90f;
                float miss = t < 0.5f ? 0.5f - t : t > 0.7f ? t - 0.7f : 0f;
                Finish(1f - miss * 4f);
            });
            RefreshSwitches();
            SetInfo("Switch loads on and off until the total sits in the *green band*.\nToo high drains the battery; too low wastes the Sun.");
        }

        private static float TotalLoad() { float t = 0f; for (int i = 0; i < 6; i++) if (switches[i]) t += loads[i]; return t; }

        private static void RefreshSwitches()
        {
            for (int i = 0; i < 6; i++)
            {
                switchButtons[i].Text = loadNames[i] + " " + loads[i].ToString("0") + (switches[i] ? "  ON" : "  off");
                switchButtons[i].Label.Color = switches[i] ? Palette.Text : Palette.MutedText;
            }
            float t = TotalLoad() / 90f;
            meterFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(10f, 880f * t), 20f);
            meterFill.color = t >= 0.5f && t <= 0.7f ? Palette.Success : Palette.Amber;
        }

        // ---------- Timing: stop the needle in the zone, three times ----------

        private static void BuildTiming(RectTransform panel)
        {
            var track = Draw.Box(area, "Track", 60f, 150f, 880f, 60f, Palette.BarTrack, 10f);
            bandFill = Draw.Box(track.transform, "Zone", 0f, 0f, 140f, 60f, Palette.WithAlpha(Palette.Success, 0.4f), 6f);
            needle = Draw.Box(track.transform, "Needle", 0f, -12f, 8f, 84f, Palette.Beige, 3f).rectTransform;
            Btn(panel, "Stop", ButtonStyle.Primary, 880f, 36f, 170f, StopNeedle);
            PlaceZone();
        }

        private static void PlaceZone()
        {
            peak = UnityEngine.Random.Range(0.2f, 0.8f);
            bandFill.rectTransform.anchoredPosition = new Vector2(880f * peak - 70f, 0f);
            SetInfo("Round " + (round + 1) + " of 3. Press *E* or Stop when the needle is in the green zone.");
        }

        private static void StopNeedle()
        {
            float pos = Mathf.PingPong(time * (0.75f + round * 0.2f), 1f);
            accuracySum += Mathf.Clamp01(1f - Mathf.Abs(pos - peak) * 5f);
            round++;
            AudioSynth.Play(Sfx.UiClick, 1f, 0.8f);
            if (round >= 3) Finish(accuracySum / 3f); else PlaceZone();
        }

        // ---------- Brush: wipe the dust off a solar panel ----------

        private static void BuildBrush(RectTransform panel)
        {
            var solar = Draw.Box(area, "Solar Panel", 100f, 40f, 800f, 300f, new Color(0.13f, 0.2f, 0.38f), 8f);
            for (int i = 1; i < 8; i++) Draw.Box(solar.transform, "Cell Line", i * 100f, 0f, 2f, 300f, Palette.WithAlpha(Palette.Cyan, 0.35f), 1f);
            for (int i = 1; i < 3; i++) Draw.Box(solar.transform, "Cell Line", 0f, i * 100f, 800f, 2f, Palette.WithAlpha(Palette.Cyan, 0.35f), 1f);
            cells = new Image[24];
            for (int i = 0; i < 24; i++)
                cells[i] = Draw.Box(solar.transform, "Dust", (i % 8) * 100f, (i / 8) * 100f, 100f, 100f, new Color(0.72f, 0.5f, 0.34f, 0.88f), 4f);
            var catcher = solar.gameObject.AddComponent<ClickCatcher>();
            solar.raycastTarget = true;
            catcher.OnDown = Wipe; catcher.OnDragTo = Wipe;
            Btn(panel, "Wipe (E)", ButtonStyle.Primary, 880f, 36f, 170f, WipeNext);
            SetInfo("Drag across the panel to *brush* the dust away,\nor press *E* to wipe the next patch.");
        }

        private static void Wipe(Vector2 local)
        {
            // local is from the panel's bottom-left pivot.
            int cx = Mathf.FloorToInt(local.x / 100f), cy = Mathf.FloorToInt(local.y / 100f);
            if (cx < 0 || cx > 7 || cy < 0 || cy > 2) return;
            ClearCell(cy * 8 + cx);
        }

        private static void WipeNext()
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++) if (cells[i].enabled) { ClearCell(i); return; }
        }

        private static void ClearCell(int i)
        {
            if (cells == null || !cells[i].enabled) return;
            cells[i].enabled = false;
            cleared++;
            if (cleared >= 22) Finish(1f);
        }

        // ---------- Spectrum: match the measured peaks to a mineral ----------

        private static readonly string[] minerals = { "Olivine", "Hydrated clay", "Carbonate", "Basalt glass" };
        private static readonly int[][] mineralPeaks = { new[] { 2, 7 }, new[] { 4, 9 }, new[] { 1, 5, 10 }, new[] { 3, 8 } };

        private static void BuildSpectrum(RectTransform panel)
        {
            answer = UnityEngine.Random.Range(0, minerals.Length);
            Draw.Text(area, "MEASURED SPECTRUM", 30f, AreaH - 44f, 400f, 30f, 20f, Palette.Cyan, true, TextAnchor.MiddleLeft);
            DrawSpectrum(area, 30f, 190f, 940f, 130f, mineralPeaks[answer], 1f - clarity, Palette.Cyan);
            for (int i = 0; i < minerals.Length; i++)
            {
                int index = i;
                float x = 30f + i * 240f;
                DrawSpectrum(area, x, 84f, 220f, 70f, mineralPeaks[i], 0f, Palette.Sand);
                var b = Btn(area, minerals[i], ButtonStyle.Secondary, x, 10f, 220f, () => Finish(index == answer ? 1f : 0.25f));
                b.Label.Size = 20f;
            }
            SetInfo("Pick the mineral whose *peaks* match the measurement.\nBetter instruments give a cleaner signal.");
        }

        private static void DrawSpectrum(Transform parent, float x, float y, float w, float h, int[] peaks, float noise, Color color)
        {
            const int bars = 12;
            float bw = w / bars;
            for (int i = 0; i < bars; i++)
            {
                float v = 0.12f;
                for (int p = 0; p < peaks.Length; p++) v += Mathf.Exp(-Mathf.Pow(i - peaks[p], 2f) * 0.9f) * 0.85f;
                v += (Mathf.PerlinNoise(i * 1.7f + noiseSeed, noiseSeed) - 0.3f) * noise * 0.9f;
                Draw.Box(parent, "Bar", x + i * bw + 2f, y, bw - 4f, Mathf.Clamp(v, 0.06f, 1f) * h, Palette.WithAlpha(color, 0.9f), 3f);
            }
        }

        /// <summary>Runs the open minigame. Call every frame from the owning screen.</summary>
        public static void Tick(float dt)
        {
            if (!IsOpen || root == null || PauseMenu.IsOpen) return;
            time += dt;
            if (limit > 0f)
            {
                int left = Mathf.CeilToInt(Mathf.Max(0f, limit - time));
                string t = left + " s";
                if (timerLabel.Text != t) timerLabel.Text = t;
            }
            float h = InputShim.Horizontal, v = InputShim.Vertical;
            switch (kind)
            {
                case MiniKind.Peak:
                    valueA = Mathf.Clamp01(valueA + h * dt * 0.28f);
                    float s = Mathf.Clamp01(Signal() + (Mathf.PerlinNoise(time * 3f, noiseSeed) - 0.5f) * 0.06f);
                    meterFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(10f, 880f * s), 44f);
                    meterFill.color = s > 0.85f ? Palette.Success : Palette.Cyan;
                    dish.localEulerAngles = new Vector3(0f, 0f, (0.5f - valueA) * 120f);
                    if (InputShim.Pressed(GameKey.Interact)) { Finish(Signal()); return; }
                    if (limit > 0f && time >= limit) { Finish(Signal() * 0.8f); return; }
                    break;
                case MiniKind.Sliders:
                    valueA = Mathf.Clamp01(valueA + h * dt * 0.42f);
                    valueB = Mathf.Clamp01(valueB + v * dt * 0.42f);
                    float tx = 0.5f + 0.3f * Mathf.Sin(time * 0.5f + noiseSeed), ty = 0.5f + 0.28f * Mathf.Cos(time * 0.37f + noiseSeed);
                    float tol = Mathf.Lerp(110f, 48f, lockFill);
                    target.anchoredPosition = new Vector2(tx * AreaW, ty * AreaH);
                    marker.anchoredPosition = new Vector2(valueA * AreaW, valueB * AreaH);
                    tolRing.sizeDelta = new Vector2(tol * 2f, tol * 2f);
                    bool inside = (target.anchoredPosition - marker.anchoredPosition).magnitude < tol;
                    if (inside) lockFill = Mathf.Clamp01(lockFill + dt / 9f);
                    tolRing.GetComponent<Image>().color = inside ? Palette.Success : Palette.Sand;
                    lockBar.rectTransform.sizeDelta = new Vector2(Mathf.Max(4f, 360f * lockFill), 16f);
                    if (lockFill >= 1f) { Finish(Mathf.Clamp01(1.15f - time / limit * 0.5f)); return; }
                    if (time >= limit) { Finish(lockFill * 0.8f); return; }
                    break;
                case MiniKind.Timing:
                    float pos = Mathf.PingPong(time * (0.75f + round * 0.2f), 1f);
                    needle.anchoredPosition = new Vector2(880f * pos - 4f, -12f);
                    if (InputShim.Pressed(GameKey.Interact)) StopNeedle();
                    break;
                case MiniKind.Brush:
                    if (InputShim.Pressed(GameKey.Interact)) WipeNext();
                    break;
                case MiniKind.Switches:
                    if (limit > 0f && time >= limit) { float t = TotalLoad() / 90f; Finish(t >= 0.5f && t <= 0.7f ? 0.9f : 0.3f); return; }
                    break;
            }
        }
    }
}
