// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Act 5, the Mars Base: one action per step (2 sols each). Deploy solar, set up the habitat, drive, collect samples,
    /// recharge and send data, while food, water and power drain and a dust storm may cut solar output.
    /// The landscape fills in as actions complete; the six-resource strip shows the whole mission at a glance.
    /// </summary>
    public sealed class BaseScreen : GameScreen
    {
        private enum BaseAction { DeploySolar, SetUpHabitat, Drive, Sample, Recharge, Send, Wait }

        private const int ActionCount = 7;
        private const float GroundHeight = 430f;
        private const float ObjectBaseY = 330f;
        private const float PowerCap = 100f;
        private const float EndDelaySeconds = 2.6f;
        private const float RoverStartX = 40f;
        private const float RoverTargetX = 420f;

        private static readonly Color SkyTop = new Color(0.45f, 0.27f, 0.2f);
        private static readonly Color SkyHorizon = new Color(0.9f, 0.66f, 0.46f);
        private static readonly Color Ground = new Color(0.45f, 0.19f, 0.12f);
        private static readonly Color Silhouette = new Color(0.16f, 0.08f, 0.08f);
        private static readonly string[] Titles =
            { "Deploy solar array", "Set up habitat", "Drive to target", "Collect sample", "Recharge", "Send data", "Wait" };

        private readonly UICard[] cards = new UICard[ActionCount];
        private readonly Image[] samplePips = new Image[Balance.MaxSamples];
        private readonly ResourceStrip strip = new ResourceStrip();

        private RectTransform fx;
        private RectTransform habitat;
        private RectTransform rover;
        private RectTransform solarArray;
        private Image stormTint;
        private Image sunGlow;
        private CanvasGroup stormBanner;
        private UILabel stormLabel;
        private UILabel header;
        private UILabel dataLabel;
        private UITypewriter ticker;
        private UIBar powerBar, waterBar, foodBar;
        private ParticleEmitter stormDust;
        private float supplyMax = 1f;
        private float time;
        private float endTimer;
        private bool ending;
        private int session;

        public override ScreenId Id => ScreenId.Base;
        public override bool ShowStarfield => false;

        public override void Build(RectTransform root)
        {
            BuildLandscape(root);
            var stage = C1Layout.Stage(root);

            header = UIKit.Label(stage, "MARS BASE", Style.HeadingSize, Palette.Text, true, TextAnchor.MiddleLeft);
            UIKit.Anchor(header.Rect, C1Layout.Anchors(40f, 18f, 1500f, 84f));

            var tickerPanel = C1Layout.Glass(stage, 40f, 100f, 1460f, 200f).rectTransform;
            C1Layout.Caption(tickerPanel, "MISSION CONTROL", Style.Padding, 8f);
            ticker = UIKit.TypewriterLabel(tickerPanel, Style.SmallSize + 2f, Palette.Text, TextAnchor.UpperLeft);
            UIKit.Stretch(ticker.Label.Rect, Style.Padding, 8f, Style.Padding, 40f);

            var supplies = C1Layout.Glass(stage, 40f, 220f, 500f, 640f).rectTransform;
            C1Layout.Caption(supplies, "SURFACE SUPPLIES");
            powerBar = SupplyBar(supplies, "POWER", 52f);
            waterBar = SupplyBar(supplies, "WATER", 132f);
            foodBar = SupplyBar(supplies, "FOOD", 212f);
            var trayLabel = UIKit.Label(supplies, "SAMPLE TRAY", 18f, Palette.MutedText, true, TextAnchor.UpperLeft);
            C1Layout.TopLeft(trayLabel.Rect, Style.Padding, 296f, 200f, 24f);
            for (int i = 0; i < samplePips.Length; i++)
            {
                var pip = UIKit.Rect("Sample", supplies);
                C1Layout.TopLeft(pip, 200f + i * 58f, 286f, 44f, 44f);
                var img = pip.gameObject.AddComponent<Image>();
                img.sprite = ProcTex.Circle;
                img.raycastTarget = false;
                UIKit.AddImage(pip, "Ring", ProcTex.Ring, Palette.Cyan);
                samplePips[i] = img;
            }
            dataLabel = UIKit.Label(supplies, string.Empty, 18f, Palette.Text, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(dataLabel.Rect, Style.Padding, 348f, 420f, 60f);

            var stripPanel = C1Layout.Glass(stage, 1480f, 100f, 1880f, 640f).rectTransform;
            C1Layout.Caption(stripPanel, "MISSION RESOURCES");
            var stripArea = UIKit.Rect("Strip", stripPanel);
            UIKit.Stretch(stripArea, 12f, 12f, 12f, 44f);
            strip.Build(stripArea, 1);

            var banner = C1Layout.Region(stage, "Storm Banner", 560f, 220f, 1420f, 290f);
            stormBanner = banner.gameObject.AddComponent<CanvasGroup>();
            var bannerBg = UIKit.AddRounded(banner, "Bg", Palette.WithAlpha(Palette.Danger, 0.85f), 14f);
            bannerBg.raycastTarget = false;
            stormLabel = UIKit.Label(banner, string.Empty, Style.BodySize, Palette.Text, true, TextAnchor.MiddleCenter);

            var row = UIKit.Row(C1Layout.Region(stage, "Actions", 40f, 812f, 1880f, 1044f), 12f);
            UIKit.Stretch(row);
            float width = (1840f - 12f * (ActionCount - 1)) / ActionCount;
            for (int i = 0; i < ActionCount; i++)
            {
                var action = (BaseAction)i;
                var card = UIKit.Card(row, Titles[i], string.Empty, true);
                UIKit.LayoutSize(card, width, 232f);
                card.Title.Size = 22f;
                card.Body.Size = 17f;
                UIKit.Stretch(card.Title.Rect, 14f, 0f, 10f, 14f);
                UIKit.Stretch(card.Body.Rect, 14f, 12f, 10f, 78f);
                card.OnClick = _ => Do(action);
                cards[i] = card;
            }
        }

        private UIBar SupplyBar(RectTransform panel, string label, float y)
        {
            var bar = UIKit.Bar(panel, label, Palette.ResourceGradient());
            bar.ShowValueAndMax = true;
            C1Layout.TopLeft((RectTransform)bar.transform, Style.Padding, y, 420f, Style.BarHeight);
            return bar;
        }

        private void BuildLandscape(RectTransform root)
        {
            UIKit.AddRaw(root, "Sky", ProcTex.GradientVertical(256, SkyTop, SkyHorizon), Color.white);
            var sun = UIKit.Rect("Sun", root);
            UIKit.PlaceCentered(sun, new Vector2(0.66f, 0.72f), Vector2.zero, new Vector2(240f, 240f));
            sunGlow = sun.gameObject.AddComponent<Image>();
            sunGlow.sprite = ProcTex.GlowCircle;
            sunGlow.color = new Color(1f, 0.96f, 0.88f, 0.95f);
            sunGlow.raycastTarget = false;
            var disc = UIKit.Rect("Sun Disc", sun);
            UIKit.PlaceCentered(disc, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
            var discImg = disc.gameObject.AddComponent<Image>();
            discImg.sprite = ProcTex.Circle;
            discImg.color = new Color(1f, 0.98f, 0.92f);
            discImg.raycastTarget = false;

            float[] hillX = { -820f, -330f, 260f, 760f };
            float[] hillSize = { 640f, 480f, 560f, 720f };
            for (int i = 0; i < hillX.Length; i++)
            {
                var hill = UIKit.Rect("Hill", root);
                UIKit.PlaceCentered(hill, new Vector2(0.5f, 0f), new Vector2(hillX[i], GroundHeight - hillSize[i] * 0.32f), new Vector2(hillSize[i] * 1.8f, hillSize[i]));
                var img = hill.gameObject.AddComponent<Image>();
                img.sprite = ProcTex.LargeCircle;
                img.color = Color.Lerp(Ground, SkyHorizon, 0.3f + 0.08f * i);
                img.raycastTarget = false;
            }
            var ground = UIKit.Rect("Ground", root);
            ground.anchorMin = Vector2.zero;
            ground.anchorMax = new Vector2(1f, 0f);
            ground.pivot = new Vector2(0.5f, 0f);
            ground.sizeDelta = new Vector2(0f, GroundHeight);
            var groundImg = ground.gameObject.AddComponent<RawImage>();
            groundImg.texture = ProcTex.GradientVertical(64, Ground, Ground * 0.5f);
            groundImg.raycastTarget = false;

            var bottom = new Vector2(0.5f, 0f);
            solarArray = UIKit.Rect("Solar Array", root);
            solarArray.anchorMin = solarArray.anchorMax = bottom;
            solarArray.pivot = new Vector2(0.5f, 0f);
            solarArray.anchoredPosition = new Vector2(-400f, ObjectBaseY);
            solarArray.sizeDelta = new Vector2(220f, 110f);
            for (int i = 0; i < 3; i++)
            {
                var panel = UIKit.Rect("Panel", solarArray);
                UIKit.Place(panel, bottom, new Vector2((i - 1) * 74f, 34f), new Vector2(66f, 44f));
                panel.pivot = new Vector2(0.5f, 0f);
                panel.localRotation = Quaternion.Euler(0f, 0f, 14f);
                var img = panel.gameObject.AddComponent<Image>();
                img.color = new Color(0.12f, 0.22f, 0.45f);
                img.raycastTarget = false;
                UIKit.AddBorder(panel, Palette.Cyan, 3f);
                var leg = UIKit.Rect("Leg", solarArray);
                UIKit.Place(leg, bottom, new Vector2((i - 1) * 74f, 0f), new Vector2(5f, 40f));
                leg.pivot = new Vector2(0.5f, 0f);
                var legImg = leg.gameObject.AddComponent<Image>();
                legImg.color = Silhouette;
                legImg.raycastTarget = false;
            }

            habitat = SceneryKit.Habitat(root, 300f, Silhouette);
            habitat.anchorMin = habitat.anchorMax = bottom;
            habitat.anchoredPosition = new Vector2(-110f, ObjectBaseY);
            rover = SceneryKit.Rover(root, 170f, Silhouette);
            rover.anchorMin = rover.anchorMax = bottom;

            fx = UIKit.Stretch(UIKit.Rect("FX", root));
            stormTint = UIKit.AddImage(root, "Storm Tint", null, new Color(0.62f, 0.36f, 0.2f, 0f));
        }

        // ---------------- Lifecycle ----------------

        public override void OnShow()
        {
            if (string.IsNullOrEmpty(GameState.siteId)) DevMenu.PrepareFor(ScreenId.Base);
            session++;
            ending = false;
            endTimer = 0f;
            supplyMax = Balance.SupplyMultiplier[GameRules.Difficulty()];
            GameState.solarEfficiency = GameRules.IsDustStormStep(GameState.step + 1) ? GameRules.DustStormEfficiency() : 1f;

            solarArray.localScale = GameState.solarDeployed ? Vector3.one : Vector3.zero;
            habitat.localScale = GameState.baseDeployed ? Vector3.one : Vector3.zero;
            rover.anchoredPosition = new Vector2(GameState.driven ? RoverTargetX : RoverStartX, ObjectBaseY - 30f);
            stormBanner.alpha = 0f;
            stormTint.color = new Color(0.62f, 0.36f, 0.2f, 0f);

            powerBar.SetInstant(GameState.surfacePower, PowerCap);
            waterBar.SetInstant(GameState.surfaceWater, Balance.SurfaceWaterStart * supplyMax);
            foodBar.SetInstant(GameState.surfaceFood, Balance.SurfaceFoodStart * supplyMax);
            ticker.Label.Color = Palette.Text;
            ticker.Play(GameData.Text("base.checklist"));
            Refresh();
        }

        public override void OnHide()
        {
            session++;
            stormDust?.Stop();
            stormDust = null;
            Particles.StopAll(fx);
        }

        // ---------------- Rules ----------------

        private static float Cost(BaseAction action)
        {
            switch (action)
            {
                case BaseAction.DeploySolar: return Balance.DeploySolarPower;
                case BaseAction.SetUpHabitat: return Balance.SetUpHabitatPower;
                case BaseAction.Drive: return GameRules.DrivePowerCost();
                case BaseAction.Sample: return GameRules.SamplePowerCost();
                case BaseAction.Send: return Balance.SendDataPower;
                default: return 0f;
            }
        }

        /// <summary>Returns null if the action can be taken, otherwise the reason it cannot.</summary>
        private static string Blocked(BaseAction action)
        {
            switch (action)
            {
                case BaseAction.DeploySolar:
                    if (GameState.solarDeployed) return "Already deployed.";
                    break;
                case BaseAction.SetUpHabitat:
                    if (GameState.baseDeployed) return "Already set up.";
                    break;
                case BaseAction.Drive:
                    if (GameState.driven) return "Already at the target.";
                    break;
                case BaseAction.Sample:
                    if (GameState.instrumentIds.Count == 0) return "No instruments on board.";
                    if (!GameState.baseDeployed) return "Set up the habitat first.";
                    if (!GameState.driven) return "Drive to the target first.";
                    if (GameState.samples >= Balance.MaxSamples) return "Sample tray is full.";
                    break;
                case BaseAction.Recharge:
                    if (!GameState.solarDeployed) return "Deploy the solar array first.";
                    break;
                case BaseAction.Send:
                    if (GameState.sendsUsed >= Balance.MaxDataSends) return "All " + Balance.MaxDataSends + " sends used.";
                    if (GameRules.DataWaiting() <= 0f) return "No data waiting. Collect a sample first.";
                    break;
            }
            float cost = Cost(action);
            if (cost > 0f && GameState.surfacePower - cost - Balance.PowerPerStep <= 0f)
                return "Not enough power (needs " + cost.ToString("0.#") + ").";
            return null;
        }

        private string Describe(BaseAction action)
        {
            switch (action)
            {
                case BaseAction.DeploySolar: return "Power -" + Balance.DeploySolarPower.ToString("0") + ". Lets you recharge.";
                case BaseAction.SetUpHabitat: return "Power -" + Balance.SetUpHabitatPower.ToString("0") + ". Needed before sampling.";
                case BaseAction.Drive:
                    return GameState.distanceToTargetKm.ToString("0.#") + " km. Power -" + GameRules.DrivePowerCost().ToString("0.#") + ". Needed before sampling.";
                case BaseAction.Sample:
                    return "Power -" + GameRules.SamplePowerCost().ToString("0.#") + ". +1 sample, +" + GameRules.DataPerSample().ToString("0") + " data.";
                case BaseAction.Recharge: return "Power +" + GameRules.RechargeAmount().ToString("0.#") + " from the Sun.";
                case BaseAction.Send:
                    return "Power -" + Balance.SendDataPower.ToString("0") + ". Returns up to " + GameRules.DownlinkPerSend().ToString("0") +
                           " data. Delay " + GameRules.SignalDelayMinutes(GameState.distanceMillionKm).ToString("0.0") + " min.";
                default: return "Rest for one step. Supplies still drain.";
            }
        }

        private void Do(BaseAction action)
        {
            if (ending || Blocked(action) != null) return;
            GameState.surfacePower -= Cost(action);
            switch (action)
            {
                case BaseAction.DeploySolar:
                    GameState.solarDeployed = true;
                    Pop(solarArray);
                    Say("Solar array deployed. Mars gets about 43 percent of Earth's sunlight, so recharge often.");
                    break;
                case BaseAction.SetUpHabitat:
                    GameState.baseDeployed = true;
                    Pop(habitat);
                    Say("Habitat is up. The crew has a safe place to work.");
                    break;
                case BaseAction.Drive:
                    GameState.driven = true;
                    Tween.To(RoverStartX, RoverTargetX, 1.2f, Ease.InOutSine, x => rover.anchoredPosition = new Vector2(x, ObjectBaseY - 30f));
                    Particles.Emit(ParticlePreset.Dust, fx, fx.InverseTransformPoint(rover.position), 14, 150f);
                    Say("Rover at the science target after " + GameState.distanceToTargetKm.ToString("0.#") + " km.");
                    break;
                case BaseAction.Sample:
                    GameState.samples = Mathf.Min(Balance.MaxSamples, GameState.samples + 1);
                    GameState.dataGenerated += GameRules.DataPerSample();
                    Particles.Emit(ParticlePreset.Sparks, fx, fx.InverseTransformPoint(rover.position) + new Vector3(0f, 40f, 0f), 14, 90f);
                    AudioSynth.Play(Sfx.Weld, 0.6f);
                    Say("Sample " + GameState.samples + " sealed. " + GameRules.DataWaiting().ToString("0") + " data units are waiting to be sent.");
                    break;
                case BaseAction.Recharge:
                    GameState.surfacePower = Mathf.Min(PowerCap, GameState.surfacePower + GameRules.RechargeAmount());
                    Tween.To(1.5f, 1f, 0.6f, Ease.OutCubic, s => sunGlow.rectTransform.localScale = new Vector3(s, s, 1f));
                    Say("Batteries recharging from the Sun.");
                    break;
                case BaseAction.Send:
                    SendData();
                    break;
                default:
                    Say("The crew rests. Food and water keep draining.");
                    break;
            }
            EndStep();
        }

        private void SendData()
        {
            float sent = Mathf.Min(GameRules.DataWaiting(), GameRules.DownlinkPerSend());
            GameState.dataReturned += sent;
            GameState.sendsUsed++;
            GameState.dataSent = true;
            float delay = GameRules.SignalDelayMinutes(GameState.distanceMillionKm);
            AudioSynth.Play(Sfx.RadioBlip);
            Say(GameData.Text("base.transmitting").Replace("{X}", delay.ToString("0.0")));
            int token = session;
            Tween.Delay(Mathf.Max(1.5f, GameRules.CompressedDelaySeconds(delay)), () =>
            {
                if (token != session) return;
                AudioSynth.Play(Sfx.RadioBlip);
                UIKit.Toast(GameData.Text("base.reply") + " (" + sent.ToString("0") + " data units)", 2.4f);
            });
        }

        private void EndStep()
        {
            GameState.surfaceFood -= Balance.FoodPerStep;
            GameState.surfaceWater -= Balance.WaterPerStep;
            GameState.surfacePower -= Balance.PowerPerStep;
            GameState.step++;

            bool storm = GameRules.IsDustStormStep(GameState.step + 1);
            if (storm && GameState.solarEfficiency >= 1f)
            {
                GameState.stormSeen = true;
                AudioSynth.Play(Sfx.Alarm, 0.4f);
                ShakeScreen(8f, 0.4f);
            }
            GameState.solarEfficiency = storm ? GameRules.DustStormEfficiency() : 1f;

            if (GameState.surfaceFood <= 0f || GameState.surfaceWater <= 0f || GameState.surfacePower <= 0f)
            {
                string what = GameState.surfacePower <= 0f ? "power" : GameState.surfaceWater <= 0f ? "water" : "food";
                GameRules.LoseMission("the base ran out of " + what);
                AudioSynth.Play(Sfx.Fail);
                ticker.Label.Color = Palette.Danger;
                Say("The base has run out of " + what + ". Contact lost.");
                End();
            }
            else if (GameState.step >= GameRules.TotalBaseSteps())
            {
                AudioSynth.Play(Sfx.Success);
                Say("Sol " + GameRules.SolForStep(GameState.step) + ". Surface mission complete. Preparing the debrief.");
                End();
            }
            Refresh();
        }

        private void End()
        {
            ending = true;
            endTimer = 0f;
            GameRules.ComputeScores();
        }

        // ---------------- Display ----------------

        private void Refresh()
        {
            int total = GameRules.TotalBaseSteps();
            header.Text = "MARS BASE   <color=#38E1FF>Sol " + GameRules.SolForStep(GameState.step) + " of " + GameRules.SolForStep(total) +
                          "  ·  step " + Mathf.Min(GameState.step + 1, total) + " of " + total + "</color>";
            for (int i = 0; i < ActionCount; i++)
            {
                var action = (BaseAction)i;
                string blocked = ending ? "Mission phase over." : Blocked(action);
                cards[i].Interactable = blocked == null;
                cards[i].Body.Text = blocked ?? Describe(action);
                cards[i].Body.Color = blocked == null ? Palette.Text : Palette.Amber;
            }
            for (int i = 0; i < samplePips.Length; i++)
                samplePips[i].color = i < GameState.samples ? Palette.Amber : Palette.WithAlpha(Palette.SpaceNavy, 0.6f);
            dataLabel.Text = "Data generated " + GameState.dataGenerated.ToString("0") + "  ·  returned " + GameState.dataReturned.ToString("0") +
                             "\nSends used " + GameState.sendsUsed + " of " + Balance.MaxDataSends;

            bool storm = GameState.solarEfficiency < 1f;
            stormLabel.Text = GameData.Text("base.dustStorm") + "  (x" + GameState.solarEfficiency.ToString("0.0") + ")";
            if (storm && stormDust == null)
            {
                stormDust = Particles.StartEmitter(ParticlePreset.Dust, fx, Vector2.zero, 9f, 0f);
                stormDust.Area = new Vector2(900f, 300f);
                Say(GameData.Text("base.dustStorm"));
            }
            else if (!storm && stormDust != null)
            {
                stormDust.Stop();
                stormDust = null;
            }

            float capacity = Mathf.Max(1f, GameState.capacity);
            float delay = GameRules.SignalDelayMinutes(GameState.distanceMillionKm);
            strip.Set(ResourceKind.Mass, GameState.massUsed / capacity, GameState.massUsed.ToString("0") + " / " + capacity.ToString("0"));
            strip.Set(ResourceKind.Power, GameState.surfacePower / Balance.SurfacePowerStart, GameState.surfacePower.ToString("0") + " power",
                GameState.surfacePower < Balance.SurfacePowerStart * Style.WarningFraction);
            strip.Set(ResourceKind.Budget, GameState.budgetLeft / GameRules.StartingBudget(), GameState.budgetLeft.ToString("0") + " left");
            strip.Set(ResourceKind.Data, GameRules.DataFraction(),
                GameState.dataReturned.ToString("0") + " / " + GameState.dataGenerated.ToString("0") + " home",
                GameState.dataGenerated > 0f && GameRules.DataFraction() < Style.WarningFraction);
            strip.Set(ResourceKind.Comms, 1f - (float)GameState.sendsUsed / Balance.MaxDataSends,
                delay.ToString("0.0") + " min · " + GameRules.DownlinkPerSend().ToString("0") + "/send");
            strip.Set(ResourceKind.Time, 1f - (float)GameState.step / total, (total - GameState.step) + " steps left",
                total - GameState.step <= 2);
            strip.SetCritical(ResourceKind.Power, true);
        }

        public override void Tick(float dt)
        {
            AlertManager.Supply("b.power", "Power", GameState.surfacePower / PowerCap, "Use *Recharge* before the next task.");
            AlertManager.Supply("b.water", "Water", GameState.surfaceWater / (Balance.SurfaceWaterStart * supplyMax), "Every step uses water. Finish the key tasks first.");
            AlertManager.Supply("b.food", "Food", GameState.surfaceFood / (Balance.SurfaceFoodStart * supplyMax), "Every step uses food. Finish the key tasks first.");
            time += dt;
            powerBar.SetValue(GameState.surfacePower, PowerCap);
            waterBar.SetValue(GameState.surfaceWater, Balance.SurfaceWaterStart * supplyMax);
            foodBar.SetValue(GameState.surfaceFood, Balance.SurfaceFoodStart * supplyMax);
            strip.Tick(dt);

            bool storm = GameState.solarEfficiency < 1f;
            float k = 1f - Mathf.Exp(-3f * dt);
            float wave = 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI * 2f);
            stormBanner.alpha = Mathf.Lerp(stormBanner.alpha, storm ? 0.75f + 0.25f * wave : 0f, k * 2f);
            var tint = stormTint.color;
            tint.a = Mathf.Lerp(tint.a, storm ? 0.45f : 0f, k);
            stormTint.color = tint;
            sunGlow.color = new Color(1f, 0.96f, 0.88f, (storm ? 0.4f : 0.85f) + 0.1f * wave);

            if (!ending) return;
            endTimer += dt;
            if (endTimer >= EndDelaySeconds)
            {
                endTimer = float.MinValue;
                Go(ScreenNames.Debrief);
            }
        }

        private void Say(string line) => ticker.Play(line, 70f);

        private static void Pop(RectTransform rt)
        {
            AudioSynth.Play(Sfx.Success, 0.5f);
            Tween.To(0f, 1f, 0.5f, Ease.OutBack, s => rt.localScale = new Vector3(s, s, 1f));
        }
    }
}
