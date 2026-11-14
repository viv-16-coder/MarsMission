// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// The crew status face on the Transit screen: smiles when food is plentiful, goes flat when it runs low,
    /// frowns when the crew is starving, and blinks every few seconds.
    /// </summary>
    internal sealed class TransitCrewFace
    {
        private const float HappyAbove = 0.5f;
        private const float NeutralAbove = Style.WarningFraction;
        private const float BlinkEvery = 3.2f;
        private const float BlinkSeconds = 0.14f;
        private const float MouthWidth = 52f;
        private const float MouthBoxHeight = 24f;

        private static readonly Color Skin = new Color(1f, 0.84f, 0.67f);
        private static readonly Color Feature = new Color(0.16f, 0.12f, 0.12f);

        private RectTransform eyeL;
        private RectTransform eyeR;
        private RectTransform ringRt;
        private GameObject ring;
        private GameObject flat;
        private UILabel status;
        private int mood = -1;
        private float time;

        /// <summary>Builds the face and its status label inside a parent rect.</summary>
        public void Build(RectTransform parent, float size)
        {
            var face = UIKit.Rect("Crew Face", parent);
            UIKit.Place(face, new Vector2(0f, 0.5f), new Vector2(Style.Padding, 0f), new Vector2(size, size));
            UIKit.AddImage(face, "Helmet", ProcTex.Ring, Palette.WithAlpha(Palette.Cyan, 0.8f));
            var skin = UIKit.AddImage(face, "Skin", ProcTex.Circle, Skin);
            UIKit.Stretch(skin.rectTransform, 8f, 8f, 8f, 8f);

            eyeL = Dot(face, new Vector2(-size * 0.16f, size * 0.08f), size * 0.1f);
            eyeR = Dot(face, new Vector2(size * 0.16f, size * 0.08f), size * 0.1f);

            var mouthBox = UIKit.Rect("Mouth", face);
            UIKit.PlaceCentered(mouthBox, new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.17f), new Vector2(MouthWidth, MouthBoxHeight));
            mouthBox.gameObject.AddComponent<RectMask2D>();
            ringRt = UIKit.Rect("Mouth Curve", mouthBox);
            ringRt.anchorMin = ringRt.anchorMax = new Vector2(0.5f, 1f);
            ringRt.sizeDelta = new Vector2(MouthWidth, MouthWidth);
            var ringImg = ringRt.gameObject.AddComponent<Image>();
            ringImg.sprite = ProcTex.Ring;
            ringImg.color = Feature;
            ringImg.raycastTarget = false;
            ring = ringRt.gameObject;

            var flatRt = UIKit.Rect("Mouth Flat", mouthBox);
            UIKit.PlaceCentered(flatRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MouthWidth * 0.7f, 6f));
            var flatImg = flatRt.gameObject.AddComponent<Image>();
            flatImg.color = Feature;
            flatImg.raycastTarget = false;
            UIKit.MakeRounded(flatImg, ProcTex.RoundedFill, 3f);
            flat = flatRt.gameObject;

            var caption = UIKit.Label(parent, "CREW STATUS", 16f, Palette.MutedText, true, TextAnchor.UpperLeft);
            UIKit.Place(caption.Rect, new Vector2(0f, 1f), new Vector2(size + Style.Padding * 2f, -20f), new Vector2(220f, 22f));
            status = UIKit.Label(parent, string.Empty, Style.BodySize, Palette.Success, true, TextAnchor.UpperLeft);
            UIKit.Place(status.Rect, new Vector2(0f, 1f), new Vector2(size + Style.Padding * 2f, -46f), new Vector2(220f, 70f));
        }

        private static RectTransform Dot(RectTransform parent, Vector2 pos, float size)
        {
            var rt = UIKit.Rect("Eye", parent);
            UIKit.PlaceCentered(rt, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ProcTex.Circle;
            img.color = Feature;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>Updates the expression from the food fraction (0..1) and animates blinking.</summary>
        public void Tick(float dt, float food01)
        {
            time += dt;
            bool blink = time % BlinkEvery < BlinkSeconds;
            var eyeScale = new Vector3(1f, blink ? 0.15f : 1f, 1f);
            eyeL.localScale = eyeScale;
            eyeR.localScale = eyeScale;

            int newMood = food01 > HappyAbove ? 2 : food01 > NeutralAbove ? 1 : 0;
            if (newMood == mood) return;
            mood = newMood;
            ring.SetActive(mood != 1);
            flat.SetActive(mood == 1);
            // Smile: ring centred on the box's top edge shows its lower half. Frown: centred lower, shows its upper half.
            ringRt.anchoredPosition = new Vector2(0f, mood == 2 ? 0f : -MouthBoxHeight + 4f);
            status.Text = mood == 2 ? "GOOD" : mood == 1 ? "HUNGRY" : "STARVING";
            status.Color = mood == 2 ? Palette.Success : mood == 1 ? Palette.Amber : Palette.Danger;
        }
    }
}
