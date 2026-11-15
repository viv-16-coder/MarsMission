// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>Animates a decorative astronaut (porthole cameo): microgravity float, slow wave, blinking suit lights.</summary>
    public sealed class AstronautFloatDriver : MonoBehaviour
    {
        public AstronautActor Actor;

        private void Update()
        {
            if (Actor == null || Actor.Root == null) return;
            Actor.Pose = AstroPose.Float;
            Actor.Waving = true;
            Actor.Tick(Time.unscaledDeltaTime, 0f);
        }
    }
}
