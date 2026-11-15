// AI-assisted: Claude Code
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Act 2b, Transit: speeding parallax stars, the dotted Earth-Mars trajectory with a glowing ship marker,
    /// progress readout, Fuel/Food/Power/Oxygen bars, crew face, speed selector with a live fuel-and-time forecast,
    /// and a typewriter Mission Control ticker. At 75 percent: red vignette, alarm, shake, then the Strike screen.
    /// After the strike the screen resumes for the last 25 percent (with any remaining leak), then goes to Landing.
    /// </summary>
    public sealed class TransitScreen : GameScreen
    {
        private const float HeaderTop = 18f, HeaderBottom = 84f;
        private const float MapTop = 92f, MapBottom = 624f;
        private const float PanelsTop = 636f, PanelsBottom = 862f;
        private const float BarsRight = 980f, SpeedLeft = 996f;
        private const float TickerTop = 876f, TickerBottom = 1050f;
        private const float CrewLeft = 1516f;
        private const float Left = 32f, Right = 1888f;

        private const float StrikeAlarmSeconds = 2.4f;
        private const float ArrivalSeconds = 2f;
        private const float LostSeconds = 2.8f;
        private const float TickerHoldSeconds = 1.6f;
        private const float VignettePulseSpeed = 1.6f;
        private const float LeakVignetteAlpha = 0.25f;
        private const float AlarmVignetteAlpha = 0.75f;
        private const float MarkerPulseSpeed = 1.2f;
        private const float CoastStarSpeed = 3f;
        private static readonly float[] StarSpeed = { 5f, 7f, 10f };
        private static readonly string[] SpeedNames = { "ECO", "NORMAL", "FAST" };

        private const string CoastingMessage = "Fuel tanks empty. Coasting to Mars at half speed.";
        private const string ArrivalMessage = "Mars orbit reached. Prepare for landing.";
        private const string LostMessage = "Oxygen depleted. Contact with the crew has been lost.";
        private const string ResumeLeakWarning = "Oxygen is still venting. Hold on until Mars.";

        private enum Phase { Flying, StrikeAlarm, Arrived, Lost, Leaving }
        private const float ForecastInterval = 0.25f;

        private readonly UICard[] speedCards = new UICard[3];
        private readonly Queue<string> tickerQueue = new Queue<string>();

        private TransitTrajectory trajectory;
        private TransitCrewFace crew;
        private UILabel readout;
        private UIBar fuelBar, foodBar, powerBar, oxygenBar;
        private UITypewriter ticker;
        private Image vignette;
        private TweenHandle markerPulse;
        private AudioSource alarmLoop;

        private Phase phase;
        private float phaseTime;
        private float tickerHold;
        private float fuelCapacity;
        private float foodStart;
        private bool strikeDone;
        private bool foodWarned;
        private bool coastWarned;
        private int fuelWarnedMode;
        private int readoutKey;
        private float forecastTimer;
        private float time;

        public override ScreenId Id => ScreenId.Transit;

        public override void Build(RectTransform screenRoot)
        {
            var root = C1Layout.Stage(screenRoot);
            var header = C1Layout.Region(root, "Header", Left, HeaderTop, Right - 260f, HeaderBottom);
            var title = UIKit.Label(header, "TRANSIT TO MARS", Style.HeadingSize, Palette.Text, true, TextAnchor.MiddleLeft);
            C1Layout.TopLeft(title.Rect, 0f, 0f, 460f, HeaderBottom - HeaderTop);
            readout = UIKit.Label(header, string.Empty, Style.SmallSize, Palette.Cyan, true, TextAnchor.MiddleLeft);
            UIKit.Stretch(readout.Rect, 480f, 0f, 0f, 0f);

            trajectory = new TransitTrajectory();
            trajectory.Build(C1Layout.Region(root, "Trajectory", Left, MapTop, Right, MapBottom), 150f, 190f);

            BuildBars(root);
            BuildSpeed(root);

            var tickerPanel = C1Layout.Glass(root, Left, TickerTop, CrewLeft - 16f, TickerBottom).rectTransform;
            C1Layout.Caption(tickerPanel, "MISSION CONTROL");
            ticker = UIKit.TypewriterLabel(tickerPanel, Style.BodySize, Palette.Text, TextAnchor.UpperLeft);
            UIKit.Stretch(ticker.Label.Rect, Style.Padding, 12f, Style.Padding, 46f);

            var crewPanel = C1Layout.Glass(root, CrewLeft, TickerTop, Right, TickerBottom).rectTransform;
            crew = new TransitCrewFace();
            crew.Build(crewPanel, 120f);

            vignette = UIKit.Vignette(screenRoot, Palette.WithAlpha(Palette.Danger, 0f));
        }

        private void BuildBars(RectTransform root)
        {
            var panel = C1Layout.Glass(root, Left, PanelsTop, BarsRight, PanelsBottom).rectTransform;
            C1Layout.Caption(panel, "SHIP RESOURCES");
            float colWidth = (BarsRight - Left - Style.Padding * 3f) * 0.5f;
            fuelBar = ResourceBar(panel, "FUEL", IconKind.Fuel, Style.Padding, 50f, colWidth);
            foodBar = ResourceBar(panel, "FOOD AND WATER", IconKind.Food, Style.Padding * 2f + colWidth, 50f, colWidth);
            powerBar = ResourceBar(panel, "POWER", IconKind.Power, Style.Padding, 136f, colWidth);
            oxygenBar = ResourceBar(panel, "OXYGEN", IconKind.Oxygen, Style.Padding * 2f + colWidth, 136f, colWidth);
        }

        private static UIBar ResourceBar(RectTransform panel, string label, IconKind icon, float x, float y, float width)
        {
            const float iconSize = 44f;
            var iconRt = SceneryKit.Icon(panel, icon, iconSize);
            C1Layout.TopLeft(iconRt, x, y + 10f, iconSize, iconSize);
            var bar = UIKit.Bar(panel, label, Palette.ResourceGradient());
            C1Layout.TopLeft((RectTransform)bar.transform, x + iconSize + 12f, y, width - iconSize - 12f, Style.BarHeight);
            return bar;
        }

        private void BuildSpeed(RectTransform root)
        {
            var panel = C1Layout.Glass(root, SpeedLeft, PanelsTop, Right, PanelsBottom).rectTransform;
            C1Layout.Caption(panel, "SPEED  ·  live forecast");
            var row = UIKit.Row(panel, 12f);
            UIKit.Stretch(row, Style.Padding, 16f, Style.Padding, 46f);
            float width = (Right - SpeedLeft - Style.Padding * 2f - 24f) / 3f;
            for (int i = 0; i < speedCards.Length; i++)
            {
                int mode = i;
                var card = UIKit.Card(row, SpeedNames[i] + "  x" + Balance.SpeedMultiplier[i].ToString("0.0"), string.Empty, true);
                UIKit.LayoutSize(card, width, PanelsBottom - PanelsTop - 62f);
                card.Title.Size = 22f;
                card.Body.Size = 18f;
                card.Body.Color = Palette.Text;
                UIKit.Stretch(card.Body.Rect, 16f, 10f, 12f, 52f);
                UIKit.Tooltip(card.gameObject, "Fuel use x" + Balance.FuelUseMultiplier[i].ToString("0.0") +
                                               ". Faster saves food and oxygen, but burns fuel faster. Run dry and you coast at half speed.");
                card.OnClick = _ => SelectSpeed(mode);
                speedCards[i] = card;
            }
        }

        // ---------------- Lifecycle ----------------

        public override void OnShow()
        {
            if (string.IsNullOrEmpty(GameState.rocketId))
            {
                Debug.LogWarning("[MarsMission] Transit opened without a ship design; loading the 'balanced' preset.");
                GameState.LoadPreset("balanced");
            }
            fuelCapacity = Mathf.Max(1f, GameRules.FuelCapacity());
            foodStart = Mathf.Max(1f, GameRules.FoodStart());
            strikeDone = GameState.progress >= Balance.StrikeProgress - 0.0001f;
            phase = Phase.Flying;
            phaseTime = 0f;
            tickerHold = 0f;
            tickerQueue.Clear();
            foodWarned = false;
            coastWarned = GameState.fuelLeft <= 0f;
            fuelWarnedMode = -1;
            readoutKey = int.MinValue;
            vignette.color = Palette.WithAlpha(Palette.Danger, 0f);

            fuelBar.SetInstant(GameState.fuelLeft, fuelCapacity);
            foodBar.SetInstant(GameState.foodLeft, foodStart);
            powerBar.SetInstant(GameState.powerLeft, Balance.PowerStart);
            oxygenBar.SetInstant(GameState.oxygenLeft, Balance.OxygenStart);
            trajectory.SetProgress(GameState.progress);
            markerPulse = Tween.Pulse(trajectory.MarkerGlow, MarkerPulseSpeed, 0.4f);

            if (strikeDone)
            {
                bool leaking = GameState.leakRate > 0.0001f;
                Say(GameData.Text(leaking ? "strike.partial" : "strike.sealed"));
                if (leaking) Say(ResumeLeakWarning);
            }
            else
            {
                Say(GameData.Text("transit.leaving"));
            }
            SelectSpeed(GameState.speedMode, false);
        }

        public override void OnHide()
        {
            markerPulse?.Kill();
            markerPulse = null;
            AudioSynth.StopLoop(alarmLoop);
            alarmLoop = null;
            var starfield = Stars();
            if (starfield != null) starfield.SetSpeed(1f);
        }

        public override void Tick(float dt)
        {
            if (AlertManager.ModalOpen || PauseMenu.IsOpen) return;
            if (phase == Phase.Flying)
            {
                AlertManager.Supply("t.fuel", "Fuel", GameState.fuelLeft / Mathf.Max(1f, GameRules.FuelCapacity()), "Switch to *Eco* speed to stretch what is left.");
                AlertManager.Supply("t.food", "Food", GameState.foodLeft / Mathf.Max(1f, GameRules.FoodStart()), "A faster transit uses less food but more fuel.");
                AlertManager.Supply("t.power", "Power", GameState.powerLeft / Balance.PowerStart, "More solar panels would have kept the battery up.");
                AlertManager.Supply("t.oxygen", "Oxygen", GameState.oxygenLeft / Balance.OxygenStart, "Seal any breach quickly to save air.");
            }
            time += dt;
            phaseTime += dt;
            switch (phase)
            {
                case Phase.Flying: Fly(dt); break;
                case Phase.StrikeAlarm:
                    vignette.color = Palette.WithAlpha(Palette.Danger, AlarmVignetteAlpha * Wave(VignettePulseSpeed * 1.5f));
                    if (phaseTime >= StrikeAlarmSeconds) { phase = Phase.Leaving; Go(ScreenNames.Strike); }
                    break;
                case Phase.Arrived:
                    if (phaseTime >= ArrivalSeconds) { phase = Phase.Leaving; Go(ScreenNames.Landing); }
                    break;
                case Phase.Lost:
                    if (phaseTime >= LostSeconds) { phase = Phase.Leaving; Go(ScreenNames.Debrief); }
                    break;
            }

            fuelBar.SetValue(GameState.fuelLeft, fuelCapacity);
            foodBar.SetValue(GameState.foodLeft, foodStart);
            powerBar.SetValue(GameState.powerLeft, Balance.PowerStart);
            oxygenBar.SetValue(GameState.oxygenLeft, Balance.OxygenStart);
            crew.Tick(dt, GameState.foodLeft / foodStart);
            UpdateReadout();
            UpdateTicker(dt);
        }

        // ---------------- Simulation ----------------

        private void Fly(float dt)
        {
            int mode = GameState.speedMode;
            // Judge Mode compresses time: the same journey (and the same drains) in fewer real seconds.
            float simDt = dt * Balance.TransitSeconds[mode] / GameRules.TransitDuration(mode);
            bool hasFuel = GameState.fuelLeft > 0f;
            if (!hasFuel) GameState.coasted = true;
            GameState.transitDays += simDt / Balance.TransitSeconds[mode] * Balance.TransitDays[mode];
            float speed = hasFuel
                ? 1f / Balance.TransitSeconds[mode]
                : Balance.CoastSpeedFactor / Balance.TransitSeconds[Balance.SpeedNormal];

            GameState.progress = Mathf.Min(1f, GameState.progress + speed * simDt);
            GameRules.ApplyTransitDrain(simDt, mode);
            if (strikeDone && GameState.leakRate > 0f) GameRules.DrainOxygen(GameState.leakRate * simDt);
            trajectory.SetProgress(GameState.progress);

            var starfield = Stars();
            if (starfield != null) starfield.SetSpeed(hasFuel ? StarSpeed[mode] : CoastStarSpeed);

            if (strikeDone && GameState.leakRate > 0f)
                vignette.color = Palette.WithAlpha(Palette.Danger, LeakVignetteAlpha * Wave(VignettePulseSpeed));

            if (!foodWarned && GameState.foodLeft / foodStart < Style.WarningFraction)
            {
                foodWarned = true;
                Say(GameData.Text("transit.foodLow"));
            }
            if (!hasFuel && !coastWarned)
            {
                coastWarned = true;
                Say(CoastingMessage);
                AudioSynth.Play(Sfx.Fail, 0.6f);
            }
            if (hasFuel && fuelWarnedMode != mode && FuelNeeded(mode) > GameState.fuelLeft)
            {
                fuelWarnedMode = mode;
                Say(GameData.Text("transit.fuelWarning"));
            }
            forecastTimer -= dt;
            if (forecastTimer <= 0f)
            {
                forecastTimer = ForecastInterval;
                RefreshForecast();
            }

            if (GameState.oxygenLeft <= 0f) { LoseCrew(); return; }
            if (!strikeDone && GameState.progress >= Balance.StrikeProgress) { TriggerStrike(); return; }
            if (GameState.progress >= 1f) Arrive();
        }

        private void TriggerStrike()
        {
            GameState.progress = Balance.StrikeProgress;
            trajectory.SetProgress(GameState.progress);
            phase = Phase.StrikeAlarm;
            phaseTime = 0f;
            alarmLoop = AudioSynth.PlayLoop(Sfx.Alarm, 0.8f);
            ShakeScreen(26f, 0.8f);
            ticker.Complete();
            tickerQueue.Clear();
            ticker.Play(GameData.Text("strike.alert"));
            ticker.Label.Color = Palette.Danger;
            var starfield = Stars();
            if (starfield != null) starfield.SetSpeed(0.5f);
        }

        private void Arrive()
        {
            phase = Phase.Arrived;
            phaseTime = 0f;
            vignette.color = Palette.WithAlpha(Palette.Danger, 0f);
            AudioSynth.Play(Sfx.Success);
            Say(ArrivalMessage);
            var starfield = Stars();
            if (starfield != null) starfield.SetSpeed(1f);
        }

        private void LoseCrew()
        {
            phase = Phase.Lost;
            phaseTime = 0f;
            GameRules.LoseMission(GameData.Text("strike.lostReason"));
            AudioSynth.Play(Sfx.Fail);
            ShakeScreen(14f, 0.5f);
            ticker.Complete();
            tickerQueue.Clear();
            Say(LostMessage);
            vignette.color = Palette.WithAlpha(Palette.Danger, AlarmVignetteAlpha);
        }

        private void SelectSpeed(int mode, bool announce = true)
        {
            GameState.speedMode = Mathf.Clamp(mode, Balance.SpeedEco, Balance.SpeedFast);
            for (int i = 0; i < speedCards.Length; i++) speedCards[i].Selected = i == GameState.speedMode;
            RefreshForecast();
            if (announce && GameState.fuelLeft > 0f && FuelNeeded(GameState.speedMode) > GameState.fuelLeft)
            {
                UIKit.Toast(GameData.Text("transit.fuelWarning"));
            }
        }

        /// <summary>Fuel units needed to finish the journey at a speed mode.</summary>
        private static float FuelNeeded(int mode) =>
            (1f - GameState.progress) * Balance.TransitSeconds[mode] * GameRules.FuelUsePerSecond(mode);

        /// <summary>Real seconds to arrival at a mode, including coasting at half speed once fuel runs out.</summary>
        private static float SecondsToArrival(int mode)
        {
            float remaining = 1f - GameState.progress;
            float fullSpeedSeconds = remaining * Balance.TransitSeconds[mode];
            float burn = GameRules.FuelUsePerSecond(mode);
            float fuelSeconds = burn > 0f ? GameState.fuelLeft / burn : float.MaxValue;
            float simSeconds;
            if (fuelSeconds >= fullSpeedSeconds) simSeconds = fullSpeedSeconds;
            else
            {
                float coveredOnFuel = fuelSeconds / Balance.TransitSeconds[mode];
                float coastRate = Balance.CoastSpeedFactor / Balance.TransitSeconds[Balance.SpeedNormal];
                simSeconds = fuelSeconds + (remaining - coveredOnFuel) / coastRate;
            }
            return simSeconds * GameRules.TransitDuration(mode) / Balance.TransitSeconds[mode];
        }

        private void RefreshForecast()
        {
            for (int i = 0; i < speedCards.Length; i++)
            {
                float need = FuelNeeded(i);
                bool enough = need <= GameState.fuelLeft;
                string fuelLine = "fuel need " + need.ToString("0") + " / have " + GameState.fuelLeft.ToString("0");
                speedCards[i].Body.Text = "~" + SecondsToArrival(i).ToString("0") + " s to Mars\n" +
                                          (enough ? fuelLine : "<color=#FF4D5E>" + fuelLine + "\nwill coast</color>");
            }
        }

        // ---------------- Readouts ----------------

        private void UpdateReadout()
        {
            float p = GameState.progress;
            int key = Mathf.RoundToInt(p * 1000f);
            if (key == readoutKey) return;
            readoutKey = key;
            float travelled = p * GameState.distanceMillionKm;
            float delay = GameRules.SignalDelayMinutes(Mathf.Max(0.01f, travelled));
            readout.Text = "DAY " + GameState.transitDays.ToString("0") + "   ·   PROGRESS " + (p * 100f).ToString("0.0") + "%   ·   " + travelled.ToString("0.0") + " of " +
                           GameState.distanceMillionKm.ToString("0") + " million km   ·   signal delay " + delay.ToString("0.0") + " min";
        }

        private void Say(string line)
        {
            if (!string.IsNullOrEmpty(line)) tickerQueue.Enqueue(line);
        }

        private void UpdateTicker(float dt)
        {
            if (ticker.IsPlaying) return;
            if (tickerHold > 0f) { tickerHold -= dt; return; }
            if (tickerQueue.Count == 0) return;
            ticker.Label.Color = phase == Phase.Lost ? Palette.Danger : Palette.Text;
            ticker.Play(tickerQueue.Dequeue(), UITypewriter.DefaultCharsPerSecond, true, () => tickerHold = TickerHoldSeconds);
        }

        private float Wave(float speed) => 0.5f + 0.5f * Mathf.Sin(time * speed * Mathf.PI * 2f);

        private static Starfield Stars() => ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
    }
}
