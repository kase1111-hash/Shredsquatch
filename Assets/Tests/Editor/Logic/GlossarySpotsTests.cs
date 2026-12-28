using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the mountain guide's pictures are taken (the Shots of the Editor's GlossaryShots, read from its code): one for
    /// each word, and each looks at a thing of that kind on the course the game is played on. When one of these fails, a
    /// place has moved: put its shot right and take the picture again.
    /// </summary>
    [TestFixture]
    public partial class GlossarySpotsTests
    {
        private const int Seed = 42;            // the terrain's in GameScene
        private const double Near = 12;         // m, from where a picture looks to the thing it is of
        private const double NearMountain = 60;
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private struct Shot
        {
            public MountainTerm Term;
            public double Z, X, EyeX, EyeY, EyeZ, LookX, LookY, LookZ;
            public double Fov, Hour;
            public override string ToString() => $"{Term}, which looks at x {LookX:0} z {LookZ:0}";
        }

        private static List<Shot> Shots()
        {
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the tool's code is not beside the tests");
            string code = File.ReadAllText(Path.Combine(root, "Assets", "Scripts", "Editor", "GlossaryShots.cs"));
            const string Number = @"(-?[\d.]+)f?", Vector = @"new Vector3\(" + Number + ", " + Number + ", " + Number + @"\)";
            var shots = new List<Shot>();
            foreach (Match line in Regex.Matches(code, @"new Shot\(MountainTerm\.(\w+), " + Number + ", " + Number + ", " + Vector + ", " + Vector + ", " + Number + ", " + Number))
            {
                double N(int group) => double.Parse(line.Groups[group].Value, CultureInfo.InvariantCulture);
                double z = N(2), x = N(3);
                shots.Add(new Shot
                {
                    Term = (MountainTerm)Enum.Parse(typeof(MountainTerm), line.Groups[1].Value),
                    Z = z, X = x,
                    EyeX = x + N(4), EyeY = N(5), EyeZ = z + N(6),
                    LookX = x + N(7), LookY = N(8), LookZ = z + N(9),
                    Fov = N(10), Hour = N(11)
                });
            }
            return shots;
        }

        private static Shot Of(MountainTerm term) => Shots().Find(s => s.Term == term);

        [Test]
        public void EveryWord_HasOneShot_InOrder()
        {
            List<Shot> shots = Shots();
            Assert.AreEqual(GlossaryText.Cards.Length, shots.Count);
            for (int i = 0; i < shots.Count; i++)
            {
                Shot s = shots[i];
                Assert.AreEqual((MountainTerm)i, s.Term);
                Assert.Greater(s.EyeY, 1, s + ": the eye is over the snow");
                Assert.GreaterOrEqual(s.Fov, 30, s.ToString());
                Assert.LessOrEqual(s.Fov, 65, s + ": wider bends the picture");
                Assert.IsTrue(s.Hour > 0 && s.Hour < 8, s + ": by daylight");
                double far = Math.Sqrt((s.LookX - s.EyeX) * (s.LookX - s.EyeX) + (s.LookZ - s.EyeZ) * (s.LookZ - s.EyeZ));
                Assert.Greater(far, 3, s.ToString());
                Assert.Less(far, 250, s + ": no further than the air is clear");
            }
        }

        [Test]
        public void TheMountainsWords_LookAtTheMountainOverAMine()
        {
            foreach (MountainTerm term in new[] { MountainTerm.Arete, MountainTerm.Col, MountainTerm.Massif, MountainTerm.Spur })
            {
                Shot s = Of(term);
                Assert.IsTrue(MineWithin(s, NearMountain), s.ToString());
                Assert.IsFalse(BigRideLayout.Takes(Seed, On, s.EyeX, s.EyeZ, 0) && s.EyeY < 80, s + ": the eye is beside it, or high over it");
            }
            Assert.IsTrue(MineWithin(Of(MountainTerm.WindSlab), 2 * Near), "its slab lies beside the mine");
        }

        private static bool MineWithin(Shot s, double reach)
        {
            var rides = new List<BigRide>();
            BigRideLayout.InRect(Seed, On, s.LookX - 200, s.LookZ - 400, s.LookX + 200, s.LookZ + 400, rides);
            foreach (BigRide ride in rides)
            {
                if (ride.Kind == BigRideKind.MineShaft && s.LookZ > ride.Z - reach && s.LookZ < ride.End + reach && Math.Abs(ride.U(s.LookX)) < ride.HalfWidth + reach) return true;
            }
            return false;
        }

        [Test]
        public void Verglas_LooksAlongASlabOfRock()
        {
            Shot s = Of(MountainTerm.Verglas);
            var crags = new List<Crag>();
            CragLayout.InRect(Seed, On, s.LookX - 60, s.LookZ - 60, s.LookX + 60, s.LookZ + 60, crags);
            Assert.IsTrue(crags.Exists(c => c.Style == CragStyle.Slab && c.Covers(s.LookX, s.LookZ, Near)), s.ToString());
        }

        [Test]
        public void TheGlaciersWords_LookAtTheGlacier()
        {
            Shot crack = Of(MountainTerm.Crevasse);
            Assert.IsTrue(GlacierLayout.NearCrevasse(Seed, On, crack.LookX, crack.LookZ, Near), crack.ToString());
            Assert.IsFalse(GlacierLayout.IsCrevasse(Seed, On, crack.EyeX, crack.EyeZ), crack + ": from its edge");

            Shot serac = Of(MountainTerm.Serac);
            var crags = new List<Crag>();
            CragLayout.InRect(Seed, On, serac.LookX - 60, serac.LookZ - 60, serac.LookX + 60, serac.LookZ + 60, crags);
            Assert.IsTrue(crags.Exists(c => c.Style == CragStyle.Serac && c.Covers(serac.LookX, serac.LookZ, Near)), serac.ToString());

            Shot bank = Of(MountainTerm.Moraine);
            double ends = GlacierLayout.FieldEnd(Seed, 0);
            Assert.GreaterOrEqual(bank.LookZ, ends + MoraineLayout.From, bank.ToString());
            Assert.LessOrEqual(bank.LookZ, ends + MoraineLayout.To, bank.ToString());

            Assert.AreEqual(CourseSection.Glacier, CourseMap.SectionAt(Of(MountainTerm.Bergschrund).LookZ));
        }

        [Test]
        public void TheCouloirsWords_AreSeenFromAGully()
        {
            foreach (MountainTerm term in new[] { MountainTerm.Cornice, MountainTerm.Couloir, MountainTerm.ObjectiveHazard, MountainTerm.Scree })
            {
                Shot s = Of(term);
                Assert.AreEqual(CourseSection.Couloir, CourseMap.SectionAt(s.LookZ), s.ToString());
                Assert.IsTrue(CourseMap.TryGetGully(Seed, s.EyeX, s.EyeZ, out CouloirGully from) && s.EyeX > from.RockLeftX + 1 && s.EyeX < from.RockRightX - 1, s + ": the eye is between the walls");
                Assert.IsTrue(CourseMap.TryGetGully(Seed, s.LookX, s.LookZ, out CouloirGully to) && to.Index == from.Index, s + ": in its own gully");
                if (term == MountainTerm.Cornice) Assert.Less(s.LookX, to.FloorLeftX, s + ": up at the left wall");
                if (term == MountainTerm.Scree) Assert.Less(Math.Min(Math.Abs(s.LookX - to.RockLeftX), Math.Abs(s.LookX - to.RockRightX)), Near, s + ": at a wall's foot");
            }
        }

        [Test]
        public void Talus_LooksAtSolidBoulders()
        {
            Shot s = Of(MountainTerm.Talus);
            Assert.AreEqual(CourseSection.Boulders, CourseMap.SectionAt(s.LookZ));
            var rocks = new List<BoulderRock>();
            BoulderFieldLayout.RocksInRect(Seed, On, s.LookX - Near, s.LookZ - Near, s.LookX + Near, s.LookZ + Near, rocks);
            Assert.GreaterOrEqual(rocks.FindAll(r => r.Solid).Count, 3, s.ToString());
        }

        [Test]
        public void Hoarfrost_LooksAtSomethingThatGrowsByTheLake()
        {
            Shot s = Of(MountainTerm.Hoarfrost);
            Assert.AreEqual(CourseSection.Lake, CourseMap.SectionAt(s.LookZ));
            var plants = new List<PlantLayout.Plant>();
            PlantLayout.Plan(Seed, On, s.LookX - 40, s.LookZ - 40, s.LookX + 40, s.LookZ + 40, (x, z) => 0, (x, z) => PlantLayout.Reserved(Seed, On, x, z), plants);
            Assert.IsTrue(plants.Exists(p => Math.Abs(p.X - s.LookX) < Near && Math.Abs(p.Z - s.LookZ) < Near), s.ToString());
        }
    }
}
