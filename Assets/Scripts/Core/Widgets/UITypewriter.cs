// AI-assisted: Claude Code
using System;
using UnityEngine;

namespace MarsMission
{
    /// <summary>
    /// Types text out character by character on unscaled time. Made by <see cref="UIKit.TypewriterLabel"/>.
    /// The full text (with *emphasis* and rich-text tags) is laid out once and then revealed, so the layout
    /// never jumps and tags never flicker.
    /// </summary>
    public sealed class UITypewriter : MonoBehaviour
    {
        /// <summary>Default typing speed in characters per second.</summary>
        public const float DefaultCharsPerSecond = 45f;

        /// <summary>The label being typed into.</summary>
        public UILabel Label { get; private set; }

        private string plain = string.Empty;
        private int total;
        private float shown;
        private int count;
        private float charsPerSecond = DefaultCharsPerSecond;
        private bool playing;
        private Action onDone;

        internal void Init(UILabel label) => Label = label;

        /// <summary>True while text is still being typed.</summary>
        public bool IsPlaying => playing;

        /// <summary>Starts typing a new line. Plays a radio blip unless radioBlip is false.</summary>
        public void Play(string text, float speed = DefaultCharsPerSecond, bool radioBlip = true, Action done = null)
        {
            string full = text ?? string.Empty;
            charsPerSecond = Mathf.Max(1f, speed);
            shown = 0f;
            count = 0;
            onDone = done;
            playing = true;
            if (Label.IsTmp)
            {
                Label.Text = full;
                total = Label.CharacterCount;
                Label.SetVisibleCharacters(0);
            }
            else
            {
                plain = full.Replace("*", string.Empty);
                total = plain.Length;
                Label.Text = string.Empty;
            }
            if (radioBlip) AudioSynth.Play(Sfx.RadioBlip);
        }

        /// <summary>Shows the whole line at once and fires the done callback.</summary>
        public void Complete()
        {
            if (!playing) return;
            shown = total;
            Step(0f);
        }

        private void Update()
        {
            if (playing) Step(Time.unscaledDeltaTime);
        }

        private void Step(float dt)
        {
            shown += charsPerSecond * dt;
            int n = Mathf.Min(total, Mathf.FloorToInt(shown));
            if (n != count)
            {
                count = n;
                if (Label.IsTmp) Label.SetVisibleCharacters(n);
                else Label.Text = plain.Substring(0, n);
            }
            if (n < total) return;
            if (Label.IsTmp) Label.SetVisibleCharacters(99999);
            playing = false;
            var done = onDone;
            onDone = null;
            done?.Invoke();
        }
    }
}
