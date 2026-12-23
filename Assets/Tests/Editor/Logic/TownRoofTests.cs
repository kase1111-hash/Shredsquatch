using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The way up onto the town's roofs and along them: a snow ramp at the top of every block of shops, on
    /// one side of its street, that meets the first shop's eaves; and the shops' gables one after another,
    /// which nobody is ever stuck between, however slow.
    /// </summary>
    [TestFixture]
    public class TownRoofTests
    {
        private const double Town0 = 9000;
        private static readonly int[] Seeds = { 1, 42, 2026 };

        private static double Snow(double x, double z) => -(z - Town0) * 0.2;
        private static float Ground(double x, double z) => (float)Snow(x, z);

        private static List<TownItem> Street(int seed, int street = 0)
        {
            var items = new List<TownItem>();
            double cx = TownLayout.StreetCentreX(seed, 0, street);
            TownLayout.ItemsInRect(seed, cx - 47, Town0, cx + 47, Town0 + 1400, items);
            return items.Where(i => i.Street == street).ToList();
        }

        private static List<List<TownItem>> Rows(List<TownItem> items)
        {
            // Shops wall to wall down one side of a block
            var rows = new List<List<TownItem>>();
            foreach (var side in items.Where(i => i.Kind == TownItemKind.Shop).GroupBy(i => i.Side))
            {
                List<TownItem> row = null;
                foreach (TownItem shop in side.OrderBy(i => i.Z))
                {
                    if (row == null || shop.Z - shop.Length * 0.5 - (row[row.Count - 1].Z + row[row.Count - 1].Length * 0.5) > 2) rows.Add(row = new List<TownItem>());
                    row.Add(shop);
                }
            }
            return rows;
        }

        // The roofs' height at z along a row, NaN past them
        private static double Roof(List<TownItem> row, double z)
        {
            double best = double.NaN;
            foreach (TownItem shop in row)
            {
                TownArt.RoofShape roof = TownArt.ShopRoof(shop);
                double along = Math.Abs(z - shop.Z);
                if (along > roof.HalfAlong) continue;
                double y = TownArt.ShopFloor(shop, Ground, out _) + roof.Ridge + (roof.Eave - roof.Ridge) * along / roof.HalfAlong;
                if (double.IsNaN(best) || y > best) best = y;
            }
            return best;
        }

        [Test]
        public void ARamp_GoesUpAtTheTopOfABlock_OnOneSideOnly()
        {
            foreach (int seed in Seeds)
            {
                List<TownItem> items = Street(seed);
                List<TownItem> ramps = items.Where(i => i.Kind == TownItemKind.RoofRamp).ToList();
                Assert.AreEqual(5, ramps.Count, "one a block of shops, none at the plaza");
                foreach (TownItem ramp in ramps)
                {
                    TownItem shop = items.Where(i => i.Kind == TownItemKind.Shop && i.Side == ramp.Side && i.Z > ramp.Z).OrderBy(i => i.Z).First();
                    Assert.AreEqual(ramp.ShopLength, shop.Length, 1e-6);
                    Assert.AreEqual(ramp.X, shop.X, 1e-6);
                    Assert.AreEqual(ramp.Z + ramp.Length * 0.5, shop.Z - TownArt.ShopRoof(shop).HalfAlong, 1e-4, "its lip is at the eaves");

                    // Up from the snow to a hand over the eaves, no steeper than a ramp is
                    TownArt.DriftShape d = TownArt.RoofRamp(ramp, ramp.X, ramp.Z, Ground);
                    Assert.AreEqual(Ground(ramp.X, ramp.Z - ramp.Length * 0.5), d.EntryLeft.Y, 0.05);
                    Assert.AreEqual(TownArt.ShopFloor(shop, Ground, out _) + TownArt.ShopRoof(shop).Eave, d.LipLeft.Y, 0.1);
                    Assert.That(d.DeckAngle, Is.InRange(5f, 25f));

                    // Nobody is put down on one, and it leaves the lanes alone
                    Assert.IsFalse(TownLayout.IsOpenGround(seed, ramp.X, ramp.Z));
                    double cx = TownLayout.StreetCentreX(seed, 0, 0);
                    Assert.IsTrue(TownLayout.IsOpenGround(seed, 2 * cx - ramp.X, ramp.Z), "the other side of the cross street is open");
                    Assert.Greater(Math.Abs(ramp.X - cx) - ramp.Width * 0.5 - TownLayout.RoofRampFlare, TownLayout.TerraceOuter - 4);
                    foreach (TownItem other in items)
                    {
                        if (other.Kind == TownItemKind.RoofRamp || other.Side != ramp.Side && other.Side != 0) continue;
                        if (other.Kind != TownItemKind.Lamp && other.Kind != TownItemKind.Arch && other.Kind != TownItemKind.WelcomeBoard && other.Kind != TownItemKind.ParkedCar
                            && other.Kind != TownItemKind.ParkedVan && other.Kind != TownItemKind.BackLamp) continue;
                        bool on = Math.Abs(other.X - ramp.X) < (other.Width + ramp.Width) * 0.5 && Math.Abs(other.Z - ramp.Z) < (other.Length + ramp.Length) * 0.5;
                        Assert.IsFalse(on, other.Kind + " stands on a ramp");
                    }
                }
            }
        }

        [Test]
        public void TheRoofs_HaveNoStepUp_AndNoSlopeTooSteep()
        {
            foreach (int seed in Seeds)
            {
                foreach (List<TownItem> row in Rows(Street(seed)))
                {
                    Assert.Greater(row.Count, 2);
                    const double step = 0.02;
                    double z = row[0].Z - row[0].Length * 0.5, before = Roof(row, z);
                    for (z += step; !double.IsNaN(Roof(row, z)); z += step)
                    {
                        double y = Roof(row, z);
                        Assert.Less((y - before) / step, Math.Tan(40 * Math.PI / 180), $"seed {seed}: a wall across the roofs at z {z:F2}");
                        Assert.Greater(y - before, -4.0, "nor a drop of more than a storey");
                        before = y;
                    }
                    Assert.AreEqual(row[row.Count - 1].Z + TownArt.ShopRoof(row[row.Count - 1]).HalfAlong, z, 0.05, "one after another to the last");
                }
            }
        }

        [Test]
        public void AValley_LetsEveryRiderGo_HoweverSlow()
        {
            // The board as the game drives it on a built deck: pulled along by its steepness, up it as down it
            const float dt = 1f / 60f;
            foreach (int seed in Seeds)
            {
                foreach (List<TownItem> row in Rows(Street(seed)))
                {
                    double end = row[row.Count - 1].Z + TownArt.ShopRoof(row[row.Count - 1]).HalfAlong;
                    for (int i = 0; i + 1 < row.Count; i++)
                    {
                        double z = row[i].Z + row[i].Length * 0.5;
                        float speed = 0.2f;
                        int frames = 0;
                        for (; z < end && frames < 60 * 40; frames++)
                        {
                            double grade = (Roof(row, z + 0.05) - Roof(row, z)) / 0.05;
                            if (double.IsNaN(grade)) break;
                            float angle = (float)(Math.Atan(Math.Min(1, Math.Abs(grade))) * 180 / Math.PI);
                            float was = speed;
                            speed = BoardSpeed.Step(speed, angle, 15f, false, 1.5f, false, 0.5f, false, 33f, 1f, dt, 1f);
                            Assert.IsFalse(speed <= 0.05f && was > speed, $"seed {seed}: stopped at z {z:F1}");
                            z += speed * Math.Cos(angle * Math.PI / 180) * dt;
                        }
                        Assert.Less(frames, 60 * 40, $"seed {seed}: still in the valley after shop {i} at z {z:F1}, {speed:F1} m/s");
                    }
                }
            }
        }
    }
}
