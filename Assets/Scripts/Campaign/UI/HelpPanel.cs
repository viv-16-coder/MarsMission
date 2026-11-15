// AI-assisted: Claude Code
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Help: a Controls page (keyboard diagram with keycaps that light up when pressed) and a How to play page
    /// (plain numbered steps for every basic activity, each with a Show me button). Opened from Settings, the "?"
    /// button and the pause menu.
    /// </summary>
    public static class HelpPanel
    {
        private const float W = 1560f, H = 900f;

        private sealed class Keycap { public Image Face; public GameKey Key; }

        private static readonly string[] Topics = { "Water", "Food", "Oxygen", "Power", "Samples", "Weather", "Landing", "Budget and mass" };
        private static readonly string[] TopicSteps =
        {
            "1. Open the dashboard (*Tab*) and its *Colony* tab. Choose an ice site.\n2. Walk right to the *Ice Drill Site* and press E to build the drill.\n3. Walk to the *Water Plant* and press E to build the purifier.\n4. On the Colony tab, build the *recycler* to reuse wastewater.",
            "1. Walk to the *Greenhouse* and press E to build it.\n2. Dig regolith at the *Regolith Pit* (hold E).\n3. Open the *Food* tab. Process soil, then plant lettuce or potato.\n4. When a crop is ready, walk to the Greenhouse and press E to *harvest*.",
            "1. Life support makes oxygen from *water* and *power*.\n2. Keep the battery charged so life support never stops.\n3. In a storm, switch off other loads on the *Power* tab first.\n4. Watch the oxygen bar. A warning shows at 25% and again at 10%.",
            "1. Walk to the *Solar Field* and press E at each slot to place a panel.\n2. Dust lowers output. Press E at a dusty panel and brush it clean.\n3. Before a storm, charge the battery and switch off extra loads.\n4. Replace a damaged panel with a spare part.",
            "1. Go to the *Rover Garage* and press E. Time the drill to collect a sample.\n2. Carry the sample left to the *Lab* (you walk slower while carrying).\n3. Press E at the Lab and match the *peaks* to name the mineral.\n4. Go to the *Comms Dish*, align it and send your data to Earth.",
            "1. The forecast strip at the top shows the next sols.\n2. The *percentage* is how sure the forecast is.\n3. Before a storm: charge the battery, clean panels, store water.\n4. In a severe storm, use *Shelter in place* on the Colony tab.",
            "1. Hold *THRUST* (W, Up or Space) to slow your fall.\n2. Press *LEFT* or *RIGHT* (A / D) to line up with the yellow zone.\n3. Touch down gently: *green* means safe.\n4. Stuck? Press Esc and choose *Auto-land* (lower score).",
            "1. Every part costs *budget* and adds *mass*.\n2. The total mass must fit your rocket's capacity.\n3. A bigger rocket lifts more, but costs more budget.\n4. If you go over, a popup lists your biggest items so you can trim."
        };

        private static GameObject overlay;
        private static RectTransform controlsPage, howPage;
        private static UILabel topicTitle, topicBody;
        private static KitButton tabControls, tabHow;
        private static readonly List<Keycap> keycaps = new List<Keycap>();
        private static int topic;

        /// <summary>Raised by a Show me button with the topic name. The current screen may point at the right place.</summary>
        public static event Action<string> ShowMeRequested;

        public static bool IsOpen => overlay != null;

        public static void ResetStatics() { overlay = null; keycaps.Clear(); ShowMeRequested = null; }

        /// <summary>Opens the help panel on the Controls page (0) or How to play (1).</summary>
        public static void Open(int tab = 0)
        {
            var layer = Bootstrap.PopupLayer;
            if (layer == null) return;
            Close();
            var root = UIKit.Stretch(UIKit.Rect("Help", layer));
            overlay = root.gameObject;
            var dim = overlay.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.NightNavy, 0.85f);
            dim.raycastTarget = true;
            var panel = UIKit.Panel(root, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.PanelOpaque, Palette.CyanBorder).rectTransform;
            panel.sizeDelta = new Vector2(W, H);
            Draw.Text(panel, "HELP", 48f, H - 92f, 300f, 60f, Style.HeadingSize, Palette.Beige, true, TextAnchor.MiddleLeft);
            tabControls = Btn(panel, "Controls", ButtonStyle.Secondary, 380f, H - 96f, 260f, () => Show(0));
            tabHow = Btn(panel, "How to play", ButtonStyle.Secondary, 656f, H - 96f, 260f, () => Show(1));
            Btn(panel, "Science cards", ButtonStyle.Secondary, 932f, H - 96f, 280f, () => { Close(); LearnCards.ShowForCurrentScreen(); });
            Btn(panel, "Close", ButtonStyle.Primary, W - 48f - 220f, H - 96f, 220f, Close);

            controlsPage = Draw.Node(panel, "Controls Page", 48f, 40f, W - 96f, H - 160f);
            howPage = Draw.Node(panel, "How To Play Page", 48f, 40f, W - 96f, H - 160f);
            BuildControls();
            BuildHow();
            Show(tab);
            overlay.transform.SetAsLastSibling();
        }

        public static void Close()
        {
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            overlay = null; keycaps.Clear();
        }

        private static void Show(int tab)
        {
            controlsPage.gameObject.SetActive(tab == 0);
            howPage.gameObject.SetActive(tab == 1);
            tabControls.Label.Color = tab == 0 ? Palette.MarsOrange : Palette.Text;
            tabHow.Label.Color = tab == 1 ? Palette.MarsOrange : Palette.Text;
        }

        private static KitButton Btn(Transform parent, string text, ButtonStyle style, float x, float y, float w, Action onClick)
        {
            var b = UIKit.Button(parent, text, style, onClick);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, 64f);
            b.Label.Size = 22f;
            return b;
        }

        // ---------------- Controls ----------------

        private static void BuildControls()
        {
            float y = H - 160f - 70f;
            Row(ref y, "MOVE", Palette.Cyan, "Walk left and right.", K("A", GameKey.Left), K("D", GameKey.Right), K("Left", GameKey.Left), K("Right", GameKey.Right));
            Row(ref y, "CLIMB", Palette.Cyan, "Climb ladders. On Mars, W makes a low-gravity hop.", K("W", GameKey.Up), K("S", GameKey.Down), K("Up", GameKey.Up), K("Down", GameKey.Down));
            Row(ref y, "INTERACT", Palette.MarsOrange, "Use what is in front of you. You can also click it.", K("E", GameKey.Interact), K("Space", GameKey.Interact));
            Row(ref y, "ITEMS", Palette.Sand, "Q drops an item. 1 to 6 are your inventory slots.", K("Q", GameKey.Drop), K("1", GameKey.Slot1), K("2", GameKey.Slot2), K("3", GameKey.Slot3), K("4", GameKey.Slot4), K("5", GameKey.Slot5), K("6", GameKey.Slot6));
            Row(ref y, "SCREENS", Palette.CoolBlue, "Dashboard, windows view, ship map.", K("Tab", GameKey.Dashboard), K("V", GameKey.Windows), K("M", GameKey.Map));
            Row(ref y, "PAUSE", Palette.CoolBlue, "Pause menu: settings, skip, restart.", K("Esc", GameKey.Pause), K("P", GameKey.Pause));
            Row(ref y, "LANDING", Palette.Success, "W, Up or Space fires the main thruster. A and D steer.", K("W", GameKey.Thrust), K("Space", GameKey.Thrust), K("A", GameKey.Left), K("D", GameKey.Right));
            Draw.Text(controlsPage, "Mouse and touch: click the floor to walk there, click an object to use it. Turn on *Touch controls* in Settings for on-screen buttons. Press any key above to see it *light up*.",
                0f, 0f, W - 96f, 84f, 20f, Palette.MutedText, false, TextAnchor.UpperLeft);
        }

        private struct KeyDef { public string Text; public GameKey Key; }
        private static KeyDef K(string text, GameKey key) => new KeyDef { Text = text, Key = key };

        private static void Row(ref float y, string group, Color color, string what, params KeyDef[] keys)
        {
            Draw.Box(controlsPage, "Group Mark", 0f, y + 8f, 8f, 48f, color, 3f);
            Draw.Text(controlsPage, group, 24f, y, 190f, 64f, 22f, color, true, TextAnchor.MiddleLeft);
            float x = 220f;
            for (int i = 0; i < keys.Length; i++)
            {
                float w = Mathf.Max(64f, keys[i].Text.Length * 15f + 34f);
                Draw.Box(controlsPage, "Keycap Shadow", x, y + 2f, w, 60f, Palette.NightNavy, 12f);
                var face = Draw.Box(controlsPage, "Keycap", x, y + 8f, w, 56f, Palette.Midnight, 12f);
                UIKit.AddBorder(face.transform, Palette.WithAlpha(color, 0.8f), 12f);
                Draw.Box(face.transform, "Inner Shadow", 4f, 4f, w - 8f, 10f, Palette.WithAlpha(Palette.NightNavy, 0.6f), 5f);
                Draw.Text(face.transform, keys[i].Text, 0f, 6f, w, 46f, 22f, Palette.Text, true);
                keycaps.Add(new Keycap { Face = face, Key = keys[i].Key });
                x += w + 12f;
            }
            float textX = Mathf.Max(x + 20f, 760f);
            Draw.Text(controlsPage, what, textX, y, W - 96f - textX, 64f, 20f, Palette.Text, false, TextAnchor.MiddleLeft);
            y -= 84f;
        }

        // ---------------- How to play ----------------

        private static void BuildHow()
        {
            float pageH = H - 160f;
            for (int i = 0; i < Topics.Length; i++)
            {
                int index = i;
                Btn(howPage, Topics[i], ButtonStyle.Secondary, 0f, pageH - 72f - i * 76f, 340f, () => SelectTopic(index));
            }
            var card = Draw.Box(howPage, "Topic Card", 380f, 0f, W - 96f - 380f, pageH, Palette.WithAlpha(Palette.NightNavy, 0.9f), 16f);
            float cw = W - 96f - 380f;
            topicTitle = Draw.Text(card.transform, string.Empty, 40f, pageH - 96f, cw - 80f, 60f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            topicBody = Draw.Text(card.transform, string.Empty, 40f, 130f, cw - 80f, pageH - 250f, 24f, Palette.Text, false, TextAnchor.UpperLeft);
            topicBody.AutoSize(20f);
            Btn(card.transform, "Show me", ButtonStyle.Primary, cw - 40f - 260f, 36f, 260f, ShowMe);
            SelectTopic(topic);
        }

        private static void SelectTopic(int i)
        {
            topic = Mathf.Clamp(i, 0, Topics.Length - 1);
            topicTitle.Text = "How to: " + Topics[topic];
            topicBody.Text = TopicSteps[topic];
        }

        private static void ShowMe()
        {
            string name = Topics[topic];
            Close();
            SettingsPanel.Close();
            if (PauseMenu.IsOpen) PauseMenu.Close();
            var current = ScreenManager.Instance != null && ScreenManager.Instance.Current != null ? ScreenManager.Instance.Current.Id : ScreenId.Title;
            if (current == ScreenId.Colony && ShowMeRequested != null) { ShowMeRequested.Invoke(name); return; }
            string where = topic == 6 ? "Landing happens after you choose a landing site in the campaign."
                : topic == 7 ? "Budget and mass are set in the Design Room, at the start of a mission."
                : "You do this at the Mars colony, in the Full Campaign. Follow the orange rings there.";
            AlertManager.Toast(where, AlertSeverity.Info);
        }

        /// <summary>Lights up the keycaps of keys being held. Called every frame by the pause watcher.</summary>
        public static void Tick()
        {
            if (overlay == null || controlsPage == null || !controlsPage.gameObject.activeSelf) return;
            for (int i = 0; i < keycaps.Count; i++)
            {
                var k = keycaps[i];
                if (k.Face == null) continue;
                k.Face.color = InputShim.Held(k.Key) ? Palette.MarsOrange : Palette.Midnight;
            }
        }
    }
}
