// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>Watches the global keys: Esc or P opens the pause menu, F9 runs the text-fit audit (dev builds).</summary>
    public sealed class PauseWatcher : MonoBehaviour
    {
        private void Update()
        {
            HelpPanel.Tick();
            if (InputShim.Pressed(GameKey.Pause) && !HelpPanel.IsOpen) PauseMenu.Toggle();
            if (Debug.isDebugBuild && InputShim.Pressed(GameKey.Audit)) TextFitAudit.Run();
        }
    }
}
