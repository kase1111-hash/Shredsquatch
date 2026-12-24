using System;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The lifts' and the slalom's models: within their triangle and part budgets, towers that
    /// stretch to their seat, cables that sag between their ends, arch text that can be written,
    /// and a beacon that is a ball, with nothing cross-shaped or named like an emblem.
    /// </summary>
    [TestFixture]
    public class LiftArtTests
    {
        private static ArtModel Tower(float seat, bool gondola)
        {
            var b = new ModelBuilder("Tower");
            LiftArt.AddTower(b, seat, gondola ? (float)LiftLayout.GondolaGauge : (float)LiftLayout.ChairGauge, gondola);
            return b.Build();
        }

        // A tower with the two cables of its uphill span, as the director merges them
        private static ArtModel TowerPiece(float seat, float span, int sides)
        {
            var b = new ModelBuilder("TowerPiece");
            float gauge = (float)LiftLayout.ChairGauge;
            LiftArt.AddTower(b, seat, gauge, false);
            int segments = LiftArt.CableSegments(span);
            LiftArt.AddCable(b, -gauge, seat, -span, seat, 0f, span * 0.02f, segments, sides, 0.06f);
            LiftArt.AddCable(b, gauge, seat, -span, seat, 0f, span * 0.02f, segments, sides, 0.06f);
            return b.Build();
        }

        [TestCase(9.84f, false)]
        [TestCase(12f, false)]
        [TestCase(14.76f, false)]
        [TestCase(13f, true)]
        [TestCase(19f, true)]
        public void Towers_KeepTheirBudget_AndStretchToTheSeat(float seat, bool gondola)
        {
            ArtModel tower = Tower(seat, gondola);
            Assert.LessOrEqual(tower.TriangleCount, gondola ? 700 : 600);
            Assert.AreEqual(4, tower.Parts.Count);
            CollectionAssert.AreEquivalent(new[] { "concrete", "paint", "steel", LiftArt.BeaconPart }, tower.Parts.Select(p => p.Name));
            Assert.IsTrue(tower.Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(seat + LiftArt.BeaconTop, max.Y, 0.05);
            Assert.AreEqual(0, min.Y, 0.05, "it stands on the snow");
        }

        [Test]
        public void TowerPieces_StayUnderTheirBudget()
        {
            Assert.LessOrEqual(TowerPiece(9.84f, 60f, 6).TriangleCount, 1100);
            Assert.LessOrEqual(TowerPiece(14.76f, 120f, 6).TriangleCount, 1200);
            Assert.LessOrEqual(TowerPiece(14.76f, 120f, 4).TriangleCount, 1000);
            Assert.AreEqual(4, TowerPiece(9.84f, 60f, 6).Parts.Count, "the cables are steel: still four draws");

            // A gondola piece at its longest span stays far under a merged mesh's limit
            var b = new ModelBuilder("GondolaPiece");
            LiftArt.AddTower(b, 19f, (float)LiftLayout.GondolaGauge, true);
            int segments = LiftArt.CableSegments(180f);
            LiftArt.AddCable(b, -3f, 19f, -180f, 19f, 0f, 4.5f, segments, 6, 0.06f);
            LiftArt.AddCable(b, 3f, 19f, -180f, 19f, 0f, 4.5f, segments, 6, 0.06f);
            Assert.Less(b.Build().TriangleCount, 21845);
        }

        [Test]
        public void Cables_SagBetweenTheirEnds()
        {
            var b = new ModelBuilder("Cable");
            LiftArt.AddCable(b, 0f, 10f, 0f, 6f, 60f, 1.2f, LiftArt.CableSegments(60f), 6, 0.06f);
            ArtModel cable = b.Build();
            Assert.AreEqual(1, cable.Parts.Count);
            Assert.AreEqual(12 * 2 * 6, cable.TriangleCount, "12 straight pieces of 6 sides, no caps");
            Assert.IsTrue(cable.Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(10 + 0.06, max.Y, 0.01);
            Assert.Less(min.Y, 6f - 0.06f + 0.01f);
            Assert.AreEqual(8, LiftArt.CableSegments(10f));
            Assert.AreEqual(24, LiftArt.CableSegments(120f));
        }

        [Test]
        public void Terminals_Cabins_AndChairs_KeepTheirBudget()
        {
            foreach (LiftKind kind in new[] { LiftKind.Chairlift, LiftKind.Gondola })
            {
                for (int look = 0; look < 4; look++)
                {
                    ArtModel terminal = LiftArt.Terminal(kind, kind == LiftKind.Gondola ? 7f : 5.5f, look);
                    Assert.LessOrEqual(terminal.TriangleCount, 400, kind.ToString());
                    Assert.LessOrEqual(terminal.Parts.Count, 7, kind.ToString());
                    Assert.IsTrue(terminal.Parts.Any(p => p.Name == LiftArt.BeaconPart));
                    Assert.IsTrue(terminal.Parts.Any(p => p.Name == LiftArt.LampPart));
                }
            }

            ArtModel cabin = LiftArt.Cabin(1);
            Assert.LessOrEqual(cabin.TriangleCount, 150);
            Assert.AreEqual(3, cabin.Parts.Count);
            Assert.IsTrue(cabin.Bounds(out Vec3 min, out Vec3 max));
            Assert.That(max.Y, Is.InRange(0.0, 0.1), "it hangs from its grip");
            Assert.AreEqual(-3.45, min.Y, 0.01);

            ArtModel chair = LiftArt.ChairLite();
            Assert.AreEqual(1, chair.Parts.Count);
            Assert.IsTrue(chair.Bounds(out min, out max));
            Assert.AreEqual(2.08, max.Y, 0.01, "its grip at y 2");
            Assert.Less(chair.TriangleCount, 100);
        }

        [Test]
        public void ATerminalsLegs_ReachTheSnow_AndLeaveRoomToRideBetween()
        {
            foreach (LiftKind kind in new[] { LiftKind.Chairlift, LiftKind.Gondola })
            {
                float opening = 2f * (LiftArt.LegX(kind) - LiftArt.LegRadius), side = 2f * (LiftArt.LegZ(kind) - LiftArt.LegRadius);
                Assert.Greater(opening, 3.5f, kind + ": across the hill, for a rider a metre wide");
                Assert.Greater(side, 2.2f, kind + ": and in from the side");

                // The steepest ground a station stands on falls less than the legs reach down
                Assert.Greater(LiftArt.LegSink, 0.25f * (LiftArt.LegZ(kind) + LiftArt.LegRadius), kind.ToString());
                ArtModel terminal = LiftArt.Terminal(kind, kind == LiftKind.Gondola ? 7f : 5.5f, 0);
                Assert.IsTrue(terminal.Bounds(out Vec3 min, out _));
                Assert.AreEqual(-LiftArt.LegSink, min.Y, 0.01);
                ArtPart steel = terminal.Parts.First(p => p.Name == "steel");
                Assert.AreEqual(4, steel.Vertices.Where(v => v.Y < 0f).Select(v => (v.X > 0f, v.Z > 0f)).Distinct().Count(), kind + ": a leg at each corner");
                Assert.IsTrue(steel.Vertices.Where(v => v.Y < 0f).All(v => Math.Abs(Math.Abs(v.X) - LiftArt.LegX(kind)) <= LiftArt.LegRadius + 1e-3f
                    && Math.Abs(Math.Abs(v.Z) - LiftArt.LegZ(kind)) <= LiftArt.LegRadius + 1e-3f), kind + ": where the solid ones stand, and nothing else at the snow");
            }
        }

        [Test]
        public void AnArchsBanner_HangsOverAFullJump_AndOverTheCamera()
        {
            const float rider = 1.8f, camera = 0.9f + 1.8f;     // over the snow (FirstPersonCamera's chase view)
            const float drift = 2.4f;                           // the most the run's snow lay over the arch's foot in 124 of them
            float cloth = SlalomArt.BannerY - SlalomArt.BannerHeight * 0.5f;
            Assert.Greater(cloth, JumpRules.FullHeight + rider + 0.5f, "a rider at the top of a full jump");
            Assert.Greater(cloth - drift, camera + 0.5f, "and the camera, where the snow lies highest");
            Assert.Greater(SlalomArt.PostTop, SlalomArt.BannerY + SlalomArt.BannerHeight * 0.5f, "the posts carry it");
            Assert.IsTrue(SlalomArt.Arch("SLALOM").Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(0, min.Y, 0.01);
            Assert.AreEqual(SlalomArt.PostTop, max.Y, 0.01);
        }

        [Test]
        public void SlalomPoles_AndArches_KeepTheirBudget()
        {
            foreach (bool red in new[] { true, false })
            {
                ArtModel pole = SlalomArt.Pole(red);
                Assert.AreEqual(1, pole.Parts.Count);
                Assert.LessOrEqual(pole.TriangleCount, 40);
                Assert.IsTrue(pole.Bounds(out _, out Vec3 max));
                Assert.AreEqual(SlalomArt.PoleHeight, max.Y, 0.01);
            }
            Assert.AreNotEqual(SlalomArt.Pole(true).Parts[0].Color.R, SlalomArt.Pole(false).Parts[0].Color.R);

            Assert.IsTrue(PropArt.CanWrite("SLALOM"));
            Assert.IsTrue(PropArt.CanWrite("FINISH"));
            foreach (string text in new[] { "SLALOM", "FINISH" })
            {
                ArtModel arch = SlalomArt.Arch(text);
                Assert.LessOrEqual(arch.TriangleCount, 200, text);
                Assert.AreEqual(3, arch.Parts.Count, text);
                Assert.IsTrue(arch.Bounds(out Vec3 min, out Vec3 max));
                Assert.AreEqual(-SlalomArt.PostSpread, min.X, 0.2);
                Assert.AreEqual(SlalomArt.PostSpread, max.X, 0.2);
            }
        }

        [Test]
        public void NothingIsAnEmblem_AndTheLooksDiffer()
        {
            var models = new[]
            {
                Tower(10f, false), Tower(13f, true), LiftArt.Terminal(LiftKind.Chairlift, 5.5f, 0), LiftArt.Cabin(0),
                LiftArt.ChairLite(), SlalomArt.Pole(true), SlalomArt.Arch("SLALOM")
            };
            foreach (ArtModel model in models)
            {
                foreach (ArtPart part in model.Parts)
                {
                    Assert.IsFalse(part.Name.ToLowerInvariant().Contains("cross"), part.Name);
                    Assert.IsTrue(part.Emission.IsBlack, part.Name + ": the director lights the night parts");
                }
            }
            for (int a = 0; a < 4; a++)
            {
                for (int b = a + 1; b < 4; b++)
                {
                    ArtColor ca = LiftArt.LookColor(a), cb = LiftArt.LookColor(b);
                    Assert.IsFalse(ca.R == cb.R && ca.G == cb.G && ca.B == cb.B);
                }
            }
            Assert.AreEqual(LiftArt.LookColor(1).B, LiftArt.LookColor(5).B);
            Assert.AreEqual(LiftArt.LookColor(3).G, LiftArt.LookColor(-1).G);
        }
    }
}
