using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The curling's place on the lake (CurlingRink.TryPlace), its mat (CurlingMatRules) and the one game a lake gives
    /// (CurlingVisit): there on every lake, on thick ice, with room to brake above it.
    /// </summary>
    [TestFixture]
    public class CurlingPlaceTests
    {
        [Test]
        public void EveryLake_HasASheet_OnThickIce_BesideSnowToBrakeOn()
        {
            for (int i = 0; i < 20; i++)
            {
                int seed = i * 7919 - 1234;
                for (int cycle = 0; cycle < 3; cycle++)
                for (int lane = -1; lane <= 1; lane++)
                {
                    string at = $"seed {seed} cycle {cycle} lane {lane}";
                    Assert.IsTrue(CurlingRink.TryPlace(seed, cycle, lane, out LakeArea apron, out LakeArea sheet), at);
                    Assert.AreEqual(CurlingRink.Length, sheet.EndZ - sheet.StartZ, 0.01, at);
                    Assert.AreEqual(CurlingRink.HalfWidth, sheet.HalfWidth, 0.01, at);
                    Assert.AreEqual(Math.Sign(sheet.CentreX - apron.CentreX), apron.Side, at + ": the sheet is on the lake's own side of the snow");
                    Assert.GreaterOrEqual(sheet.StartZ, apron.EndZ, at);

                    for (double z = apron.StartZ; z < apron.EndZ; z += 4) Assert.AreEqual(0, LakeLayout.IceAt(seed, apron.CentreX, z), at + ": snow to brake on");
                    for (double z = sheet.StartZ; z <= sheet.EndZ; z += 3)
                    for (double x = sheet.CentreX - 2; x <= sheet.CentreX + 2; x += 2)
                    {
                        Assert.IsFalse(LakeLayout.ThinAt(seed, x, z), at);
                    }

                    // Straight on from the mat is open, thick ice as far as anyone's first look goes
                    Assert.IsFalse(LakeLayout.ThinWithin(seed, apron.CentreX, apron.StartZ, 200, out _), at);
                    for (double z = apron.StartZ; z < sheet.EndZ + 30; z += 5)
                    {
                        Assert.IsFalse(LakeLayout.Blocks(seed, new TerrainFeatureSettings(), apron.CentreX, z), at + ": the way on from the mat is clear");
                    }
                }
            }
        }

        [Test]
        public void ThereIsRoomToBrake_FromAnyOrdinarySpeed()
        {
            // The snow begins 35 m above the mat's upper edge and the mat's reach ends 9 m below it: the brakes alone,
            // on the lake's own slope, are enough from 90 km/h
            Assert.IsTrue(CurlingRink.TryPlace(42, 0, 0, out LakeArea apron, out LakeArea sheet));
            double room = sheet.StartZ - 17 + 4 + 5 - apron.StartZ;
            Assert.Greater(room, 40);

            float speed = 90f / 3.6f, dt = 1f / 60f;
            double gone = 0;
            while (speed * 3.6f > CurlingMatRules.SlowKmh && gone < 100)
            {
                speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle(0.04f), 15f, false, 1.3f, true, 0.5f, false, 140f / 3.6f, 1f, dt, 1f);
                gone += speed * dt;
            }
            Assert.Less(gone, room);
        }

        [Test]
        public void TheMat_StartsForASlowRiderOnTheSnow()
        {
            Assert.AreEqual(CurlingWelcome.Play, CurlingMatRules.Ask(true, false, false, 20f));
            Assert.AreEqual(CurlingWelcome.Play, CurlingMatRules.Ask(true, false, false, CurlingMatRules.SlowKmh));
            Assert.AreEqual(CurlingWelcome.TooFast, CurlingMatRules.Ask(true, false, false, 26f));
            Assert.AreEqual(CurlingWelcome.Towing, CurlingMatRules.Ask(true, false, true, 10f), "home first");
            Assert.AreEqual(CurlingWelcome.Nothing, CurlingMatRules.Ask(false, false, false, 10f), "in the air");
            Assert.AreEqual(CurlingWelcome.Nothing, CurlingMatRules.Ask(true, true, false, 0f), "down");
        }

        [Test]
        public void ALake_GivesOneGameARun()
        {
            var visit = new CurlingVisit();
            Assert.IsTrue(visit.MayPlay(0, 0));
            visit.Note(0, 0);
            Assert.IsFalse(visit.MayPlay(0, 0));
            Assert.IsTrue(visit.MayPlay(1, 0), "the next lake");
            Assert.IsTrue(visit.MayPlay(0, 1), "the lake beside it");
            visit.Forget();
            Assert.IsTrue(visit.MayPlay(0, 0), "a new run");
        }

        [Test]
        public void TheRunsCounts_KnowTheCurling()
        {
            var run = new RunStats { CurlingGames = 2, CurlingWins = 1 };
            run.Reset();
            Assert.AreEqual((0, 0), (run.CurlingGames, run.CurlingWins));
            Assert.AreEqual(26, (int)ScoreSource.Curling, "appended, never moved");
        }
    }
}
