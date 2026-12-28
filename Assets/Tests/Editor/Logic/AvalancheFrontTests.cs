using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The avalanche's wall of snow: it breaks loose where the Sasquatch would come, is never left behind, gets a rider
    /// who lies in the snow, waits where no snow comes, and comes on in a run that is ridden on.
    /// </summary>
    [TestFixture]
    public class AvalancheFrontTests
    {
        private const float Frame = 1f / 60f;
        private static readonly Difficulty[] Walled = { Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        private static FrontRider At(double z, float km = 8f, bool down = false) => new FrontRider { Z = z, Km = km, Down = down, Grade = 0.3f, Footing = 1f };

        /// <summary>One that is on its way, the rider at z 0.</summary>
        private static AvalancheFront Loose(Difficulty difficulty, float km = 8f)
        {
            var front = new AvalancheFront();
            front.Reset(difficulty);
            front.Step(Frame, At(0.0, km));
            Assert.IsTrue(front.Active);
            return front;
        }

        /// <summary>Ride on at a pace for so long, from z; where that ends.</summary>
        private static double Ride(AvalancheFront front, double z, float pace, float seconds, Action<double> each = null, bool down = false)
        {
            for (float t = 0f; t < seconds && !front.Caught; t += Frame)
            {
                z += pace * Frame;
                front.Step(Frame, At(z, 8f, down));
                each?.Invoke(z);
            }
            return z;
        }

        [Test]
        public void ItBreaksLoose_WhereTheSasquatchWouldCome_Once()
        {
            foreach (Difficulty d in Walled)
            {
                ChaseTuning tuning = ChaseTuning.For(d);
                var front = new AvalancheFront();
                front.Reset(d);
                front.Step(Frame, At(100.0, tuning.SpawnKm - 0.01f));
                Assert.IsFalse(front.Active, d + ": too early");
                Assert.AreEqual(0f, front.Near);
                front.Step(Frame, At(100.0, tuning.SpawnKm));
                Assert.IsTrue(front.Broke && front.Active, d.ToString());
                Assert.AreEqual(Math.Min(tuning.FirstGap, AvalancheFront.Farthest(d)), front.Gap, 0.01f);
                front.Step(Frame, At(100.2, tuning.SpawnKm));
                Assert.IsFalse(front.Broke, d + ": once");
            }
        }

        [Test]
        public void NoRiderIsEverRidOfIt([Values(Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme)] Difficulty d)
        {
            AvalancheFront front = Loose(d);
            Ride(front, 0.0, 60f, 120f, z =>
            {
                Assert.LessOrEqual(front.Gap, AvalancheFront.Farthest(d));
                Assert.AreEqual(z - front.Gap, front.Z, 0.01, "and it is where the gap says");
            });
            Assert.IsTrue(front.Active && !front.Caught);
            Assert.AreEqual(AvalancheFront.Farthest(d), front.Gap, 1f);
            Assert.Less(front.Gap, ChaseRules.EscapeGap, "nobody escapes it, so nobody is paid for that");
        }

        [Test]
        public void TheHarder_TheNearerItStays()
        {
            Assert.AreEqual(500f, AvalancheFront.Farthest(Difficulty.Normal));
            Assert.AreEqual(300f, AvalancheFront.Farthest(Difficulty.Hard));
            Assert.AreEqual(220f, AvalancheFront.Farthest(Difficulty.Extreme));
        }

        [Test]
        public void ARiderWhoStaysDown_IsCaught_AndItStopsThere()
        {
            foreach (Difficulty d in Walled)
            {
                AvalancheFront front = Loose(d);
                float before = front.Gap;
                Ride(front, 0.0, 0f, 90f, _ =>
                {
                    Assert.LessOrEqual(front.Gap, before + 1e-3f, "it never falls back from one who lies there");
                    before = front.Gap;
                }, true);
                Assert.IsTrue(front.Caught, d + ": still " + front.Gap + " m off");
                Assert.LessOrEqual(front.Gap, AvalancheFront.Reach);
                double z = front.Z;
                front.Step(1f, At(50.0));
                Assert.AreEqual(z, front.Z, d + ": it has come to rest");
            }
        }

        [Test]
        public void IndoorsAndUnderCover_ItWaitsWithTheSameGap()
        {
            AvalancheFront front = Loose(Difficulty.Normal);
            double z = Ride(front, 0.0, 4f, 12f);
            float gap = front.Gap;
            FrontRider covered = At(z);
            covered.Covered = true;
            for (int i = 0; i < 600; i++)
            {
                covered.Z = z += 0.2;
                front.Step(Frame, covered);
                Assert.IsTrue(front.Held);
                Assert.AreEqual(gap, front.Gap, 1e-3f);
                Assert.AreEqual(0f, front.Near, "and nothing of it in the air");
                Assert.AreEqual(0f, front.Speed);
            }
            front.Step(Frame, At(z));
            Assert.IsFalse(front.Held, "out of a tunnel it is there at once");
            Assert.AreEqual(gap, front.Gap, 1f);
        }

        [Test]
        public void AfterABuilding_ItComesOnFromFurtherOff()
        {
            foreach (Difficulty d in Walled)
            {
                ChaseTuning tuning = ChaseTuning.For(d);
                AvalancheFront front = Loose(d);
                double z = 0.0;
                while (front.Gap > 40f) { z += 2f * Frame; front.Step(Frame, At(z)); }
                FrontRider inside = At(z);
                inside.Indoors = true;
                for (int i = 0; i < 300; i++) front.Step(Frame, inside);
                Assert.IsTrue(front.Held && !front.Caught);
                front.Step(Frame, At(z));
                Assert.IsTrue(front.Held, "a moment's grace at the door");
                for (int i = 0; i < 120 && front.Held; i++) front.Step(Frame, At(z));
                Assert.IsFalse(front.Held);
                Assert.That(front.Gap, Is.InRange(Math.Min(tuning.LodgeMinGap, AvalancheFront.Farthest(d)) - 2f, tuning.LodgeMaxGap + 1f), d.ToString());
            }
        }

        [Test]
        public void ItNeverBreaksLoose_OnARiderIndoors()
        {
            var front = new AvalancheFront();
            front.Reset(Difficulty.Normal);
            FrontRider inside = At(0.0);
            inside.Indoors = true;
            front.Step(Frame, inside);
            Assert.IsFalse(front.Active);
            front.Step(Frame, At(0.0));
            Assert.IsTrue(front.Broke);
        }

        [Test]
        public void ARiderPutBackUpTheHill_IsNotPutIntoIt()
        {
            AvalancheFront front = Loose(Difficulty.Hard);
            double z = 0.0;
            while (front.Gap > 25f) { z += 2f * Frame; front.Step(Frame, At(z)); }
            float gap = front.Gap;
            front.Step(Frame, At(z - 40.0));
            Assert.IsFalse(front.Caught);
            Assert.AreEqual(gap, front.Gap, 1f);
        }

        [Test]
        public void NearAndClose_GoByTheMetersGaps()
        {
            foreach (Difficulty d in Walled)
            {
                AvalancheFront front = Loose(d);
                bool far = false, near = false, close = false;
                Ride(front, 0.0, 0f, 90f, _ =>
                {
                    if (front.Caught) return;
                    Assert.AreEqual(front.Gap < front.Gaps.Pulse, front.IsClose);
                    Assert.AreEqual(front.Gap < front.Gaps.Danger, front.Near > 0f);
                    far |= front.Near <= 0f;
                    near |= front.Near > 0f && !front.IsClose;
                    close |= front.IsClose;
                }, true);
                Assert.IsTrue(far && near && close, d.ToString());
            }
        }

        [Test]
        public void AfterStandingStillForSomething_ItIsNoNearerThanAsked()
        {
            AvalancheFront front = Loose(Difficulty.Normal);
            double z = 0.0;
            while (front.Gap > 60f) { z += 2f * Frame; front.Step(Frame, At(z)); }
            front.HoldAtLeast(300f);
            Assert.AreEqual(300f, front.Gap);
            front.HoldAtLeast(100f);
            Assert.AreEqual(300f, front.Gap, "and never nearer by it");
        }

        [Test]
        public void AKeptRun_IsRiddenOnWithIt()
        {
            AvalancheFront front = Loose(Difficulty.Normal);
            double z = 0.0;
            while (front.Gap > 470f) { z += 5f * Frame; front.Step(Frame, At(z)); }
            var run = new KeptRun();
            front.Keep(run);
            Assert.IsTrue(run.Hunted && run.HuntActive);
            Assert.AreEqual(front.Gap, run.HuntGap);

            var next = new AvalancheFront();
            next.Reset(Difficulty.Normal);
            next.Restore(run, 5000.0, 8f);
            Assert.IsTrue(next.Active);
            Assert.AreEqual(5000.0 - next.Gap, next.Z, 0.01);
            Assert.AreEqual(run.HuntGap, next.Gap, 0.01f);
            next.Step(Frame, At(5000.0));
            Assert.IsFalse(next.Broke, "it is not announced again");

            run.HuntGap = 5f;
            next.Reset(Difficulty.Normal);
            next.Restore(run, 5000.0, 8f);
            Assert.GreaterOrEqual(next.Gap, ChaseTuning.Normal.LodgeMinGap, "not from right behind");
        }

        [Test]
        public void ARunKeptBeforeItCame_HasNone()
        {
            var front = new AvalancheFront();
            front.Reset(Difficulty.Normal);
            var run = new KeptRun { Hunted = true, HuntActive = true, HuntGap = 12f };
            front.Keep(run);
            Assert.IsFalse(run.Hunted || run.HuntActive);
            front.Restore(run, 0.0, 2f);
            Assert.IsFalse(front.Active);
        }

        [Test]
        public void ALongFrameOrNone_DoesNoHarm()
        {
            AvalancheFront front = Loose(Difficulty.Normal);
            float gap = front.Gap;
            front.Step(0f, At(0.0));
            Assert.AreEqual(gap, front.Gap);
            front.Step(Frame, At(double.NaN));
            Assert.AreEqual(gap, front.Gap);
            front.Step(1f, At(20.0));
            Assert.IsFalse(front.Caught);
            Assert.IsFalse(float.IsNaN(front.Gap));
        }

        [Test]
        public void TheAirClosesIn_AsItComes()
        {
            Assert.AreEqual(FrontWeather.SeesAtFirst, FrontWeather.Sees(0f), 0.01f);
            Assert.AreEqual(FrontWeather.SeesAtLast, FrontWeather.Sees(1f), 0.01f);
            Assert.AreEqual(0f, FrontWeather.Balls(0f, false));
            Assert.AreEqual(0f, FrontWeather.Gusts(0.4f, false), "powder only blows past once the wall is close");
            Assert.Greater(FrontWeather.Gusts(1f, false), FrontWeather.Gusts(0.7f, false));
            Assert.Less(FrontWeather.Gusts(1f, true), FrontWeather.Gusts(1f, false), "a phone has fewer");
            Assert.AreEqual(0f, FrontWeather.Overcast(0f));
            Assert.AreEqual(0f, FrontWeather.Snow(0f));
            for (int i = 1; i <= 100; i++)
            {
                float a = (i - 1) / 100f, b = i / 100f;
                Assert.Less(FrontWeather.Sees(b), FrontWeather.Sees(a));
                Assert.Greater(FrontWeather.Overcast(b), FrontWeather.Overcast(a));
                Assert.Greater(FrontWeather.Snow(b), FrontWeather.Snow(a));
                Assert.Greater(FrontWeather.Balls(b, false), FrontWeather.Balls(a, false));
                Assert.Less(FrontWeather.Balls(b, true), FrontWeather.Balls(b, false), "a phone has fewer");
            }
            Assert.LessOrEqual(FrontWeather.Overcast(5f), 1f);

            // Half way in the peaks are as good as gone, and one sees less than half as far as on a clear day
            Assert.Greater(FrontWeather.Overcast(0.5f), 0.7f);
            Assert.Less(FrontWeather.Sees(0.5f), 100f);
        }
    }
}
