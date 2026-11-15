// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Build and Verify (S2): the astronaut walks round the ship on the pad and runs five inspections.
    /// A failed check can be fixed for budget or accepted as risk (which makes the later hull breach worse).
    /// </summary>
    public sealed class VerifyScreen : GameScreen
    {
        private const float FixCost = 4f;
        private const float RiskBreachFactor = 1.06f;
        private static readonly string[] Names = { "Mass scale", "Power test", "Comms ping", "Leak test", "Instrument check" };
        private static readonly string[] PassText =
        {
            "Mass is inside *90%* of the rocket's capacity.", "The solar arrays deliver power.", "The antenna reaches the ground station.",
            "The hull holds pressure behind its shielding.", "At least one instrument matches the objective."
        };
        private static readonly string[] FailText =
        {
            "The ship is above *90%* of capacity: thin margin.", "No solar arrays: the battery is the only power.", "A small antenna: weak link to Earth.",
            "No shielding: a strike will open a large breach.", "No instrument matches the objective."
        };

        private WalkWorld world;
        private RectTransform stage, card;
        private UILabel goal, cardTitle, cardBody;
        private KitButton fixButton, acceptButton, launchButton;
        private readonly Interactable[] stations = new Interactable[5];
        private readonly Image[] lamps = new Image[5];
        private readonly int[] state = new int[5]; // 0 untested, 1 pass, 2 risk accepted
        private int pending = -1;

        public override ScreenId Id => ScreenId.Verify;

        public override void Build(RectTransform root)
        {
            stage = C1Layout.Stage(root);
            world = new WalkWorld();
            world.Build(stage, 3400f);
            Draw.Gradient(world.Back, "Dusk Sky", 0f, 0f, 3400f, 1080f, new Color(0.07f, 0.09f, 0.22f, 0.6f), new Color(0.79f, 0.35f, 0.12f, 0.75f));
            Draw.Shape(world.Back, "Sun Glow", ProcTex.GlowCircle, 200f, 120f, 700f, 500f, new Color(1f, 0.75f, 0.45f, 0.35f));
            for (int i = 0; i < 9; i++)
                Draw.Shape(world.Back, "Far Hill", ProcTex.Circle, i * 420f - 200f, 60f, 760f, 300f, new Color(0.14f, 0.12f, 0.2f, 0.9f));
            Draw.Box(world.Back, "Pad", 0f, 0f, 3400f, 200f, new Color(0.2f, 0.2f, 0.25f), 0f);
            Draw.Box(world.Back, "Pad Edge", 0f, 196f, 3400f, 4f, new Color(1f, 0.85f, 0.6f, 0.35f), 0f);
            for (float x = 80f; x < 3400f; x += 240f) Draw.Box(world.Back, "Pad Stripe", x, 150f, 120f, 12f, Palette.WithAlpha(Palette.Amber, 0.5f), 2f);
            Draw.Box(world.Back, "Launch Tower", 1980f, 200f, 70f, 760f, new Color(0.25f, 0.22f, 0.25f), 4f);
            for (float y = 260f; y < 940f; y += 90f) Draw.Box(world.Back, "Tower Arm", 1880f, y, 110f, 10f, new Color(0.3f, 0.26f, 0.28f), 2f);
            var rig = SceneryKit.Ship(world.Back, 700f);
            rig.Root.anchorMin = rig.Root.anchorMax = Vector2.zero;
            rig.Root.pivot = new Vector2(0.5f, 0f);
            rig.Root.anchoredPosition = new Vector2(1760f, 205f);
            world.AddFloor(200f, 0f, 3400f);

            float[] xs = { 500f, 1000f, 1450f, 2400f, 2900f };
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                Draw.Box(world.Props, "Station", xs[i] - 60f, 200f, 120f, 150f, new Color(0.24f, 0.27f, 0.4f), 10f);
                Draw.Gradient(world.Props, "Station Screen", xs[i] - 48f, 270f, 96f, 64f, Palette.WithAlpha(Palette.Cyan, 0.55f), Palette.WithAlpha(Palette.CoolBlue, 0.3f));
                lamps[i] = Draw.Shape(world.Props, "Result Lamp", ProcTex.Circle, xs[i] - 12f, 362f, 24f, 24f, Palette.MutedText);
                var sign = Draw.Box(world.Props, "Station Sign", xs[i] - 140f, 400f, 280f, 38f, Palette.WithAlpha(Palette.NightNavy, 0.85f), 8f);
                Draw.Text(sign.transform, Names[i], 0f, 0f, 280f, 38f, 20f, Palette.Beige, true);
                stations[i] = world.AddItem("station" + i, "Run " + Names[i].ToLowerInvariant(), xs[i], 200f, _ => Test(index), 1.2f);
            }

            var top = C1Layout.Glass(stage, 24f, 20f, 1100f, 190f).rectTransform;
            top.GetComponent<Image>().raycastTarget = false;
            Draw.Text(top, "BUILD AND VERIFY", 24f, 110f, 900f, 44f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            goal = Draw.Text(top, string.Empty, 24f, 14f, 1030f, 90f, 20f, Palette.Text, false, TextAnchor.UpperLeft);
            launchButton = UIKit.Button(stage, "Proceed to launch", ButtonStyle.Primary, () => { CampaignState.verifyDone = true; Go(ScreenId.Takeoff); });
            UIKit.Anchor((RectTransform)launchButton.transform, C1Layout.Anchors(1180f, 960f, 1620f, 1040f));
            ShipScreen.BuildTouch(stage, world);

            var c = UIKit.Panel(stage, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Palette.WithAlpha(Palette.PanelOpaque, 0.96f), Palette.CyanBorder);
            card = c.rectTransform;
            card.sizeDelta = new Vector2(960f, 400f);
            UIKit.AddRounded(card, "Solid Backing", Palette.PanelOpaque, Style.PanelRadius).transform.SetAsFirstSibling();
            cardTitle = Draw.Text(card, string.Empty, 40f, 310f, 880f, 56f, Style.Heading2Size, Palette.Beige, true, TextAnchor.MiddleLeft);
            cardBody = Draw.Text(card, string.Empty, 40f, 120f, 880f, 180f, 22f, Palette.Text, false, TextAnchor.UpperLeft);
            fixButton = UIKit.Button(card, "Fix it", ButtonStyle.Primary, () => Resolve(true));
            UIKit.Place((RectTransform)fixButton.transform, new Vector2(0f, 0f), new Vector2(40f, 30f), new Vector2(420f, 70f));
            fixButton.Label.Size = 20f;
            acceptButton = UIKit.Button(card, "Accept the risk", ButtonStyle.Secondary, () => Resolve(false));
            UIKit.Place((RectTransform)acceptButton.transform, new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(420f, 70f));
            acceptButton.Label.Size = 20f;
            card.gameObject.SetActive(false);
        }

        public override void OnShow()
        {
            for (int i = 0; i < 5; i++) { state[i] = 0; stations[i].Enabled = true; stations[i].IsTarget = true; lamps[i].color = Palette.MutedText; }
            CampaignState.verifyPassed = 0; CampaignState.verifyFailed = 0; CampaignState.risksAccepted = 0;
            pending = -1;
            card.gameObject.SetActive(false);
            world.SpawnActor(SuitKind.Habitat, 200f, 0);
            Refresh();
        }

        private static bool Check(int i)
        {
            switch (i)
            {
                case 0: return GameRules.TotalMass() <= 0.9f * Mathf.Max(1, GameRules.Capacity());
                case 1: return GameState.solarLevel >= 1;
                case 2: return GameState.antennaLevel >= 2;
                case 3: return GameState.shieldingLevel >= 1;
                default: return GameRules.InstrumentsMatchingObjective() >= 1;
            }
        }

        private void Test(int i)
        {
            if (state[i] != 0) return;
            if (Check(i))
            {
                state[i] = 1; CampaignState.verifyPassed++;
                lamps[i].color = Palette.Success;
                AudioSynth.Play(Sfx.Success, 0.6f);
                UIKit.Toast(Names[i] + ": PASS. " + PassText[i], 3f);
                Done(i);
                return;
            }
            pending = i;
            AudioSynth.Play(Sfx.Fail, 0.6f);
            cardTitle.Text = Names[i] + ": FAIL";
            bool canFix = GameState.budgetLeft >= FixCost;
            cardBody.Text = FailText[i] + "\n\nFix it now for *" + FixCost.ToString("0") + "* budget, or accept the risk. " +
                            "An accepted risk makes a later hull breach *worse*.";
            fixButton.Text = "Fix it (budget -" + FixCost.ToString("0") + ")";
            fixButton.Interactable = canFix;
            card.gameObject.SetActive(true);
            card.SetAsLastSibling();
        }

        private void Resolve(bool fix)
        {
            if (pending < 0) return;
            int i = pending; pending = -1;
            card.gameObject.SetActive(false);
            if (fix)
            {
                GameState.budgetLeft -= FixCost;
                state[i] = 1; CampaignState.verifyPassed++;
                lamps[i].color = Palette.Success;
            }
            else
            {
                state[i] = 2; CampaignState.verifyFailed++; CampaignState.risksAccepted++;
                GameState.breachMultiplier *= RiskBreachFactor;
                lamps[i].color = Palette.Amber;
            }
            Done(i);
        }

        private void Done(int i)
        {
            stations[i].Enabled = false; stations[i].IsTarget = false;
            Refresh();
        }

        private void Refresh()
        {
            int done = 0;
            for (int i = 0; i < 5; i++) if (state[i] != 0) done++;
            goal.Text = done < 5
                ? "Walk to each of the five stations and run its check (*A / D* to move, *E* to use). Checks done: " + done + " of 5."
                : "All checks recorded: " + CampaignState.verifyPassed + " passed, " + CampaignState.risksAccepted + " accepted as risk. You are *go* for launch.";
            launchButton.gameObject.SetActive(done >= 5);
        }

        public override void Tick(float dt)
        {
            if (PauseMenu.IsOpen) return;
            world.InputEnabled = !card.gameObject.activeSelf;
            world.Tick(Mathf.Min(dt, 0.05f));
        }
    }
}
