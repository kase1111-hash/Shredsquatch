using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The button's throw goes by the frame as it is drawn: the press is read in Update after the
    /// input, and the throw leaves from ProjectileThrower's own LateUpdate, which runs after
    /// RiderAnimator has posed the rider and the camera has placed the view, so this frame's spin,
    /// look and hand are the ones it uses.
    /// </summary>
    [TestFixture]
    public class ThrowFrameOrderTests
    {
        /// <summary>A script's place in each frame (0 when it has no DefaultExecutionOrder).</summary>
        private static int OrderOf(Type type)
        {
            var order = (DefaultExecutionOrder)Attribute.GetCustomAttribute(type, typeof(DefaultExecutionOrder), true);
            return order != null ? order.order : 0;
        }

        [Test]
        public void TheButtonsThrowLeaves_AfterTheRiderAndTheViewArePlaced()
        {
            int thrower = OrderOf(typeof(ProjectileThrower));
            int view = OrderOf(typeof(FirstPersonCamera));
            int rider = OrderOf(typeof(RiderAnimator));

            Assert.Greater(thrower, OrderOf(typeof(PlayerInput)), "the press is read after the input has read it");
            Assert.Greater(thrower, view, "the throw goes after the camera has placed the view");
            Assert.Greater(view, rider, "and the camera after the rider is posed");

            MethodInfo late = typeof(ProjectileThrower).GetMethod("LateUpdate",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            Assert.IsNotNull(late, "the button's throw leaves from ProjectileThrower's own LateUpdate");
        }
    }
}
