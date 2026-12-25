using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the eight huge rocks stand: in the bare country, off all that was there before them, far apart, never two of a kind next to each other, and known to everything that asks about rock.</summary>
    [TestFixture]
    public class GreatRockLayoutTests
    {
        private const double Side = 1536;
        private static readonly double End = CourseMap.CycleStart(1);

        private static TerrainFeatureSettings On() => new TerrainFeatureSettings();
        private static TerrainFeatureSettings Off() => new TerrainFeatureSettings { GreatRocks = false };

        private static List<GreatRock> All(int seed, TerrainFeatureSettings s)
        {
            var found = new List<GreatRock>();
            GreatRockLayout.InRect(seed, s, -Side, 0, Side, End, found);
            return found;
        }

        private static string Where(int seed, in GreatRock r) => "seed " + seed + ": the " + r.Kind + " at " + r.Shape.X.ToString("F0") + ", " + r.Shape.Z.ToString("F0");

        [Test]
        public void TheBareCountryHasThem_OfEveryKind_AndNowhereElseDoes()
        {
            const int seeds = 14;
            var places = new int[Enum.GetValues(typeof(CragPlace)).Length];
            var kinds = new int[Enum.GetValues(typeof(GreatRockKind)).Length];
            for (int seed = 1; seed <= seeds; seed++)
            {
                foreach (GreatRock r in All(seed, On()))
                {
                    places[(int)r.Shape.Place]++;
                    kinds[(int)r.Kind]++;
                }
            }

            // To a cell of half a kilometre, over the length each place has
            double Each(CragPlace place, double length) => places[(int)place] / (seeds * length * 2 * Side / (GreatRockLayout.Cell * GreatRockLayout.Cell));
            double mountain = Each(CragPlace.Mountain, CragLayout.MountainEnd - CragLayout.FirstZ), ice = Each(CragPlace.Glacier, CourseMap.LengthOf(CourseSection.Glacier)), moguls = Each(CragPlace.Moguls, CourseMap.LengthOf(CourseSection.Moguls));
            TestContext.WriteLine("Mountain " + mountain.ToString("F2") + ", glacier " + ice.ToString("F2") + ", moguls " + moguls.ToString("F2") + "; kinds " + string.Join(" ", kinds));
            Assert.That(mountain, Is.InRange(0.35, 0.8));
            Assert.That(ice, Is.InRange(0.3, 0.8));
            Assert.That(moguls, Is.InRange(0.5, 1.2));
            int all = 0;
            for (int k = 0; k < places.Length; k++)
            {
                all += places[k];
                if (k != (int)CragPlace.Mountain && k != (int)CragPlace.Glacier && k != (int)CragPlace.Moguls) Assert.That(places[k], Is.Zero, ((CragPlace)k).ToString());
            }
            foreach (int n in kinds) Assert.That((double)n / all, Is.GreaterThan(0.08), "each a fair share");
        }

        [Test]
        public void OneStands_OnGroundNothingElseWants_AndSoDoesItsLanding()
        {
            var s = On();
            for (int seed = 1; seed <= 12; seed++)
            {
                foreach (GreatRock r in All(seed, s))
                {
                    Crag c = r.Shape;
                    string where = Where(seed, in r);
                    Assert.That(CourseMap.SectionAt(c.Z + c.Down), Is.EqualTo(CourseMap.SectionAt(c.Z)), where);
                    if (c.Place == CragPlace.Mountain) Assert.That(c.Z, Is.GreaterThanOrEqualTo(CragLayout.FirstZ), where);
                    for (double u = -10; u <= c.Down; u += 4)
                    {
                        for (double a = -c.Side; a <= c.Side; a += 2)
                        {
                            double x = c.X + a, z = c.Z + u;
                            if (!c.Covers(x, z, 1) && !c.InGap(x, z, 0) && !c.OnRide(x, z, 0)) continue;
                            string at = where + ", " + a + " across and " + u + " m down it";
                            Assert.That(TerrainFeatures.IsReservedByTerrain(seed, s, x, z), Is.False, at + ": a chute, a drop, a crevasse or a wall");
                            Assert.That(StructureLayout.IsReserved(seed, s, x, z), Is.False, at + ": a cabin");
                            Assert.That(LiftLayout.IsReserved(seed, s, x, z), Is.False, at + ": a lift");
                            Assert.That(SlalomLayout.IsReserved(seed, s, x, z), Is.False, at + ": a slalom");
                            Assert.That(RailLineLayout.IsReserved(seed, s, x, z), Is.False, at + ": a long rail");
                            Assert.That(RunLayout.IsOnRun(seed, s, x, z), Is.False, at + ": a run");
                            Assert.That(GlacierLayout.NearCrevasse(seed, s, x, z, 8), Is.False, at + ": a crevasse");
                            Assert.That(AFrameLayout.IsReserved(seed, s, x, z), Is.False, at + ": an A-frame");
                            Assert.That(SnowBeltLayout.Blocks(seed, s, x, z, 1), Is.False, at + ": a snow belt");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheLittleCrags_KeepWellAway()
        {
            var s = On();
            for (int seed = 1; seed <= 8; seed++)
            {
                List<GreatRock> great = All(seed, s);
                var crags = new List<Crag>();
                CragLayout.InRect(seed, s, -Side, 0, Side, End, crags);
                foreach (GreatRock r in great)
                {
                    Crag g = r.Shape;
                    foreach (Crag c in crags)
                    {
                        // From the great rock's own outline, which is narrow at its ends, to the ground the crag stands on
                        double open = double.MaxValue;
                        if (Math.Abs(g.X - c.X) > 120 || c.Z - g.Z > 250 || g.Z - c.Z > 250) continue;
                        for (double u = 0; u <= g.Length; u += 0.5)
                        {
                            double across = Math.Max(0, Math.Abs(g.X - c.X) - g.LegOffset - g.HalfWidthAt(u) - c.Reach), along = Math.Max(0, Math.Max(g.Z + u - c.Z - c.Length, c.Z - g.Z - u));
                            open = Math.Min(open, Math.Sqrt(across * across + along * along));
                        }
                        Assert.That(open, Is.GreaterThan(0.9 * CragLayout.Apart), Where(seed, in r) + " and the " + c.Style + " at " + c.X.ToString("F0") + ", " + c.Z.ToString("F0"));
                    }
                }
            }
        }

        [Test]
        public void TwoNextToEachOther_AreFarApart_AndNeverOfOneKind()
        {
            var s = On();
            for (int seed = 1; seed <= 20; seed++)
            {
                for (int j = 0; j < 45; j++)
                {
                    for (int i = -4; i <= 4; i++)
                    {
                        if (!GreatRockLayout.TryGet(seed, s, i, j, out GreatRock a)) continue;
                        Assert.That(GreatRockLayout.CellOf(a.Shape.X), Is.EqualTo(i));
                        Assert.That(GreatRockLayout.CellOf(a.Shape.Z), Is.EqualTo(j));
                        for (int k = 0; k < 9; k++)
                        {
                            if (k == 4 || !GreatRockLayout.TryGet(seed, s, i - 1 + k % 3, j - 1 + k / 3, out GreatRock b)) continue;
                            Assert.That(b.Kind, Is.Not.EqualTo(a.Kind), Where(seed, in a) + " and " + Where(seed, in b));
                            double across = Math.Abs(a.Shape.X - b.Shape.X) - a.Shape.Side - b.Shape.Side, along = Math.Max(a.Shape.Z - b.Shape.Z - b.Shape.Down, b.Shape.Z - a.Shape.Z - a.Shape.Down);
                            Assert.That(Math.Max(across, along), Is.GreaterThanOrEqualTo(GreatRockLayout.Apart - 1e-6), Where(seed, in a) + " and " + Where(seed, in b));
                        }
                    }
                }
            }
        }

        [Test]
        public void ARunMeetsSeveralKinds_AndAFewRunsMeetThemAll()
        {
            // Down the middle of the first lap: what stands no more than 200 m to a side is seen from the way down
            var s = On();
            int most = 0, least = int.MaxValue, total = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var near = new HashSet<GreatRockKind>();
                foreach (GreatRock r in All(seed, s)) if (Math.Abs(r.Shape.X) < 200) near.Add(r.Kind);
                most = Math.Max(most, near.Count);
                least = Math.Min(least, near.Count);
                total += near.Count;
            }
            TestContext.WriteLine("Kinds on one lap: " + least + " to " + most + ", " + (total / 20.0).ToString("F1") + " on the average");
            Assert.That(least, Is.GreaterThanOrEqualTo(3));
            Assert.That(total / 20.0, Is.GreaterThan(4.5));
        }

        [Test]
        public void EveryRock_IsAsBigAsItsKind_AndInsideTheLimitsThatFindIt()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                foreach (GreatRock r in All(seed, On()))
                {
                    Crag c = r.Shape;
                    string where = Where(seed, in r);
                    Assert.That(c.Length, Is.InRange(60, GreatRockLayout.MaxLength), where);
                    Assert.That(c.Down, Is.LessThanOrEqualTo(GreatRockLayout.MaxDown), where);
                    Assert.That(c.Side, Is.LessThanOrEqualTo(GreatRockLayout.MaxReach), where);
                    Assert.That(c.Shoulder, Is.LessThan(c.Hip), where + " opens and closes within its length");
                    Assert.That(c.Landing > 0, Is.EqualTo(GreatRock.IsRidden(r.Kind)), where);
                    Assert.That(c.Legs, Is.EqualTo(r.Kind == GreatRockKind.Bridge || r.Kind == GreatRockKind.Narrows || r.Kind == GreatRockKind.Eye || r.Kind == GreatRockKind.Organ ? 2 : 1), where);
                    Assert.That(r.Brim, Is.EqualTo(r.Kind == GreatRockKind.Toadstool ? GreatRockLayout.MaxBrim : 0), where);
                    Assert.That(c.Reach + r.Brim, Is.LessThanOrEqualTo(GreatRockLayout.MaxReach), where);
                    if (c.Legs > 1) Assert.That(2 * c.GapHalf, Is.GreaterThanOrEqualTo(14 - 1e-9), where + ": wide enough at any speed");
                    if (r.Kind == GreatRockKind.Prow) Assert.That(Math.Abs(r.Side), Is.EqualTo(1), where);
                }
            }
        }

        [Test]
        public void EverythingThatAsksAboutCrags_KnowsThem()
        {
            var s = On();
            var alone = new TerrainFeatureSettings { Crags = false };
            for (int seed = 1; seed <= 6; seed++)
            {
                foreach (GreatRock r in All(seed, s))
                {
                    Crag c = r.Shape;
                    double x = c.X + c.LegOffset, z = c.Z + 0.5 * c.Length;
                    string where = Where(seed, in r);
                    Assert.That(CragLayout.Blocks(seed, s, x, z, 0), Is.True, where);
                    Assert.That(CragLayout.Blocks(seed, alone, x, z, 0) == GreatRockLayout.Blocks(seed, alone, x, z, 0), where + " with the crags switched off");
                    Assert.That(CragLayout.IsReserved(seed, s, x, z), Is.True, where);
                    Assert.That(TerrainFeatures.IsReserved(seed, s, x, z), Is.True, where);
                    Assert.That(TerrainFeatures.IsReservedApartFromWalls(seed, s, x, z), Is.True, where);
                    Assert.That(TerrainFeatures.BlocksPark(seed, s, x, z), Is.True, where);
                    double[] fan = { x - 2, z - 60, x + 2, z - 60, x + 30, z + 60, x - 30, z + 60 };
                    Assert.That(CragLayout.Meets(seed, s, fan, 0), Is.True, where);
                    if (c.Legs > 1)
                    {
                        Assert.That(CragLayout.Blocks(seed, s, c.X, z, 2), Is.False, where + ": the way through is open");
                        Assert.That(CragLayout.BlocksWithGap(seed, s, c.X, z, 0), Is.True, where);
                        Assert.That(TerrainFeatures.IsReserved(seed, s, c.X, z), Is.True, where + ": a tree could stand in the way");
                    }
                    if (r.Brim > 0)
                    {
                        double under = c.X + c.HalfWidth + r.Brim - 1;
                        Assert.That(CragLayout.Blocks(seed, s, under, z, 0), Is.False, where + ": the snow under the brim is free to ride");
                        Assert.That(TerrainFeatures.IsReserved(seed, s, under, z), Is.True, where + ": a tree could grow through the brim");
                        Assert.That(TerrainFeatures.IsReserved(seed, s, c.X, c.Z - r.Brim + 1), Is.True, where + ": or at its upper end");
                    }
                    if (!(c.Landing > 0)) continue;
                    for (double u = c.LandingFrom + 1; u < c.Down; u += 6)
                    {
                        Assert.That(TerrainFeatures.IsReserved(seed, s, c.X + c.LandingX, c.Z + u), Is.True, where + ": a tree could stand on the landing");
                        Assert.That(CragLayout.Blocks(seed, s, c.X + c.LandingX, c.Z + u, 0), Is.EqualTo(c.Covers(c.X + c.LandingX, c.Z + u, 0)), where + ": nor rock, past its own");
                    }
                    Assert.That(TerrainFeatures.IsReserved(seed, s, c.X, c.Z - 10), Is.True, where + ": nor on the way onto it");
                }
            }
        }

        [Test]
        public void TheWayRound_LeadsPastEveryOne_AndNeverThroughIt()
        {
            var s = On();
            int round = 0, rides = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                foreach (GreatRock r in All(seed, s))
                {
                    Crag c = r.Shape;
                    double leg = c.LegOffset;
                    foreach (double start in new[] { leg - 6, leg, leg + 5 })
                    {
                        double x = c.X + start, z = c.Z - 40, toX = c.X + leg - (start - leg) * 0.5, toZ = c.Z + c.Down + 40;
                        if (CragLayout.Blocks(seed, s, x, z, 1) || CragLayout.Blocks(seed, s, toX, toZ, 1)) continue;
                        rides++;
                        for (int n = 0; n < 1000 && z < toZ - 2; n++)
                        {
                            if (CragLayout.TryWayRound(seed, s, x, z, toX, toZ, out double wayX, out double wayZ)) round++;
                            double far = Math.Sqrt((wayX - x) * (wayX - x) + (wayZ - z) * (wayZ - z));
                            x += 0.5 * (wayX - x) / far;
                            z += 0.5 * (wayZ - z) / far;
                            Assert.That(CragLayout.Blocks(seed, s, x, z, 0), Is.False, Where(seed, in r) + ": in it, " + (z - c.Z) + " m down");
                        }
                        Assert.That(z, Is.GreaterThan(toZ - 3), Where(seed, in r) + ": stuck");
                    }
                }
            }
            Assert.That(rides, Is.GreaterThan(60));
            Assert.That(round, Is.GreaterThan(1000));
        }

        [Test]
        public void WhoeverChasesARiderOnADeck_KeepsBesideIt()
        {
            var s = On();
            int checkedOnes = 0;
            for (int seed = 1; seed <= 4; seed++)
            {
                foreach (GreatRock r in All(seed, s))
                {
                    if (!GreatRock.IsRidden(r.Kind)) continue;
                    Crag c = r.Shape;
                    checkedOnes++;
                    foreach (double beside in new[] { -1.0, 1.0 })
                    {
                        // The rider down the deck's middle, the runner from outside it at their height
                        double x = c.X + beside * (c.HalfWidth + 12), z = c.Z - 5, line = r.Kind == GreatRockKind.Prow ? r.Side * (c.HalfWidth - 3.5) : 0;
                        for (double u = 5; u < GreatRock.DeckEnd(r.Kind, c.Length) - 2; u += 0.4)
                        {
                            double aimX = c.X + (r.Kind == GreatRockKind.Prow ? r.Side * (c.HalfWidthAt(u) - 3.5) : line), aimZ = c.Z + u;
                            CragLayout.TryWayRound(seed, s, x, z, aimX, aimZ, out double wayX, out double wayZ);
                            double far = Math.Sqrt((wayX - x) * (wayX - x) + (wayZ - z) * (wayZ - z));
                            if (far < 0.5) continue;
                            x += 0.45 * (wayX - x) / far;
                            z += 0.45 * (wayZ - z) / far;
                            Assert.That(CragLayout.Blocks(seed, s, x, z, 0), Is.False, Where(seed, in r) + ": the runner is in the rock, " + (z - c.Z) + " m down it");
                        }
                        Assert.That(z, Is.GreaterThan(c.Z + 0.6 * GreatRock.DeckEnd(r.Kind, c.Length)), Where(seed, in r) + ": left behind");
                    }
                }
            }
            Assert.That(checkedOnes, Is.GreaterThan(20));
        }

        [Test]
        public void TheCoins_LieOnTheRideOrInTheWayThrough_WhicheverChunkLaysThem()
        {
            var s = On();
            var places = new List<(double Across, double Down)>();
            for (int seed = 1; seed <= 4; seed++)
            {
                var coins = new List<TerrainFeatures.TrailCoin>();
                for (double z = -128; z < End; z += 256) for (double x = -Side; x < Side; x += 256) GreatRockLayout.CoinsInRect(seed, s, x, z, x + 256, z + 256, coins);
                var whole = new List<TerrainFeatures.TrailCoin>();
                GreatRockLayout.CoinsInRect(seed, s, -Side, -128, Side, Math.Ceiling((End + 128) / 256) * 256 - 128, whole);
                Assert.That(coins.Count, Is.EqualTo(whole.Count));
                foreach (GreatRock r in All(seed, s))
                {
                    Crag c = r.Shape;
                    places.Clear();
                    r.Coins(places);
                    Assert.That(places.Count, Is.InRange(6, 16), Where(seed, in r));
                    CragDeck deck = r.DeckOn((x, z) => -0.23 * z);
                    foreach ((double across, double down) in places)
                    {
                        if (Math.Abs(c.X + across) < Side) Assert.That(coins.Exists(o => Math.Abs(o.X - c.X - across) < 1e-6 && Math.Abs(o.Z - c.Z - down) < 1e-6), Where(seed, in r));
                        if (deck == null && c.Legs > 1) Assert.That(Math.Abs(across), Is.LessThan(c.GapHalf - 3), Where(seed, in r) + ": near a wall");
                        else if (deck == null)
                        {
                            Assert.That(c.Covers(c.X + across, c.Z + down, 1.5), Is.False, Where(seed, in r) + ": a coin in the rock, " + down + " m down it");
                            Assert.That(GreatRockLayout.Takes(seed, s, c.X + across, c.Z + down, GreatRockLayout.KeepOff), Is.True, Where(seed, in r) + ": where a tree could stand");
                        }
                        else Assert.That(deck.TryAt(across - 1, down, out _) && deck.TryAt(across + 1, down, out _), Where(seed, in r) + ": a coin beside the deck at " + across + ", " + down);
                    }
                }
            }
        }

        [Test]
        public void ADeck_GoesDownAllTheWay_InHopsARiderCanTake_AndLandsOnClearedSnow()
        {
            var s = On();
            var hops = new List<double>();
            for (int seed = 1; seed <= 6; seed++)
            {
                var scene = new CliffScene(seed);
                foreach (GreatRock r in All(seed, s))
                {
                    if (!GreatRock.IsRidden(r.Kind)) continue;
                    Crag c = r.Shape;
                    CragDeck deck = r.DeckOn(scene.Snow);
                    double Middle(double u) => r.Kind == GreatRockKind.Prow ? r.Side * (c.HalfWidthAt(u) - 0.5 * GreatRock.LedgeWide) : 0;
                    double last = deck.Ridden(Middle(0), 0);
                    Assert.That(last, Is.EqualTo(scene.Snow(c.X + Middle(0), c.Z)).Within(0.01), "it begins at the snow");
                    for (double u = 1; u <= deck.End; u += 1)
                    {
                        double y = deck.Ridden(Middle(u), u);
                        Assert.That(y, Is.LessThan(last + 0.25), Where(seed, in r) + ": uphill at " + u);
                        Assert.That(last - y, Is.LessThan(GreatRock.MostStep + 1), Where(seed, in r) + ": too far down at " + u);
                        last = y;
                    }

                    // Off the end at 120 km/h, straight on as the deck lies
                    double hop = last - scene.Snow(c.X + Middle(deck.End), c.Z + deck.End);
                    hops.Add(hop);
                    Assert.That(hop, Is.InRange(1.5, 9), Where(seed, in r));
                    Assert.That(CragLandings.Fly((x, z) => scene.Snow(c.X + x, c.Z + z), Middle(deck.End), deck.End, last, -deck.Flights[deck.Flights.Count - 1].Fall, 120), Is.LessThan(c.Landing), Where(seed, in r));
                }
            }
            hops.Sort();
            TestContext.WriteLine(hops.Count + " decks; the last hop " + hops[0].ToString("F1") + " to " + hops[hops.Count - 1].ToString("F1") + " m, the middle one " + hops[hops.Count / 2].ToString("F1"));
        }

        // Everything the layouts before them say over a stretch of the course, as one number
        private static ulong Everything(int seed, TerrainFeatureSettings s)
        {
            ulong h = 14695981039346656037UL;
            void Mix(ulong v) { h = (h ^ v) * 1099511628211UL; }
            for (double z = 300 + seed; z < End; z += 97)
            {
                for (double x = -640 + seed; x < 640; x += 113)
                {
                    Mix((TerrainFeatures.IsReservedByTerrain(seed, s, x, z) ? 1u : 0) | (StructureLayout.IsReserved(seed, s, x, z) ? 2u : 0)
                        | (LiftLayout.IsReserved(seed, s, x, z) ? 4u : 0) | (SlalomLayout.IsReserved(seed, s, x, z) ? 8u : 0)
                        | (SectionLayouts.IsReserved(seed, s, x, z) ? 16u : 0) | (RailLineLayout.IsReserved(seed, s, x, z) ? 32u : 0) | (RunLayout.IsOnRun(seed, s, x, z) ? 64u : 0));
                    Mix((ulong)BitConverter.DoubleToInt64Bits(TerrainFeatures.HeightOffset(seed, s, x, z)));
                }
            }
            return h;
        }

        [Test]
        public void EveryEarlierLayout_IsTheSameWithThemAndWithout()
        {
            const int seeds = 20;
            var before = new ulong[seeds];
            for (int seed = 0; seed < seeds; seed++) before[seed] = Everything(seed + 1, Off());
            for (int seed = 0; seed < seeds; seed++)
            {
                All(seed + 1, On());
                Assert.That(Everything(seed + 1, On()), Is.EqualTo(before[seed]), "seed " + (seed + 1));
            }
        }

        [Test]
        public void ChunkByChunk_InAnyOrderAndOnAnyThread_TheSameOnesComeOut()
        {
            var whole = new List<GreatRock>();
            GreatRockLayout.InRect(77, On(), -1536, 2048, 1536, 8192, whole);
            Assert.That(whole.Count, Is.GreaterThan(15));

            All(78, On());
            var parts = new List<GreatRock>();
            Parallel.For(0, 24 * 12, n =>
            {
                var chunk = new List<GreatRock>();
                double x = -1536 + n % 12 * 256, z = 7936 - n / 12 * 256;
                CragLayout.Blocks(77, new TerrainFeatureSettings(), x + 40, z + 60, 5);
                GreatRockLayout.InRect(77, new TerrainFeatureSettings(), x, z, x + 256, z + 256, chunk);
                lock (parts) parts.AddRange(chunk);
            });
            whole.Sort((a, b) => a.Shape.Z.CompareTo(b.Shape.Z));
            parts.Sort((a, b) => a.Shape.Z.CompareTo(b.Shape.Z));
            Assert.That(parts.Count, Is.EqualTo(whole.Count));
            for (int i = 0; i < parts.Count; i++) Assert.That(parts[i], Is.EqualTo(whole[i]));
        }

        [Test]
        public void SwitchedOff_OrAskedNonsense_ThereAreNone()
        {
            foreach (TerrainFeatureSettings s in new[] { Off(), new TerrainFeatureSettings { Enabled = false }, null })
            {
                Assert.That(GreatRockLayout.Enabled(s), Is.False);
                Assert.That(All(3, s), Is.Empty);
                var coins = new List<TerrainFeatures.TrailCoin>();
                GreatRockLayout.CoinsInRect(3, s, -Side, 0, Side, End, coins);
                Assert.That(coins, Is.Empty);
                foreach (GreatRock r in All(3, On())) Assert.That(GreatRockLayout.Takes(3, s, r.Shape.X, r.Shape.Z + 10, 5), Is.False);
            }

            foreach (double odd in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 1e9, -1e9 })
            {
                Assert.That(GreatRockLayout.Blocks(1, On(), odd, 5000, 4), Is.False);
                Assert.That(GreatRockLayout.Takes(1, On(), 0, odd, 4), Is.False);
                Assert.That(GreatRockLayout.Meets(1, On(), new[] { odd, 0, 1, 0, 1, 1 }, 1), Is.False);
                Assert.That(CragLayout.TryDeck(1, On(), odd, 5000, (x, z) => 0, out _, out _), Is.False);
            }
            Assert.That(GreatRockLayout.Meets(1, On(), null, 1), Is.False);
            GreatRockLayout.InRect(1, On(), double.NaN, 0, 1, 1, new List<GreatRock>());
            GreatRockLayout.InRect(1, On(), 0, 0, 1, 1, null);
        }
    }

    /// <summary>How far a rider who rides off something flies: the board's gravity, straight on, nothing steered.</summary>
    internal static class CragLandings
    {
        private const double Gravity = 20;      // SnowboardPhysics

        /// <summary>Metres down the hill from (x, z), height y, to where a rider at kmh who climbs rise a metre, and extra m/s on top, meets the snow.</summary>
        public static double Fly(Func<double, double, double> snow, double x, double z, double y, double rise, double kmh, double extra = 0)
        {
            const double dt = 0.01;
            double speed = kmh / 3.6 / Math.Sqrt(1 + rise * rise), up = rise * speed + extra, at = z;
            while (at - z < 400)
            {
                at += speed * dt;
                up -= Gravity * dt;
                y += up * dt;
                if (y <= snow(x, at)) break;
            }
            return at - z;
        }
    }
}
