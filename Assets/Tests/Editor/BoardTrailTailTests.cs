using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The board trail starts at the end of the board that trails: the tail riding regular, the
    /// nose riding switch (the board turned round under the rider), whatever the skid.
    /// </summary>
    [TestFixture]
    public class BoardTrailTailTests
    {
        private const float Reach = 0.675f;   // TailOffset 0.45 of a 1.5 m board

        // The two ends of a board under a rider travelling along +Z, its nose turned by yaw degrees
        private static void Ends(float yaw, out Vector3 back, out Vector3 front)
        {
            Quaternion board = Quaternion.Euler(0f, yaw, 0f);
            back = board * new Vector3(0f, 0f, -Reach);
            front = board * new Vector3(0f, 0f, Reach);
        }

        [TestCase(0f)]
        [TestCase(-32f)]    // a regular brake: the board skids across
        [TestCase(32f)]
        public void Regular_TrailsFromTheTail(float yaw)
        {
            Ends(yaw, out Vector3 back, out Vector3 front);
            Vector3 tail = BoardTrail.TailEnd(back, front, Vector3.forward);
            Assert.AreEqual(back, tail);
            Assert.Less(tail.z, 0f, "behind the board's centre");
        }

        [TestCase(180f)]
        [TestCase(148f)]    // a switch brake
        [TestCase(-148f)]
        public void Switch_TrailsFromTheNose(float yaw)
        {
            Ends(yaw, out Vector3 back, out Vector3 front);
            Vector3 tail = BoardTrail.TailEnd(back, front, Vector3.forward);
            Assert.AreEqual(front, tail);
            Assert.Less(tail.z, 0f, "behind the board's centre");
        }

        [Test]
        public void ABoardSquareAcross_TrailsFromTheTail()
        {
            var back = new Vector3(-Reach, 0f, 0f);
            var front = new Vector3(Reach, 0f, 0f);
            Assert.AreEqual(back, BoardTrail.TailEnd(back, front, Vector3.forward));
        }
    }
}
