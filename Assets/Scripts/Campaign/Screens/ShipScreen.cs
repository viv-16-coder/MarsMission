// AI-assisted: Claude Code
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Campaign transit (S4): the astronaut roams the ship cutaway through nine mission-day events, including the
    /// micrometeoroid strike. Every event has a goal, a fair timer, a result written to state and a "why it matters".
    /// </summary>
    public sealed class ShipScreen : GameScreen
    {
        private const int EventCount = 9;
        private const float CampaignLeakScale = 0.28f;
        private const float DoorLeakFactor = 0.4f;
        private const float RoamSeconds = 20f;

        private enum Phase { Intro, Active, Result, Roam }

        private static readonly string[] Titles =
        {
            "Departure checkout", "Mid-course correction", "Communications check", "Solar storm warning", "Food and nutrient check",
            "Observation session", "Power balancing", "Micrometeoroid strike", "Hull inspection"
        };
        private static readonly string[] Briefs =
        {
            "MISSION CONTROL: Welcome aboard. Walk to the *Bridge*, the *Engine Room* and the *Power Bay* and check each console. Your boots are magnetic; real astronauts float.",
            "MISSION CONTROL: We are drifting off course. Go to the *navigation console* on the Bridge and line up the trajectory. It costs a little fuel.",
            "MISSION CONTROL: Time to point the high-gain antenna at Earth. Use the *comms console* on the Bridge and find the signal peak.",
            "ALERT: a *solar storm* is on its way. Reach the shelter in the Crew Quarters before the countdown ends.",
            "MISSION CONTROL: Stored food slowly loses nutrients. Carry *three food packs* from the Storage Locker to the Galley and rotate the stock.",
            "MISSION CONTROL: Quiet day. Climb to the *Observation Deck* above the Bridge and take *three photos* through different windows.",
            "MISSION CONTROL: The battery is drifting out of its safe band. Go to the *Power Bay* and balance the loads.",
            "ALERT: *micrometeoroid impact*. Hull breach, oxygen is venting. Search crates and lockers for *hull patches* and weld them onto the hole.",
            "MISSION CONTROL: One last job. Go to the *Airlock* in the Cargo Bay and run the tethered hull inspection."
        };
        private static readonly string[] Whys =
        {
            "Why it matters: crews check every system before leaving Earth's neighbourhood, while help is still close.",
            "Why it matters: a small early correction saves a large late one. Accuracy lowers your landing risk.",
            "Why it matters: a well-pointed antenna returns more of your science data.",
            "Why it matters: space weather can harm crews and electronics, so missions watch the Sun.",
            "Why it matters: on long missions, stored food loses nutrients. Good stock rotation slows the loss.",
            "Why it matters: observations are science too. Photos add to your Science score.",
            "Why it matters: power is a budget. Too much load drains the battery; too little wastes sunlight.",
            "Why it matters: your shielding set the size of the hole, and your spares set how many patches exist.",
            "Why it matters: inspecting the hull before arrival catches damage while it can still be fixed."
        };
        private static readonly float[] Limits = { 90f, 0f, 0f, 75f, 120f, 150f, 0f, 0f, 0f };
        private static readonly string[] DecoyNames = { "Coffee flask", "Spare sock", "Rubber duck" };

        private WalkWorld world;
        private ShipInterior ship;
        private RectTransform stage, hud, card;
        private UILabel dayLabel, titleLabel, goalLabel, timerLabel, cardTitle, cardBody, bannerLabel;
        private KitButton cardButton, nextButton;
        private CanvasGroup bannerGroup;
        private readonly Image[] barFill = new Image[4];
        private readonly UILabel[] barValue = new UILabel[4];
        private readonly Image[] slotIcon = new Image[WalkWorld.Slots];
        private readonly UILabel[] slotLabel = new UILabel[WalkWorld.Slots];
        private RectTransform mapDot, mapTarget;
        private Image vignette;
        private WindowsView windows;

        private Phase phase;
        private int ev, lastRoom = -1, visited, foodDelivered, leakRoom, placed, photosAtStart;
        private float timer, roamTimer, uiTimer, resultAccuracy;
        private bool sheltered, strikeActive;
        private Interactable nav, comms, mcScreen, valves, switchboard, airlock, galley, shelter, deckWindows, hole;
        private readonly List<Interactable> lockers = new List<Interactable>();
        private readonly List<Interactable> containers = new List<Interactable>();
        private readonly List<string> containerLoot = new List<string>();
        private readonly List<Interactable> doorPanels = new List<Interactable>();
        private readonly bool[] checkoutDone = new bool[3];
        private RectTransform holeVisual;
        private ParticleEmitter vent;
        private AudioSource alarm;
        private string lastGoal;

        public override ScreenId Id => ScreenId.Ship;

        public override void Build(RectTransform root)
        {
            vignette = UIKit.Vignette(root, Palette.WithAlpha(Palette.Rust, 0f));
            stage = C1Layout.Stage(root);
            world = new WalkWorld();
            world.Build(stage, ShipInterior.WorldWidth);
            ship = new ShipInterior();
            ship.Build(world);
            world.Footstep = v => AudioSynth.Play(Sfx.UiHover, 0.5f * v + 0.2f, 0.6f);
            BuildInteractables();
            BuildHud();
            windows = new WindowsView();
            windows.Build(stage);
            vignette.transform.SetAsLastSibling();
        }

        private void BuildInteractables()
        {
            float y = ShipInterior.FloorY;
            valves = world.AddItem("valves", "Check thrusters", ShipInterior.RoomX(ShipInterior.Engine) + 635f, y, OnConsole);
            switchboard = world.AddItem("switchboard", "Power switchboard", ShipInterior.RoomX(ShipInterior.Power) + 655f, y, OnConsole);
            airlock = world.AddItem("airlock", "Airlock", ShipInterior.RoomX(ShipInterior.Cargo) + 725f, y, OnConsole);
            galley = world.AddItem("galley", "Galley station", ShipInterior.RoomX(ShipInterior.Galley) + 300f, y, OnConsole);
            shelter = world.AddItem("shelter", "Storm shelter", ShipInterior.RoomX(ShipInterior.Quarters) + 670f, y, OnConsole);
            nav = world.AddItem("nav", "Navigation console", ShipInterior.RoomX(ShipInterior.Bridge) + 375f, y, OnConsole);
            comms = world.AddItem("comms", "Comms console", ShipInterior.RoomX(ShipInterior.Bridge) + 575f, y, OnConsole);
            mcScreen = world.AddItem("mc", "Mission Control screen", ShipInterior.RoomX(ShipInterior.Bridge) + 745f, y, OnConsole);
            mcScreen.Radius = 70f;
            deckWindows = world.AddItem("windows", "Look through the windows", ShipInterior.RoomX(ShipInterior.Bridge) + 480f, ShipInterior.DeckY, OnConsole);
            deckWindows.Radius = 260f;
            for (int i = 0; i < 4; i++)
                lockers.Add(world.AddItem("locker", "Food locker", ShipInterior.RoomX(ShipInterior.Storage) + 155f + i * 150f, y, OnLocker));

            // Search containers for the strike: two per room on the main deck.
            float[] offsets = { 200f, 480f };
            for (int r = 0; r < 8; r++)
                for (int k = 0; k < 2; k++)
                {
                    float x = ShipInterior.RoomX(r) + offsets[k] + (r % 2) * 40f;
                    var box = Draw.Box(world.Props, "Supply Case", x - 34f, y, 68f, 50f, new Color(0.5f, 0.42f, 0.3f), 8f);
                    Draw.Box(box.transform, "Case Latch", 26f, 34f, 16f, 8f, Palette.Beige, 2f);
                    var c = world.AddItem("case", "Search case", x, y, OnSearch, 1f);
                    c.Radius = 80f; c.Visual = box.rectTransform; c.Enabled = false;
                    box.gameObject.SetActive(false);
                    containers.Add(c);
                }
            for (int i = 0; i < world.Doors.Count; i++)
            {
                var d = world.Doors[i];
                var p = world.AddItem("door" + i, "Close bulkhead door (3 s)", d.X - 90f, y, OnDoorPanel, 3f);
                p.Radius = 60f;
                Draw.Box(world.Props, "Door Panel", d.X - 100f, y + 150f, 20f, 30f, Palette.Amber, 4f);
                doorPanels.Add(p);
            }
        }

        private void BuildHud()
        {
            hud = UIKit.Stretch(UIKit.Rect("Ship HUD", stage));
            var top = C1Layout.Glass(hud, 24f, 20f, 800f, 204f).rectTransform;
            top.GetComponent<Image>().raycastTarget = false;
            dayLabel = Draw.Text(top, string.Empty, 24f, 136f, 730f, 34f, 20f, Palette.Cyan, true, TextAnchor.MiddleLeft);
            titleLabel = Draw.Text(top, string.Empty, 24f, 96f, 560f, 40f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            timerLabel = Draw.Text(top, string.Empty, 590f, 96f, 164f, 40f, Style.BodySize, Palette.Amber, true, TextAnchor.MiddleRight);
            goalLabel = Draw.Text(top, string.Empty, 24f, 12f, 730f, 80f, 20f, Palette.Text, false, TextAnchor.UpperLeft);

            var bars = C1Layout.Glass(hud, 820f, 20f, 1560f, 124f).rectTransform;
            bars.GetComponent<Image>().raycastTarget = false;
            string[] names = { "OXYGEN", "FUEL", "FOOD", "POWER" };
            for (int i = 0; i < 4; i++)
            {
                float x = 20f + i * 180f;
                Draw.Text(bars, names[i], x, 60f, 100f, 30f, 18f, Palette.MutedText, true, TextAnchor.MiddleLeft);
                barValue[i] = Draw.Text(bars, "0", x + 96f, 60f, 64f, 30f, 18f, Palette.Text, true, TextAnchor.MiddleRight);
                var track = Draw.Box(bars, "Track", x, 26f, 160f, 16f, Palette.BarTrack, 6f);
                barFill[i] = Draw.Box(track.transform, "Fill", 0f, 0f, 160f, 16f, Palette.Success, 6f);
                for (int t = 1; t < 4; t++) Draw.Box(track.transform, "Tick", t * 40f, 0f, 2f, 16f, Palette.WithAlpha(Palette.NightNavy, 0.6f), 1f);
            }

            var banner = Draw.Box(hud, "Room Banner", 760f, 820f, 400f, 50f, Palette.WithAlpha(Palette.NightNavy, 0.85f), 12f);
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f; bannerGroup.blocksRaycasts = false;
            bannerLabel = Draw.Text(banner.transform, string.Empty, 0f, 0f, 400f, 50f, 22f, Palette.Beige, true);

            // Minimap
            var map = C1Layout.Glass(hud, 24f, 926f, 560f, 1056f).rectTransform;
            map.GetComponent<Image>().raycastTarget = false;
            Draw.Text(map, "SHIP MAP", 18f, 84f, 200f, 26f, 18f, Palette.Cyan, true, TextAnchor.MiddleLeft);
            for (int r = 0; r < 8; r++)
                Draw.Box(map, "Map Room", 14f + r * 63f, 28f, 59f, 30f, Palette.WithAlpha(ShipInterior.AccentOf(r), 0.35f), 4f);
            Draw.Box(map, "Map Deck", 14f + 7 * 63f, 60f, 59f, 20f, Palette.WithAlpha(Palette.Cyan, 0.3f), 4f);
            mapTarget = Draw.Shape(map, "Map Target", ProcTex.Ring, 0f, 0f, 22f, 22f, Palette.MarsOrange).rectTransform;
            mapDot = Draw.Shape(map, "Map You", ProcTex.Circle, 0f, 0f, 12f, 12f, Palette.Beige).rectTransform;

            // Inventory
            var inv = C1Layout.Glass(hud, 580f, 950f, 1340f, 1056f).rectTransform;
            inv.GetComponent<Image>().raycastTarget = false;
            for (int i = 0; i < WalkWorld.Slots; i++)
            {
                var slot = Draw.Box(inv, "Slot", 12f + i * 124f, 10f, 118f, 86f, Palette.WithAlpha(Palette.NightNavy, 0.8f), 8f);
                slotIcon[i] = Draw.Box(slot.transform, "Item", 44f, 44f, 30f, 30f, Palette.Sand, 6f);
                slotLabel[i] = Draw.Text(slot.transform, string.Empty, 2f, 2f, 114f, 44f, 18f, Palette.Text, false, TextAnchor.MiddleCenter);
                slotIcon[i].enabled = false;
            }
            world.InventoryChanged = RefreshInventory;

            var win = UIKit.Button(hud, "Windows (V)", ButtonStyle.Secondary, () => windows.Toggle(Progress01()));
            UIKit.Anchor((RectTransform)win.transform, C1Layout.Anchors(1360f, 990f, 1590f, 1056f));
            win.Label.Size = 20f;
            nextButton = UIKit.Button(hud, "Next day", ButtonStyle.Primary, () => { if (phase == Phase.Roam) BeginEvent(); });
            UIKit.Anchor((RectTransform)nextButton.transform, C1Layout.Anchors(1360f, 912f, 1590f, 978f));
            nextButton.Label.Size = 20f;
            BuildTouch(hud, world);

            // Mission Control card
            var c = UIKit.Panel(hud, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.WithAlpha(Palette.PanelOpaque, 0.96f), Palette.CyanBorder);
            card = c.rectTransform;
            card.sizeDelta = new Vector2(1000f, 440f);
            UIKit.AddRounded(card, "Solid Backing", Palette.PanelOpaque, Style.PanelRadius).transform.SetAsFirstSibling();
            cardTitle = Draw.Text(card, string.Empty, 44f, 350f, 912f, 56f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            cardBody = Draw.Text(card, string.Empty, 44f, 120f, 912f, 220f, 22f, Palette.Text, false, TextAnchor.UpperLeft);
            cardButton = UIKit.Button(card, "Begin", ButtonStyle.Primary, OnCardButton);
            UIKit.Place((RectTransform)cardButton.transform, new Vector2(1f, 0f), new Vector2(-44f, 32f), new Vector2(280f, 70f));
            card.gameObject.SetActive(false);
        }

        /// <summary>On-screen movement buttons (shown when Touch controls is on).</summary>
        public static void BuildTouch(RectTransform hud, WalkWorld world)
        {
            if (!GameSettings.TouchControls) return;
            string[] text = { "<", ">", "^", "v" };
            GameKey[] keys = { GameKey.Left, GameKey.Right, GameKey.Up, GameKey.Down };
            for (int i = 0; i < 4; i++)
            {
                var b = UIKit.Button(hud, text[i], ButtonStyle.Secondary, null);
                UIKit.Anchor((RectTransform)b.transform, C1Layout.Anchors(1610f + (i % 2) * 84f, 830f + (i / 2) * 76f, 1686f + (i % 2) * 84f, 898f + (i / 2) * 76f));
                b.gameObject.AddComponent<HoldButton>().Key = keys[i];
            }
            var use = UIKit.Button(hud, "Use", ButtonStyle.Primary, world.UseNearest);
            UIKit.Anchor((RectTransform)use.transform, C1Layout.Anchors(1786f, 830f, 1896f, 974f));
            use.Label.Size = 20f;
        }

        public override void OnShow()
        {
            var sf = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (sf != null) { sf.SetSpeed(1.6f); sf.SetNebulaAlpha(0.8f); }
            PauseMenu.SkipRequested -= OnSkip;
            PauseMenu.SkipRequested += OnSkip;
            world.ClearInventory();
            for (int i = 0; i < world.Doors.Count; i++) world.Doors[i].Locked = false;
            for (int i = 0; i < doorPanels.Count; i++) doorPanels[i].Label = "Close bulkhead door (3 s)";
            EndStrikeVisuals();
            world.SpawnActor(SuitKind.Habitat, ShipInterior.RoomCenter(ShipInterior.Quarters) - 120f, 0);
            world.InputEnabled = true;
            ev = Mathf.Clamp(CampaignState.eventIndex, 0, EventCount);
            if (CampaignState.showcase && ev < 7) { ev = 7; CampaignState.eventIndex = 7; ApplyDrain(7); }
            lastRoom = -1;
            RefreshInventory();
            RefreshBars();
            if (ev >= EventCount) { Arrive(); return; }
            BeginEvent();
        }

        public override void OnHide()
        {
            PauseMenu.SkipRequested -= OnSkip;
            EndStrikeVisuals();
            MiniGame.Close();
            windows.Close();
        }

        private float Progress01() => Mathf.Clamp01((ev + (phase == Phase.Roam ? 1f : 0.5f)) / EventCount);

        private static void ApplyDrain(int events)
        {
            float seconds = GameRules.TransitDuration(Balance.SpeedNormal) / EventCount * events;
            GameRules.ApplyTransitDrain(seconds, Balance.SpeedNormal);
            GameState.transitDays += Balance.TransitDays[Balance.SpeedNormal] / (float)EventCount * events;
        }

        // ---------- Event flow ----------

        private void BeginEvent()
        {
            phase = Phase.Intro;
            timer = Limits[ev] * (CampaignState.showcase ? 0.7f : 1f);
            visited = 0; foodDelivered = 0; sheltered = false;
            for (int i = 0; i < checkoutDone.Length; i++) checkoutDone[i] = false;
            photosAtStart = CampaignState.photos;
            ClearTargets();
            dayLabel.Text = "MISSION DAY " + (ev + 1) + " OF " + EventCount + "  ·  " + (CampaignState.astronautName ?? "Alex").ToUpperInvariant();
            titleLabel.Text = Titles[ev];
            ShowCard("Day " + (ev + 1) + ": " + Titles[ev], Briefs[ev], ev == 7 ? "Go" : "Begin");
            AudioSynth.Play(ev == 3 || ev == 7 ? Sfx.Alarm : Sfx.RadioBlip, 0.7f);
            if (ev == 7) StartStrike();
        }

        private void ShowCard(string title, string body, string button)
        {
            cardTitle.Text = title;
            cardBody.Text = body;
            cardButton.Text = button;
            card.gameObject.SetActive(true);
            card.SetAsLastSibling();
            world.InputEnabled = false;
            card.localScale = new Vector3(0.95f, 0.95f, 1f);
            Tween.To(0.95f, 1f, 0.3f, Ease.OutBack, s => { if (card != null) card.localScale = new Vector3(s, s, 1f); });
        }

        private void OnCardButton()
        {
            card.gameObject.SetActive(false);
            world.InputEnabled = true;
            if (phase == Phase.Intro) { phase = Phase.Active; SetTargets(); }
            else if (phase == Phase.Result)
            {
                if (GameState.missionLost) { Go(ScreenId.Debrief); return; }
                if (ev >= EventCount) return;
                ev++;
                CampaignState.eventIndex = ev;
                ApplyDrain(1);
                GameState.progress = (float)ev / EventCount;
                RefreshBars();
                if (ev >= EventCount) { Arrive(); return; }
                phase = Phase.Roam;
                roamTimer = CampaignState.showcase ? 3f : RoamSeconds;
                ClearTargets();
                titleLabel.Text = "Free time";
            }
        }

        private void Arrive()
        {
            GameState.progress = 1f;
            UIKit.Toast("Mars orbit reached. Choose your landing site.", 3f);
            Go(ScreenId.Landing);
        }

        private void ClearTargets()
        {
            for (int i = 0; i < world.Items.Count; i++) world.Items[i].IsTarget = false;
        }

        private void SetTargets()
        {
            ClearTargets();
            switch (ev)
            {
                case 0: nav.IsTarget = !checkoutDone[0]; valves.IsTarget = !checkoutDone[1]; switchboard.IsTarget = !checkoutDone[2]; break;
                case 1: nav.IsTarget = true; break;
                case 2: comms.IsTarget = true; break;
                case 3: shelter.IsTarget = true; break;
                case 4: for (int i = 0; i < lockers.Count; i++) lockers[i].IsTarget = world.Count("Food pack") + foodDelivered < 3; galley.IsTarget = world.Count("Food pack") > 0; break;
                case 5: deckWindows.IsTarget = true; break;
                case 6: switchboard.IsTarget = true; break;
                case 7: if (hole != null) hole.IsTarget = world.Count("Hull patch") > 0; for (int i = 0; i < containers.Count; i++) containers[i].IsTarget = containers[i].Enabled; break;
                case 8: airlock.IsTarget = true; break;
            }
        }

        private string Goal()
        {
            switch (ev)
            {
                case 0: return "Check the consoles: Bridge nav " + Mark(checkoutDone[0]) + ", Engine Room " + Mark(checkoutDone[1]) + ", Power Bay " + Mark(checkoutDone[2]) + ".";
                case 1: return "Use the navigation console on the Bridge (far right).";
                case 2: return "Use the comms console on the Bridge.";
                case 3: return "Get to the storm shelter in the Crew Quarters and take cover.";
                case 4: return "Food packs moved to the Galley: " + foodDelivered + " of 3. Lockers are in the Storage Locker.";
                case 5: return "Photos taken: " + Mathf.Min(3, CampaignState.photos - photosAtStart) + " of 3. Use the ladder in the Bridge, or press V.";
                case 6: return "Use the switchboard in the Power Bay.";
                case 7: return "Patches welded: " + placed + " of " + GameState.partsNeeded + ". Hole: " + ShipInterior.Names[leakRoom] + ". Close doors to slow the leak.";
                default: return "Use the Airlock in the Cargo Bay.";
            }
        }

        private static string Mark(bool done) => done ? "done" : "to do";

        private void Complete(float accuracy, string result)
        {
            if (phase != Phase.Active) return;
            phase = Phase.Result;
            resultAccuracy = accuracy;
            CampaignState.ScoreTask(accuracy);
            ClearTargets();
            MiniGame.Close();
            windows.Close();
            ShowCard(Titles[ev] + ": " + (accuracy >= 0.5f ? "done" : "poor result"), result + "\n\n" + Whys[ev], "Continue");
        }

        private void OnSkip()
        {
            if (ScreenManager.Instance == null || ScreenManager.Instance.Current != this) return;
            if (ev >= EventCount) return;
            if (phase == Phase.Roam) { BeginEvent(); return; }
            if (phase == Phase.Result) { OnCardButton(); return; }
            if (phase == Phase.Intro) { OnCardButton(); }
            if (phase == Phase.Active)
            {
                if (ev == 7) { FinishStrike(Mathf.Min(GameState.partsAvailable, GameState.partsNeeded)); return; }
                ApplyResult(0.6f);
            }
        }

        /// <summary>Writes an event's outcome into state and shows the result card.</summary>
        private void ApplyResult(float a)
        {
            switch (ev)
            {
                case 0:
                    Complete(a, "All three consoles respond. Systems are *go* for the cruise.");
                    break;
                case 1:
                    float fuel = 2f + (1f - a) * 6f;
                    GameState.fuelLeft = Mathf.Max(0f, GameState.fuelLeft - fuel);
                    CampaignState.navAccuracy = a;
                    Complete(a, "Correction burn complete. Accuracy *" + Mathf.RoundToInt(a * 100f) + "%*, fuel used *" + fuel.ToString("0.0") + "*.");
                    break;
                case 2:
                    CampaignState.commsQuality = a;
                    Complete(a, "Antenna pointed. Signal quality *" + Mathf.RoundToInt(a * 100f) + "%*. Your data return on Mars will scale with it.");
                    break;
                case 3:
                    CampaignState.stormSheltered = a >= 0.5f;
                    if (a < 0.5f) CampaignState.crewHealth = Mathf.Max(0f, CampaignState.crewHealth - 30f);
                    Complete(a, a >= 0.5f ? "You were in the shelter when the storm passed. Crew health is *unchanged*."
                        : "The storm caught you outside the shelter. Crew health fell by *30*.");
                    break;
                case 4:
                    CampaignState.foodRotated = a >= 0.99f;
                    GameState.foodLeft += a >= 0.99f ? 6f : -4f;
                    if (GameState.foodLeft < 0f) GameState.foodLeft = 0f;
                    Complete(a, a >= 0.99f ? "Stock rotated. Food will last longer: *+6* food." : "Some packs were not rotated in time: *-4* food.");
                    break;
                case 5:
                    Complete(a, "Photos saved to the gallery: *" + (CampaignState.photos - photosAtStart) + "*. Observation points: *" + CampaignState.observationPoints + "*.");
                    break;
                case 6:
                    CampaignState.powerBalanced = a >= 0.7f;
                    GameState.powerLeft = Mathf.Clamp(GameState.powerLeft + (a >= 0.7f ? 10f : -10f), 0f, Balance.PowerStart);
                    Complete(a, a >= 0.7f ? "Loads balanced inside the safe band: *+10* power." : "The battery ran outside its safe band: *-10* power.");
                    break;
                case 8:
                    CampaignState.evaDone = true;
                    Complete(a, "Inspection complete. Panel fastened with *" + Mathf.RoundToInt(a * 100f) + "%* accuracy. The hull is ready for arrival.");
                    break;
            }
            RefreshBars();
        }

        // ---------- Interactions ----------

        private void OnConsole(Interactable it)
        {
            if (it == deckWindows || it == mcScreen)
            {
                if (it == mcScreen) { UIKit.Toast("Mission Control: " + Goal(), 4f); return; }
                windows.Open(Progress01());
                return;
            }
            if (phase != Phase.Active) { UIKit.Toast(it.Label + ": all nominal."); return; }
            switch (ev)
            {
                case 0:
                    int k = it == nav ? 0 : it == valves ? 1 : it == switchboard ? 2 : -1;
                    if (k < 0) break;
                    if (!checkoutDone[k]) { checkoutDone[k] = true; visited++; AudioSynth.Play(Sfx.Success, 0.5f); SetTargets(); }
                    if (visited >= 3) ApplyResult(1f);
                    return;
                case 1:
                    if (it == nav) { OpenGame(MiniKind.Sliders, "Mid-course correction", "Hold the ship marker inside the shrinking tolerance ring."); return; }
                    break;
                case 2:
                    if (it == comms) { OpenGame(MiniKind.Peak, "Point the high-gain antenna", "Rotate the dish until the signal from Earth peaks."); return; }
                    break;
                case 3:
                    if (it == shelter) { sheltered = true; world.Actor.Pose = AstroPose.Sit; ApplyResult(1f); return; }
                    break;
                case 4:
                    if (it == galley)
                    {
                        if (world.Take("Food pack"))
                        {
                            foodDelivered++; world.Actor.SetCarry(world.Count("Food pack") > 0, Palette.Success);
                            AudioSynth.Play(Sfx.Success, 0.4f);
                            SetTargets();
                            if (foodDelivered >= 3) ApplyResult(1f);
                        }
                        else UIKit.Toast("Bring food packs from the Storage Locker.");
                        return;
                    }
                    break;
                case 6:
                    if (it == switchboard) { OpenGame(MiniKind.Switches, "Balance the power loads", "Keep the battery in its safe band."); return; }
                    break;
                case 8:
                    if (it == airlock) { OpenGame(MiniKind.Timing, "Tethered hull inspection", "Fasten three bolts on the replacement panel. Time each one."); return; }
                    break;
            }
            UIKit.Toast(it.Label + ": nothing to do here right now.");
        }

        private void OpenGame(MiniKind kind, string title, string why)
        {
            world.InputEnabled = false;
            MiniGame.Open(stage, kind, title, why, a => { world.InputEnabled = true; ApplyResult(a); });
        }

        private void OnLocker(Interactable it)
        {
            if (phase != Phase.Active || ev != 4) { UIKit.Toast("Food and water stocks. Sealed for now."); return; }
            if (world.Count("Food pack") + foodDelivered >= 3) { UIKit.Toast("You have enough packs. Take them to the Galley."); return; }
            if (world.Give("Food pack", Palette.Success)) { world.Actor.SetCarry(true, Palette.Success); SetTargets(); }
        }

        private void OnDoorPanel(Interactable it)
        {
            int index = doorPanels.IndexOf(it);
            if (index < 0) return;
            var d = world.Doors[index];
            d.Locked = !d.Locked;
            it.Label = d.Locked ? "Open bulkhead door (3 s)" : "Close bulkhead door (3 s)";
            AudioSynth.Play(Sfx.Whoosh, 0.4f, d.Locked ? 0.7f : 1.3f);
            UIKit.Toast(d.Locked ? "Bulkhead door sealed. That route is blocked." : "Bulkhead door open.");
        }

        // ---------- Strike ----------

        private void StartStrike()
        {
            int[] rooms = { ShipInterior.Cargo, ShipInterior.Engine, ShipInterior.Storage, ShipInterior.Galley };
            leakRoom = rooms[Random.Range(0, rooms.Length)];
            placed = 0;
            GameState.partsPlaced = 0; GameState.strikeSeconds = 0f;
            strikeActive = true;
            float hx = ShipInterior.RoomX(leakRoom) + 760f, hy = ShipInterior.FloorY + 210f;
            holeVisual = Draw.Node(world.Props, "Hull Breach", hx - 50f, hy - 50f, 100f, 100f);
            Draw.Shape(holeVisual, "Scorch", ProcTex.GlowCircle, -40f, -40f, 180f, 180f, new Color(0f, 0f, 0f, 0.7f));
            Draw.Shape(holeVisual, "Glowing Edge", ProcTex.Ring, 0f, 0f, 100f, 100f, Palette.MarsOrange);
            float size = 50f + 30f * Mathf.Clamp01(GameState.breachMultiplier);
            Draw.Shape(holeVisual, "Hole", ProcTex.Circle, 50f - size * 0.5f, 50f - size * 0.5f, size, size, new Color(0.01f, 0.01f, 0.03f));
            hole = world.AddItem("hole", "Weld a hull patch", hx, ShipInterior.FloorY, OnHole, 1.2f);
            vent = Particles.StartEmitter(ParticlePreset.AirVent, world.Front, new Vector2(hx, hy), 14f * GameSettings.Density);
            alarm = AudioSynth.PlayLoop(Sfx.Alarm, 0.35f);
            ShakeScreen(22f * GameSettings.Motion, 0.5f);

            // Scatter real patches and decoys in the other rooms.
            var pool = new List<int>();
            for (int i = 0; i < containers.Count; i++)
            {
                bool inLeakRoom = i / 2 == leakRoom;
                containers[i].Enabled = !inLeakRoom;
                containers[i].Label = "Search case";
                containers[i].Visual.gameObject.SetActive(!inLeakRoom);
                if (!inLeakRoom) pool.Add(i);
            }
            containerLoot.Clear();
            for (int i = 0; i < containers.Count; i++) containerLoot.Add(null);
            int real = GameState.partsAvailable;
            for (int n = 0; n < real + Balance.StrikeDecoyCount && pool.Count > 0; n++)
            {
                int pick = Random.Range(0, pool.Count);
                containerLoot[pool[pick]] = n < real ? "Hull patch" : DecoyNames[(n - real) % DecoyNames.Length];
                pool.RemoveAt(pick);
            }
        }

        private void OnSearch(Interactable it)
        {
            int i = containers.IndexOf(it);
            if (i < 0) return;
            string loot = containerLoot[i];
            if (loot == null) { UIKit.Toast("Empty."); it.Enabled = false; it.Visual.gameObject.SetActive(false); SetTargets(); return; }
            bool real = loot == "Hull patch";
            if (!world.Give(loot, real ? Palette.Sand : Palette.MutedText)) return;
            containerLoot[i] = null;
            it.Enabled = false; it.Visual.gameObject.SetActive(false);
            UIKit.Toast(real ? "Found a *hull patch*. Take it to the breach." : "Found a " + loot + ". Not useful. Drop it with Q.");
            world.Actor.SetCarry(world.Count("Hull patch") > 0, Palette.Sand);
            SetTargets();
        }

        private void OnHole(Interactable it)
        {
            if (!strikeActive) return;
            if (!world.Take("Hull patch")) { UIKit.Toast("You need a hull patch. Search the cases in other rooms."); return; }
            placed++;
            GameState.partsPlaced = placed;
            world.Actor.SetCarry(world.Count("Hull patch") > 0, Palette.Sand);
            AudioSynth.Play(Sfx.Weld, 0.8f);
            Particles.Emit(ParticlePreset.Sparks, world.Front, new Vector2(it.Pos.x, ShipInterior.FloorY + 210f), 18);
            if (placed >= GameState.partsNeeded) FinishStrike(placed);
            else if (placed >= GameState.partsAvailable) FinishStrike(placed);
            else SetTargets();
        }

        private bool LeakRoomSealed()
        {
            bool left = leakRoom == 0 || world.Doors[leakRoom - 1].Locked;
            bool right = leakRoom >= world.Doors.Count || world.Doors[leakRoom].Locked;
            return left && right;
        }

        private float CurrentLeak()
        {
            float leak = GameRules.LeakRate(GameState.breachMultiplier, placed, GameState.partsNeeded) * CampaignLeakScale;
            if (LeakRoomSealed()) leak *= DoorLeakFactor;
            return leak;
        }

        private void FinishStrike(int partsPlaced)
        {
            if (!strikeActive) return;
            placed = partsPlaced;
            GameState.partsPlaced = placed;
            bool sealedHull = placed >= GameState.partsNeeded;
            GameState.leakRate = GameRules.LeakRate(GameState.breachMultiplier, placed, GameState.partsNeeded);
            float fuelPenalty = GameRules.RepairFuelPenalty(GameState.strikeSeconds) * CampaignLeakScale;
            GameState.fuelLeft = Mathf.Max(0f, GameState.fuelLeft - fuelPenalty);
            if (!sealedHull) GameRules.DrainOxygen(Mathf.Min(GameState.oxygenLeft - 5f, GameState.leakRate * 8f));
            CampaignState.strikeDone = true;
            EndStrikeVisuals();
            for (int i = 0; i < world.Doors.Count; i++) { world.Doors[i].Locked = false; doorPanels[i].Label = "Close bulkhead door (3 s)"; }
            world.ClearInventory();
            world.Actor.SetCarry(false, Palette.Sand);
            float acc = Mathf.Clamp01(GameState.oxygenLeft / 100f) * (sealedHull ? 1f : 0.6f);
            Complete(acc, (sealedHull ? GameData.Text("strike.sealed") : GameData.Text("strike.partial")) +
                " Repair took *" + Mathf.RoundToInt(GameState.strikeSeconds) + " s*. Oxygen left: *" + Mathf.RoundToInt(GameState.oxygenLeft) +
                "%*. Fuel used to hold attitude: *" + fuelPenalty.ToString("0.0") + "*.");
            RefreshBars();
        }

        private void EndStrikeVisuals()
        {
            strikeActive = false;
            if (vent != null) { vent.Stop(); vent = null; }
            if (alarm != null) { AudioSynth.StopLoop(alarm); alarm = null; }
            if (hole != null) { hole.Enabled = false; hole.IsTarget = false; hole = null; }
            if (holeVisual != null)
            {
                // Leave a scorched, patched decal.
                var edge = holeVisual.Find("Glowing Edge");
                if (edge != null) edge.GetComponent<Image>().color = new Color(0.4f, 0.4f, 0.45f);
                var h = holeVisual.Find("Hole");
                if (h != null) h.GetComponent<Image>().color = new Color(0.55f, 0.5f, 0.42f);
                holeVisual = null;
            }
            for (int i = 0; i < containers.Count; i++) { containers[i].Enabled = false; if (containers[i].Visual != null) containers[i].Visual.gameObject.SetActive(false); }
            for (int r = 0; r < ship.Hazard.Length; r++) ship.Hazard[r].color = new Color(0.9f, 0.2f, 0.2f, 0f);
            if (vignette != null) vignette.color = Palette.WithAlpha(Palette.Rust, 0f);
        }

        // ---------- Tick ----------

        public override void Tick(float dt)
        {
            if (PauseMenu.IsOpen || AlertManager.ModalOpen) return;
            dt = Mathf.Min(dt, 0.05f);
            if (phase == Phase.Active || phase == Phase.Roam)
            {
                AlertManager.Supply("c.oxygen", "Oxygen", GameState.oxygenLeft / Balance.OxygenStart, "Seal the breach and close bulkhead doors to slow the leak.");
                AlertManager.Supply("c.fuel", "Fuel", GameState.fuelLeft / Mathf.Max(1f, GameRules.FuelCapacity()), "Landing fuel comes from what transit leaves over. Fly the next tasks carefully.");
                AlertManager.Supply("c.food", "Food", GameState.foodLeft / Mathf.Max(1f, GameRules.FoodStart()), "Rotate the food stock on Day 5 to slow the loss.");
                AlertManager.Supply("c.power", "Power", GameState.powerLeft / Balance.PowerStart, "Balance the loads in the Power Bay on Day 7.");
            }
            MiniGame.Tick(dt);
            windows.Tick(dt);
            bool overlay = MiniGame.IsOpen || windows.IsOpen || card.gameObject.activeSelf;
            // The Observation Deck is a full view: hide the ship and its HUD under it.
            if (hud.gameObject.activeSelf == windows.IsOpen)
            {
                hud.gameObject.SetActive(!windows.IsOpen);
                world.World.gameObject.SetActive(!windows.IsOpen);
            }
            world.InputEnabled = !overlay;
            world.SpeedFactor = world.Count("Hull patch") >= 2 ? 0.65f : 1f;
            world.Tick(dt);

            if (!overlay)
            {
                if (InputShim.Pressed(GameKey.Windows)) windows.Open(Progress01());
                if (InputShim.Pressed(GameKey.Drop)) DropLast();
            }

            if (phase == Phase.Active)
            {
                if (timer > 0f && !MiniGame.IsOpen)
                {
                    timer -= dt;
                    if (timer <= 0f) TimeUp();
                }
                if (ev == 5 && CampaignState.photos - photosAtStart >= 3) { windows.Close(); ApplyResult(1f); }
                if (ev == 7 && strikeActive) TickStrike(dt);
            }
            else if (phase == Phase.Roam)
            {
                roamTimer -= dt;
                if (roamTimer <= 0f && !overlay) BeginEvent();
            }

            // Room banner on entry.
            int room = world.FloorIndex == 1 ? ShipInterior.Deck : ShipInterior.RoomAt(world.Pos.x);
            if (room != lastRoom)
            {
                lastRoom = room;
                bannerLabel.Text = ShipInterior.Names[room];
                bannerLabel.Color = ShipInterior.AccentOf(room);
                world.Actor.SetRim(ShipInterior.AccentOf(room));
                Tween.To(0f, 1f, 0.3f, Ease.OutCubic, a => { if (bannerGroup != null) bannerGroup.alpha = a; });
                Tween.Delay(2.2f, () => Tween.To(1f, 0f, 0.5f, Ease.InOutSine, a => { if (bannerGroup != null && lastRoom == room) bannerGroup.alpha = a; }));
            }

            uiTimer -= dt;
            if (uiTimer <= 0f)
            {
                uiTimer = 0.2f;
                RefreshHud();
            }
            float mx = 14f + Mathf.Clamp01((world.Pos.x - ShipInterior.Left) / (ShipInterior.RoomW * 8f)) * 504f;
            mapDot.anchoredPosition = new Vector2(mx - 6f, world.FloorIndex == 1 ? 67f : 37f);
        }

        private void RefreshHud()
        {
            string goal = phase == Phase.Roam ? "Explore the ship, visit the Observation Deck, or press Next day. Next event in " + Mathf.CeilToInt(Mathf.Max(0f, roamTimer)) + " s."
                : Goal();
            if (goal != lastGoal) { lastGoal = goal; goalLabel.Text = goal; }
            string t = phase == Phase.Active && timer > 0f ? Mathf.CeilToInt(timer) + " s" : string.Empty;
            if (timerLabel.Text != t) timerLabel.Text = t;
            nextButton.gameObject.SetActive(phase == Phase.Roam);
            RefreshBars();
            Interactable target = null;
            for (int i = 0; i < world.Items.Count; i++) if (world.Items[i].IsTarget && world.Items[i].Enabled) { target = world.Items[i]; break; }
            mapTarget.gameObject.SetActive(target != null);
            if (target != null)
            {
                float tx = 14f + Mathf.Clamp01((target.Pos.x - ShipInterior.Left) / (ShipInterior.RoomW * 8f)) * 504f;
                mapTarget.anchoredPosition = new Vector2(tx - 11f, target.Pos.y > ShipInterior.FloorY + 10f ? 62f : 32f);
            }
        }

        private void RefreshBars()
        {
            SetBar(0, GameState.oxygenLeft, Balance.OxygenStart);
            SetBar(1, GameState.fuelLeft, Mathf.Max(1f, GameRules.FuelCapacity()));
            SetBar(2, GameState.foodLeft, Mathf.Max(1f, GameRules.FoodStart()));
            SetBar(3, GameState.powerLeft, Balance.PowerStart);
        }

        private void SetBar(int i, float value, float max)
        {
            float f = Mathf.Clamp01(value / max);
            barFill[i].rectTransform.sizeDelta = new Vector2(160f * f, 16f);
            barFill[i].color = f < 0.25f ? Palette.Danger : f < 0.5f ? Palette.Amber : Palette.Success;
            string s = Mathf.RoundToInt(value).ToString();
            if (barValue[i].Text != s) barValue[i].Text = s;
        }

        private void RefreshInventory()
        {
            for (int i = 0; i < WalkWorld.Slots; i++)
            {
                bool has = world.Inventory[i] != null;
                slotIcon[i].enabled = has;
                if (has) slotIcon[i].color = world.InventoryColor[i];
                slotLabel[i].Text = has ? world.Inventory[i] : (i + 1).ToString();
                slotLabel[i].Color = has ? Palette.Text : Palette.MutedText;
            }
        }

        private void DropLast()
        {
            for (int i = WalkWorld.Slots - 1; i >= 0; i--)
            {
                if (world.Inventory[i] == null) continue;
                // Decoys go first so a real patch is never dropped by accident.
                int drop = i;
                for (int k = 0; k < WalkWorld.Slots; k++) if (world.Inventory[k] != null && world.Inventory[k] != "Hull patch" && world.Inventory[k] != "Food pack") { drop = k; break; }
                UIKit.Toast("Dropped: " + world.Inventory[drop] + ".");
                world.Inventory[drop] = null;
                world.InventoryChanged?.Invoke();
                world.Actor.SetCarry(world.Count("Hull patch") + world.Count("Food pack") > 0, Palette.Sand);
                return;
            }
        }

        private void TimeUp()
        {
            switch (ev)
            {
                case 0: ApplyResult(0.4f + 0.2f * visited); break;
                case 3: ApplyResult(sheltered ? 1f : 0f); break;
                case 4: ApplyResult(foodDelivered / 3f * 0.9f); break;
                case 5: ApplyResult(Mathf.Clamp01((CampaignState.photos - photosAtStart) / 3f)); break;
            }
        }

        private void TickStrike(float dt)
        {
            float leak = CurrentLeak();
            GameState.strikeSeconds += dt;
            GameRules.DrainOxygen(leak * dt);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f * GameSettings.Motion);
            vignette.color = Palette.WithAlpha(Palette.Rust, 0.25f + 0.2f * pulse);
            for (int r = 0; r < ship.Hazard.Length; r++)
                ship.Hazard[r].color = new Color(0.9f, 0.2f, 0.2f, r == leakRoom ? 0.1f + 0.1f * pulse : 0f);
            if (GameState.oxygenLeft <= 0f)
            {
                EndStrikeVisuals();
                GameRules.LoseMission(GameData.Text("strike.lostReason"));
                phase = Phase.Result;
                ShowCard("Oxygen lost", "The breach was not sealed in time and the ship lost its air. " + Whys[7], "See the review");
            }
        }
    }
}
