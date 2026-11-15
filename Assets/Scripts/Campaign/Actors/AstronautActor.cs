// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>Astronaut suit variants (reference sheet language).</summary>
    public enum SuitKind { Habitat, Eva, Rover, Scientist }

    /// <summary>Animation states for the astronaut rig.</summary>
    public enum AstroPose { Idle, Walk, Climb, Reach, Float, Sit, Flinch, Shield }

    /// <summary>
    /// The procedural astronaut: a rig of separately moving parts (helmet, visor, backpack, torso, arms, legs, boots)
    /// drawn from rounded shapes with dark outlines, rim light and a ground shadow. About 120 x 200 units.
    /// </summary>
    public sealed class AstronautActor
    {
        public static readonly Color[] SuitColors =
        {
            new Color32(0xE2, 0x71, 0x3C, 0xFF), new Color32(0x5B, 0xC8, 0xE8, 0xFF), new Color32(0x6C, 0xC5, 0x9A, 0xFF),
            new Color32(0xD9, 0xA8, 0x77, 0xFF), new Color32(0x5C, 0x8F, 0xEA, 0xFF)
        };

        private static readonly Color Outline = new Color(0.05f, 0.06f, 0.1f, 1f);
        private static readonly Color SuitWhite = new Color(0.86f, 0.84f, 0.8f);
        private static readonly Color SuitShade = new Color(0.62f, 0.62f, 0.66f);
        private static readonly Color VisorGold = new Color(0.86f, 0.62f, 0.22f);

        public RectTransform Root { get; private set; }
        public AstroPose Pose = AstroPose.Idle;
        /// <summary>+1 facing right, -1 facing left.</summary>
        public int Facing = 1;
        /// <summary>Uniform size multiplier (1 = about 120 x 200 units).</summary>
        public float Scale = 1f;
        /// <summary>True when the astronaut carries something (arms forward, item shown).</summary>
        public bool Carrying;
        /// <summary>True for a slow friendly wave with the front arm.</summary>
        public bool Waving;

        private RectTransform body, legL, legR, armBack, armFront, head, visorGlint, pack, carry, shadow;
        private Image led1, led2, bootGlowL, bootGlowR, rim, carryImg;
        private float phase, time, reachTimer;

        /// <summary>Builds the rig with its feet at the parent's origin.</summary>
        public void Build(Transform parent, SuitKind suit, Color accent)
        {
            Root = UIKit.Rect("Astronaut", parent);
            Root.anchorMin = Root.anchorMax = Vector2.zero;
            Root.pivot = new Vector2(0.5f, 0f);
            Root.sizeDelta = new Vector2(120f, 200f);

            shadow = Part(Root, "Shadow", ProcTex.Circle, new Vector2(0f, -6f), new Vector2(110f, 18f), new Color(0f, 0f, 0f, 0.35f), new Vector2(0.5f, 0.5f));
            body = UIKit.Rect("Body", Root);
            body.anchorMin = body.anchorMax = new Vector2(0.5f, 0f);
            body.pivot = new Vector2(0.5f, 0f);
            body.sizeDelta = new Vector2(120f, 200f);

            Color suitColor = suit == SuitKind.Eva ? SuitWhite : suit == SuitKind.Rover ? Draw.Mix(SuitWhite, accent, 0.25f)
                : suit == SuitKind.Scientist ? Draw.Mix(SuitWhite, Palette.Cyan, 0.18f) : Draw.Mix(SuitWhite, Palette.Sand, 0.2f);

            armBack = Limb(body, "Arm Back", new Vector2(-4f, 128f), 20f, 62f, Draw.Shade(suitColor, 0.8f), accent);
            pack = Rounded(body, "PLSS Backpack", new Vector2(-30f, 84f), new Vector2(34f, 74f), SuitShade, 10f);
            led1 = Part(pack, "Pack LED", ProcTex.Circle, new Vector2(0f, 20f), new Vector2(7f, 7f), Palette.Success, new Vector2(0.5f, 0.5f)).GetComponent<Image>();
            led2 = Part(pack, "Pack LED 2", ProcTex.Circle, new Vector2(0f, 4f), new Vector2(7f, 7f), Palette.Amber, new Vector2(0.5f, 0.5f)).GetComponent<Image>();
            legL = Limb(body, "Leg Back", new Vector2(-10f, 78f), 26f, 76f, Draw.Shade(suitColor, 0.78f), accent, true);
            legR = Limb(body, "Leg Front", new Vector2(12f, 78f), 26f, 76f, suitColor, accent, true);
            bootGlowL = legL.Find("Boot Glow").GetComponent<Image>();
            bootGlowR = legR.Find("Boot Glow").GetComponent<Image>();

            var torso = Rounded(body, "Torso", new Vector2(0f, 72f), new Vector2(60f, 78f), suitColor, 18f);
            Rounded(torso, "Seam", new Vector2(0f, 22f), new Vector2(54f, 3f), Draw.Shade(suitColor, 0.7f), 1f);
            Rounded(torso, "Accent Band", new Vector2(0f, 8f), new Vector2(56f, 8f), accent, 3f);
            var chest = Rounded(torso, "Chest Panel", new Vector2(8f, 40f), new Vector2(30f, 22f), new Color(0.16f, 0.2f, 0.32f), 5f);
            Part(chest, "Chest LED", ProcTex.Circle, new Vector2(-7f, 0f), new Vector2(6f, 6f), Palette.Cyan, new Vector2(0.5f, 0.5f));
            Part(chest, "Chest LED 2", ProcTex.Circle, new Vector2(4f, 0f), new Vector2(6f, 6f), Palette.MarsOrange, new Vector2(0.5f, 0.5f));
            Rounded(torso, "Mission Patch", new Vector2(-16f, 46f), new Vector2(14f, 14f), accent, 7f);
            if (suit == SuitKind.Scientist) Rounded(torso, "Instrument Panel", new Vector2(8f, 16f), new Vector2(30f, 12f), Palette.Cyan, 3f);

            head = UIKit.Rect("Head", body);
            head.anchorMin = head.anchorMax = new Vector2(0.5f, 0f);
            head.pivot = new Vector2(0.5f, 0f);
            head.anchoredPosition = new Vector2(2f, 144f);
            head.sizeDelta = new Vector2(64f, 60f);
            Part(head, "Helmet Outline", ProcTex.Circle, new Vector2(0f, 30f), new Vector2(66f, 66f), Outline, new Vector2(0.5f, 0.5f));
            Part(head, "Helmet", ProcTex.Circle, new Vector2(0f, 30f), new Vector2(61f, 61f), suitColor, new Vector2(0.5f, 0.5f));
            rim = Part(head, "Rim Light", ProcTex.Ring, new Vector2(-1f, 31f), new Vector2(64f, 64f), new Color(1f, 0.9f, 0.75f, 0.35f), new Vector2(0.5f, 0.5f)).GetComponent<Image>();
            var visor = Part(head, "Visor", ProcTex.Circle, new Vector2(9f, 30f), new Vector2(40f, 36f), VisorGold, new Vector2(0.5f, 0.5f));
            visor.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            visorGlint = Part(visor, "Visor Reflection", ProcTex.GlowCircle, new Vector2(0f, 4f), new Vector2(26f, 18f), new Color(1f, 1f, 1f, 0.75f), new Vector2(0.5f, 0.5f));

            armFront = Limb(body, "Arm Front", new Vector2(10f, 130f), 21f, 62f, suitColor, accent);
            carry = Rounded(armFront, "Carried Item", new Vector2(0f, -40f), new Vector2(34f, 30f), Palette.Sand, 5f);
            carryImg = carry.GetComponent<Image>();
            carry.gameObject.SetActive(false);
        }

        private static RectTransform Part(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, Vector2 pivot)
        {
            var rt = UIKit.Rect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, parent.name == "Body" || parent.name == "Astronaut" || parent.name == "Head" ? 0f : 0.5f);
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static RectTransform Rounded(Transform parent, string name, Vector2 pos, Vector2 size, Color color, float radius)
        {
            bool feet = parent.name == "Body";
            var outline = UIKit.Rect(name, parent);
            outline.anchorMin = outline.anchorMax = new Vector2(0.5f, feet ? 0f : 0.5f);
            outline.pivot = new Vector2(0.5f, feet ? 0f : 0.5f);
            outline.anchoredPosition = pos;
            outline.sizeDelta = size;
            var o = outline.gameObject.AddComponent<Image>();
            o.color = Outline; o.raycastTarget = false;
            UIKit.MakeRounded(o, ProcTex.RoundedFill, radius + 2f);
            var fill = UIKit.Stretch(UIKit.Rect("Fill", outline), 2f, 2f, 2f, 2f);
            var f = fill.gameObject.AddComponent<Image>();
            f.color = color; f.raycastTarget = false;
            UIKit.MakeRounded(f, ProcTex.RoundedFill, radius);
            return outline;
        }

        /// <summary>A limb that rotates from its top (shoulder or hip), with a joint band and a glove or boot.</summary>
        private static RectTransform Limb(Transform parent, string name, Vector2 top, float width, float length, Color color, Color accent, bool leg = false)
        {
            var rt = UIKit.Rect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = top;
            rt.sizeDelta = new Vector2(width, length);
            var o = rt.gameObject.AddComponent<Image>();
            o.color = Outline; o.raycastTarget = false;
            UIKit.MakeRounded(o, ProcTex.RoundedFill, width * 0.5f);
            var fill = UIKit.Stretch(UIKit.Rect("Fill", rt), 2f, 2f, 2f, 2f);
            var f = fill.gameObject.AddComponent<Image>();
            f.color = color; f.raycastTarget = false;
            UIKit.MakeRounded(f, ProcTex.RoundedFill, width * 0.5f - 2f);
            var joint = UIKit.Rect("Joint", rt);
            UIKit.PlaceCentered(joint, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(width - 4f, 5f));
            var j = joint.gameObject.AddComponent<Image>(); j.color = Draw.Shade(color, 0.7f); j.raycastTarget = false;
            var end = UIKit.Rect(leg ? "Boot" : "Glove", rt);
            UIKit.PlaceCentered(end, new Vector2(0.5f, 0f), new Vector2(leg ? 5f : 0f, leg ? 7f : 8f), new Vector2(leg ? width + 12f : width, leg ? 16f : 18f));
            var e = end.gameObject.AddComponent<Image>(); e.color = leg ? new Color(0.25f, 0.27f, 0.34f) : accent; e.raycastTarget = false;
            UIKit.MakeRounded(e, ProcTex.RoundedFill, 6f);
            if (leg)
            {
                var glow = UIKit.Rect("Boot Glow", rt);
                UIKit.PlaceCentered(glow, new Vector2(0.5f, 0f), new Vector2(5f, -2f), new Vector2(width + 26f, 12f));
                var g = glow.gameObject.AddComponent<Image>(); g.sprite = ProcTex.GlowCircle; g.color = Palette.WithAlpha(Palette.Cyan, 0.3f); g.raycastTarget = false;
            }
            return rt;
        }

        /// <summary>Shows a carried item in the front hand.</summary>
        public void SetCarry(bool on, Color color)
        {
            Carrying = on;
            carry.gameObject.SetActive(on);
            if (on) carryImg.transform.GetChild(0).GetComponent<Image>().color = color;
        }

        /// <summary>Plays a short reach animation.</summary>
        public void Reach() => reachTimer = 0.45f;

        /// <summary>Magnetic boot glow on or off (off on Mars).</summary>
        public void SetBootGlow(bool on) { bootGlowL.enabled = on; bootGlowR.enabled = on; }

        /// <summary>Tints the rim light (nearest light source).</summary>
        public void SetRim(Color c) => rim.color = Palette.WithAlpha(c, 0.4f);

        /// <summary>Animates the rig. speed01 is the walk speed fraction.</summary>
        public void Tick(float dt, float speed01)
        {
            time += dt;
            reachTimer -= dt;
            Root.localScale = new Vector3(Facing * Scale, Scale, 1f);
            float legA = 0f, legB = 0f, armA = 0f, armB = 0f, bob = 0f, tilt = 0f;
            switch (Pose)
            {
                case AstroPose.Walk:
                    phase += dt * (7f + 5f * speed01);
                    legA = Mathf.Sin(phase) * 28f; legB = -legA;
                    armA = -legA * 0.7f; armB = legA * 0.7f;
                    bob = Mathf.Abs(Mathf.Sin(phase)) * 5f;
                    break;
                case AstroPose.Climb:
                    phase += dt * 8f;
                    armA = 150f + Mathf.Sin(phase) * 22f; armB = 150f - Mathf.Sin(phase) * 22f;
                    legA = Mathf.Sin(phase) * 22f; legB = -legA;
                    break;
                case AstroPose.Float:
                    tilt = 12f + Mathf.Sin(time * 0.8f) * 5f;
                    legA = -18f; legB = -30f; armA = 40f; armB = 70f;
                    bob = Mathf.Sin(time * 1.3f) * 8f + 14f;
                    break;
                case AstroPose.Sit:
                    legA = 80f; legB = 80f; armA = 55f; armB = 60f; bob = -22f;
                    break;
                case AstroPose.Flinch:
                    armA = 140f; armB = 150f; tilt = -8f;
                    break;
                case AstroPose.Shield:
                    armB = 125f; armA = 20f; tilt = 8f;
                    break;
                default:
                    bob = Mathf.Sin(time * 1.6f) * 1.8f;
                    armA = Mathf.Sin(time * 1.6f) * 3f; armB = -armA;
                    break;
            }
            if (Carrying) { armB = 62f; }
            if (Waving) armB = 150f + Mathf.Sin(time * 2.2f) * 22f;
            if (reachTimer > 0f) armB = Mathf.Lerp(armB, 95f, Mathf.Sin(Mathf.Clamp01(reachTimer / 0.45f) * Mathf.PI));
            legL.localEulerAngles = new Vector3(0f, 0f, legA);
            legR.localEulerAngles = new Vector3(0f, 0f, legB);
            armBack.localEulerAngles = new Vector3(0f, 0f, armA);
            armFront.localEulerAngles = new Vector3(0f, 0f, armB);
            body.anchoredPosition = new Vector2(0f, bob);
            body.localEulerAngles = new Vector3(0f, 0f, -tilt);
            visorGlint.anchoredPosition = new Vector2(Mathf.Sin(time * 0.7f) * 9f, 4f + Mathf.Cos(time * 0.5f) * 3f);
            led1.color = Palette.WithAlpha(Palette.Success, 0.5f + 0.5f * Mathf.Sin(time * 3f));
            led2.color = Palette.WithAlpha(Palette.Amber, 0.5f + 0.5f * Mathf.Sin(time * 2.1f + 1f));
            shadow.localScale = new Vector3(1f - bob * 0.01f, 1f, 1f);
        }
    }
}
