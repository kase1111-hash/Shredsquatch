using Shredsquatch.UI.Layout;
using UnityEngine;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The on-screen touch controls as drawn: their own canvas over the HUD, with the stick and
    /// the buttons placed by TouchLayout. TouchControls tells it every frame whether to show and
    /// what to show; it reads no input itself, and nothing on it is a raycast target.
    /// </summary>
    public sealed class TouchOverlay : MonoBehaviour
    {
        /// <summary>Above the HUD (10), under the crevasse fade (15) and the menus (20).</summary>
        public const int SortingOrder = 12;

        public static TouchOverlay Create(Transform parent = null)
        {
            var go = new GameObject("TouchOverlay");
            if (parent != null) go.transform.SetParent(parent, false);
            return go.AddComponent<TouchOverlay>();
        }

        /// <summary>Shows or hides the whole overlay.</summary>
        public void Show(bool visible)
        {
        }

        /// <summary>Draws this frame's stick and buttons, laid out for the given format.</summary>
        public void Render(in TouchPadView view, UiFormat format)
        {
        }
    }
}
