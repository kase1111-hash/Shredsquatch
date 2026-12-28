using System;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The start of a dogsled race: four sleds with room between them, the camp aside, and nothing standing in anybody's way.</summary>
    [TestFixture]
    public class DogRaceStartTests
    {
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        [Test]
        public void FourSleds_StandSideBySide_EachAboveItsOwnColumn()
        {
            for (int seed = 0; seed < 24; seed++)
            {
                DogRacePlace place = DogRaceStart.At(seed * 71, seed % 3, seed % 5 - 2);
                var x = new[] { place.RiderX, place.RivalX(0), place.RivalX(1), place.RivalX(2) };
                Array.Sort(x);
                for (int i = 1; i < 4; i++) Assert.AreEqual(DogRaceWay.Beside, x[i] - x[i - 1], 1e-9);
                foreach (double sled in x)
                {
                    Assert.Greater(Math.Abs(sled - place.GateInnerX), 2);
                    Assert.Greater(Math.Abs(sled - place.GateOuterX), 2);
                    Assert.Greater((sled - place.GateInnerX) * (place.GateOuterX - sled), 0, "through the gate");
                    Assert.Greater((place.MatFromX - sled) * place.Side, 0, "the mat is outside them");
                }

                // Nearest to the ice, as the way down the bank is the rivals' own
                foreach (int rival in new[] { 0, 1, 2 }) Assert.Less(Math.Abs(place.RiderX - place.MiddleX), Math.Abs(place.RivalX(rival) - place.MiddleX));
            }
        }

        [Test]
        public void TheRowsWay_GoesByThePolesOfTheRiversBoard()
        {
            for (int k = 0; k < 4; k++)
            {
                int seed = 42 + 977 * k, lane = k % 3 - 1;
                DogRacePlace place = DogRaceStart.At(seed, 0, lane);
                for (int i = 0; i < 3; i++)
                {
                    double pole = place.StartZ + DogRaceGround.SignPoleV, x = DogRaceLine.XAt(seed, Settings, lane, pole, DogRaceRivals.HomeColumn(i));
                    Assert.AreEqual(place.RivalX(i), x, 0.5, "straight down from where it stood");
                    foreach (double u in new[] { DogRaceGround.SignPoleIn, DogRaceGround.SignPoleOut })
                    {
                        Assert.Greater(Math.Abs(x - place.Out(u)), DogRaceGround.SignPole + 1.5, "seed " + seed + ", rival " + i);
                    }
                }
                Assert.Greater(Math.Abs(place.RiderX - place.Out(DogRaceGround.SignPoleIn)), 2);
                Assert.Greater(Math.Abs(place.RiderX - place.Out(DogRaceGround.SignPoleOut)), 2);
            }
        }

        [Test]
        public void EverythingAtTheStart_StandsAboveTheRamp_AndTheCampClearOfTheWay()
        {
            Assert.Less(DogRaceStart.RowV + DogRaceRivals.TeamLength, DogRaceStart.GateV, "a team has room before the gate");
            Assert.Less(DogRaceStart.GateV + 5, DogRaceGround.SignPoleV);
            Assert.Less(DogRaceStart.CampV1, IceRiverLayout.RampFrom - 20);
            Assert.Greater(DogRaceStart.MatV0, 0);
            Assert.Greater(DogRaceStart.MatInner - (DogRaceWay.Bank + DogRaceWay.Beside), 4, "the outermost sled goes by the mat");
            Assert.Less(DogRaceStart.CampOuter, IceRiverLayout.LanePitch / 2);
            foreach (double u in new[] { DogRaceStart.MusherU, DogRaceStart.PatientU, DogRaceStart.TentU, DogRaceStart.WreckU })
            {
                Assert.Greater(u, DogRaceStart.MatOuter + 1.5);
                Assert.Less(u, DogRaceStart.CampOuter);
            }
            for (int seed = 0; seed < 30; seed++)
            {
                // No layout has put anything there either
                DogRacePlace place = DogRaceStart.At(seed * 97, seed % 3, seed % 5 - 2);
                var ground = new DogRaceGround(seed * 97, Settings, place.MiddleX);
                ground.Gather(DogRaceGround.StripOf(place.StartZ) - 1);
                ground.Gather(DogRaceGround.StripOf(place.StartZ));
                ground.Gather(DogRaceGround.StripOf(place.StartZ + 60));
                for (double u = DogRaceStart.GateInner; u <= DogRaceStart.CampOuter; u += 2.3)
                {
                    for (double v = 2; v <= DogRaceStart.CampV1 + 4; v += 2) Assert.IsFalse(ground.Blocked(place.Out(u), place.StartZ + v, 0.5), $"seed {seed * 97}: {u}, {v}");
                }
            }
        }

        [Test]
        public void ItIsFound_AtEveryRiver_AndOnlyThere()
        {
            Assert.IsTrue(DogRaceStart.TryNear(42, Settings, 530, IceRiverLayout.Start(2) + 10, 100, out DogRacePlace place));
            Assert.AreEqual(2, place.Cycle);
            Assert.AreEqual(1, place.Lane);
            Assert.AreEqual(DogRaceLine.BankSide(42, 2, 1), place.Side);
            Assert.IsTrue(DogRaceStart.TryNear(42, Settings, 0, IceRiverLayout.Start(0) - 90, 100, out _));
            Assert.IsFalse(DogRaceStart.TryNear(42, Settings, 0, IceRiverLayout.Start(0) + 400, 100, out _));
            Assert.IsFalse(DogRaceStart.TryNear(42, Settings, 0, 3000, 100, out _));
            Assert.IsFalse(DogRaceStart.TryNear(42, null, 0, IceRiverLayout.Start(0), 100, out _));
            Assert.IsTrue(place.OnTheMat((place.MatFromX + place.MatToX) / 2, (place.MatFromZ + place.MatToZ) / 2));
            Assert.IsFalse(place.OnTheMat(place.RiderX, place.RowZ), "nobody in the row stands on it");
        }

        [Test]
        public void TheMat_AsksWhoeverIsSlow_AndHasBothHandsFree()
        {
            Assert.AreEqual(DogRaceWelcome.Ride, DogRaceStart.Ask(true, false, false, true, 12f));
            Assert.AreEqual(DogRaceWelcome.NoLeader, DogRaceStart.Ask(true, false, false, false, 12f));
            Assert.AreEqual(DogRaceWelcome.NoLeader, DogRaceStart.Ask(true, false, true, false, 12f));
            Assert.AreEqual(DogRaceWelcome.TooFast, DogRaceStart.Ask(true, false, false, true, 60f));
            Assert.AreEqual(DogRaceWelcome.Towing, DogRaceStart.Ask(true, false, true, true, 12f));
            Assert.AreEqual(DogRaceWelcome.Nothing, DogRaceStart.Ask(false, false, false, true, 12f));
            Assert.AreEqual(DogRaceWelcome.Nothing, DogRaceStart.Ask(true, true, false, true, 12f));
        }
    }
}
