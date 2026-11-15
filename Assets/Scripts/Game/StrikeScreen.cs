// AI-assisted: Claude Code
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Act 3, the hull strike: a ship cutaway with 8 searchable rooms hiding repair parts and decoys, a glowing breach
    /// venting air, and an inventory tray. Drag (or click) parts onto the breach to cut the leak before oxygen runs out.
    /// Writes partsPlaced, leakRate, strikeSeconds and the fuel penalty into GameState, then resumes Transit.
    /// </summary>
    public sealed class StrikeScreen : GameScreen
    {
        private const float JudgeSearchSeconds = 0.4f;
        private const float EndDelaySeconds = 2.4f;
        private const float ChipWidth = 190f;
        private const float ChipHeight = 120f;
        private const float ChipGap = 14f;
        private const float MaxShownMinutes = 99f;
        private const float VentRatePerLeak = 28f;
        private const int RoomColumns = 4;

        private static readonly string[] RoomNames =
            { "Bridge", "Galley", "Lab", "Engine Room", "Cargo Bay", "Crew Quarters", "Storage Locker", "Airlock" };
        private static readonly string[] PartNames =
            { "Patch Plate", "Sealant Canister", "Bolt Kit", "Insulation Foam", "Clamp Ring", "Weld Torch" };
        private static readonly string[] PartArt =
            { "part_patch", "part_sealant", "part_bolts", "part_foam", "part_clamp", "part_torch" };
        private static readonly string[] DecoyNames = { "Unlabelled Cable", "Crew Photo", "Duct-Taped Tablet" };
        private static readonly Color[] PartColors =
            { Palette.Cyan, Palette.Amber, Palette.MutedText, Palette.Success, Palette.MarsOrange, Palette.Danger };

        private enum Phase { Active, Ending, Done }

        private sealed class Room
        {
            public KitButton Button;
            public UILabel Status;
            public RectTransform Ring;
            public readonly List<int> Items = new List<int>(); // >= 0 part index, < 0 decoy (-1 - index)
            public bool Searched;
        }

        private readonly Room[] rooms = new Room[RoomNames.Length];
        private readonly List<StrikePartChip> chips = new List<StrikePartChip>();
        private readonly List<GameObject> patches = new List<GameObject>();

        private RectTransform stage;
        private RectTransform tray;
        private RectTransform breach;
        private RectTransform fx;
        private Image breachGlow;
        private Image vignette;
        private UIBar oxygenBar;
        private UILabel countdown;
        private UILabel leakLabel;
        private UILabel partsLabel;
        private UITypewriter ticker;
        private ParticleEmitter vent;
        private AudioSource alarm;

        private Phase phase;
        private float phaseTime;
        private float time;
        private Room searching;
        private float searchLeft;
        private int partsFound;
        private int placed;
        private int lastCountdownKey;
        private ScreenId exitTo;

        public override ScreenId Id => ScreenId.Strike;

        public override void Build(RectTransform root)
        {
            stage = C1Layout.Stage(root);

            var title = UIKit.Label(stage, "HULL BREACH", Style.HeadingSize, Palette.Danger, true, TextAnchor.MiddleLeft);
            UIKit.Anchor(title.Rect, C1Layout.Anchors(40f, 18f, 600f, 84f));
            ticker = UIKit.TypewriterLabel(stage, Style.SmallSize, Palette.Text, TextAnchor.MiddleLeft);
            UIKit.Anchor(ticker.Label.Rect, C1Layout.Anchors(420f, 18f, 1600f, 84f));

            BuildCutaway();
            BuildStatus();

            tray = C1Layout.Glass(stage, 40f, 800f, 1880f, 1044f).rectTransform;
            C1Layout.Caption(tray, "INVENTORY  ·  drag a part onto the breach, or click it", Style.Padding, 12f, 900f);

            vignette = UIKit.Vignette(root, Palette.WithAlpha(Palette.Danger, 0f));
        }

        private void BuildCutaway()
        {
            var panel = C1Layout.Glass(stage, 40f, 104f, 1320f, 780f).rectTransform;
            C1Layout.Caption(panel, "SHIP CUTAWAY  ·  search rooms for repair parts");

            var hull = UIKit.Rect("Hull", panel);
            UIKit.Stretch(hull, 28f, 28f, 170f, 56f);
            var art = ProcTex.Override("ship_cutaway");
            var hullImg = hull.gameObject.AddComponent<Image>();
            hullImg.raycastTarget = false;
            if (art != null) hullImg.sprite = art;
            else
            {
                hullImg.color = new Color(0.2f, 0.25f, 0.36f, 0.9f);
                UIKit.MakeRounded(hullImg, ProcTex.RoundedFill, 60f);
                UIKit.AddBorder(hull, new Color(0.7f, 0.78f, 0.9f, 0.8f), 60f);
            }

            int rowsCount = RoomNames.Length / RoomColumns;
            for (int i = 0; i < RoomNames.Length; i++)
            {
                int col = i % RoomColumns;
                int row = i / RoomColumns;
                int index = i;
                var button = UIKit.Button(hull, RoomNames[i], ButtonStyle.Secondary, () => Search(index));
                var rt = (RectTransform)button.transform;
                rt.anchorMin = new Vector2(0.04f + col * 0.23f, 1f - 0.08f - (row + 1) * (0.84f / rowsCount));
                rt.anchorMax = new Vector2(0.04f + (col + 1) * 0.23f, 1f - 0.08f - row * (0.84f / rowsCount));
                rt.offsetMin = new Vector2(10f, 10f);
                rt.offsetMax = new Vector2(-10f, -10f);
                button.Label.Align = TextAnchor.UpperCenter;
                UIKit.Stretch(button.Label.Rect, 8f, 8f, 8f, 18f);
                var status = UIKit.Label(rt, string.Empty, 18f, Palette.MutedText, false, TextAnchor.LowerCenter);
                UIKit.Stretch(status.Rect, 8f, 18f, 8f, 8f);
                var ring = UIKit.Rect("Search Ring", rt);
                UIKit.PlaceCentered(ring, new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(110f, 110f));
                var ringImg = ring.gameObject.AddComponent<Image>();
                ringImg.sprite = ProcTex.Ring;
                ringImg.color = Palette.Cyan;
                ringImg.raycastTarget = false;
                var sweep = UIKit.Rect("Sweep", ring);
                UIKit.PlaceCentered(sweep, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(22f, 22f));
                var sweepImg = sweep.gameObject.AddComponent<Image>();
                sweepImg.sprite = ProcTex.GlowCircle;
                sweepImg.color = Palette.Text;
                sweepImg.raycastTarget = false;
                ring.gameObject.SetActive(false);
                rooms[i] = new Room { Button = button, Status = status, Ring = ring };
            }

            // The breach sits on the hull's right edge; particles vent to the right.
            fx = UIKit.Stretch(UIKit.Rect("FX", panel));
            breach = UIKit.Rect("Breach", panel);
            UIKit.Place(breach, new Vector2(1f, 0.5f), new Vector2(-40f, -10f), new Vector2(190f, 280f));
            var hit = breach.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = false;
            var glowRt = UIKit.Rect("Glow", breach);
            UIKit.Stretch(glowRt, -60f, -40f, -60f, -40f);
            breachGlow = glowRt.gameObject.AddComponent<Image>();
            breachGlow.sprite = ProcTex.GlowCircle;
            breachGlow.color = Palette.WithAlpha(Palette.Danger, 0.8f);
            breachGlow.raycastTarget = false;
            var breachArt = ProcTex.Override("hull_breach");
            if (breachArt != null) UIKit.AddImage(breach, "Art", breachArt, Color.white).preserveAspect = true;
            else
            {
                float[] angles = { 12f, -24f, 38f, -8f, 61f };
                float[] lengths = { 200f, 150f, 120f, 90f, 80f };
                for (int i = 0; i < angles.Length; i++)
                {
                    var crack = UIKit.Rect("Crack", breach);
                    UIKit.PlaceCentered(crack, new Vector2(0.5f, 0.5f), new Vector2(i * 6f - 12f, i * 10f - 20f), new Vector2(16f - i * 2f, lengths[i]));
                    crack.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
                    var img = crack.gameObject.AddComponent<Image>();
                    img.color = new Color(0.02f, 0.02f, 0.05f);
                    img.raycastTarget = false;
                    UIKit.MakeRounded(img, ProcTex.RoundedFill, 4f);
                }
            }
            var label = UIKit.Label(breach, "BREACH\ndrop parts here", 18f, Palette.Text, true, TextAnchor.LowerCenter);
            UIKit.Stretch(label.Rect, -30f, -44f, -30f, 0f);
        }

        private void BuildStatus()
        {
            var panel = C1Layout.Glass(stage, 1340f, 104f, 1880f, 780f).rectTransform;
            C1Layout.Caption(panel, "LIFE SUPPORT");
            oxygenBar = UIKit.Bar(panel, "OXYGEN", Palette.ResourceGradient());
            C1Layout.TopLeft((RectTransform)oxygenBar.transform, 30f, 60f, 480f, Style.BarHeight);

            var cdCaption = UIKit.Label(panel, "TIME UNTIL OXYGEN RUNS OUT", 18f, Palette.MutedText, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(cdCaption.Rect, 30f, 160f, 480f, 24f);
            countdown = UIKit.Label(panel, string.Empty, Style.TitleSize, Palette.Amber, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(countdown.Rect, 30f, 184f, 480f, 90f);
            leakLabel = UIKit.Label(panel, string.Empty, Style.SmallSize, Palette.Text, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(leakLabel.Rect, 30f, 290f, 480f, 60f);
            partsLabel = UIKit.Label(panel, string.Empty, Style.BodySize, Palette.Cyan, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(partsLabel.Rect, 30f, 372f, 480f, 80f);

            var lesson = UIKit.Label(panel,
                "Shielding you chose in the Design Room sets how big this breach is. Spare parts set how many repairs you can make.",
                18f, Palette.MutedText, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(lesson.Rect, 30f, 500f, 480f, 150f);
            UIKit.Tooltip(lesson.Rect.gameObject, GameData.Text("learn.shielding.body"));
        }

        // ---------------- Lifecycle ----------------

        public override void OnShow()
        {
            if (string.IsNullOrEmpty(GameState.rocketId))
            {
                Debug.LogWarning("[MarsMission] Strike opened without a ship design; preparing the 'balanced' preset.");
                DevMenu.PrepareFor(ScreenId.Strike);
            }
            for (int i = 0; i < chips.Count; i++) if (chips[i] != null) Object.Destroy(chips[i].gameObject);
            chips.Clear();
            for (int i = 0; i < patches.Count; i++) if (patches[i] != null) Object.Destroy(patches[i]);
            patches.Clear();

            phase = Phase.Active;
            phaseTime = 0f;
            searching = null;
            partsFound = 0;
            placed = 0;
            lastCountdownKey = int.MinValue;
            GameState.partsPlaced = 0;
            GameState.strikeSeconds = 0f;
            HideItems();

            oxygenBar.SetInstant(GameState.oxygenLeft, Balance.OxygenStart);
            ticker.Label.Color = Palette.Danger;
            ticker.Play(GameData.Text("strike.alert"), UITypewriter.DefaultCharsPerSecond, true, () =>
                Tween.Delay(1.2f, () =>
                {
                    if (phase != Phase.Active) return;
                    ticker.Label.Color = Palette.Text;
                    ticker.Play(GameData.Text("strike.search"));
                }));

            vent = Particles.StartEmitter(ParticlePreset.AirVent, fx, BreachPoint(), VentRatePerLeak, 0f);
            alarm = AudioSynth.PlayLoop(Sfx.Alarm, 0.35f);
            ShakeScreen(24f, 0.7f);
            var starfield = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (starfield != null) starfield.SetSpeed(0.6f);
            UpdateReadouts();
        }

        public override void OnHide()
        {
            vent?.Stop();
            vent = null;
            AudioSynth.StopLoop(alarm);
            alarm = null;
            Particles.StopAll(fx);
        }

        /// <summary>Spreads the real parts and three decoys randomly across the rooms.</summary>
        private void HideItems()
        {
            for (int i = 0; i < rooms.Length; i++)
            {
                rooms[i].Items.Clear();
                rooms[i].Searched = false;
                rooms[i].Button.Interactable = true;
                rooms[i].Status.Text = "Tap to search";
                rooms[i].Status.Color = Palette.MutedText;
                rooms[i].Ring.gameObject.SetActive(false);
            }
            for (int i = 0; i < GameState.partsAvailable; i++)
                rooms[Random.Range(0, rooms.Length)].Items.Add(i % PartNames.Length);
            for (int i = 0; i < Balance.StrikeDecoyCount; i++)
                rooms[Random.Range(0, rooms.Length)].Items.Add(-1 - (i % DecoyNames.Length));
            // Shuffle each room so decoys and parts come out in random order.
            for (int r = 0; r < rooms.Length; r++)
            {
                var list = rooms[r].Items;
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (list[i], list[j]) = (list[j], list[i]);
                }
            }
        }

        // ---------------- Search and repair ----------------

        private void Search(int index)
        {
            if (phase != Phase.Active || searching != null) return;
            var room = rooms[index];
            searching = room;
            searchLeft = GameState.judgeMode ? JudgeSearchSeconds : Balance.RoomSearchSeconds;
            room.Ring.gameObject.SetActive(true);
            room.Status.Text = "Searching...";
            room.Status.Color = Palette.Cyan;
            AudioSynth.Play(Sfx.Whoosh, 0.5f);
        }

        private void FinishSearch()
        {
            var room = searching;
            searching = null;
            room.Ring.gameObject.SetActive(false);
            if (room.Items.Count == 0)
            {
                room.Status.Text = "EMPTY";
                room.Status.Color = Palette.MutedText;
                room.Button.Interactable = false;
                if (!room.Searched) UIKit.Toast("Nothing useful in the " + room.Button.Text + ".", 1.6f);
                room.Searched = true;
                return;
            }
            room.Searched = true;
            int item = room.Items[room.Items.Count - 1];
            room.Items.RemoveAt(room.Items.Count - 1);
            if (item >= 0)
            {
                AddChip(item);
                partsFound++;
                AudioSynth.Play(Sfx.Success, 0.6f);
                UIKit.Toast("Found: " + PartNames[item] + ". Drag it onto the breach.", 1.8f);
            }
            else
            {
                AudioSynth.Play(Sfx.Fail, 0.4f);
                UIKit.Toast("Just a decoy: " + DecoyNames[-1 - item] + ".", 1.6f);
            }
            room.Status.Text = "Search again";
            room.Status.Color = Palette.Text;
        }

        private void AddChip(int part)
        {
            var rt = UIKit.Rect("Part " + PartNames[part], tray);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(ChipWidth, ChipHeight);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = Palette.WithAlpha(Palette.PanelOpaque, 0.95f);
            bg.raycastTarget = true;
            UIKit.MakeRounded(bg, ProcTex.RoundedFill, 14f);
            UIKit.AddGlow(rt, Palette.WithAlpha(PartColors[part], 0.5f), 14f);
            UIKit.AddBorder(rt, PartColors[part], 14f);

            var icon = UIKit.Rect("Icon", rt);
            UIKit.PlaceCentered(icon, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(56f, 56f));
            var art = ProcTex.Override(PartArt[part]);
            var iconImg = icon.gameObject.AddComponent<Image>();
            iconImg.raycastTarget = false;
            iconImg.sprite = art != null ? art : ProcTex.Circle;
            iconImg.color = art != null ? Color.white : PartColors[part];
            if (art == null) UIKit.AddImage(icon, "Ring", ProcTex.Ring, Palette.Text);
            var name = UIKit.Label(rt, PartNames[part], 18f, Palette.Text, true, TextAnchor.LowerCenter);
            UIKit.Stretch(name.Rect, 6f, 10f, 6f, 6f);

            var chip = rt.gameObject.AddComponent<StrikePartChip>();
            chip.DropTarget = breach;
            chip.OnPlaced = PlaceChip;
            chips.Add(chip);
            LayoutChips();
            Tween.To(0.3f, 1f, 0.35f, Ease.OutBack, s => { if (rt != null) rt.localScale = new Vector3(s, s, 1f); });
        }

        private void LayoutChips()
        {
            int slot = 0;
            for (int i = 0; i < chips.Count; i++)
            {
                if (chips[i] == null) continue;
                chips[i].SetHome(new Vector2(Style.Padding + ChipWidth * 0.5f + slot * (ChipWidth + ChipGap), 20f + ChipHeight * 0.5f));
                slot++;
            }
        }

        private void PlaceChip(StrikePartChip chip)
        {
            if (phase != Phase.Active) return;
            chips.Remove(chip);
            Object.Destroy(chip.gameObject);
            LayoutChips();
            placed++;
            GameState.partsPlaced = placed;

            // A welded plate appears over the breach.
            var plate = UIKit.Rect("Weld Plate", breach);
            UIKit.PlaceCentered(plate, new Vector2(0.5f, 0.5f), new Vector2(Random.Range(-20f, 20f), Random.Range(-70f, 70f)), new Vector2(120f, 64f));
            plate.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            var img = plate.gameObject.AddComponent<Image>();
            img.color = new Color(0.62f, 0.68f, 0.78f);
            img.raycastTarget = false;
            UIKit.MakeRounded(img, ProcTex.RoundedFill, 8f);
            UIKit.AddBorder(plate, Palette.Amber, 8f);
            patches.Add(plate.gameObject);
            Tween.To(1.5f, 1f, 0.3f, Ease.OutBack, s => { if (plate != null) plate.localScale = new Vector3(s, s, 1f); });

            Particles.Emit(ParticlePreset.Sparks, fx, BreachPoint(), 26, 180f);
            AudioSynth.Play(Sfx.Weld);
            ShakeScreen(8f, 0.25f);

            if (placed >= GameState.partsNeeded) Finish(true);
            else if (placed >= GameState.partsAvailable) Finish(false);
        }

        private void Finish(bool sealedFully)
        {
            phase = Phase.Ending;
            phaseTime = 0f;
            exitTo = ScreenId.Transit;
            GameState.leakRate = CurrentLeak();
            GameState.fuelLeft = Mathf.Max(0f, GameState.fuelLeft - GameRules.RepairFuelPenalty(GameState.strikeSeconds));
            AudioSynth.StopLoop(alarm);
            alarm = null;
            AudioSynth.Play(sealedFully ? Sfx.Success : Sfx.Fail, 0.8f);
            string line = GameData.Text(sealedFully ? "strike.sealed" : "strike.partial");
            UIKit.Toast(line, 2.2f);
            ticker.Label.Color = sealedFully ? Palette.Success : Palette.Amber;
            ticker.Play(line);
            if (sealedFully) vent?.Stop();
        }

        private void Lose()
        {
            phase = Phase.Ending;
            phaseTime = 0f;
            exitTo = ScreenId.Debrief;
            GameState.leakRate = CurrentLeak();
            GameRules.LoseMission(GameData.Text("strike.lostReason"));
            AudioSynth.StopLoop(alarm);
            alarm = null;
            AudioSynth.Play(Sfx.Fail);
            ShakeScreen(18f, 0.6f);
            UIKit.Toast("Oxygen depleted. The hull breach was unrecoverable.", 2.4f);
            ticker.Label.Color = Palette.Danger;
            ticker.Play("Oxygen depleted. Contact with the crew has been lost.");
        }

        // ---------------- Tick ----------------

        public override void Tick(float dt)
        {
            if (AlertManager.ModalOpen || PauseMenu.IsOpen) return;
            AlertManager.Supply("s.oxygen", "Oxygen", GameState.oxygenLeft / Balance.OxygenStart, "Weld every patch you have found onto the breach *now*.");
            time += dt;
            phaseTime += dt;
            float wave = 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 3f);
            float leak = CurrentLeak();

            if (phase == Phase.Active)
            {
                GameState.strikeSeconds += dt;
                GameRules.DrainOxygen(leak * dt);
                if (searching != null)
                {
                    searching.Ring.localRotation = Quaternion.Euler(0f, 0f, -time * 420f);
                    searchLeft -= dt;
                    if (searchLeft <= 0f) FinishSearch();
                }
                if (GameState.oxygenLeft <= 0f) Lose();
            }
            else if (phase == Phase.Ending && phaseTime >= EndDelaySeconds)
            {
                phase = Phase.Done;
                Go(exitTo);
            }

            float danger = Mathf.Clamp01(leak / Balance.LeakBasePerSecond);
            vignette.color = Palette.WithAlpha(Palette.Danger, (0.15f + 0.45f * danger) * wave * (leak > 0f ? 1f : 0f));
            breachGlow.color = Palette.WithAlpha(leak > 0f ? Palette.Danger : Palette.Success, 0.35f + 0.5f * wave);
            if (vent != null) vent.Rate = VentRatePerLeak * leak + (leak > 0f ? 6f : 0f);
            oxygenBar.SetValue(GameState.oxygenLeft, Balance.OxygenStart);
            UpdateReadouts();
        }

        private float CurrentLeak() => GameRules.LeakRate(GameState.breachMultiplier, placed, GameState.partsNeeded);

        private Vector2 BreachPoint() => fx.InverseTransformPoint(breach.position);

        private void UpdateReadouts()
        {
            float leak = CurrentLeak();
            float minutes = leak > 0.0001f
                ? Mathf.Min(MaxShownMinutes, GameRules.InGameMinutesRemaining(GameState.oxygenLeft / leak))
                : MaxShownMinutes;
            int key = Mathf.RoundToInt(minutes * 10f) * 100 + placed * 10 + partsFound;
            if (key == lastCountdownKey) return;
            lastCountdownKey = key;
            countdown.Text = leak > 0.0001f ? minutes.ToString("0.0") + " min" : "STABLE";
            countdown.Color = leak <= 0.0001f ? Palette.Success : minutes < 4f ? Palette.Danger : Palette.Amber;
            leakLabel.Text = "Leak rate: " + leak.ToString("0.00") + " % oxygen per second\nBreach size x" +
                             GameState.breachMultiplier.ToString("0.00") + " (from your shielding)";
            partsLabel.Text = "Parts welded: " + placed + " of " + GameState.partsNeeded + " needed\nParts found: " +
                              partsFound + " of " + GameState.partsAvailable + " on board";
        }
    }
}
