using System;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Lifts;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The run's clock and its distance are taken once the rider has moved for the frame: whatever is
    /// placed from them in LateUpdate goes by the same moment as the rider's own position.
    /// </summary>
    [TestFixture]
    public class RunClockOrderTests
    {
        /// <summary>A script's place in each frame (0 when it has no DefaultExecutionOrder).</summary>
        private static int OrderOf(Type type)
        {
            var order = (DefaultExecutionOrder)Attribute.GetCustomAttribute(type, typeof(DefaultExecutionOrder), true);
            return order != null ? order.order : 0;
        }

        [Test]
        public void TheRunIsMeasured_AfterEverythingThatMovesTheRider(
            [Values(typeof(SnowboardPhysics), typeof(PlayerController), typeof(CrevasseWatcher), typeof(RailGrindController),
                typeof(LiftDirector), typeof(CourseOriginShifter))] Type mover)
        {
            Assert.Greater(OrderOf(typeof(GameManager)), OrderOf(mover));
        }
    }
}
