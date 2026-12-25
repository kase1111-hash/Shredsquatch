using System;
using NUnit.Framework;
using Shredsquatch.Toys;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The peels on the snow: three at most with the oldest making way, who has gone over one at any speed and frame
    /// rate and who has jumped it, and how one pops up, shrinks away and flies off.
    /// </summary>
    [TestFixture]
    public class PeelRulesTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void ThreeAtMost_TheOldestMakesWay()
        {
            var pile = new PeelPile();
            Assert.IsTrue(pile.Empty);
            int first = pile.Put(), second = pile.Put(), third = pile.Put();
            CollectionAssert.AllItemsAreUnique(new[] { first, second, third });
            Assert.AreEqual(3, pile.Lying);

            pile.Step(1f);
            int fourth = pile.Put();
            Assert.AreEqual(PeelRules.Most, pile.Lying);
            Assert.AreEqual(PeelState.Shrinking, pile.StateOf(first), "the oldest shrinks away");
            Assert.AreEqual(PeelState.Lying, pile.StateOf(second));
            Assert.AreNotEqual(first, fourth, "it has a body of its own while the old one shrinks");

            for (float t = 0f; t < PeelRules.ShrinkSeconds + Dt; t += Dt) pile.Step(Dt);
            Assert.AreEqual(PeelState.None, pile.StateOf(first), "back in the pool");
            pile.Put();
            Assert.AreEqual(PeelState.Shrinking, pile.StateOf(second), "then the next oldest");
        }

        [Test]
        public void AVolley_NeverRunsOutOfBodies()
        {
            var pile = new PeelPile();
            int last = -1;
            for (int i = 0; i < 40; i++)
            {
                int body = pile.Put();
                Assert.That(body, Is.InRange(0, PeelRules.Bodies - 1));
                Assert.AreNotEqual(last, body, "the last one down is never the one taken");
                Assert.AreEqual(PeelState.Lying, pile.StateOf(body));
                Assert.LessOrEqual(pile.Lying, PeelRules.Most);
                if (i % 5 == 0) pile.Use(body);
                last = body;
            }
            pile.Clear();
            Assert.IsTrue(pile.Empty);
        }

        [Test]
        public void OneThatIsUsed_FliesOff_AndMakesRoom()
        {
            var pile = new PeelPile();
            int body = pile.Put();
            Assert.IsFalse(pile.Ready(body), "not in the instant it lands");
            pile.Step(PeelRules.LiesAfter + Dt);
            Assert.IsTrue(pile.Ready(body));

            pile.Use(body);
            Assert.IsFalse(pile.Ready(body), "used up");
            Assert.AreEqual(0, pile.Lying);
            Assert.AreEqual(PeelState.Flying, pile.StateOf(body));
            pile.Step(PeelRules.FlySeconds + Dt);
            Assert.IsTrue(pile.Empty);
            pile.Use(body);
            Assert.AreEqual(PeelState.None, pile.StateOf(body), "nothing there to use");
        }

        [Test]
        public void WhoeverGoesOverIt_IsOnIt_AtAnySpeed([Values(2f, 12f, 30f, 55f)] float speed, [Values(20, 60, 144)] int fps)
        {
            float step = speed / fps;
            int hits = 0;
            for (float z = -8f; z < 8f; z += step)
            {
                if (PeelRules.Crossed(0.3f, 0f, z, 0.3f, 0f, z + step, PeelRules.RiderHalf)) hits++;
            }
            Assert.Greater(hits, 0, "straight over it");

            for (float z = -8f; z < 8f; z += step)
            {
                Assert.IsFalse(PeelRules.Crossed(1f, 0f, z, 1f, 0f, z + step, PeelRules.RiderHalf), "past it");
                Assert.IsFalse(PeelRules.Crossed(0f, 0.8f, z, 0f, 0.8f, z + step, PeelRules.RiderHalf), "over it in the air");
                Assert.IsFalse(PeelRules.Crossed(0f, -3f, z, 0f, -3f, z + step, PeelRules.RiderHalf), "under it");
            }
        }

        [Test]
        public void AJump_IsMeasuredWhereItPassesOver()
        {
            Assert.IsTrue(PeelRules.Crossed(0f, 1f, -1f, 0f, -1f, 1f, 0.2f), "down on it halfway");
            Assert.IsFalse(PeelRules.Crossed(0f, 2f, -1f, 0f, 0f, 1f, 0.2f), "still a metre up as it goes over");
        }

        [Test]
        public void BeingPutSomewhereElse_IsNoStep()
        {
            Assert.IsFalse(PeelRules.Crossed(0f, 0f, -400f, 0f, 0f, 400f, 0.35f));
            Assert.IsTrue(PeelRules.Crossed(0f, 0f, -400f, 0f, 0f, 0.1f, 0.35f), "put down right on it");
            Assert.IsFalse(PeelRules.Crossed(float.NaN, 0f, -1f, 0f, 0f, 1f, 0.35f));
        }

        [Test]
        public void ItPopsUp_ShrinksAway_AndFliesOff_Smoothly()
        {
            Assert.Less(PeelRules.Pop(0f), 0.05f);
            Assert.AreEqual(1f, PeelRules.Pop(PeelRules.PopSeconds), 1e-4f);
            Assert.AreEqual(1f, PeelRules.Pop(100f), 1e-4f);
            Assert.AreEqual(1f, PeelRules.Shrink(0f), 1e-4f);
            Assert.Less(PeelRules.Shrink(PeelRules.ShrinkSeconds), 0.05f);

            float before = 2f;
            for (float t = 0f; t <= PeelRules.ShrinkSeconds; t += Dt)
            {
                float size = PeelRules.Shrink(t);
                Assert.LessOrEqual(size, before);
                Assert.Greater(size, 0f, "never a scale of nothing");
                before = size;
                Assert.Less(PeelRules.Pop(t), 1.2f);
                Assert.Greater(PeelRules.Pop(t), 0f);
            }

            PeelRules.Fly(0f, out float along, out float up, out float over, out float full);
            Assert.AreEqual(0f, along + up + over, 1e-5f, "from where it lay");
            Assert.AreEqual(1f, full, 1e-5f);
            float last = 0f, top = 0f;
            for (float t = 0f; t <= PeelRules.FlySeconds; t += Dt)
            {
                PeelRules.Fly(t, out along, out up, out over, out full);
                Assert.GreaterOrEqual(along, last);
                Assert.GreaterOrEqual(up, 0f, "never under the snow");
                Assert.Greater(full, 0f);
                last = along;
                top = Math.Max(top, up);
            }
            Assert.That(top, Is.InRange(0.8f, 2.5f));
        }
    }
}
