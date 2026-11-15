// AI-assisted: Claude Code
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// S0 Mission Briefing: name the astronaut, pick a suit colour and an objective, and choose three mission
    /// requirements, each with the way it will be verified. Shows NASA's six-step process as a stepper.
    /// </summary>
    public sealed class BriefingScreen : GameScreen
    {
        private const float CardWidth = 590f;
        private const float CardHeight = 164f;
        private const float CardGap = 12f;
        private const float SwatchSize = 56f;

        private KitButton nameButton;
        private KitButton confirm;
        private UILabel requirementCaption;
        private UILabel status;
        private readonly List<UICard> objectiveCards = new List<UICard>();
        private readonly List<string> objectiveIds = new List<string>();
        private readonly List<UICard> requirementCards = new List<UICard>();
        private readonly List<Image> swatchRings = new List<Image>();
        private int nameIndex;

        public override ScreenId Id => ScreenId.Briefing;

        public override void Build(RectTransform root)
        {
            var stage = C1Layout.Stage(root);
            var title = UIKit.Label(stage, "MISSION BRIEFING", Style.HeadingSize, Palette.Text, true, TextAnchor.MiddleLeft);
            UIKit.Anchor(title.Rect, C1Layout.Anchors(40f, 24f, 700f, 84f));
            var sub = UIKit.Label(stage, "Step 3: define requirements", Style.SmallSize, Palette.Beige, false, TextAnchor.MiddleLeft);
            UIKit.Anchor(sub.Rect, C1Layout.Anchors(40f, 84f, 700f, 116f));

            var stepper = ProcessStepper.Build(stage, 2);
            C1Layout.TopLeft(stepper, 560f, 24f, ProcessStepper.Width, ProcessStepper.Height);
            stepper.localScale = new Vector3(0.9f, 0.9f, 1f);

            BuildLeft(stage);
            BuildRequirements(stage);

            status = UIKit.Label(stage, string.Empty, Style.SmallSize, Palette.MutedText, false, TextAnchor.MiddleLeft);
            UIKit.Anchor(status.Rect, C1Layout.Anchors(40f, 960f, 1240f, 1040f));
            confirm = UIKit.Button(stage, "Confirm and open the Design Room", ButtonStyle.Primary, Confirm);
            UIKit.Anchor((RectTransform)confirm.transform, C1Layout.Anchors(1260f, 960f, 1880f, 1040f));
        }

        private void BuildLeft(RectTransform stage)
        {
            var left = C1Layout.Glass(stage, 40f, 136f, 620f, 940f).rectTransform;
            C1Layout.Caption(left, "YOUR ASTRONAUT");
            nameButton = UIKit.Button(left, "Name", ButtonStyle.Secondary, CycleName);
            C1Layout.TopLeft((RectTransform)nameButton.transform, 20f, 48f, 540f, 60f);
            UIKit.Tooltip(nameButton.gameObject, "Click to change the astronaut's name.");

            var colours = CampaignRules.SuitColors;
            for (int i = 0; i < colours.Length; i++)
            {
                int index = i;
                var b = UIKit.Rect("Swatch " + i, left);
                C1Layout.TopLeft(b, 20f + i * (SwatchSize + 16f), 124f, SwatchSize, SwatchSize);
                var img = b.gameObject.AddComponent<Image>();
                img.sprite = ProcTex.Circle;
                img.color = colours[i];
                img.raycastTarget = true;
                var click = b.gameObject.AddComponent<Button>();
                click.transition = Selectable.Transition.None;
                click.onClick.AddListener(() => { CampaignState.suitColor = index; AudioSynth.Play(Sfx.UiClick); Refresh(); });
                var ringRt = UIKit.Rect("Ring", b);
                UIKit.Stretch(ringRt, -6f, -6f, -6f, -6f);
                var ring = ringRt.gameObject.AddComponent<Image>();
                ring.sprite = ProcTex.Ring;
                ring.color = Palette.Beige;
                ring.raycastTarget = false;
                swatchRings.Add(ring);
            }
            var suit = UIKit.Label(left, "Suit accent", Style.SmallSize, Palette.MutedText, false, TextAnchor.MiddleLeft);
            C1Layout.TopLeft(suit.Rect, 20f + colours.Length * (SwatchSize + 16f), 124f, 170f, SwatchSize);

            C1Layout.Caption(left, "MISSION OBJECTIVE (PICK 1)", Style.Padding, 204f);
            var objectives = GameData.Objectives;
            for (int i = 0; i < objectives.Count; i++)
            {
                string id = objectives[i].id;
                var card = UIKit.Card(left, objectives[i].name, string.Empty, true);
                C1Layout.TopLeft((RectTransform)card.transform, 20f, 240f + i * 96f, 540f, 84f);
                card.Title.Size = Style.SmallSize;
                card.OnClick = _ => { GameState.objectiveId = id; Refresh(); };
                objectiveCards.Add(card);
                objectiveIds.Add(id);
            }

            C1Layout.Caption(left, "PLAN THE TEST FIRST", Style.Padding, 544f);
            var teach = UIKit.Label(left,
                "Plan how you will *verify* each requirement before you build. NASA's example: a " +
                "\"less than 250 g\" requirement is verified by *weighing* the empty container.\n\n" +
                "Your three choices are checked in the debrief.",
                Style.SmallSize, Palette.Text, false, TextAnchor.UpperLeft);
            C1Layout.TopLeft(teach.Rect, 20f, 580f, 540f, 210f);
        }

        private void BuildRequirements(RectTransform stage)
        {
            var right = C1Layout.Glass(stage, 640f, 136f, 1880f, 940f).rectTransform;
            requirementCaption = C1Layout.Caption(right, "CHOOSE 3 MISSION REQUIREMENTS", Style.Padding, 12f, 900f);
            var all = CampaignRules.All;
            for (int i = 0; i < all.Length; i++)
            {
                var def = all[i];
                var card = UIKit.Card(right, def.text, "Verified by: " + def.verifiedBy, true);
                int col = i % 2, row = i / 2;
                C1Layout.TopLeft((RectTransform)card.transform, 20f + col * (CardWidth + CardGap + 8f),
                    52f + row * (CardHeight + CardGap), CardWidth, CardHeight);
                card.Body.Size = Style.MinSize;
                card.Body.Color = Palette.Beige;
                card.OnClick = _ => ToggleRequirement(def.id);
                requirementCards.Add(card);
            }
        }

        public override void OnShow()
        {
            var starfield = ScreenManager.Instance != null ? ScreenManager.Instance.Starfield : null;
            if (starfield != null) starfield.SetSpeed(1f);
            nameIndex = Mathf.Max(0, System.Array.IndexOf(CampaignRules.AstronautNames, CampaignState.astronautName));
            Refresh();
        }

        private void CycleName()
        {
            nameIndex = (nameIndex + 1) % CampaignRules.AstronautNames.Length;
            CampaignState.astronautName = CampaignRules.AstronautNames[nameIndex];
            Refresh();
        }

        private void ToggleRequirement(string id)
        {
            var ids = CampaignState.requirementIds;
            if (ids.Contains(id)) ids.Remove(id);
            else if (ids.Count < CampaignRules.RequirementsToChoose) ids.Add(id);
            else UIKit.Toast("Three requirements are chosen. Click one to remove it first.");
            Refresh();
        }

        private void Refresh()
        {
            nameButton.Text = "Name: " + CampaignState.astronautName + "  (change)";
            for (int i = 0; i < swatchRings.Count; i++) swatchRings[i].enabled = i == CampaignState.suitColor;
            for (int i = 0; i < objectiveCards.Count; i++) objectiveCards[i].Selected = objectiveIds[i] == GameState.objectiveId;

            var ids = CampaignState.requirementIds;
            var all = CampaignRules.All;
            for (int i = 0; i < requirementCards.Count; i++) requirementCards[i].Selected = ids.Contains(all[i].id);
            requirementCaption.Text = "CHOOSE 3 MISSION REQUIREMENTS (" + ids.Count + " of " + CampaignRules.RequirementsToChoose + ")";

            bool hasObjective = !string.IsNullOrEmpty(GameState.objectiveId);
            bool ready = hasObjective && ids.Count == CampaignRules.RequirementsToChoose;
            confirm.Interactable = ready;
            status.Text = ready ? "Ready. Next: *design* a ship that can meet these requirements."
                : !hasObjective ? "Pick a mission objective on the left."
                : "Pick " + (CampaignRules.RequirementsToChoose - ids.Count) + " more requirement(s).";
        }

        private void Confirm()
        {
            if (string.IsNullOrEmpty(GameState.objectiveId) ||
                CampaignState.requirementIds.Count != CampaignRules.RequirementsToChoose) return;
            Go(ScreenId.DesignRoom);
        }
    }
}
