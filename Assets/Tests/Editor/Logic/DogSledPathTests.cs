using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Sleighs;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where a sled and its team are along their way: on the snow, off a lip each in turn, aside of a tree; and the sled itself, its back out
    /// in a bend and over on its side after a fall.
    /// </summary>
    [TestFixture]
    public class DogSledPathTests
    {
        private const float Gravity = 20f;

        private static DogSledPath Over(Func<float, float> snow)
        {
            var path = new DogSledPath();
            for (int i = 0; i < DogSledPath.Places; i++) path.Snow[i] = snow(DogSledPath.At(i));
            return path;
        }

        private static float Boards => DogSledPath.At(DogSledPath.Boards);

        [Test]
        public void ItReachesPastTheLeadersNoses_AndBehindTheRunners()
        {
            Assert.Greater(DogSledPath.At(DogSledPath.Places - 1), DogTeamRig.RowAt(DogTeamRig.Rows(6) - 1) + DogTeamRig.Nose);
            Assert.Less(DogSledPath.At(0), -DogTeamRig.Reach);
            Assert.AreEqual(DogTeamRig.BoardZ, Boards, 0.03f, "the rider stands at one of its places");
        }

        [Test]
        public void OnAnEvenHill_EverybodyIsOnTheSnow()
        {
            foreach (float grade in new[] { 0.23f, 0f, -0.2f })
            {
                DogSledPath path = Over(z => -grade * z);
                path.Fly(-grade * Boards, -grade, 20f, Gravity, false);
                for (float z = -1.4f; z < 8.4f; z += 0.3f)
                {
                    Assert.AreEqual(-grade * z, path.Height(z), 0.03f, "at " + z);
                    Assert.Less(path.Over(z), DogSledPath.InTheAir);
                }
            }
        }

        [Test]
        public void PastALip_TheTeamIsInTheAir_AndTheSledStillOnTheSnow()
        {
            DogSledPath path = Over(z => z < 4f ? 0f : -6f);
            path.Fly(0f, 0f, 18f, Gravity, false);
            Assert.AreEqual(0f, path.Height(0.9f), 1e-4f);
            Assert.Greater(path.Over(6.35f), 4f, "the leaders have only begun to fall");
            Assert.Less(path.Height(6.35f), path.Height(4.6f) + 1e-4f);

            // Slower, they are down sooner
            DogSledPath slow = Over(z => z < 4f ? 0f : -6f);
            slow.Fly(0f, 0f, 5f, Gravity, false);
            Assert.Less(slow.Height(6.35f), path.Height(6.35f));
            for (float z = -1f; z < 8f; z += 0.1f) Assert.GreaterOrEqual(slow.Height(z), slow.SnowAt(z) - 1e-4f, "nobody is under the snow");
        }

        [Test]
        public void ComingDown_ItMeetsTheSnow_WhereverThatIs()
        {
            DogSledPath path = Over(z => -0.3f * z);
            path.Fly(1f, -0.5f, 15f, Gravity, true);
            Assert.AreEqual(1f, path.Height(Boards), 0.02f);
            Assert.Greater(path.Over(0f), 0.3f);
            for (float z = -1.4f; z < 8.4f; z += 0.2f) Assert.GreaterOrEqual(path.Height(z), path.SnowAt(z) - 1e-4f);
            float was = path.Height(2f);
            path.Shift(-100f);
            Assert.AreEqual(was - 100f, path.Height(2f), 1e-3f, "the world moves with it");
        }

        [Test]
        public void TheLeadersStepAside_AndTheSledDoesNot()
        {
            Assert.AreEqual(0f, DogSledPath.Aside(1.2f, 0f));
            Assert.AreEqual(1.2f, DogSledPath.Aside(1.2f, 6f), 1e-5f);
            Assert.That(DogSledPath.Aside(1.2f, DogTeamRig.FirstPair), Is.InRange(0.5f, 1.1f));

            Assert.Less(DogSledPath.StepAside(0.3f, 0.3f, 0f), 0f, "away from what is on the right");
            Assert.Greater(DogSledPath.StepAside(-0.3f, 0.3f, 0f), 0f);
            Assert.Less(DogSledPath.StepAside(0f, 0.3f, -0.5f), 0f, "dead ahead, the way it is steered");
            Assert.Greater(DogSledPath.StepAside(0f, 0.3f, 0.5f), 0f);
            Assert.AreEqual(0f, DogSledPath.StepAside(2f, 0.3f, 0f), "it is not in the way");
        }

        private static SleighFrame Level => new SleighFrame { At = new Vec3(0f, 0f, 0f), Right = new Vec3(1f, 0f, 0f), Up = new Vec3(0f, 1f, 0f), Forward = new Vec3(0f, 0f, 1f) };

        [Test]
        public void ToTheRight_ItsBackGoesLeft_AndItsBowStaysWithTheTeam()
        {
            SleighFrame swung = DogSledPath.Swung(Level, 8f, 0f);
            Vec3 bow = swung.Point(DogTeamRig.Hitch), back = swung.Point(new Vec3(0f, 0f, DogTeamRig.RunnerBack));
            Assert.AreEqual(0f, bow.X, 1e-4f);
            Assert.AreEqual(DogTeamRig.Hitch.Z, bow.Z, 1e-4f);
            Assert.That(back.X, Is.InRange(-0.5f, -0.2f));
            Assert.Greater(swung.Yaw, 0f);
        }

        [Test]
        public void RolledOver_ItLiesOnThatSide_OnTheSnow()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                SleighFrame over = DogSledPath.Rolled(Level, DogSledTip.OnItsSide * side, DogSledTip.Edge * side);
                Vec3 bar = over.Point(new Vec3(0f, DogTeamRig.GripY, DogTeamRig.GripZ));
                Assert.Greater(bar.X * side, 0.9f, "the handlebar has gone over");
                Assert.That(bar.Y, Is.InRange(0.1f, 0.6f));
                Assert.Greater(over.Point(new Vec3(side * DogTeamRig.RunnerHalf, 0f, 0f)).Y, 0f);
            }
        }

        [Test]
        public void AFallenSled_GoesOver_LiesThere_AndIsUpAgainBeforeTheRiderIs()
        {
            Assert.AreEqual(0f, DogSledTip.Over(WipeoutPhase.None, 0.5f));
            Assert.AreEqual(0f, DogSledTip.Over(WipeoutPhase.Tumble, 0f));
            Assert.AreEqual(1f, DogSledTip.Over(WipeoutPhase.Tumble, 1f), 1e-3f);
            Assert.AreEqual(1f, DogSledTip.Over(WipeoutPhase.Settle, 0.5f));
            Assert.AreEqual(1f, DogSledTip.Over(WipeoutPhase.GetUp, 0f));
            Assert.AreEqual(0f, DogSledTip.Over(WipeoutPhase.GetUp, 0.75f), 1e-3f);
            Assert.AreEqual(0f, DogSledTip.Away(WipeoutPhase.GetUp, 1f), 1e-4f);
            Assert.AreEqual(0f, DogSledTip.Away(WipeoutPhase.Tumble, 0f));

            // No jump from one part to the next, nor within one
            float was = 0f, off = 0f;
            foreach (WipeoutPhase phase in new[] { WipeoutPhase.Tumble, WipeoutPhase.Settle, WipeoutPhase.GetUp })
            {
                for (float t = 0f; t <= 1f; t += 0.01f)
                {
                    float over = DogSledTip.Over(phase, t), away = DogSledTip.Away(phase, t);
                    Assert.Less(Math.Abs(over - was), 0.06f, phase + " at " + t);
                    Assert.Less(Math.Abs(away - off), 0.05f, phase + " at " + t);
                    was = over;
                    off = away;
                }
            }
        }
    }
}
