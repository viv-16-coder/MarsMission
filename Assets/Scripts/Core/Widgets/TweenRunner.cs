// AI-assisted: Claude Code
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsMission
{
    /// <summary>The single hidden MonoBehaviour that advances every <see cref="Tween"/> on unscaled time.</summary>
    public sealed class TweenRunner : MonoBehaviour
    {
        private readonly List<TweenJob> jobs = new List<TweenJob>(64);

        internal void Add(TweenJob job) => jobs.Add(job);

        /// <summary>Returns the resting position of a rect, ignoring any shake already running on it.</summary>
        internal Vector2 RestingPosition(RectTransform rect)
        {
            for (int i = 0; i < jobs.Count; i++)
            {
                var j = jobs[i];
                if (j.kind == TweenKind.Shake && j.rect == rect && j.handle.IsActive)
                {
                    j.handle.killed = true;
                    j.rect = null; // do not restore: the new shake takes over from the same resting position
                    return j.basePosition;
                }
            }
            return rect.anchoredPosition;
        }

        internal void KillAll()
        {
            for (int i = 0; i < jobs.Count; i++) jobs[i].handle.killed = true;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            int count = jobs.Count;
            for (int i = 0; i < count; i++)
            {
                var job = jobs[i];
                if (job.handle.killed) { Restore(job); continue; }
                try
                {
                    Step(job, dt);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    job.handle.killed = true;
                }
            }

            // Compact: remove finished and killed jobs without allocating.
            int write = 0;
            for (int read = 0; read < jobs.Count; read++)
            {
                var job = jobs[read];
                if (job.handle.IsActive) jobs[write++] = job;
            }
            if (write < jobs.Count) jobs.RemoveRange(write, jobs.Count - write);
        }

        private static void Step(TweenJob job, float dt)
        {
            job.elapsed += dt;
            switch (job.kind)
            {
                case TweenKind.Value:
                {
                    float t = job.duration > 0f ? Mathf.Clamp01(job.elapsed / job.duration) : 1f;
                    job.onUpdate?.Invoke(Mathf.LerpUnclamped(job.from, job.to, Tween.Evaluate(job.ease, t)));
                    if (t >= 1f)
                    {
                        job.handle.finished = true;
                        job.onDone?.Invoke();
                    }
                    break;
                }
                case TweenKind.Shake:
                {
                    if (job.rect == null) { job.handle.finished = true; break; }
                    float t = Mathf.Clamp01(job.elapsed / job.duration);
                    if (t >= 1f)
                    {
                        job.rect.anchoredPosition = job.basePosition;
                        job.handle.finished = true;
                        break;
                    }
                    float strength = job.amplitude * (1f - t) * (1f - t);
                    job.rect.anchoredPosition = job.basePosition + UnityEngine.Random.insideUnitCircle * strength;
                    break;
                }
                case TweenKind.Pulse:
                {
                    if (job.graphic == null) { job.handle.finished = true; break; }
                    float wave = 0.5f + 0.5f * Mathf.Sin(job.elapsed * job.speed * Mathf.PI * 2f);
                    var c = job.baseColor;
                    c.a = job.baseColor.a * Mathf.Lerp(job.amplitude, 1f, wave);
                    job.graphic.color = c;
                    break;
                }
            }
        }

        private static void Restore(TweenJob job)
        {
            if (job.kind == TweenKind.Shake && job.rect != null) job.rect.anchoredPosition = job.basePosition;
            else if (job.kind == TweenKind.Pulse && job.graphic != null) job.graphic.color = job.baseColor;
        }
    }
}
