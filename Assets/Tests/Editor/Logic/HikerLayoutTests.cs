using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the hiker in red and white stripes hides: the same places whoever asks, never two of him in sight of
    /// each other, once or twice in ten kilometres from the first ones on; beside a real trunk with a clear way to
    /// him, or in the place of somebody who was planned there, who then is not there twice.
    /// </summary>
    [TestFixture]
    public class HikerLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 777, 12345, -9001 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private static readonly Func<double, double, double> Groves = Cover;

        private const double Reach = 420;

        private AlleyFireSource _fires;

        [SetUp]
        public void SetUp()
        {
            _fires = TownPeopleLayout.AlleyFires;
            TownPeopleLayout.AlleyFires = TownAlley.BarrelsInRect;
        }

        [TearDown]
        public void TearDown()
        {
            TownPeopleLayout.AlleyFires = _fires;
        }

        // Groves and glades some 200 m across, as the generator's noise makes them
        private static double Cover(double x, double z)
        {
            double noise = 0.5 + 0.35 * Math.Sin(x / 61) * Math.Cos(z / 83) + 0.15 * Math.Sin((x + z) / 29);
            return Math.Min(1, Math.Max(0, (noise - 0.4) / 0.2));
        }

        private static double Lap => CourseMap.SectionStart(CourseSection.Town, 1) - CourseMap.SectionStart(CourseSection.Town, 0);

        // The mountain and two laps
        private static double End => CourseMap.HighCountryZ + 2 * Lap;

        private static HikerAsk Ask(int seed, double minX, double minZ, double maxX, double maxZ) => new HikerAsk(seed, Settings, Groves, minX, minZ, maxX, maxZ);

        private static List<PersonSpot> All(int seed)
        {
            var spots = new List<PersonSpot>();
            Assert.AreEqual(HikerLayout.SpotsInRect(Ask(seed, -Reach, 0, Reach, End), spots), spots.Count);
            return spots;
        }

        private static double Far(in PersonSpot a, double x, double z) => Math.Sqrt((a.X - x) * (a.X - x) + (a.Z - z) * (a.Z - z));

        [Test]
        public void HeIsHimself_WhereverHeIs()
        {
            foreach (int seed in Seeds)
            {
                List<PersonSpot> all = All(seed);
                Assert.Greater(all.Count, 10);
                Assert.AreEqual(all.Count, all.Select(s => s.Key).Distinct().Count(), "a number of its own for each place");
                foreach (PersonSpot spot in all)
                {
                    Assert.IsTrue(spot.Hiker);
                    Assert.AreEqual(PersonLooks.Hiker, spot.Look);
                    Assert.AreEqual(PersonLines.Hiker, PersonLines.SpeakerOf(spot));
                    Assert.GreaterOrEqual(spot.Key, 0);
                    Assert.IsTrue(spot.RoomLeft == 0f && spot.RoomRight == 0f, "nowhere to hop to: who rides at him gets him");
                    Assert.That(spot.Activity, Is.Not.EqualTo(PersonActivity.Walk).And.Not.EqualTo(PersonActivity.Cross).And.Not.EqualTo(PersonActivity.Keeper).And.Not.EqualTo(PersonActivity.Soak));
                    Assert.GreaterOrEqual(spot.Z, HikerLayout.FirstZ);
                }
            }
        }

        [Test]
        public void WhoeverAsks_AndHoweverMuch_GetsTheSamePlaces()
        {
            foreach (int seed in new[] { 42, 777 })
            {
                List<PersonSpot> whole = All(seed);
                // From the bottom up, in pieces, with another mountain asked for in between
                var parts = new List<PersonSpot>();
                double tall = End / 60;
                for (int row = 59; row >= 0; row--)
                {
                    if (row % 20 == 0) HikerLayout.SpotsInRect(Ask(9, 0, 5000, 100, 5200), new List<PersonSpot>());
                    for (int side = 0; side < 6; side++)
                    {
                        double x = -Reach + side * Reach / 3;
                        HikerLayout.SpotsInRect(Ask(seed, x, row * tall, x + Reach / 3, (row + 1) * tall), parts);
                    }
                }
                Assert.AreEqual(whole.Count, parts.Count, "seed " + seed);
                foreach (PersonSpot spot in whole) Assert.AreEqual(spot, parts.Single(p => p.Key == spot.Key));
            }
            Assert.IsFalse(All(1).Any(a => All(2).Any(b => b.Key == a.Key)), "another mountain, other places");
        }

        [Test]
        public void ThereAreNeverTwoOfHim_WithinSightOfEachOther()
        {
            foreach (int seed in Seeds)
            {
                List<PersonSpot> all = All(seed);
                for (int i = 0; i < all.Count; i++)
                {
                    for (int j = 0; j < i; j++) Assert.GreaterOrEqual(Far(all[i], all[j].X, all[j].Z), HikerLayout.Apart, $"seed {seed}: {all[i].X:0}, {all[i].Z:0} and {all[j].X:0}, {all[j].Z:0}");
                }
            }
        }

        [Test]
        public void ARider_ComesByHim_OnceOrTwiceInTenKilometres_FromTheFirstOnesOn()
        {
            double whole = 0, early = 0;
            int lines = 0, never = 0;
            foreach (int seed in Seeds)
            {
                List<PersonSpot> all = All(seed);
                for (double x = -300; x <= 300; x += 20)
                {
                    // Straight down the hill: those who would have a body as the rider goes by
                    int met = all.Count(s => Math.Abs(s.X - x) < PersonRules.Across), first = all.Count(s => Math.Abs(s.X - x) < PersonRules.Across && s.Z < 10000);
                    whole += met / (End / 10000);
                    early += first;
                    lines++;
                    if (met == 0) never++;
                }
            }
            Assert.That(whole / lines, Is.InRange(1.0, 2.2), "in ten kilometres");
            Assert.That(early / lines, Is.InRange(1.0, 3.2), "in the first ten");
            Assert.LessOrEqual(never, lines / 20, "and hardly a way down without him");
        }

        [Test]
        public void EverySection_HasHisTurn_EveryOtherTime()
        {
            foreach (int seed in Seeds)
            {
                int first = 0, sections = 0;
                foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
                {
                    if (section == CourseSection.Mountain || !(HikerLayout.HasTurn(seed, section, 0) || HikerLayout.HasTurn(seed, section, 1))) continue;
                    sections++;
                    if (HikerLayout.HasTurn(seed, section, 0)) first++;
                    for (int lap = 0; lap < 6; lap++)
                    {
                        Assert.AreNotEqual(HikerLayout.HasTurn(seed, section, lap), HikerLayout.HasTurn(seed, section, lap + 1), $"{section} in lap {lap}");
                    }
                }
                Assert.GreaterOrEqual(sections, 4);
                Assert.That(first, Is.InRange(sections / 2, (sections + 1) / 2), "half of them each time");
            }
            Assert.IsFalse(HikerLayout.HasTurn(1, CourseSection.Glacier, 0) || HikerLayout.HasTurn(1, CourseSection.Glacier, 1), "nowhere to hide on the ice");
        }

        [Test]
        public void OnTheOpenSlope_ATrunkHidesHim_AndNothingIsInTheWay()
        {
            var trees = new List<ForestLayout.Tree>();
            var tall = new List<TreeLineTree>();
            int wild = 0, inTheTreeLine = 0;
            foreach (int seed in Seeds)
            {
                foreach (PersonSpot spot in All(seed))
                {
                    CourseSection section = CourseMap.SectionAt(spot.Z);
                    if (section != CourseSection.Mountain && section != CourseSection.TreeLine) continue;
                    string who = $"seed {seed}: {spot.X:0.0}, {spot.Z:0.0}";
                    var trunks = new List<(double X, double Z)>();
                    if (section == CourseSection.Mountain)
                    {
                        wild++;
                        trees.Clear();
                        ForestLayout.Bands(seed, Settings, spot.X - 20, spot.Z - 20, spot.X + 20, spot.Z + 20, null, trees);
                        ForestLayout.Thickets(seed, Settings, spot.X - 20, spot.Z - 20, spot.X + 20, spot.Z + 20, Groves, null, trees);
                        trunks.AddRange(trees.Where(t => t.Species != ForestLayout.Species.Sapling).Select(t => (t.X, t.Z)));

                        ForestLayout.Species behind = trees.Where(t => t.Species != ForestLayout.Species.Sapling).OrderBy(t => Far(spot, t.X, t.Z)).First().Species;
                        Assert.AreNotEqual(ForestLayout.Species.Ponderosa, behind, who + ": a bare trunk hides nobody");
                        Assert.AreNotEqual(ForestLayout.Species.Broadleaf, behind, who + ": a bare tree hides nobody");
                    }
                    else
                    {
                        inTheTreeLine++;
                        tall.Clear();
                        CourseMap.TreesInRect(seed, spot.X - 20, spot.Z - 20, spot.X + 20, spot.Z + 20, tall);
                        trunks.AddRange(tall.Select(t => (t.X, t.Z)));
                    }

                    var near = trunks.OrderBy(t => Far(spot, t.X, t.Z)).ToList();
                    Assert.That(near.Count, Is.GreaterThan(0), who + ": no tree at all");
                    Assert.That(trunks.Any(t => Far(spot, t.X, t.Z) < 3 && t.Z < spot.Z), who + ": no trunk uphill of him");
                    // Room for a person between them, and for a board to get at him
                    Assert.Greater(Far(spot, near[0].X, near[0].Z), 1.1, who + ": in a tree");
                    Assert.IsFalse(TerrainFeatures.IsReserved(seed, Settings, spot.X, spot.Z), who + ": somewhere that is taken");
                    Assert.AreEqual(PersonActivity.Stand, spot.Activity);
                    Assert.IsFalse(spot.Raised);
                }
            }
            Assert.Greater(wild, 40);
            Assert.Greater(inTheTreeLine, 15);
        }

        [Test]
        public void InACrowd_HeHasSomebodysPlace_AndMostlyCompany()
        {
            int crowds = 0, company = 0, alone = 0;
            var kinds = new HashSet<CourseSection>();
            foreach (int seed in Seeds)
            {
                foreach (PersonSpot his in All(seed))
                {
                    CourseSection section = CourseMap.SectionAt(his.Z);
                    if (section == CourseSection.Mountain || section == CourseSection.TreeLine) continue;
                    List<PersonSpot> people = People(seed, section, his);
                    string who = $"seed {seed}, {section}: {his.X:0.0}, {his.Z:0.0}";

                    PersonSpot theirs = people.Single(p => Far(his, p.X, p.Z) < 1e-6);
                    Assert.AreEqual(theirs.Activity, his.Activity, who);
                    Assert.AreEqual(theirs.Yaw, his.Yaw, who);
                    Assert.AreEqual(theirs.SeatHeight, his.SeatHeight, who);
                    Assert.AreEqual(theirs.Raised, his.Raised, who);
                    crowds++;
                    kinds.Add(section);
                    // Every fisherman has a hole to himself
                    if (section == CourseSection.Lake) alone++;
                    else if (people.Any(p => p.Key != theirs.Key && Far(his, p.X, p.Z) < 5)) company++;

                    // He joins them, and nobody stands inside him
                    var street = new List<PersonSpot>(people);
                    Assert.AreEqual(1, HikerLayout.Join(Ask(seed, his.X - 30, his.Z - 30, his.X + 30, his.Z + 30), street), who);
                    Assert.AreEqual(people.Count, street.Count, who + ": one goes and he comes");
                    Assert.IsFalse(street.Any(p => p.Key == theirs.Key), who);
                    Assert.AreEqual(1, street.Count(p => p.Hiker));
                    Assert.AreEqual(his, street[street.Count - 1]);

                    // With half of the street at home (a phone) he is there all the same
                    street.Clear();
                    Assert.AreEqual(1, HikerLayout.Join(Ask(seed, his.X - 30, his.Z - 30, his.X + 30, his.Z + 30), street), who);
                }
            }
            Assert.GreaterOrEqual(kinds.Count, 4, "the town, the light show, the lake and the lodge");
            Assert.Greater(crowds, 30);
            Assert.Greater(company, (crowds - alone) * 3 / 4, "where there is a crowd he is in it");
        }

        private static List<PersonSpot> People(int seed, CourseSection section, in PersonSpot near)
        {
            var people = new List<PersonSpot>();
            if (section == CourseSection.Town) TownPeopleLayout.SpotsInRect(seed, near.X - 30, near.Z - 60, near.X + 30, near.Z + 60, people);
            else if (section == CourseSection.Lake) LakeLayout.Fishers(seed, near.X - 60, near.Z - 60, near.X + 60, near.Z + 60, true, people);
            else if (section == CourseSection.LightShow) LightShowLayout.PeopleInRect(seed, near.X - 30, near.Z - 60, near.X + 30, near.Z + 60, true, people);
            else if (section == CourseSection.Lodge) LodgePeopleLayout.Spots(LodgeLayout.PlanAt(seed, CourseMap.CycleOf(near.Z), (int)Math.Round(CourseMap.LodgeLane(near.X) / CourseMap.LodgeLanePitch)), people);
            else if (section == CourseSection.Resort) ResortLayout.PeopleInRect(seed, near.X - 30, near.Z - 60, near.X + 30, near.Z + 60, true, people);
            return people;
        }

        [Test]
        public void WithoutACourse_OrGroves_NothingGoesWrong()
        {
            var spots = new List<PersonSpot>();
            Assert.AreEqual(0, HikerLayout.SpotsInRect(new HikerAsk(42, null, Groves, -400, 0, 400, 9000), spots));
            Assert.AreEqual(0, HikerLayout.SpotsInRect(new HikerAsk(42, new TerrainFeatureSettings { Sections = false }, Groves, -400, 0, 400, 9000), spots));
            Assert.AreEqual(0, HikerLayout.SpotsInRect(Ask(42, 400, 0, -400, 9000), spots));
            Assert.AreEqual(0, HikerLayout.SpotsInRect(Ask(42, -400, 0, 400, 9000), null));
            Assert.AreEqual(0, HikerLayout.Join(Ask(42, -400, 0, 400, 9000), null));
            Assert.AreEqual(0, HikerLayout.SpotsInRect(Ask(42, -400, -500, 400, HikerLayout.FirstZ), spots), "not on the first slope");
            Assert.AreEqual(0, spots.Count);

            // No terrain to say where the groves are: the runs still have their trees
            Assert.Greater(HikerLayout.SpotsInRect(new HikerAsk(42, Settings, null, -400, 0, 400, 9000), spots), 0);
        }
    }
}
