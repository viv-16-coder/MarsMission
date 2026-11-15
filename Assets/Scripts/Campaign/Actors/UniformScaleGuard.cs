// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>Dev-only check: warns once if the rocket is ever scaled differently on x and y (which would deform it).</summary>
    public sealed class UniformScaleGuard : MonoBehaviour
    {
        private bool warned;

        private void LateUpdate()
        {
            if (warned || !Debug.isDebugBuild) return;
            var s = transform.lossyScale;
            if (Mathf.Abs(Mathf.Abs(s.x) - Mathf.Abs(s.y)) > 0.01f * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)))
            {
                warned = true;
                Debug.LogWarning("[MarsMission] Rocket is scaled non-uniformly (" + s.x + ", " + s.y + "). Scale only uniformly.");
            }
        }
    }
}
