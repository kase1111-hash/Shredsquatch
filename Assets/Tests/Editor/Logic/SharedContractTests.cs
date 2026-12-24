using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Progression;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The values the batch's workstreams share and must not move: enum slots that are saved or
    /// serialized, the restart speed, the grind lines' pay tables, the rails' and lifts' models,
    /// and the town's keep-offs as TerrainFeatures sees them.
    /// </summary>
    [TestFixture]
    public class SharedContractTests
    {
        [Test]
        public void RailType_KeepsItsOldValues_AndAppendsTheNewKinds()
        {
            Assert.AreEqual(new[]
            {
                "FallenPine", "FenceRail", "LogPile", "MetalBarrier", "CabinRidge", "PipeRail", "ChairliftCable",
                "FunBox", "FlatBox", "DownBox", "Bench", "Ledge", "Cable"
            }, Enum.GetNames(typeof(RailType)));
            for (int i = 0; i <= 12; i++)
            {
                Assert.AreEqual(i, (int)(RailType)Enum.Parse(typeof(RailType), Enum.GetNames(typeof(RailType))[i]));
            }
        }

        [Test]
        public void TheAppendedSlots_HaveTheirValues()
        {
            Assert.AreEqual(2, (int)SpeedSource.Stomp);
            Assert.AreEqual(3, (int)SpeedSource.Tow);
            Assert.AreEqual(4, (int)SpeedSource.Water);
            Assert.AreEqual(22, (int)AchievementId.EscapeArtist);
            Assert.AreEqual(23, (int)AchievementId.SlalomAce);
            Assert.AreEqual(5, (int)CourseSection.Town);
            Assert.AreEqual(0, (int)LiftKind.Chairlift);
            Assert.AreEqual(1, (int)LiftKind.Gondola);
            string[] kinds = Enum.GetNames(typeof(ScoreTargetKind));
            Assert.AreEqual("SlalomGate", kinds[kinds.Length - 1], "SlalomGate is appended");
        }

        [Test]
        public void Rails_FencesLiftsAndTheLongRails_KeepTheirSharedNumbers()
        {
            Assert.AreEqual(27, (int)AchievementId.WholeRail);
            Assert.AreEqual(28, (int)AchievementId.NotWaldo);
            Assert.AreEqual(208, LiftLayout.SaltChairCut);
            Assert.AreEqual(460, LongRailSupers.SaltLongRail);
            Assert.AreEqual(new[] { 0, 1, 2 }, new[] { (int)FenceMaterial.Wood, (int)FenceMaterial.Metal, (int)FenceMaterial.Net });
            Assert.AreEqual(WallRules.CrashKmh, BounceFenceRules.NormalWreckKmh, "a wall's own number");
            Assert.AreEqual(4000, RailLineLooks.Cap);
            Assert.AreEqual(230f, GrindLineRules.WholeSuper, "what counts as a whole 250 m rail");
            Assert.Greater(LongRailSupers.MinRun, GrindLineRules.WholeSuper);

            // What the wind and the snow bike do to the balance
            Assert.AreEqual(0.5f, GrindTilt.Wind);
            Assert.AreEqual(0.9f, GrindTilt.BikeGrowth);
            Assert.AreEqual(0.85f, GrindTilt.BikeSteer);
        }

        [Test]
        public void SlalomGates_AreLabelledSkyBlue()
        {
            uint c = LabelStyle.KindColor(ScoreTargetKind.SlalomGate);
            Assert.AreEqual(0x73C7FFFFu, c);
            Assert.AreEqual(0.45, ((c >> 24) & 0xFF) / 255.0, 0.003);
            Assert.AreEqual(0.78, ((c >> 16) & 0xFF) / 255.0, 0.003);
            Assert.AreEqual(1.0, ((c >> 8) & 0xFF) / 255.0, 0.003);
            foreach (ScoreTargetKind other in Enum.GetValues(typeof(ScoreTargetKind)))
            {
                if (other == ScoreTargetKind.SlalomGate) continue;
                Assert.AreNotEqual(c, LabelStyle.KindColor(other), "a colour of its own, unlike " + other);
            }
        }

        [Test]
        public void ACrashRestarts_FasterThanARelocation()
        {
            Assert.AreEqual(35f, Constants.Speed.CrashRestart);
            Assert.AreEqual(30f, Constants.Speed.WipeoutRecovery);
        }

        [Test]
        public void GrindLines_PayTheirRates_UpToTheirCaps()
        {
            Assert.AreEqual(60f, GrindLineRules.PointsPerMetre(RailType.Bench));
            Assert.AreEqual(45f, GrindLineRules.PointsPerMetre(RailType.Ledge));
            Assert.AreEqual(30f, GrindLineRules.PointsPerMetre(RailType.Cable));
            Assert.AreEqual(1000, GrindLineRules.Cap(RailType.Bench, 0));
            Assert.AreEqual(1500, GrindLineRules.Cap(RailType.Ledge, 0));
            Assert.AreEqual(4000, GrindLineRules.Cap(RailType.Cable, 0));
            Assert.AreEqual(0, GrindLineRules.Cap(RailType.FunBox, 0), "the park's boxes are not capped");
            Assert.AreEqual(700, GrindLineRules.Cap(RailType.Bench, 700), "a line's own cap wins");
        }

        [Test]
        public void RailArt_BuildsTheThreeRails_AndNamesTheirKeys()
        {
            Assert.AreEqual(ArtLibrary.Build(ArtKind.FenceRail, 0).TriangleCount, RailArt.Build(RailKind.Fence, 0f).TriangleCount);
            Assert.AreEqual(ArtLibrary.Build(ArtKind.PipeRail, 0).TriangleCount, RailArt.Build(RailKind.Pipe, 0f).TriangleCount);
            Assert.AreEqual(ArtLibrary.Build(ArtKind.MetalRail, 0).TriangleCount, RailArt.Build(RailKind.Metal, 0f).TriangleCount);
            Assert.AreEqual("Rail/Pipe/0", RailArt.Key(RailKind.Pipe, 0f));
            Assert.AreEqual("Rail/Fence/-15", RailArt.Key(RailKind.Fence, -7.5f));
            Assert.AreEqual(RailKind.Pipe, RailArt.KindOf("PipeRail(Clone)"));
            Assert.AreEqual(RailKind.Metal, RailArt.KindOf("MetalRail"));
            Assert.AreEqual(RailKind.Fence, RailArt.KindOf("FenceRail"));
            Assert.AreEqual(RailKind.Fence, RailArt.KindOf(null));
        }

        [Test]
        public void TheSharedTowerPiece_AtTheOldSeat_IsTheOldTower()
        {
            // AddChairliftTower is internal to the game assembly (LiftArt builds the lifts' towers
            // with it), so the test reaches it by reflection; that also pins its signature.
            var add = typeof(ArtLibrary).GetMethod("AddChairliftTower",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static, null,
                new[] { typeof(ModelBuilder), typeof(float), typeof(float), typeof(float), typeof(float), typeof(float) }, null);
            Assert.IsNotNull(add, "ArtLibrary.AddChairliftTower(ModelBuilder, seat, halfGauge, mastBase, mastTop, armLength)");
            var b = new ModelBuilder("Tower");
            add.Invoke(null, new object[] { b, 9.84f, 2.5f, 0.3f, 0.19f, 5.6f });
            ArtModel tower = b.Build();
            ArtModel old = ArtLibrary.Build(ArtKind.ChairliftTower, 0);
            Assert.AreEqual(old.TriangleCount, tower.TriangleCount);
            Assert.IsTrue(tower.Bounds(out Vec3 min, out Vec3 max));
            Assert.IsTrue(old.Bounds(out Vec3 oldMin, out Vec3 oldMax));
            Assert.AreEqual(oldMax.Y, max.Y, 1e-5f);
            Assert.AreEqual(oldMin.Y, min.Y, 1e-5f);
            Assert.AreEqual(oldMin.X, min.X, 1e-5f);
            Assert.AreEqual(oldMax.X, max.X, 1e-5f);
            Assert.AreEqual(oldMin.Z, min.Z, 1e-5f);
            Assert.AreEqual(oldMax.Z, max.Z, 1e-5f);
        }

        [Test]
        public void TheTown_LiftsAndSlalom_AreOnByDefault_AndTheTownStartsEachCycle()
        {
            var s = new TerrainFeatureSettings();
            Assert.IsTrue(s.Lifts, "lifts are on by default");
            Assert.IsTrue(s.Slalom, "slalom courses are on by default");
            double town = CourseMap.SectionStart(CourseSection.Town, 0) + 600;
            Assert.AreEqual(CourseSection.Town, CourseMap.SectionAt(town));
            for (double z = town - 600; z < town + 600; z += 37.5)
            {
                for (double x = -120; x <= 120; x += 7.5)
                {
                    bool own = TownLayout.IsReserved(42, s, x, z) || LiftLayout.IsReserved(42, s, x, z)
                        || SlalomLayout.IsReserved(42, s, x, z);
                    if (own)
                    {
                        Assert.IsTrue(TerrainFeatures.IsReserved(42, s, x, z),
                            "TerrainFeatures.IsReserved ORs in the town's, lifts' and slalom's keep-offs at " + x + ", " + z);
                    }
                }
            }
            Assert.AreEqual(9000.0, TownLayout.TownStart(0));
            Assert.AreEqual(9000.0 + CourseMap.CycleLength, TownLayout.TownStart(1));
        }
    }
}
