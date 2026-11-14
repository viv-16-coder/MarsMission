// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>
    /// Keeps a 1920x1080 stage centred in its parent and uniformly scaled to fit, so fixed-size layouts never
    /// overlap on unusual window shapes (the stage letterboxes; full-screen backgrounds stay outside it).
    /// </summary>
    public sealed class C1StageFitter : MonoBehaviour
    {
        private RectTransform rect;
        private RectTransform parent;
        private Vector2 lastSize;

        private void Awake()
        {
            rect = (RectTransform)transform;
            parent = rect.parent as RectTransform;
        }

        private void Update()
        {
            if (parent == null) return;
            var size = parent.rect.size;
            if (size == lastSize) return;
            lastSize = size;
            float scale = Mathf.Min(size.x / Style.ReferenceWidth, size.y / Style.ReferenceHeight);
            rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
