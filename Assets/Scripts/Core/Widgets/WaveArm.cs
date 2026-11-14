// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>Rotates a transform back and forth on a sine wave (the astronaut's waving arm, gentle bobbing).</summary>
    public sealed class WaveArm : MonoBehaviour
    {
        /// <summary>Centre angle in degrees.</summary>
        public float BaseAngle = 20f;
        /// <summary>Swing either side of the centre, in degrees.</summary>
        public float Amplitude = 30f;
        /// <summary>Waves per second.</summary>
        public float Frequency = 1.6f;

        private float time;

        private void Update()
        {
            time += Time.unscaledDeltaTime;
            float angle = BaseAngle + Amplitude * Mathf.Sin(time * Frequency * Mathf.PI * 2f);
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
