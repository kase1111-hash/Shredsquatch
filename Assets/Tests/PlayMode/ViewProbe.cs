using UnityEngine;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// For the throwing tests: in the frame a throw leaves, once RiderAnimator (0), the camera (20)
    /// and the thrower (30) have all had their LateUpdate, where the throw's start is on the screen
    /// and which way the view looks, as that frame is drawn.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class ViewProbe : MonoBehaviour
    {
        public ProjectileThrower Thrower;
        public Camera View;

        /// <summary>The frame it last saw a throw leave in (0: none yet).</summary>
        public int Frame;

        /// <summary>The throw's start in the view's viewport: x and y 0 to 1 across the screen, z metres in front.</summary>
        public Vector3 Viewport;

        /// <summary>Which way the view looked in that frame.</summary>
        public Vector3 Forward;

        private void LateUpdate()
        {
            if (Thrower == null || View == null) return;

            ProjectileThrower.ThrowRecord thrown = Thrower.LastThrow;
            if (thrown.Frame != Time.frameCount) return;

            Frame = thrown.Frame;
            Viewport = View.WorldToViewportPoint(thrown.Origin);
            Forward = View.transform.forward;
        }
    }
}
