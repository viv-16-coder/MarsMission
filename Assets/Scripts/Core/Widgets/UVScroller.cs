// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>Scrolls a RawImage's uvRect (used to spin planets and drift textures).</summary>
    public sealed class UVScroller : MonoBehaviour
    {
        /// <summary>UV units per second.</summary>
        public Vector2 Speed;

        private RawImage image;

        private void Awake() => image = GetComponent<RawImage>();

        private void Update()
        {
            if (image == null) return;
            var r = image.uvRect;
            r.x += Speed.x * Time.unscaledDeltaTime;
            r.y += Speed.y * Time.unscaledDeltaTime;
            if (r.x > 100f) r.x -= 100f;
            if (r.x < -100f) r.x += 100f;
            image.uvRect = r;
        }
    }
}
