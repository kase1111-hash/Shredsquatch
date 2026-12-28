using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>What is asked of the places the hiker may hide in: whose mountain, and which course rectangle, [MinX, MaxX) x [MinZ, MaxZ).</summary>
    public readonly struct HikerAsk
    {
        public readonly int Seed;
        public readonly TerrainFeatureSettings Settings;

        /// <summary>How thickly the groves stand at a place, 0 to 1 (TerrainGenerator.GroveCover).</summary>
        public readonly Func<double, double, double> Cover;

        public readonly double MinX, MinZ, MaxX, MaxZ;

        public HikerAsk(int seed, TerrainFeatureSettings settings, Func<double, double, double> cover, double minX, double minZ, double maxX, double maxZ)
        {
            Seed = seed;
            Settings = settings;
            Cover = cover;
            MinX = minX;
            MinZ = minZ;
            MaxX = maxX;
            MaxZ = maxZ;
        }

        public HikerAsk In(double minX, double minZ, double maxX, double maxZ) => new HikerAsk(Seed, Settings, Cover, minX, minZ, maxX, maxZ);

        public bool Has(double x, double z) => x >= MinX && x < MaxX && z >= MinZ && z < MaxZ;
    }

    /// <summary>
    /// Offers the hiker places: adds every spot in the rectangle that he may have for his own to output. They are
    /// the planned spots of a place's people, whoever they are of (he takes somebody's over, and only of those who
    /// stand or sit still), or places of its own that are as clear. The same places whenever it is asked.
    /// </summary>
    public delegate void HikerPlaces(in HikerAsk ask, List<PersonSpot> output);

    /// <summary>
    /// Where the hiker in red and white stripes hides: beside a trunk at the edge of the trees on the mountain
    /// and in the tree line, among the people of Hollypine, of the lodge and of the resort, by a fisherman's hole on the lake. Every
    /// ground he may be in (Grounds) is cut into columns down the hill, and he has at most one place in each. Of
    /// the grounds of a lap every other one has him, turn about from lap to lap, and never are two of his
    /// places within Apart of each other, so a rider comes by him once or twice in ten kilometres and never
    /// sees two of him. A pure function of the seed and the place (course metres), the same however it is asked.
    /// Not for a section's own layout to ask: on the mountain it asks TerrainFeatures.IsReserved.
    /// </summary>
    public static class HikerLayout
    {
        public const int SaltWindow = 250, SaltPick = 251, SaltRank = 252, SaltTurn = 253, SaltTrunk = 254, SaltKey = 255;

        /// <summary>No two of his places are nearer each other than this (m).</summary>
        public const double Apart = 200;

        /// <summary>He is nowhere above this: the first slope is for finding one's feet (m).</summary>
        public const double FirstZ = CourseMap.BunnyEndZ;

        /// <summary>The mountain above the high country is this many stretches, each with one place a column.</summary>
        public const int MountainStretches = 2;

        // Places with somebody else this near come before places alone: a crowd is where he hides best
        private const double Company = 5;

        // He is by a fire this often where there is anywhere else to be: the town has most of its fires round the back
        private const double FiresideChance = 0.25;

        // This many pieces of a ground are looked through for a place before he gives it up
        private const int MaxTries = 14;

        /// <summary>A part of the course he may hide in.</summary>
        private readonly struct Ground
        {
            public readonly CourseSection Section;

            /// <summary>His columns: their middles are whole multiples of Pitch, and they reach Half to either side (m).</summary>
            public readonly double Pitch, Half;

            /// <summary>He looks for a place in one piece of the ground, about this long, at a time (m).</summary>
            public readonly double Window;

            public readonly HikerPlaces Places;

            public Ground(CourseSection section, double pitch, double half, double window, HikerPlaces places)
            {
                Section = section;
                Pitch = pitch;
                Half = half;
                Window = window;
                Places = places;
            }
        }

        /// <summary>
        /// The mountain first, then the sections in the order a lap meets them, but for what came later. To hide him in
        /// another section, give it a row here, the last: a column for each way a rider may take through it (its streets' or its lanes'
        /// pitch), and what lists its people's spots. Nothing else needs to know: who stood there makes way for
        /// him (Join), and the turns and the distances see to themselves.
        /// </summary>
        private static readonly Ground[] Grounds =
        {
            new Ground(CourseSection.Mountain, 96, 48, 128, Trees),
            new Ground(CourseSection.Town, TownLayout.StreetSpacing, TownLayout.StreetSpacing * 0.5, 120,
                (in HikerAsk ask, List<PersonSpot> output) => TownPeopleLayout.SpotsInRect(ask.Seed, ask.MinX, ask.MinZ, ask.MaxX, ask.MaxZ, output)),
            // Those who are there on a phone too, whatever this is: he must not sit by a hole that is not drawn
            new Ground(CourseSection.Lake, CourseMap.LodgeLanePitch, CourseMap.LodgeLanePitch * 0.5, CourseMap.LakeLength,
                (in HikerAsk ask, List<PersonSpot> output) => LakeLayout.Fishers(ask.Seed, ask.MinX, ask.MinZ, ask.MaxX, ask.MaxZ, true, output)),
            new Ground(CourseSection.TreeLine, 2 * CourseMap.TreeModuleWidth, CourseMap.TreeModuleWidth, 100, TallTrees),
            new Ground(CourseSection.Lodge, CourseMap.LodgeLanePitch, LodgeLayout.Footprint, CourseMap.LodgeLength, Guests),
            new Ground(CourseSection.Resort, ResortLayout.StreetPitch, ResortLayout.StreetPitch * 0.5, 120,
                (in HikerAsk ask, List<PersonSpot> output) => ResortLayout.PeopleInRect(ask.Seed, ask.MinX, ask.MinZ, ask.MaxX, ask.MaxZ, true, output)),
            // At the end though a lap meets it earlier: a row's number is part of its rolls, and he stays where he was in the others
            new Ground(CourseSection.LightShow, LightShowLayout.LanePitch, LightShowLayout.LanePitch * 0.5, 160,
                (in HikerAsk ask, List<PersonSpot> output) => LightShowLayout.PeopleInRect(ask.Seed, ask.MinX, ask.MinZ, ask.MaxX, ask.MaxZ, true, output))
        };

        /// <summary>His place in one column of one ground, if he has one there.</summary>
        private struct Haunt
        {
            public int Ground, Cycle, Column;
            public bool Known, Has;
            /// <summary>When it was last looked at (_clock).</summary>
            public int Used;
            public uint Rank;
            public PersonSpot Spot;
        }

        // What has been worked out for one mountain, by column, each in one of Probes places; used on the main thread only
        private const int Probes = 8;
        private static readonly Haunt[] _known = new Haunt[16 * Probes];
        private static int _clock;
        private static LayoutKey _key;
        private static Func<double, double, double> _cover;
        private static AlleyFireSource _fires;

        private static readonly List<Haunt> _asked = new List<Haunt>(), _near = new List<Haunt>();
        private static readonly List<PersonSpot> _places = new List<PersonSpot>();
        private static readonly List<ForestLayout.Tree> _trees = new List<ForestLayout.Tree>();
        private static readonly List<TreeLineTree> _tall = new List<TreeLineTree>();

        /// <summary>
        /// His places in the rectangle, added to output; returns how many. They have his look and his words
        /// (PersonSpot.Hiker) and no room to hop aside, so a rider who comes straight at him always gets him.
        /// </summary>
        public static int SpotsInRect(in HikerAsk ask, List<PersonSpot> output)
        {
            if (output == null || !On(ask.Settings) || !(ask.MaxX > ask.MinX) || !(ask.MaxZ > ask.MinZ)) return 0;
            Remember(ask);

            int before = output.Count;
            _asked.Clear();
            Gather(ask, _asked);
            for (int i = 0; i < _asked.Count; i++)
            {
                if (!Outranked(ask, _asked[i])) output.Add(_asked[i].Spot);
            }
            return output.Count - before;
        }

        /// <summary>Adds his places in the rectangle to those of everybody else; whoever stood where he does now makes way. Returns how many he has.</summary>
        public static int Join(in HikerAsk ask, List<PersonSpot> spots)
        {
            if (spots == null) return 0;
            int others = spots.Count, his = SpotsInRect(ask, spots);
            if (his == 0) return 0;

            int kept = 0;
            for (int i = 0; i < spots.Count; i++)
            {
                PersonSpot spot = spots[i];
                if (i < others && Taken(spots, others, his, spot)) continue;
                spots[kept++] = spot;
            }
            spots.RemoveRange(kept, spots.Count - kept);
            return his;
        }

        /// <summary>Whether one of a lap's sections has him in this cycle at all: every other one of them, and the others the next time round.</summary>
        public static bool HasTurn(int seed, CourseSection section, int cycle)
        {
            for (int g = 0; g < Grounds.Length; g++)
            {
                if (Grounds[g].Section == section) return HasTurn(seed, g, cycle);
            }
            return false;
        }

        private static bool HasTurn(int seed, int ground, int cycle)
        {
            if (Grounds[ground].Section == CourseSection.Mountain) return true;
            // An odd number of places a lap, so the turns change over from one lap to the next
            int lap = (Grounds.Length - 1) | 1, first = TerrainFeatures.U01(seed, 0, 0, SaltTurn) < 0.5 ? 0 : 1;
            return ((ground + cycle * lap + first) & 1) == 0;
        }

        private static bool On(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        // Another mountain, other settings: nothing worked out before counts
        private static void Remember(in HikerAsk ask)
        {
            LayoutKey key = LayoutKey.For(ask.Seed, ask.Settings);
            if (key.Equals(_key) && ReferenceEquals(ask.Cover, _cover) && ReferenceEquals(TownPeopleLayout.AlleyFires, _fires)) return;
            _key = key;
            _cover = ask.Cover;
            _fires = TownPeopleLayout.AlleyFires;
            Array.Clear(_known, 0, _known.Length);
        }

        private static bool Taken(List<PersonSpot> spots, int from, int count, in PersonSpot spot)
        {
            for (int i = from; i < from + count; i++)
            {
                double dx = spots[i].X - spot.X, dz = spots[i].Z - spot.Z;
                if (dx * dx + dz * dz < 0.25) return true;
            }
            return false;
        }

        #region Columns

        // Every column's place in the rectangle, before they are held against each other
        private static void Gather(in HikerAsk ask, List<Haunt> output)
        {
            for (int g = 0; g < Grounds.Length; g++)
            {
                Ground ground = Grounds[g];
                bool mountain = ground.Section == CourseSection.Mountain;
                int c0 = mountain ? 0 : Math.Max(0, CourseMap.CycleOf(ask.MinZ)), c1 = mountain ? MountainStretches - 1 : CourseMap.CycleOf(ask.MaxZ);
                int k0 = (int)Math.Ceiling((ask.MinX - ground.Half) / ground.Pitch), k1 = (int)Math.Floor((ask.MaxX + ground.Half) / ground.Pitch);
                for (int c = c0; c <= c1; c++)
                {
                    Stretch(ground, c, out double from, out double to);
                    if (to <= ask.MinZ || from >= ask.MaxZ || !HasTurn(ask.Seed, g, c)) continue;
                    for (int k = k0; k <= k1; k++)
                    {
                        Haunt haunt = Find(ask, g, c, k);
                        if (haunt.Has && ask.Has(haunt.Spot.X, haunt.Spot.Z)) output.Add(haunt);
                    }
                }
            }
        }

        private static void Stretch(in Ground ground, int cycle, out double from, out double to)
        {
            if (ground.Section == CourseSection.Mountain)
            {
                const double length = (CourseMap.HighCountryZ - FirstZ) / MountainStretches;
                from = FirstZ + cycle * length;
                to = from + length;
                return;
            }
            from = CourseMap.SectionStart(ground.Section, cycle);
            to = CourseMap.SectionEnd(ground.Section, cycle);
        }

        // Of two places too near each other the one that ranks higher stays; a place that is itself outranked still counts
        private static bool Outranked(in HikerAsk ask, in Haunt haunt)
        {
            double x = haunt.Spot.X, z = haunt.Spot.Z;
            _near.Clear();
            Gather(ask.In(x - Apart, z - Apart, x + Apart, z + Apart), _near);
            for (int i = 0; i < _near.Count; i++)
            {
                Haunt other = _near[i];
                if (other.Ground == haunt.Ground && other.Cycle == haunt.Cycle && other.Column == haunt.Column) continue;
                double dx = other.Spot.X - x, dz = other.Spot.Z - z;
                if (dx * dx + dz * dz >= Apart * Apart) continue;
                if (other.Rank > haunt.Rank || (other.Rank == haunt.Rank && (other.Spot.Z > z || (other.Spot.Z == z && other.Spot.X > x)))) return true;
            }
            return false;
        }

        private static Haunt Find(in HikerAsk ask, int ground, int cycle, int column)
        {
            // In one of a few slots, or worked out and put in the one that was looked at longest ago
            int home = (int)(TerrainFeatures.Hash(ground, column, cycle, SaltRank) % (uint)(_known.Length / Probes)) * Probes, oldest = home;
            _clock++;
            for (int slot = home; slot < home + Probes; slot++)
            {
                Haunt known = _known[slot];
                if (known.Known && known.Ground == ground && known.Cycle == cycle && known.Column == column)
                {
                    _known[slot].Used = _clock;
                    return known;
                }
                if (known.Used < _known[oldest].Used) oldest = slot;
            }

            Haunt haunt = Work(ask, ground, cycle, column);
            haunt.Used = _clock;
            _known[oldest] = haunt;
            return haunt;
        }

        // One piece of the column after another, from somewhere along it, until there is a place in one
        private static Haunt Work(in HikerAsk ask, int g, int cycle, int column)
        {
            Ground ground = Grounds[g];
            int row = cycle * 16 + g;
            var haunt = new Haunt { Ground = g, Cycle = cycle, Column = column, Known = true, Rank = TerrainFeatures.Hash(ask.Seed, column, row, SaltRank) };

            Stretch(ground, cycle, out double from, out double to);
            int pieces = Math.Max(1, (int)((to - from) / ground.Window));
            double length = (to - from) / pieces, middle = column * ground.Pitch;
            int first = (int)(TerrainFeatures.U01(ask.Seed, column, row, SaltWindow) * pieces);
            for (int n = 0; n < pieces && n < MaxTries && !haunt.Has; n++)
            {
                double top = from + (first + n) % pieces * length;
                HikerAsk piece = ask.In(middle - ground.Half, top, middle + ground.Half, top + length);
                _places.Clear();
                ground.Places(piece, _places);
                haunt.Has = Pick(piece, _places, out haunt.Spot);
            }
            _places.Clear();
            if (!haunt.Has) return haunt;

            // His own look and words. Nowhere to hop to: who rides straight at him has found him
            PersonSpot spot = haunt.Spot;
            spot.Hiker = true;
            spot.Look = PersonLooks.Hiker;
            spot.Cast = PersonLooks.Get(PersonLooks.Hiker).Cast;
            spot.RoomLeft = spot.RoomRight = 0f;
            spot.WalkToX = spot.X;
            spot.WalkToZ = spot.Z;
            spot.Key = (int)(TerrainFeatures.Hash(ask.Seed, column, row, SaltKey) >> 1);
            haunt.Spot = spot;
            return haunt;
        }

        // One of the places somebody stays at: by a fire or not, and with others about if there is one
        private static bool Pick(in HikerAsk piece, List<PersonSpot> places, out PersonSpot best)
        {
            best = default;
            double most = -1;
            bool fireside = TerrainFeatures.U01(piece.Seed, (int)Math.Floor(piece.MinX), (int)Math.Floor(piece.MinZ), SaltPick) < FiresideChance;
            for (int i = 0; i < places.Count; i++)
            {
                PersonSpot spot = places[i];
                // Not in Chris's place: whoever comes by has to be able to hear him
                if (spot.Story || !StaysPut(spot.Activity) || !piece.Has(spot.X, spot.Z)) continue;
                double rank = TerrainFeatures.U01(piece.Seed, spot.Key, 0, SaltPick);
                if (spot.Activity == PersonActivity.Fire == fireside) rank += 2;
                for (int j = 0; j < places.Count; j++)
                {
                    double dx = places[j].X - spot.X, dz = places[j].Z - spot.Z;
                    if (j == i || dx * dx + dz * dz > Company * Company) continue;
                    rank += 1;
                    break;
                }
                if (rank <= most) continue;
                most = rank;
                best = spot;
            }
            return most >= 0;
        }

        // Not on the way somewhere, nor behind a counter, nor in the water with a rucksack on
        private static bool StaysPut(PersonActivity activity)
        {
            return activity == PersonActivity.Stand || activity == PersonActivity.Sit || activity == PersonActivity.Fire
                || activity == PersonActivity.Chat || activity == PersonActivity.Queue;
        }

        #endregion

        #region Behind a tree, and in the lodge

        // Between the trunk and him: about at the tips of the lowest boughs, so half of him shows (m)
        private const double TrunkNear = 1.2, TrunkFar = 2.8, UnderTallTree = 1.35;

        // No other trunk nearer him than this, and none between him and the open within this of his line down the hill (m)
        private const double TrunkClear = 1.5, OpenLane = 2.5, OpenReach = 12;

        // On the mountain: by the front row beside a groomed run, on the run's side of it, or at the edge of a thicket
        private static void Trees(in HikerAsk ask, List<PersonSpot> output)
        {
            _trees.Clear();
            ForestLayout.Bands(ask.Seed, ask.Settings, ask.MinX - OpenReach, ask.MinZ - OpenLane, ask.MaxX + OpenReach, ask.MaxZ + OpenLane, null, _trees);
            int bands = _trees.Count;
            ForestLayout.Thickets(ask.Seed, ask.Settings, ask.MinX - OpenReach, ask.MinZ - OpenLane, ask.MaxX + OpenReach, ask.MaxZ + OpenLane, ask.Cover, null, _trees);

            // The likeliest first, until one will do
            double under = 2;
            for (int n = 0; n < _trees.Count; n++)
            {
                int host = -1;
                double most = -1;
                for (int i = 0; i < _trees.Count; i++)
                {
                    ForestLayout.Tree tree = _trees[i];
                    if (!Hides(tree.Species) || !ask.Has(tree.X, tree.Z)) continue;
                    if (i < bands && tree.Keep < ForestLayout.BandRows - 1) continue;
                    double roll = TreeRoll(ask.Seed, tree.X, tree.Z);
                    if (roll >= under || roll <= most) continue;
                    most = roll;
                    host = i;
                }
                if (host < 0) break;
                under = most;

                ForestLayout.Tree at = _trees[host];
                double away = at.X - Middle(ask.Seed, at, host < bands);
                // Toward the run from a band's tree, out of the thicket from one of its own
                int side = (host < bands ? away <= 0 : away >= 0) ? 1 : -1;
                double reach = Math.Max(TrunkNear, Math.Min(TrunkFar, 0.8 * ForestLayout.Reach(at.Species) * at.Scale));
                if (AnyTrunkNear(host, at.X, at.Z, side, reach) || Reserved(ask, at.X, at.Z)) continue;
                PersonSpot spot = Beside(ask.Seed, at.X, at.Z, side, reach);
                if (!ask.Has(spot.X, spot.Z) || Reserved(ask, spot.X, spot.Z) || RunLayout.ClearsTrees(ask.Seed, ask.Settings, spot.X, spot.Z)) continue;
                output.Add(spot);
                break;
            }
            _trees.Clear();
        }

        // A tree with boughs down to where a person stands: not a sapling, a bare tree or a ponderosa's bare trunk
        private static bool Hides(ForestLayout.Species species)
        {
            return species != ForestLayout.Species.Sapling && species != ForestLayout.Species.Broadleaf && species != ForestLayout.Species.Ponderosa;
        }

        // The run beside a band's tree, or the thicket a tree is in: its middle's x
        private static double Middle(int seed, in ForestLayout.Tree tree, bool band)
        {
            if (band) return RunLayout.CentreX(seed, RunLayout.TrackOf(tree.X), tree.Z);
            ForestLayout.ThicketCentre(seed, (int)Math.Floor(tree.X / ForestLayout.ThicketCell), (int)Math.Floor(tree.Z / ForestLayout.ThicketCell), out double x, out _);
            return x;
        }

        private static bool AnyTrunkNear(int host, double hostX, double hostZ, int side, double reach)
        {
            Stand(hostX, hostZ, side, reach, out double x, out double z);
            for (int i = 0; i < _trees.Count; i++)
            {
                if (i != host && InTheWay(_trees[i].X - x, _trees[i].Z - z, side)) return true;
            }
            return false;
        }

        // Too near him, or between him and the open on his side
        private static bool InTheWay(double dx, double dz, int side)
        {
            return dx * dx + dz * dz < TrunkClear * TrunkClear || (dx * side > 0 && dx * side < OpenReach && Math.Abs(dz) < OpenLane);
        }

        private static bool Reserved(in HikerAsk ask, double x, double z)
        {
            for (int k = 0; k < 5; k++)
            {
                if (TerrainFeatures.IsReserved(ask.Seed, ask.Settings, x + (k == 1 ? 1 : k == 2 ? -1 : 0), z + (k == 3 ? 1 : k == 4 ? -1 : 0))) return true;
            }
            return false;
        }

        // In the tree line: by a tunnel's edge tree, on the tunnel's side of it, or by a tree in a glade
        private static void TallTrees(in HikerAsk ask, List<PersonSpot> output)
        {
            _tall.Clear();
            CourseMap.TreesInRect(ask.Seed, ask.MinX - 3, ask.MinZ - 3, ask.MaxX + 3, ask.MaxZ + 3, _tall);
            double under = 2;
            for (int n = 0; n < _tall.Count; n++)
            {
                int host = -1;
                double most = -1;
                for (int i = 0; i < _tall.Count; i++)
                {
                    TreeLineTree tree = _tall[i];
                    if ((tree.Role != TreeLineRole.Edge && tree.Role != TreeLineRole.Glade) || !ask.Has(tree.X, tree.Z)) continue;
                    double roll = TreeRoll(ask.Seed, tree.X, tree.Z);
                    if (roll >= under || roll <= most) continue;
                    most = roll;
                    host = i;
                }
                if (host < 0) break;
                under = most;

                // An edge tree leans over its tunnel
                TreeLineTree at = _tall[host];
                int side = at.LeanSide != 0 ? at.LeanSide : most * 1024 % 1 < 0.5 ? -1 : 1;
                PersonSpot spot = Beside(ask.Seed, at.X, at.Z, side, UnderTallTree);
                bool clear = ask.Has(spot.X, spot.Z) && !Reserved(ask, spot.X, spot.Z);
                for (int i = 0; i < _tall.Count && clear; i++)
                {
                    double dx = _tall[i].X - spot.X, dz = _tall[i].Z - spot.Z;
                    clear = i == host || dx * dx + dz * dz >= TrunkClear * TrunkClear;
                }
                if (!clear) continue;
                output.Add(spot);
                break;
            }
            _tall.Clear();
        }

        private static double TreeRoll(int seed, double x, double z)
        {
            return TerrainFeatures.U01(seed, (int)Math.Floor(x * 8), (int)Math.Floor(z * 8), SaltTrunk);
        }

        // Down the hill from the trunk and out to one side, so that it stands between him and whoever comes down until they are nearly there
        private static void Stand(double trunkX, double trunkZ, int side, double reach, out double x, out double z)
        {
            x = trunkX + 0.85 * side * reach;
            z = trunkZ + 0.53 * reach;
        }

        private static PersonSpot Beside(int seed, double trunkX, double trunkZ, int side, double reach)
        {
            Stand(trunkX, trunkZ, side, reach, out double x, out double z);
            return new PersonSpot
            {
                // Peeps round the tree, up the hill
                X = x, Z = z, Yaw = (float)Math.Atan2(0.5 * side, -1), Activity = PersonActivity.Stand,
                Key = (int)(TerrainFeatures.Hash(seed, (int)Math.Floor(trunkX * 8), (int)Math.Floor(trunkZ * 8), SaltTrunk) >> 1)
            };
        }

        // The guests of the one lodge the column is
        private static void Guests(in HikerAsk ask, List<PersonSpot> output)
        {
            double middle = 0.5 * (ask.MinX + ask.MaxX);
            int cycle = CourseMap.CycleOf(0.5 * (ask.MinZ + ask.MaxZ));
            LodgePeopleLayout.Spots(LodgeLayout.PlanAt(ask.Seed, cycle, (int)Math.Round(CourseMap.LodgeLane(middle) / CourseMap.LodgeLanePitch)), output);
        }

        #endregion
    }
}
