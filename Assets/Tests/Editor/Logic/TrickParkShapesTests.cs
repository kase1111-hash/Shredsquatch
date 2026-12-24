using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What a rider rides in the trick park, on the snow it stands on: the kickers rise smoothly out of the
    /// slope to a lip of their size, boxes and rails can be ridden straight onto, the banks stand at an
    /// angle a board can carry, and every face of a solid looks out.
    /// </summary>
    [TestFixture]
    public class TrickParkShapesTests
    {
        private TrickParkScene _scene;
        private double _originZ;

        [OneTimeSetUp]
        public void Load()
        {
            _scene = new TrickParkScene(42);
            _originZ = TrickParkScene.Start(0) + 256;
        }

        private IEnumerable<TrickParkItem> Of(TrickParkItemKind kind) => _scene.Lane().Where(i => i.Kind == kind);

        [Test]
        public void Kickers_RiseSmoothly_ToALipOfTheirSize()
        {
            double lastLip = 0;
            for (int size = 0; size < 3; size++)
            {
                Assert.That(TrickParkShapes.LipAngle(size), Is.InRange(12.0, 28.0));
                Assert.Greater(TrickParkShapes.LipOverSnow(size), lastLip, "a bigger kicker is higher");
                lastLip = TrickParkShapes.LipOverSnow(size);
            }

            int n = 0;
            foreach (TrickParkItem item in Of(TrickParkItemKind.Kicker))
            {
                n++;
                TrickParkShapes.Cut[] cuts = TrickParkShapes.Kicker(item, 0, _originZ, _scene.Snow);
                double before = -Math.Atan(CourseMap.TrickParkGrade) * 180 / Math.PI;
                for (int i = 0; i + 1 < cuts.Length; i++)
                {
                    Vec3 d = (cuts[i + 1].Left + cuts[i + 1].Right) * 0.5f - (cuts[i].Left + cuts[i].Right) * 0.5f;
                    double angle = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) * 180 / Math.PI;
                    Assert.Greater(angle, before, "each piece is steeper than the last");
                    Assert.Less(angle - before, 12.0, "and by no more than a board rides without a knock");
                    before = angle;
                }

                // The first edge is in the snow, the lip its height over it, and every side's foot in the snow
                double edge = Math.Max(cuts[0].Left.Y - _scene.Snow(cuts[0].Left.X, cuts[0].Left.Z + _originZ),
                    cuts[0].Right.Y - _scene.Snow(cuts[0].Right.X, cuts[0].Right.Z + _originZ));
                Assert.Less(edge, 0.12, $"kicker at x {item.X}: a step at its foot");
                TrickParkShapes.Cut lip = cuts[cuts.Length - 1];
                Assert.AreEqual(TrickParkShapes.LipOverSnow(item.Size), (lip.Left.Y + lip.Right.Y) / 2 - _scene.Snow(item.X, item.Z), 0.5);
                foreach (TrickParkShapes.Cut cut in cuts)
                {
                    Assert.Less(cut.LeftFoot.Y, _scene.Snow(cut.LeftFoot.X, cut.LeftFoot.Z + _originZ) + 0.02);
                    Assert.Less(cut.RightFoot.Y, _scene.Snow(cut.RightFoot.X, cut.RightFoot.Z + _originZ) + 0.02);
                }

                var tris = new List<Vec3>();
                TrickParkShapes.KickerSolid(cuts, tris);
                // Its deck, its left side and its right side to each piece, then the face under the lip
                var left = lip.Left - lip.Right;
                Vec3 down = lip.Left - cuts[0].Left;
                int pieces = TrickParkShapes.DeckPieces;
                Assert.AreEqual(6 * pieces + 2, tris.Count / 3);
                for (int t = 0; t < tris.Count / 3; t++)
                {
                    Vec3 normal = TrickParkScene.Normal(tris, t);
                    if (Vec3.Dot(normal, normal) < 0.01f) continue;
                    if (t >= 6 * pieces) Assert.Greater(Vec3.Dot(normal, down), 0f, "the face under the lip looks down the slope");
                    else if (t % 6 < 2) Assert.Greater(normal.Y, 0f, "the deck looks up");
                    else Assert.Greater(Vec3.Dot(normal, left) * (t % 6 < 4 ? 1f : -1f), 0f, "a side looks out");
                }
            }
            Assert.AreEqual(TrickParkLayout.JumpCount + 2, n);
        }

        [Test]
        public void Banks_StandAt35To40Degrees_LongEnoughToRide()
        {
            Assert.That(TrickParkShapes.BankAngle, Is.InRange(35.0, 40.0));
            foreach (TrickParkItem item in Of(TrickParkItemKind.Wallride).Concat(Of(TrickParkItemKind.Spine)))
            {
                double full = 0;
                for (double t = 0; t < item.Length; t += 0.5)
                {
                    if (TrickParkShapes.BankShare(item, t) > 0.95) full += 0.5;
                }
                Assert.GreaterOrEqual(full, 12.0, $"{item.Kind}: metres of it at its full height");
                Assert.Greater(TrickParkShapes.BankZones(item), 1);
                Assert.Greater(TrickParkShapes.BankShare(item, TrickParkShapes.BankFrom), 0.6, "the takeoffs begin where it is worth jumping");

                foreach (int side in item.Kind == TrickParkItemKind.Spine ? new[] { -1, 1 } : new[] { item.Side })
                {
                    Vec3[][] bank = TrickParkShapes.Bank(item, side, 0, _originZ, _scene.Snow);
                    var deck = new List<Vec3>();
                    TrickParkShapes.BankDeck(bank, side, deck);
                    for (int t = 0; t < deck.Count / 3; t++)
                    {
                        Vec3 normal = TrickParkScene.Normal(deck, t);
                        Assert.Greater(normal.Y, 0f, "the ridden face looks up");
                        // No steeper than a rider's 45 degree slope limit
                        Assert.Greater(normal.Y / Math.Sqrt(Vec3.Dot(normal, normal)), Math.Cos(44 * Math.PI / 180), "and is ground to a board");
                    }

                    // Rises the way it should, out of the snow at its uphill end
                    Vec3[] mid = bank[bank.Length / 2];
                    Assert.Greater((mid[2].X - mid[0].X) * side, 4f);
                    Assert.Greater(mid[2].Y - mid[0].Y, 2.5f);
                    Assert.Less(bank[0][2].Y - _scene.Snow(bank[0][2].X, bank[0][2].Z + _originZ), 0.05f);
                }

                if (item.Kind != TrickParkItemKind.Wallride) continue;
                Vec3[][] face = TrickParkShapes.Bank(item, item.Side, 0, _originZ, _scene.Snow);
                var back = new List<Vec3>();
                TrickParkShapes.BankBack(item, face, 0, _originZ, _scene.Snow, back);
                for (int t = 0; t < back.Count / 3; t++)
                {
                    Vec3 normal = TrickParkScene.Normal(back, t);
                    if (Vec3.Dot(normal, normal) < 1e-8f) continue;
                    Assert.IsTrue(normal.X * item.Side > 1e-4f || normal.Z > 1e-4f, "the back looks away from the bank, its end down the slope");
                    Assert.AreEqual(0f, normal.Y / (float)Math.Sqrt(Vec3.Dot(normal, normal)), 0.05f, "and is upright");
                }
            }
        }

        [Test]
        public void TheSpinesTwoFaces_MeetAtItsRidge()
        {
            TrickParkItem spine = Of(TrickParkItemKind.Spine).Single();
            Vec3[][] left = TrickParkShapes.Bank(spine, 1, 0, _originZ, _scene.Snow), right = TrickParkShapes.Bank(spine, -1, 0, _originZ, _scene.Snow);
            Assert.AreEqual(left.Length, right.Length);
            for (int i = 0; i < left.Length; i++)
            {
                Assert.AreEqual(left[i][2].X, right[i][2].X, 1e-3f);
                Assert.AreEqual(left[i][2].Y, right[i][2].Y, 1e-3f);
                Assert.Less(left[i][0].X, right[i][0].X, "one foot each side");
            }
        }

        [Test]
        public void BoxesAndRails_CanBeRiddenStraightOnto()
        {
            foreach (TrickParkItem item in Of(TrickParkItemKind.Box).Concat(Of(TrickParkItemKind.SnowCat)))
            {
                TrickParkShapes.BoxPiece(item.Size, 0, out float z0, out float y0, out float z1, out float y1);
                Assert.LessOrEqual(y0, 0f, "its way up starts in the snow");
                Assert.Less(Math.Atan2(y1 - y0, z1 - z0) * 180 / Math.PI, 20.0);
                TrickParkShapes.BoxDeck(item.Size, out float from, out float to);
                Assert.Greater(to - from, item.Kind == TrickParkItemKind.SnowCat ? 5f : 10f);
                for (int i = 0; i < TrickParkShapes.BoxPieces(item.Size); i++)
                {
                    TrickParkShapes.BoxPiece(item.Size, i, out float a, out float ya, out float b, out float yb);
                    Assert.IsTrue(b <= from || a >= to || Math.Min(ya, yb) > 0.3f, "its whole deck is over the snow");
                }
                TrickParkShapes.BoxSeat(item, 0, _originZ, _scene.Snow, out Vec3 at, out float pitch);
                Assert.AreEqual(_scene.Snow(item.X, item.Z), at.Y, 1e-3f);
                Assert.That(pitch, Is.InRange(5f, 16f), "nose down along the slope");

                // Straight as it is, no hump of the slope under it comes through its deck
                for (double t = from; t < to; t += 1)
                {
                    double down = Math.Tan(pitch * Math.PI / 180) * t;
                    Assert.Less(_scene.Snow(item.X, item.Z + t) - (at.Y - down), 0.45, $"box {item.Size}, {t} m along");
                }
            }
            foreach (TrickParkItem item in Of(TrickParkItemKind.Rail))
            {
                Vec3[] line = TrickParkShapes.Rail(item, 0, _originZ, _scene.Snow);
                Assert.LessOrEqual(line[0].Y - _scene.Snow(item.X, item.Z), 0.25f, "a low end is its own way up");
                for (int i = 0; i + 1 < line.Length; i++) Assert.Greater(line[i + 1].Z, line[i].Z);
                Assert.AreEqual(item.Length, line[line.Length - 1].Z - line[0].Z, 1e-3);
                Assert.Less(line[line.Length - 1].Y - _scene.Snow(item.X, item.Z + item.Length), item.Size == TrickParkShapes.UpRail ? 2.5f : 1.0f, "off its end is a short drop");
                for (int i = 1; i + 1 < line.Length; i++)
                {
                    double before = Math.Atan2(line[i].Y - line[i - 1].Y, line[i].Z - line[i - 1].Z), after = Math.Atan2(line[i + 1].Y - line[i].Y, line[i + 1].Z - line[i].Z);
                    Assert.Less(Math.Abs(after - before) * 180 / Math.PI, 24, $"rail {item.Size}: no kink a board jumps off");
                }
            }
        }
    }
}
