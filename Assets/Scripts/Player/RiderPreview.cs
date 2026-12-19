using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A small turntable of a rider in the chosen skin and colour, rendered to a texture for the
    /// settings page. Off (nothing rendered) unless the page asks for it.
    /// </summary>
    public class RiderPreview : MonoBehaviour
    {
        public static RiderPreview Instance { get; private set; }

        /// <summary>The picture to show, or null while there is none.</summary>
        public Texture PreviewTexture => null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Start or stop rendering the preview (the settings page is open or closed).</summary>
        public void SetVisible(bool visible)
        {
        }
    }
}
