// AI-assisted: Claude Code
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>Easing curves.</summary>
    public enum Ease { Linear, OutCubic, InOutSine, OutBack }

    /// <summary>A running tween. Kill() stops it; Shake and Pulse restore their target when killed.</summary>
    public sealed class TweenHandle
    {
        internal bool killed;
        internal bool finished;

        /// <summary>True until the tween finishes or is killed.</summary>
        public bool IsActive => !killed && !finished;

        /// <summary>Stops the tween without calling onDone.</summary>
        public void Kill() => killed = true;
    }

    /// <summary>
    /// Tiny tween engine on unscaled time, driven by one hidden <see cref="TweenRunner"/>.
    /// </summary>
    public static class Tween
    {
        private const float OutBackOvershoot = 1.70158f;
        private const float DefaultPulseMinAlpha = 0.35f;

        private static TweenRunner runner;

        private static TweenRunner Runner
        {
            get
            {
                if (runner == null)
                {
                    var go = new GameObject("TweenRunner");
                    go.hideFlags = HideFlags.HideInHierarchy;
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    runner = go.AddComponent<TweenRunner>();
                }
                return runner;
            }
        }

        /// <summary>Animates a float from one value to another; onUpdate receives the eased value each frame.</summary>
        public static TweenHandle To(float from, float to, float duration, Ease ease, Action<float> onUpdate, Action onDone = null)
        {
            var job = new TweenJob
            {
                kind = TweenKind.Value, from = from, to = to, duration = Mathf.Max(0f, duration), ease = ease,
                onUpdate = onUpdate, onDone = onDone, handle = new TweenHandle()
            };
            Runner.Add(job);
            return job.handle;
        }

        /// <summary>Calls onDone after a delay in unscaled seconds.</summary>
        public static TweenHandle Delay(float seconds, Action onDone) => To(0f, 1f, seconds, Ease.Linear, null, onDone);

        /// <summary>Shakes a RectTransform around its resting position with decaying random offsets.</summary>
        public static TweenHandle Shake(RectTransform rect, float amplitude, float duration)
        {
            if (rect == null) return new TweenHandle { finished = true };
            var job = new TweenJob
            {
                kind = TweenKind.Shake, rect = rect, amplitude = amplitude, duration = Mathf.Max(0.01f, duration),
                handle = new TweenHandle(), basePosition = Runner.RestingPosition(rect)
            };
            Runner.Add(job);
            return job.handle;
        }

        /// <summary>Loops a graphic's alpha between its current alpha and a lower value until killed. Speed is in pulses per second.</summary>
        public static TweenHandle Pulse(Graphic graphic, float speed, float minAlphaFactor = DefaultPulseMinAlpha)
        {
            if (graphic == null) return new TweenHandle { finished = true };
            var job = new TweenJob
            {
                kind = TweenKind.Pulse, graphic = graphic, speed = speed, amplitude = minAlphaFactor,
                baseColor = graphic.color, handle = new TweenHandle()
            };
            Runner.Add(job);
            return job.handle;
        }

        /// <summary>Kills every running tween (used when the game restarts).</summary>
        public static void KillAll()
        {
            if (runner != null) runner.KillAll();
        }

        /// <summary>Evaluates an easing curve for t in 0..1.</summary>
        public static float Evaluate(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case Ease.OutCubic:
                    float inv = 1f - t;
                    return 1f - inv * inv * inv;
                case Ease.InOutSine:
                    return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
                case Ease.OutBack:
                    const float c3 = OutBackOvershoot + 1f;
                    float u = t - 1f;
                    return 1f + c3 * u * u * u + OutBackOvershoot * u * u;
                default:
                    return t;
            }
        }
    }

    internal enum TweenKind { Value, Shake, Pulse }

    internal sealed class TweenJob
    {
        public TweenKind kind;
        public TweenHandle handle;
        public float elapsed;
        public float duration;
        public float from;
        public float to;
        public Ease ease;
        public Action<float> onUpdate;
        public Action onDone;
        public RectTransform rect;
        public Vector2 basePosition;
        public float amplitude;
        public Graphic graphic;
        public Color baseColor;
        public float speed;
    }
}
