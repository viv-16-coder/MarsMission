// AI-assisted: Claude Code
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Act 1, the Design Room (SPEC section 9, screen 1): objective cards, rocket cards, a live ship schematic,
    /// part steppers and instrument slots with "Why this matters" tooltips, budget and mass bars, launch-window
    /// selector with distance and signal delay, four reactive advisors, and a Launch button with validation.
    /// </summary>
    public sealed class DesignRoomScreen : GameScreen
    {
        // Layout in 1920x1080 reference pixels (left, top, right, bottom).
        private const float ColLeft = 32f, ColLeftEnd = 412f, ColMid = 428f, ColMidEnd = 1180f, ColRight = 1196f, ColRightEnd = 1888f;
        private const float HeaderTop = 14f, HeaderBottom = 84f;
        private const float ObjTop = 92f, ObjBottom = 222f;
        private const float MidTop = 236f, MidBottom = 760f;
        private const float AdvTop = 772f, AdvBottom = 872f;
        private const float BottomTop = 884f, BottomBottom = 1056f;
        private const float BarsRight = 620f, WindowsLeft = 636f;

        private const float RowHeight = 46f;
        private const float RowGap = 4f;
        private const float InstrumentRowHeight = 40f;
        private const float StepButtonSize = 44f;
        private const float PipSize = 20f;
        private const float PipGap = 6f;
        private const float AdvisorTypeSpeed = 70f;
        private const float WelcomeTypeSpeed = 50f;
        private const float LaunchPulseSpeed = 0.9f;
        private const string WhyPrefix = "Why this matters: ";
        private const string MaxInstrumentsMessage = "Max 3 instruments. Remove one first.";

        private static readonly string[] TeamShortNames = { "PLANNER", "ENGINEER", "SCIENCE LEAD", "RESOURCES" };
        private static readonly Color PipOff = Palette.WithAlpha(Palette.MutedText, 0.25f);
        private static readonly Color InstrumentOn = Palette.WithAlpha(Palette.Cyan, 0.22f);

        private sealed class PartRow
        {
            public PartDef Part;
            public Image[] Pips;
            public KitButton Minus;
            public KitButton Plus;
            public UILabel Info;
        }

        private sealed class InstrumentRow
        {
            public InstrumentDef Def;
            public KitButton Button;
        }

        private sealed class Advisor
        {
            public UITypewriter Line;
            public UILabel Name;
            public string DefaultName;
            public Image Ring;
            public Color RingColor;
            public string Shown;
            public GameObject Hover;
            public TweenHandle Pulse;
        }

        private readonly List<KeyValuePair<string, UICard>> objectiveCards = new List<KeyValuePair<string, UICard>>();
        private readonly List<KeyValuePair<string, UICard>> rocketCards = new List<KeyValuePair<string, UICard>>();
        private readonly List<KeyValuePair<string, UICard>> windowCards = new List<KeyValuePair<string, UICard>>();
        private readonly List<PartRow> partRows = new List<PartRow>();
        private readonly List<InstrumentRow> instrumentRows = new List<InstrumentRow>();
        private readonly KitButton[] slots = new KitButton[Balance.MaxInstruments];
        private readonly Advisor[] advisors = new Advisor[4];

        private UITypewriter welcome;
        private DesignShipSchematic schematic;
        private readonly ResourceStrip strip = new ResourceStrip();
        private KitButton launch;
        private UILabel reason;
        private Image launchGlow;
        private TweenHandle launchPulse;
        private bool lastValid;

        public override ScreenId Id => ScreenId.DesignRoom;

        public override void Build(RectTransform screenRoot)
        {
            var root = C1Layout.Stage(screenRoot);
            BuildHeader(root);
            BuildObjectives(root);
            BuildRockets(root);
            BuildSchematic(root);
            BuildSystems(root);
            BuildAdvisors(root);
            BuildBars(root);
            BuildWindows(root);
            BuildLaunch(root);
        }

        // ---------------- Build ----------------

        private void BuildHeader(RectTransform root)
        {
            var header = C1Layout.Region(root, "Header", ColLeft, HeaderTop, 1660f, HeaderBottom);
            var title = UIKit.Label(header, "DESIGN ROOM", Style.HeadingSize, Palette.Text, true, TextAnchor.MiddleLeft);
            C1Layout.TopLeft(title.Rect, 0f, 0f, 360f, HeaderBottom - HeaderTop);
            welcome = UIKit.TypewriterLabel(header, Style.SmallSize, Palette.Cyan, TextAnchor.MiddleLeft);
            UIKit.Stretch(welcome.Label.Rect, 370f, 0f, 330f, 0f);
            welcome.Label.AutoSize();
        }

        private void BuildObjectives(RectTransform root)
        {
            var row = UIKit.Row(C1Layout.Region(root, "Objectives", ColLeft, ObjTop, ColMidEnd, ObjBottom), Style.Spacing);
            UIKit.Stretch(row);
            var objectives = GameData.Objectives;
            float width = (ColMidEnd - ColLeft - Style.Spacing * (objectives.Count - 1)) / Mathf.Max(1, objectives.Count);
            for (int i = 0; i < objectives.Count; i++)
            {
                var def = objectives[i];
                int matching = CountInstrumentsWithTag(def.id);
                var card = UIKit.Card(row, def.name, matching + " of " + GameData.Instruments.Count + " instruments match", true);
                UIKit.LayoutSize(card, width, ObjBottom - ObjTop);
                card.Title.Size = 24f;
                UIKit.Stretch(card.Body.Rect, Style.Padding, 8f, Style.Padding, 88f);
                UIKit.Tooltip(card.gameObject, "Instruments that suit this objective: " + InstrumentNamesWithTag(def.id) + ".");
                string id = def.id;
                card.OnClick = _ => { GameState.objectiveId = id; Refresh(); };
                objectiveCards.Add(new KeyValuePair<string, UICard>(id, card));
            }
        }

        private void BuildRockets(RectTransform root)
        {
            var area = C1Layout.Region(root, "Rockets", ColLeft, MidTop, ColLeftEnd, MidBottom);
            var column = UIKit.Column(area, 12f);
            UIKit.Stretch(column);
            var rockets = GameData.Rockets;
            float height = (MidBottom - MidTop - 12f * (rockets.Count - 1)) / Mathf.Max(1, rockets.Count);
            for (int i = 0; i < rockets.Count; i++)
            {
                var def = rockets[i];
                var card = UIKit.Card(column, def.name,
                    "Capacity " + def.capacity.ToString("0") + "  ·  Cost " + def.cost.ToString("0") + "\n" + def.note, true);
                UIKit.LayoutSize(card, ColLeftEnd - ColLeft, height);
                card.Body.Color = Palette.Text;
                string id = def.id;
                card.OnClick = _ => { GameState.rocketId = id; Refresh(); };
                rocketCards.Add(new KeyValuePair<string, UICard>(id, card));
            }
        }

        private void BuildSchematic(RectTransform root)
        {
            var panel = C1Layout.Glass(root, ColMid, MidTop, ColMidEnd, MidBottom);
            C1Layout.Caption(panel.rectTransform, "SHIP SCHEMATIC");
            schematic = new DesignShipSchematic();
            schematic.Build(panel.rectTransform);
        }

        private void BuildSystems(RectTransform root)
        {
            var panel = C1Layout.Glass(root, ColRight, ObjTop, ColRightEnd, MidBottom).rectTransform;
            C1Layout.Caption(panel, "SHIP SYSTEMS");
            float width = ColRightEnd - ColRight - Style.Padding * 2f;
            float y = 46f;
            var parts = GameData.Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                partRows.Add(BuildPartRow(panel, parts[i], y, width));
                y += RowHeight + RowGap;
            }

            y += 8f;
            C1Layout.Caption(panel, "INSTRUMENTS (max " + Balance.MaxInstruments + ")", Style.Padding, y);
            y += 32f;
            float slotWidth = (width - 2f * 10f) / slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                var slot = UIKit.Button(panel, string.Empty, ButtonStyle.Ghost, () => RemoveInstrumentAt(index));
                slot.Label.Size = 18f;
                C1Layout.TopLeft((RectTransform)slot.transform, Style.Padding + i * (slotWidth + 10f), y, slotWidth, 38f);
                slots[i] = slot;
            }
            y += 46f;

            var instruments = GameData.Instruments;
            for (int i = 0; i < instruments.Count; i++)
            {
                var def = instruments[i];
                var button = UIKit.Button(panel, InstrumentText(def), ButtonStyle.Secondary, () => ToggleInstrument(def.id));
                button.Label.Size = 18f;
                button.Label.Align = TextAnchor.MiddleLeft;
                UIKit.Stretch(button.Label.Rect, 16f, 2f, 12f, 2f);
                C1Layout.TopLeft((RectTransform)button.transform, Style.Padding, y, width, InstrumentRowHeight);
                UIKit.Tooltip(button.gameObject, WhyPrefix + def.why);
                instrumentRows.Add(new InstrumentRow { Def = def, Button = button });
                y += InstrumentRowHeight + RowGap;
            }
        }

        private PartRow BuildPartRow(RectTransform panel, PartDef part, float y, float width)
        {
            var row = UIKit.Rect("Part " + part.id, panel);
            C1Layout.TopLeft(row, Style.Padding, y, width, RowHeight);

            var name = UIKit.Label(row, part.name + " <color=#5BC8E8>?</color>", Style.SmallSize, Palette.Text, true, TextAnchor.MiddleLeft);
            C1Layout.TopLeft(name.Rect, 0f, 0f, 200f, RowHeight);
            UIKit.Tooltip(name.Rect.gameObject, WhyPrefix + part.why);

            string id = part.id;
            var minus = UIKit.Button(row, "-", ButtonStyle.Secondary, () => Step(id, -1));
            C1Layout.TopLeft((RectTransform)minus.transform, 205f, 1f, StepButtonSize, StepButtonSize);
            UIKit.Stretch(minus.Label.Rect, 2f, 2f, 2f, 2f);

            var pips = new Image[Mathf.Max(1, part.maxLevel)];
            for (int i = 0; i < pips.Length; i++)
            {
                var pip = UIKit.Rect("Pip", row);
                C1Layout.TopLeft(pip, 258f + i * (PipSize + PipGap), (RowHeight - PipSize) * 0.5f, PipSize, PipSize);
                var img = pip.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                UIKit.MakeRounded(img, ProcTex.RoundedFill, 5f);
                pips[i] = img;
            }

            var plus = UIKit.Button(row, "+", ButtonStyle.Secondary, () => Step(id, +1));
            C1Layout.TopLeft((RectTransform)plus.transform, 258f + pips.Length * (PipSize + PipGap) + 4f, 1f, StepButtonSize, StepButtonSize);

            UIKit.Stretch(plus.Label.Rect, 2f, 2f, 2f, 2f);
            var info = UIKit.Label(row, string.Empty, 18f, Palette.MutedText, false, TextAnchor.MiddleRight);
            C1Layout.TopLeft(info.Rect, 380f, 0f, width - 380f, RowHeight);
            return new PartRow { Part = part, Pips = pips, Minus = minus, Plus = plus, Info = info };
        }

        private void BuildAdvisors(RectTransform root)
        {
            var panel = C1Layout.Glass(root, ColLeft, AdvTop, ColMidEnd, AdvBottom).rectTransform;
            string[] names = { "POWER", "COMMS", "FLIGHT", "SCIENCE" };
            Color[] colors = { Palette.Amber, Palette.Cyan, Palette.MarsOrange, Palette.Success };
            float columnWidth = (ColMidEnd - ColLeft) / advisors.Length;
            for (int i = 0; i < advisors.Length; i++)
            {
                var col = UIKit.Rect("Advisor " + names[i], panel);
                col.anchorMin = new Vector2((float)i / advisors.Length, 0f);
                col.anchorMax = new Vector2((float)(i + 1) / advisors.Length, 1f);
                col.offsetMin = col.offsetMax = Vector2.zero;

                var avatar = UIKit.Rect("Avatar", col);
                UIKit.Place(avatar, new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(36f, 36f));
                var ring = UIKit.AddImage(avatar, "Ring Glow", ProcTex.GlowCircle, Palette.WithAlpha(colors[i], 0.6f));
                UIKit.Stretch(ring.rectTransform, -8f, -8f, -8f, -8f);
                UIKit.AddImage(avatar, "Face", ProcTex.Circle, Palette.WithAlpha(colors[i], 0.25f));
                UIKit.AddImage(avatar, "Outline", ProcTex.Ring, colors[i]);
                UIKit.Label(avatar, names[i].Substring(0, 1), 20f, colors[i], true, TextAnchor.MiddleCenter);

                var nameLabel = UIKit.Label(col, names[i], 16f, colors[i], true, TextAnchor.UpperLeft);
                C1Layout.TopLeft(nameLabel.Rect, 62f, 12f, columnWidth - 78f, 26f);
                var line = UIKit.TypewriterLabel(col, 17f, Palette.Text, TextAnchor.UpperLeft);
                UIKit.Stretch(line.Label.Rect, 16f, 2f, 12f, 48f);
                var hover = col.gameObject.AddComponent<Image>();
                hover.color = new Color(0f, 0f, 0f, 0f);
                advisors[i] = new Advisor { Hover = col.gameObject, Line = line, Ring = ring, RingColor = ring.color, Name = nameLabel, DefaultName = names[i] };
            }
        }

        private void BuildBars(RectTransform root)
        {
            var panel = C1Layout.Glass(root, ColLeft, BottomTop, BarsRight, BottomBottom).rectTransform;
            var area = UIKit.Rect("Resource Strip", panel);
            UIKit.Stretch(area, 8f, 8f, 8f, 8f);
            strip.Build(area, 3);
        }

        private void BuildWindows(RectTransform root)
        {
            var panel = C1Layout.Glass(root, WindowsLeft, BottomTop, ColMidEnd, BottomBottom).rectTransform;
            C1Layout.Caption(panel, "LAUNCH WINDOW", Style.Padding, 16f);
            var row = UIKit.Row(panel, 10f);
            UIKit.Stretch(row, 16f, 16f, 16f, 50f);
            var windows = GameData.Windows;
            float width = (ColMidEnd - WindowsLeft - 28f - 10f * (windows.Count - 1)) / Mathf.Max(1, windows.Count);
            for (int i = 0; i < windows.Count; i++)
            {
                var def = windows[i];
                float delay = GameRules.SignalDelayMinutes(def.distanceMillionKm);
                var card = UIKit.Card(row, def.name,
                    def.distanceMillionKm.ToString("0") + " M km\n" + delay.ToString("0.0") + " min", true);
                UIKit.LayoutSize(card, width - 2f, BottomBottom - BottomTop - 66f);
                card.Title.Size = Style.SmallSize;
                card.Body.Size = 17f;
                card.Body.Color = Palette.Text;
                UIKit.Stretch(card.Title.Rect, 10f, 0f, 8f, 6f);
                card.Title.AutoSize();
                UIKit.Stretch(card.Body.Rect, 10f, 4f, 8f, 58f);
                card.Body.AutoSize();
                UIKit.Tooltip(card.gameObject, "Distance sets the signal delay: " + def.distanceMillionKm.ToString("0") +
                                               " million km / 299,792 km/s = " + delay.ToString("0.0") + " minutes one way.");
                string id = def.id;
                card.OnClick = _ => { GameState.windowId = id; Refresh(); };
                windowCards.Add(new KeyValuePair<string, UICard>(id, card));
            }
        }

        private void BuildLaunch(RectTransform root)
        {
            var panel = C1Layout.Glass(root, ColRight, BottomTop, ColRightEnd, BottomBottom).rectTransform;
            reason = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.MutedText, true, TextAnchor.MiddleCenter);
            UIKit.Stretch(reason.Rect, Style.Padding, 100f, Style.Padding, 10f);

            var glowRt = UIKit.Rect("Launch Glow", panel);
            UIKit.Place(glowRt, new Vector2(0.5f, 0f), new Vector2(-40f, -10f), new Vector2(640f, 130f));
            launchGlow = glowRt.gameObject.AddComponent<Image>();
            launchGlow.sprite = ProcTex.GlowCircle;
            launchGlow.color = Palette.WithAlpha(Palette.Cyan, 0f);
            launchGlow.raycastTarget = false;

            launch = UIKit.Button(panel, "LAUNCH", ButtonStyle.Primary, Launch);
            launch.Label.Size = 34f;
            UIKit.Place((RectTransform)launch.transform, new Vector2(0.5f, 0f), new Vector2(-40f, 14f), new Vector2(520f, 80f));
        }

        // ---------------- Lifecycle ----------------

        public override void OnShow()
        {
            var starfield = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (starfield != null) starfield.SetSpeed(1f);
            for (int i = 0; i < advisors.Length; i++) advisors[i].Shown = null;
            lastValid = false;
            welcome.Play(GameData.Text("design.welcome"), WelcomeTypeSpeed);
            if (GameState.teamMode) UIKit.Toast(GameData.Text("team.negotiate"), 5f);
            Refresh();
        }

        public override void OnHide()
        {
            StopLaunchPulse();
            for (int i = 0; i < advisors.Length; i++)
            {
                advisors[i].Pulse?.Kill();
                advisors[i].Pulse = null;
            }
        }

        public override void Tick(float dt)
        {
            schematic.Tick(dt);
            strip.Tick(dt);
        }

        /// <summary>Feeds the six-resource strip and marks the resources most critical for the chosen objective.</summary>
        private void RefreshStrip(float mass, int capacity, float budget)
        {
            float start = GameRules.StartingBudget();
            strip.Set(ResourceKind.Mass, capacity > 0 ? mass / capacity : 1f,
                capacity > 0 ? mass.ToString("0") + " / " + capacity : mass.ToString("0") + " / ?", capacity > 0 && mass > capacity);
            strip.Set(ResourceKind.Budget, budget / start, budget.ToString("0") + " / " + start.ToString("0"), budget < 0f);

            float draw = GameRules.MeanInstrumentPowerDraw();
            bool noPower = GameState.solarLevel == 0 && GameState.instrumentIds.Count > 0;
            strip.Set(ResourceKind.Power, GameRules.SolarFactor() / 2.2f, "sun x" + GameRules.SolarFactor().ToString("0.0"), noPower);

            float perSample = GameRules.DataPerSample();
            float downlink = GameRules.DownlinkPerSend() * Balance.MaxDataSends;
            float made = perSample * Balance.MaxSamples;
            strip.Set(ResourceKind.Data, made > 0f ? downlink / made : 1f, downlink.ToString("0") + " of " + made.ToString("0"),
                made > 0f && downlink < made * 0.5f);

            var window = GameData.FindWindow(GameState.windowId);
            float delay = window != null ? GameRules.SignalDelayMinutes(window.distanceMillionKm) : 0f;
            strip.Set(ResourceKind.Comms, GameState.antennaLevel / 3f,
                window != null ? delay.ToString("0.0") + " min" : "no window");
            strip.Set(ResourceKind.Time, window != null ? 1f - window.distanceMillionKm / Balance.MaxEarthMarsMillionKm : 0f,
                window != null ? Balance.TransitDays[Balance.SpeedNormal].ToString("0") + " days" : "no window");

            string objective = GameState.objectiveId;
            strip.SetCritical(ResourceKind.Mass, objective == "ice");
            strip.SetCritical(ResourceKind.Power, objective == "ice" || objective == "life");
            strip.SetCritical(ResourceKind.Data, objective == "life" || objective == "weather");
            strip.SetCritical(ResourceKind.Comms, objective == "weather");
        }

        // ---------------- Actions ----------------

        private void Step(string partId, int delta)
        {
            GameRules.SetLevel(partId, GameRules.Level(partId) + delta);
            Refresh();
        }

        private void ToggleInstrument(string id)
        {
            var ids = GameState.instrumentIds;
            if (ids.Contains(id)) ids.Remove(id);
            else if (ids.Count >= Balance.MaxInstruments)
            {
                UIKit.Toast(MaxInstrumentsMessage);
                AudioSynth.Play(Sfx.Fail, 0.5f);
                return;
            }
            else ids.Add(id);
            Refresh();
        }

        private void RemoveInstrumentAt(int index)
        {
            var ids = GameState.instrumentIds;
            if (index < ids.Count)
            {
                ids.RemoveAt(index);
                Refresh();
            }
        }

        private void Launch()
        {
            if (!GameRules.ValidateDesign(out var why))
            {
                UIKit.Toast(why);
                return;
            }
            GameRules.ApplyLoadout();
            AudioSynth.Play(Sfx.Whoosh);
            Go(ScreenNames.Takeoff);
        }

        // ---------------- Refresh ----------------

        /// <summary>Updates every card, row, bar, advisor and the schematic from GameState.</summary>
        private void Refresh()
        {
            SelectCards(objectiveCards, GameState.objectiveId);
            SelectCards(rocketCards, GameState.rocketId);
            SelectCards(windowCards, GameState.windowId);

            for (int i = 0; i < partRows.Count; i++) RefreshPartRow(partRows[i]);
            RefreshInstruments();

            float mass = GameRules.TotalMass();
            int capacity = GameRules.Capacity();
            float budget = GameRules.BudgetLeft();
            GameState.massUsed = mass;
            GameState.capacity = capacity;
            GameState.budgetLeft = budget;

            RefreshStrip(mass, capacity, budget);

            bool valid = GameRules.ValidateDesign(out var why);
            reason.Text = why;
            reason.Color = valid ? Palette.Success : budget < 0f || (capacity > 0 && mass > capacity) ? Palette.Danger : Palette.Amber;
            CheckAlerts(mass, capacity, budget);
            launch.Interactable = valid;
            if (valid && !lastValid) StartLaunchPulse();
            else if (!valid && lastValid) StopLaunchPulse();
            lastValid = valid;

            schematic.Refresh();
            RefreshAdvisors(mass, capacity, budget);
        }

        private int massAlertState;

        /// <summary>Budget and mass warnings: a toast at 90 percent of capacity, popups when over budget or over mass.</summary>
        private void CheckAlerts(float mass, int capacity, float budget)
        {
            if (ScreenManager.Instance == null || ScreenManager.Instance.Current != this) return;
            if (budget < 0f)
            {
                AlertManager.Modal("design.budget", AlertSeverity.Critical, "Over budget by " + (-budget).ToString("0"),
                    "Biggest costs: " + TopItems(true) + ".\nTry a *smaller rocket* or *fewer instruments*.",
                    () => strip.SetCritical(ResourceKind.Budget, true));
            }
            if (capacity <= 0) return;
            float f = mass / capacity;
            if (f > 1f)
            {
                massAlertState = 2;
                AlertManager.Modal("design.mass", AlertSeverity.Critical, "Mass limit reached",
                    "Remove *" + (mass - capacity).ToString("0") + "* mass or choose a bigger rocket.\nHeaviest items: " + TopItems(false) + ".",
                    () => strip.SetCritical(ResourceKind.Mass, true));
            }
            else if (f >= 0.9f)
            {
                if (massAlertState == 0) AlertManager.Toast("Mass limit nearly reached: " + Mathf.RoundToInt(f * 100f) + "%.", AlertSeverity.Warning);
                massAlertState = Mathf.Max(massAlertState, 1);
            }
            else if (f < 0.85f) massAlertState = 0;
        }

        /// <summary>The three largest cost (or mass) items in the current design, as plain text.</summary>
        private static string TopItems(bool byCost)
        {
            var names = new List<string>();
            var values = new List<float>();
            var rocket = GameRules.Rocket();
            if (byCost && rocket != null) { names.Add(rocket.name); values.Add(rocket.cost); }
            var parts = GameData.Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                int level = GameRules.Level(parts[i].id);
                float v = byCost ? parts[i].Cost(level) : parts[i].Mass(level);
                if (v > 0f) { names.Add(parts[i].name); values.Add(v); }
            }
            for (int i = 0; i < GameState.instrumentIds.Count; i++)
            {
                var def = GameData.FindInstrument(GameState.instrumentIds[i]);
                if (def == null) continue;
                names.Add(def.name); values.Add(byCost ? def.cost : def.mass);
            }
            var sb = new System.Text.StringBuilder();
            for (int n = 0; n < 3 && names.Count > 0; n++)
            {
                int best = 0;
                for (int i = 1; i < values.Count; i++) if (values[i] > values[best]) best = i;
                if (n > 0) sb.Append(", ");
                sb.Append(names[best]).Append(" (").Append(values[best].ToString("0")).Append(')');
                names.RemoveAt(best); values.RemoveAt(best);
            }
            return sb.Length > 0 ? sb.ToString() : "none yet";
        }

        private static void SelectCards(List<KeyValuePair<string, UICard>> cards, string selectedId)
        {
            for (int i = 0; i < cards.Count; i++) cards[i].Value.Selected = cards[i].Key == selectedId;
        }

        private static void RefreshPartRow(PartRow row)
        {
            var part = row.Part;
            int level = GameRules.Level(part.id);
            for (int i = 0; i < row.Pips.Length; i++) row.Pips[i].color = i < level ? Palette.Cyan : PipOff;
            row.Minus.Interactable = level > part.minLevel;
            row.Plus.Interactable = level < part.maxLevel;

            string now = part.Mass(level).ToString("0") + " mass · " + part.Cost(level).ToString("0") + " cost";
            string next = level < part.maxLevel
                ? "next +" + (part.Mass(level + 1) - part.Mass(level)).ToString("0") + " mass +" + (part.Cost(level + 1) - part.Cost(level)).ToString("0") + " cost"
                : "MAX";
            row.Info.Text = now + "\n<color=#5BC8E8>" + next + "</color>";
        }

        private void RefreshInstruments()
        {
            var ids = GameState.instrumentIds;
            for (int i = 0; i < instrumentRows.Count; i++)
            {
                var row = instrumentRows[i];
                bool on = ids.Contains(row.Def.id);
                row.Button.Fill.color = on ? InstrumentOn : Palette.Panel;
                row.Button.Border.color = on ? Palette.Cyan : Palette.CyanBorderDim;
                row.Button.Interactable = on || ids.Count < Balance.MaxInstruments;
            }
            for (int i = 0; i < slots.Length; i++)
            {
                if (i < ids.Count)
                {
                    var def = GameData.FindInstrument(ids[i]);
                    DesignShipSchematic.InstrumentLook(ids[i], out var color, out var code);
                    slots[i].Text = "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + code + "</color>  " + (def != null ? Shorten(def.name) : ids[i]) + "  x";
                }
                else
                {
                    slots[i].Text = "Slot " + (i + 1) + ": empty";
                }
            }
        }

        private void RefreshAdvisors(float mass, int capacity, float budget)
        {
            if (GameState.teamMode)
            {
                for (int i = 0; i < advisors.Length; i++)
                {
                    advisors[i].Name.Text = TeamShortNames[i];
                    SetAdvisor(i, (GameRules.TeamGoalMet(i) ? "GOAL MET. " : "NOT YET. ") + GameRules.TeamGoalTexts[i]);
                }
                return;
            }
            for (int i = 0; i < advisors.Length; i++) advisors[i].Name.Text = advisors[i].DefaultName;
            SetAdvisor(0, PowerLine());
            SetAdvisor(1, CommsLine());
            SetAdvisor(2, FlightLine(mass, capacity, budget));
            SetAdvisor(3, ScienceLine());
        }

        private void SetAdvisor(int index, string line)
        {
            var a = advisors[index];
            if (a.Shown == line) return;
            bool first = a.Shown == null;
            a.Shown = line;
            // The strip shows the first sentence (two short lines at most); the full line is in the hover tooltip.
            int stop = line.IndexOf(". ", System.StringComparison.Ordinal);
            string shortLine = stop > 0 ? line.Substring(0, stop + 1) : line;
            UIKit.Tooltip(a.Hover, line);
            a.Line.Play(shortLine, AdvisorTypeSpeed, !first);
            a.Pulse?.Kill();
            a.Ring.color = a.RingColor;
            a.Pulse = Tween.Pulse(a.Ring, 1.2f, 0.2f);
            var handle = a.Pulse;
            Tween.Delay(2.5f, () => handle.Kill());
        }

        private static string PowerLine()
        {
            if (GameState.solarLevel == 0 && GameState.instrumentIds.Count > 0)
                return "No solar array. Your instruments will need power on Mars.";
            return GameData.Text("advisor.power");
        }

        private static string CommsLine()
        {
            var w = GameData.FindWindow(GameState.windowId);
            if (w == null) return GameData.Text("advisor.comms");
            return GameData.Text("advisor.comms") + " " + w.name + ": " + GameRules.SignalDelayMinutes(w.distanceMillionKm).ToString("0.0") + " min one way.";
        }

        private static string FlightLine(float mass, int capacity, float budget)
        {
            if (capacity > 0 && mass > capacity) return "Too heavy by " + (mass - capacity).ToString("0") + ". Lighten the ship or go bigger.";
            if (budget < 0f) return "Over budget by " + (-budget).ToString("0") + ". Something has to go.";
            return GameData.Text("advisor.flight");
        }

        private static string ScienceLine()
        {
            if (string.IsNullOrEmpty(GameState.objectiveId) || GameState.instrumentIds.Count == 0) return GameData.Text("advisor.science");
            int n = GameRules.InstrumentsMatchingObjective();
            if (n >= Balance.ObjectiveFullInstrumentCount) return "Strong match: " + n + " instruments fit.";
            if (n == 1) return "Only one instrument fits your objective. " + GameData.Text("advisor.science");
            return "No instrument fits your objective. " + GameData.Text("advisor.science");
        }

        private void StartLaunchPulse()
        {
            StopLaunchPulse();
            launchGlow.color = Palette.WithAlpha(Palette.Cyan, 0.55f);
            launchPulse = Tween.Pulse(launchGlow, LaunchPulseSpeed, 0.25f);
        }

        private void StopLaunchPulse()
        {
            launchPulse?.Kill();
            launchPulse = null;
            if (launchGlow != null) launchGlow.color = Palette.WithAlpha(Palette.Cyan, 0f);
        }

        // ---------------- Helpers ----------------

        private static string InstrumentText(InstrumentDef def) =>
            def.name + "   <color=#A9B3CB>+" + def.mass.ToString("0") + " mass +" + def.cost.ToString("0") + " cost · pwr " +
            def.powerDraw.ToString("0") + " · sci " + def.science.ToString("0") + "</color>";

        private static string Shorten(string name)
        {
            const int max = 14;
            return name.Length <= max ? name : name.Substring(0, max - 1) + ".";
        }

        private static int CountInstrumentsWithTag(string tag)
        {
            int n = 0;
            var list = GameData.Instruments;
            for (int i = 0; i < list.Count; i++) if (list[i].HasTag(tag)) n++;
            return n;
        }

        private static string InstrumentNamesWithTag(string tag)
        {
            var names = new List<string>();
            var list = GameData.Instruments;
            for (int i = 0; i < list.Count; i++) if (list[i].HasTag(tag)) names.Add(list[i].name);
            return string.Join(", ", names);
        }
    }
}
