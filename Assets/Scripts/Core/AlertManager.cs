// AI-assisted: Claude Code
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>How serious a message is. Each has its own colour, icon letter and sound.</summary>
    public enum AlertSeverity { Info, Warning, Critical }

    /// <summary>
    /// One place for every warning in the game: toasts (bottom centre, up to two stacked), modal popups (one at a
    /// time, queued, with Got it / Show me / Fix it) and persistent banners (top strip while a condition holds).
    /// Messages are debounced per key and use hysteresis so a value hovering at a threshold does not spam.
    /// </summary>
    public static class AlertManager
    {
        private const float ToastSeconds = 4f, ToastWidth = 980f, ToastHeight = 64f, ToastBottom = 150f, ToastGap = 10f;
        private const float DefaultCooldown = 20f;
        private const float ModalWidth = 900f, ModalHeight = 440f;

        private sealed class ModalRequest
        {
            public AlertSeverity Severity; public string Title, Body, FixLabel; public Action ShowMe, FixIt;
        }

        private static RectTransform toastLayer, popupLayer, bannerRoot;
        private static readonly List<RectTransform> toasts = new List<RectTransform>();
        private static readonly Queue<ModalRequest> queue = new Queue<ModalRequest>();
        private static readonly Dictionary<string, float> lastShown = new Dictionary<string, float>();
        private static readonly Dictionary<string, int> levelState = new Dictionary<string, int>();
        private static GameObject modal;
        private static UILabel bannerLabel;
        private static Image bannerBand;
        private static string bannerKey;

        /// <summary>True while a modal popup is on screen. Screens pause (or slow) their simulation while it is.</summary>
        public static bool ModalOpen => modal != null;

        /// <summary>Clears everything (Play mode without domain reload, and on returning to the Title).</summary>
        public static void ResetStatics()
        {
            toastLayer = null; popupLayer = null; bannerRoot = null; bannerLabel = null; bannerBand = null; bannerKey = null;
            toasts.Clear(); queue.Clear(); lastShown.Clear(); levelState.Clear(); modal = null;
        }

        /// <summary>Called once by Bootstrap with the layers to draw on.</summary>
        public static void Configure(RectTransform toastsLayer, RectTransform popups)
        {
            toastLayer = toastsLayer; popupLayer = popups;
        }

        /// <summary>Forgets cooldowns and threshold states (call when a new run starts).</summary>
        public static void NewRun()
        {
            lastShown.Clear(); levelState.Clear(); queue.Clear();
            ClearBanner(null);
            if (modal != null) UnityEngine.Object.Destroy(modal);
            modal = null;
        }

        public static Color ColorOf(AlertSeverity s) => s == AlertSeverity.Critical ? Palette.Danger : s == AlertSeverity.Warning ? Palette.Amber : Palette.CoolBlue;
        private static string IconOf(AlertSeverity s) => s == AlertSeverity.Critical ? "!!" : s == AlertSeverity.Warning ? "!" : "i";
        private static string WordOf(AlertSeverity s) => s == AlertSeverity.Critical ? "CRITICAL" : s == AlertSeverity.Warning ? "WARNING" : "INFO";

        private static bool Allowed(AlertSeverity s) => s == AlertSeverity.Critical || !GameSettings.AlertsReduced;

        /// <summary>True (and starts the cooldown) if this key has not been shown within its cooldown.</summary>
        public static bool Ready(string key, float cooldown = DefaultCooldown)
        {
            if (string.IsNullOrEmpty(key)) return true;
            float now = Time.unscaledTime;
            if (lastShown.TryGetValue(key, out float t) && now - t < cooldown) return false;
            lastShown[key] = now;
            return true;
        }

        private static void Sound(AlertSeverity s)
        {
            if (s == AlertSeverity.Critical) AudioSynth.Play(Sfx.Alarm, 0.45f);
            else if (s == AlertSeverity.Warning) AudioSynth.Play(Sfx.Countdown, 0.6f, 0.8f);
            else AudioSynth.Play(Sfx.RadioBlip, 0.5f);
        }

        // ---------------- Toasts ----------------

        /// <summary>A short non-blocking message at the bottom centre (4 seconds, up to two stacked).</summary>
        public static void Toast(string text, AlertSeverity severity = AlertSeverity.Info, string key = null, float seconds = ToastSeconds)
        {
            if (toastLayer == null) { Debug.Log("[MarsMission] Toast: " + text); return; }
            if (!Allowed(severity)) return;
            if (key != null && !Ready(key)) return;
            while (toasts.Count >= 2) Remove(toasts[0]);

            var panel = UIKit.Panel(toastLayer, new Vector4(0.5f, 0f, 0.5f, 0f), Palette.WithAlpha(Palette.PanelOpaque, 0.96f), Palette.CyanBorder);
            panel.raycastTarget = false;
            var rt = panel.rectTransform;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(ToastWidth, ToastHeight);
            var band = UIKit.AddRounded(rt, "Severity Band", ColorOf(severity), 6f);
            band.rectTransform.anchorMin = new Vector2(0f, 0f); band.rectTransform.anchorMax = new Vector2(0f, 1f);
            band.rectTransform.pivot = new Vector2(0f, 0.5f);
            band.rectTransform.offsetMin = new Vector2(8f, 8f); band.rectTransform.offsetMax = new Vector2(56f, -8f);
            UIKit.Label(band.rectTransform, IconOf(severity), 22f, Palette.NightNavy, true, TextAnchor.MiddleCenter);
            var label = UIKit.Label(rt, text, 20f, Palette.Text, true, TextAnchor.MiddleLeft);
            UIKit.Stretch(label.Rect, 72f, 6f, 20f, 6f);
            label.AutoSize();
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            toasts.Add(rt);
            Layout();
            if (severity != AlertSeverity.Info) Sound(severity);
            Tween.To(0f, 1f, 0.25f, Ease.OutCubic, a => { if (group != null) group.alpha = a; });
            Tween.Delay(seconds, () =>
            {
                if (rt == null) return;
                Tween.To(1f, 0f, 0.25f, Ease.InOutSine, a => { if (group != null) group.alpha = a; }, () => Remove(rt));
            });
        }

        private static void Remove(RectTransform rt)
        {
            toasts.Remove(rt);
            if (rt != null) UnityEngine.Object.Destroy(rt.gameObject);
            Layout();
        }

        private static void Layout()
        {
            for (int i = 0; i < toasts.Count; i++)
                if (toasts[i] != null) toasts[i].anchoredPosition = new Vector2(0f, ToastBottom + (toasts.Count - 1 - i) * (ToastHeight + ToastGap));
        }

        // ---------------- Modal popups ----------------

        /// <summary>
        /// A serious event: a centred card with a severity band, a title, one or two sentences and buttons.
        /// Queued if another is open. Returns false when debounced (same key shown within its cooldown).
        /// </summary>
        public static bool Modal(string key, AlertSeverity severity, string title, string body, Action showMe = null,
            Action fixIt = null, string fixLabel = "Fix it", float cooldown = DefaultCooldown)
        {
            if (popupLayer == null) { Debug.Log("[MarsMission] Alert: " + title + " " + body); return false; }
            if (!Allowed(severity)) return false;
            if (!Ready(key, cooldown)) return false;
            var req = new ModalRequest { Severity = severity, Title = title, Body = body, ShowMe = showMe, FixIt = fixIt, FixLabel = fixLabel };
            if (modal != null) { if (queue.Count < 4) queue.Enqueue(req); return true; }
            Show(req);
            return true;
        }

        private static void Show(ModalRequest req)
        {
            var root = UIKit.Stretch(UIKit.Rect("Alert Popup", popupLayer));
            modal = root.gameObject;
            var dim = modal.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.NightNavy, 0.6f);
            dim.raycastTarget = true;
            var panel = UIKit.Panel(root, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.PanelOpaque, ColorOf(req.Severity)).rectTransform;
            panel.sizeDelta = new Vector2(ModalWidth, ModalHeight);
            var band = UIKit.AddRounded(panel, "Severity Band", ColorOf(req.Severity), 12f);
            band.rectTransform.anchorMin = new Vector2(0f, 1f); band.rectTransform.anchorMax = new Vector2(1f, 1f);
            band.rectTransform.pivot = new Vector2(0.5f, 1f);
            band.rectTransform.offsetMin = new Vector2(16f, -72f); band.rectTransform.offsetMax = new Vector2(-16f, -16f);
            var word = UIKit.Label(band.rectTransform, IconOf(req.Severity) + "  " + WordOf(req.Severity), 22f, Palette.NightNavy, true, TextAnchor.MiddleLeft);
            UIKit.Stretch(word.Rect, 20f, 0f, 20f, 0f);
            var title = UIKit.Label(panel, req.Title, Style.Heading2Size, Palette.Beige, true, TextAnchor.UpperLeft);
            UIKit.Stretch(title.Rect, 36f, 0f, 36f, 92f);
            title.Rect.anchorMin = new Vector2(0f, 1f); title.Rect.offsetMin = new Vector2(36f, -172f);
            title.AutoSize(24f);
            var body = UIKit.Label(panel, req.Body, 22f, Palette.Text, false, TextAnchor.UpperLeft);
            UIKit.Stretch(body.Rect, 36f, 118f, 36f, 180f);
            body.AutoSize();

            float x = -36f;
            AddButton(panel, "Got it", ButtonStyle.Primary, ref x, 200f, null);
            if (req.FixIt != null) AddButton(panel, req.FixLabel, ButtonStyle.Secondary, ref x, 260f, req.FixIt);
            if (req.ShowMe != null) AddButton(panel, "Show me", ButtonStyle.Secondary, ref x, 220f, req.ShowMe);
            Sound(req.Severity);
            if (GameSettings.ReduceMotion) return;
            panel.localScale = new Vector3(0.94f, 0.94f, 1f);
            Tween.To(0.94f, 1f, 0.3f, Ease.OutBack, s => { if (panel != null) panel.localScale = new Vector3(s, s, 1f); });
        }

        private static void AddButton(RectTransform panel, string text, ButtonStyle style, ref float x, float width, Action then)
        {
            var b = UIKit.Button(panel, text, style, () => { Dismiss(); then?.Invoke(); });
            UIKit.Place((RectTransform)b.transform, new Vector2(1f, 0f), new Vector2(x, 32f), new Vector2(width, 68f));
            b.Label.Size = 22f;
            x -= width + 16f;
        }

        /// <summary>Closes the open popup and shows the next one in the queue.</summary>
        public static void Dismiss()
        {
            if (modal != null) UnityEngine.Object.Destroy(modal);
            modal = null;
            if (queue.Count > 0) Show(queue.Dequeue());
        }

        // ---------------- Banner ----------------

        /// <summary>Shows a persistent strip at the top while a condition holds (one banner at a time).</summary>
        public static void Banner(string key, string text, AlertSeverity severity)
        {
            if (toastLayer == null) return;
            if (bannerRoot == null)
            {
                var panel = UIKit.Panel(toastLayer, new Vector4(0.5f, 1f, 0.5f, 1f), Palette.WithAlpha(Palette.PanelOpaque, 0.96f), Palette.CyanBorder);
                panel.raycastTarget = false;
                bannerRoot = panel.rectTransform;
                bannerRoot.pivot = new Vector2(0.5f, 1f);
                bannerRoot.sizeDelta = new Vector2(1100f, 52f);
                bannerRoot.anchoredPosition = new Vector2(0f, -232f);
                bannerBand = UIKit.AddRounded(bannerRoot, "Severity Band", Palette.Amber, 6f);
                bannerBand.rectTransform.anchorMin = new Vector2(0f, 0f); bannerBand.rectTransform.anchorMax = new Vector2(0f, 1f);
                bannerBand.rectTransform.pivot = new Vector2(0f, 0.5f);
                bannerBand.rectTransform.offsetMin = new Vector2(8f, 8f); bannerBand.rectTransform.offsetMax = new Vector2(20f, -8f);
                bannerLabel = UIKit.Label(bannerRoot, string.Empty, 20f, Palette.Text, true, TextAnchor.MiddleCenter);
                UIKit.Stretch(bannerLabel.Rect, 36f, 6f, 24f, 6f);
                bannerLabel.AutoSize();
                bannerRoot.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            }
            bannerKey = key;
            bannerBand.color = ColorOf(severity);
            string full = WordOf(severity) + ": " + text;
            if (bannerLabel.Text != full) bannerLabel.Text = full;
            if (!bannerRoot.gameObject.activeSelf) bannerRoot.gameObject.SetActive(true);
        }

        /// <summary>Hides the banner (pass null to hide whatever is showing).</summary>
        public static void ClearBanner(string key)
        {
            if (bannerRoot == null || (key != null && key != bannerKey)) return;
            bannerRoot.gameObject.SetActive(false);
            bannerKey = null;
        }

        // ---------------- Supply thresholds with hysteresis ----------------

        /// <summary>
        /// Watches a supply fraction (0..1): a warning toast at 25 percent and a critical popup at 10 percent.
        /// Each fires once; it re-arms only after the value climbs 5 points back above the threshold.
        /// </summary>
        public static void Supply(string key, string name, float fraction, string advice, Action showMe = null)
        {
            if (string.IsNullOrEmpty(GameState.rocketId)) return; // no mission in progress (state was just reset)
            levelState.TryGetValue(key, out int state);
            int pct = Mathf.RoundToInt(Mathf.Clamp01(fraction) * 100f);
            if (state < 2 && fraction <= 0.10f)
            {
                levelState[key] = 2;
                Modal(null, AlertSeverity.Critical, name + " is critical (" + pct + "%)", advice, showMe);
            }
            else if (state < 1 && fraction <= 0.25f)
            {
                levelState[key] = 1;
                Toast(name + " is low (" + pct + "%). " + advice, AlertSeverity.Warning);
            }
            else if (state == 2 && fraction > 0.15f) levelState[key] = 1;
            else if (state == 1 && fraction > 0.30f) levelState[key] = 0;
        }
    }
}
