using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Decision 13's balance: on steeper snow a board's top speed rises (BoardSpeed.TopScale), and the
    /// Sasquatch's pace rises alike (BoardSpeed.ChasePace), so a wipeout costs about the ground it costs
    /// on the 0.15 grade, where neither changes. A model of a wipeout with the Sasquatch behind: the
    /// rider at its top speed goes down (4 s), gets up (1.5 s) and rides off from 30 km/h in a tuck;
    /// the Sasquatch runs at its rubber band's pace (1.3 far behind, 0.8 close, 1.3 x 1.2 while the
    /// rider is down).
    /// </summary>
    [TestFixture]
    public class ChaseBalanceTests
    {
        /// <summary>
        /// Metres of gap the Sasquatch gains from gap0 on a slope of grade G before the rider is back
        /// up to speed (or caught). isNew: the board with BoardSpeed (a top raised by the steepness);
        /// otherwise the board as it rides the 0.15 grade (IceGrip.StepSpeed, a 120 km/h top). pace: the
        /// Sasquatch's multiple.
        /// </summary>
        private static double Lost(double grade, bool isNew, double pace, double gap0)
        {
            const float dt = 0.02f;
            double cos2 = 1.0 / (1.0 + grade * grade);
            double stretch = Math.Sqrt(1.0 + grade * grade);
            float baseTop = 120f / 3.6f;
            float top = isNew ? baseTop * BoardSpeed.TopScale((float)grade) : baseTop;
            float angle = (float)(Math.Atan(grade) * 180.0 / Math.PI);
            float slope = BoardSpeed.SlopeAngle((float)grade);

            double rider = 0.0;
            double sasquatch = -gap0 / stretch;
            float v = top;
            double sv = 25.0 * pace * Band(gap0);
            double ragdoll = 2.0 + 2.0 * Math.Clamp((v * 3.6 - 50.0) / 50.0, 0.0, 1.0);
            const double recover = 1.5;

            double time = 0.0, smallest = gap0;
            bool restarted = false;
            while (time < 120.0)
            {
                bool down = time < ragdoll;
                bool gettingUp = !down && time < ragdoll + recover;
                if (down || gettingUp) v = 0f;
                else if (!restarted)
                {
                    v = 30f / 3.6f;
                    restarted = true;
                }
                else
                {
                    v = isNew
                        ? BoardSpeed.Step(v, slope, 15f, true, 1.5f, false, 0.5f, false, top, 1f, dt, 1f)
                        : IceGrip.StepSpeed(v, angle, 15f, true, 1.5f, false, 0.5f, false, top, dt, 1f);
                }

                double gap = (rider - sasquatch) * stretch;
                double multiplier = down ? 1.3 * 1.2 : Band(gap);
                sv += (25.0 * pace * multiplier - sv) * Math.Min(1.0, 2.0 * dt);
                rider += v * cos2 * dt;
                sasquatch += sv * dt;
                time += dt;

                gap = (rider - sasquatch) * stretch;
                if (gap < smallest) smallest = gap;
                if (gap <= 3.0) break;
            }
            return gap0 - smallest;
        }

        /// <summary>The rubber band by the gap: far behind it hurries, close by it eases off.</summary>
        private static double Band(double gap) => gap > 800.0 ? 1.3 : (gap < 200.0 ? 0.8 : 1.0);

        [Test]
        public void AWipeout_CostsAboutTheSameOnSteeperSnow_WhenThePaceFollows()
        {
            foreach (double gap in new[] { 800.0, 500.0, 300.0 })
            {
                double bunny = Lost(0.15, false, 1.0, gap);
                double main = Lost(0.23, true, BoardSpeed.ChasePace(0.23f), gap);
                double steep = Lost(0.30, true, BoardSpeed.ChasePace(0.30f), gap);
                Assert.That(main / bunny, Is.EqualTo(1.0).Within(0.08), "the 0.23 grade at a gap of " + gap + " m: " + main + " against " + bunny);
                Assert.That(steep / bunny, Is.EqualTo(1.0).Within(0.08), "the 0.30 grade at a gap of " + gap + " m: " + steep + " against " + bunny);
            }
        }

        [Test]
        public void WithoutThePace_TheSasquatchFallsBehindOnSteepSnow()
        {
            double bunny = Lost(0.15, false, 1.0, 800.0);
            double paceOne = Lost(0.30, true, 1.0, 800.0);
            Assert.That(paceOne, Is.LessThanOrEqualTo(bunny * 0.95), "a pace of 1 on the 0.30 grade: " + paceOne + " against " + bunny);
        }

        [Test]
        public void OnTheBunnyGrade_ThePaceIsUnchanged()
        {
            Assert.That(BoardSpeed.ChasePace(0.15f), Is.EqualTo(1f));
        }
    }
}
