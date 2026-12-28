using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The placement salts: every int constant named Salt* in the game's code. Two placements
    /// sharing a salt would roll the same dice and line up with each other, so every salt is used
    /// once. The old salts keep their ranges; new ones come from 180 up to NewLast, in the block of the
    /// feature that owns them.
    /// </summary>
    [TestFixture]
    public class SaltRegistryTests
    {
        private struct Salt
        {
            public Type Owner;
            public string Name;
            public int Value;
            public override string ToString() => Owner.FullName + "." + Name + " = " + Value;
        }

        /// <summary>The ranges taken before the 180-255 blocks were handed out (inclusive).</summary>
        private static readonly int[][] OldRanges =
        {
            new[] { 21, 24 }, new[] { 31, 33 }, new[] { 41, 43 }, new[] { 51, 59 }, new[] { 61, 69 },
            new[] { 71, 79 }, new[] { 81, 89 }, new[] { 91, 99 }, new[] { 101, 117 }, new[] { 121, 129 },
            new[] { 131, 138 }, new[] { 141, 179 }, new[] { 0x5A17, 0x5A1C }
        };

        private const int NewFirst = 180;
        private const int NewLast = 819;

        /// <summary>
        /// Who owns a type's salts, by the type's namespace and name, and the owner's block
        /// (inclusive). The first match wins; a type that matches none salts from the shared block
        /// (250-255). From 256 to 409 the blocks are the lodge and cliffs batch's, from 410 the frozen lake batch's, from 510 the resort batch's, from 660 the ice river batch's, from 750 the moose and jump gap batch's:
        /// those stand first, for some of their names start like an older owner's. What belongs to them salts
        /// from a type whose name starts so, or not at all: a long rail's own rolls from a LongRail type, say.
        /// </summary>
        private static readonly (string Owner, Func<Type, bool> Match, int First, int Last)[] Blocks =
        {
            ("hills", t => Starts(t, "Hill"), 800, 809),
            ("dogsled races", t => Starts(t, "DogRace"), 810, 819),
            ("ice river", t => Starts(t, "IceRiver"), 660, 679),
            ("canyons and mine shafts", t => Starts(t, "BigRide", "Canyon", "MineShaft"), 680, 699),
            ("sleighs, sledders and old tracks", t => Starts(t, "Sleigh", "Sledder", "Reindeer", "OldTracks", "DogTeam"), 700, 709),
            ("snow gauntlet", t => Starts(t, "Yukigassen"), 710, 719),
            ("mini games", t => Starts(t, "MiniGame", "Fishing", "Darts", "Toast", "Shuffle"), 720, 729),
            ("snow tunnels", t => Starts(t, "SnowTunnel"), 730, 739),
            ("icicles and clear ice", t => Starts(t, "Icicle", "ClearIce"), 740, 749),
            ("moose", t => Starts(t, "Moose"), 750, 754),
            ("owls", t => Starts(t, "Owl"), 755, 759),
            ("ski jump", t => Starts(t, "SkiJump"), 760, 769),
            ("jump gaps", t => Starts(t, "JumpGap"), 770, 779),
            ("the snow's writing", t => Starts(t, "SnowWriting"), 780, 789),
            ("plants", t => Starts(t, "Plant"), 510, 529),
            ("the mountain guide's own features", t => Starts(t, "MountainTerm"), 790, 799),
            ("fog wisps and clouds", t => Starts(t, "FogWisp", "SkyCloud"), 530, 539),
            ("great rocks", t => Starts(t, "GreatRock"), 540, 559),
            ("resort", t => Starts(t, "Resort"), 560, 589),
            ("hot springs", t => Starts(t, "HotSpring"), 590, 599),
            ("light show", t => Starts(t, "LightShow", "NorthPole", "Santa"), 600, 639),
            ("street signals and cross traffic", t => Starts(t, "StreetPlan", "StreetSignal", "CrossTraffic"), 640, 649),
            ("sasquatch film", t => Starts(t, "SasquatchFilm"), 650, 659),
            ("curling", t => Starts(t, "Curling"), 445, 449),
            ("skaters and hockey", t => Starts(t, "Skat", "Hockey", "Rink"), 430, 444),
            ("frozen lake", t => Starts(t, "Lake", "ThinIce", "Ice", "Shack"), 410, 429),
            ("snow bikes", t => Starts(t, "Bike", "SnowBike"), 450, 459),
            ("long rails and fences", t => Starts(t, "LongRail", "RailSide", "Fence"), 460, 469),
            ("weather", t => Starts(t, "Flake", "Wind", "Snowfall", "Weather"), 470, 474),
            ("rock styles and A-frames", t => Starts(t, "Spire", "RockFeature", "RockStyle", "AFrame"), 475, 494),
            ("snow belts", t => Starts(t, "SnowBelt"), 495, 499),
            ("rabbits", t => Starts(t, "Rabbit"), 500, 509),
            ("rock faces", t => Starts(t, "RockFace", "CliffStep"), 260, 269),
            ("glacier and boulder field", t => Starts(t, "Glacier", "Crevasse", "Boulder", "Creek", "Moraine"), 290, 309),
            ("couloir", t => Starts(t, "CourseMap", "Couloir", "Gully"), 310, 319),
            ("cliff section", t => Starts(t, "Cliff"), 320, 339),
            ("trick park", t => Starts(t, "TrickPark"), 340, 354),
            ("Alpine Lodge", t => Starts(t, "Lodge"), 355, 379),
            ("crags", t => Starts(t, "Crag"), 380, 399),
            ("riders and ski patrol", t => Starts(t, "Npc", "Patrol"), 400, 409),
            ("town", t => InNamespace(t, "Shredsquatch.Town") || Starts(t, "Town", "Car", "Traffic", "Vehicle") && !Starts(t, "Carve"), 180, 199),
            ("lifts", t => InNamespace(t, "Shredsquatch.Lifts") || Starts(t, "Lift"), 200, 209),
            ("slalom", t => InNamespace(t, "Shredsquatch.Slalom") || Starts(t, "Slalom", "Flag"), 210, 219),
            ("chase", t => InNamespace(t, "Shredsquatch.Sasquatch") || Starts(t, "Chase", "Sasquatch"), 220, 224),
            ("ramps and rails", t => Starts(t, "Grind", "Rail", "Takeoff", "Kicker", "Ramp", "ScatterRail"), 235, 239),
            ("tricks", t => InNamespace(t, "Shredsquatch.Tricks") || Starts(t, "Landing", "Trick"), 225, 229),
            ("crash", t => Starts(t, "Wipeout", "Tumble", "Crash", "RiderRelocation"), 230, 234),
            ("carving", t => Starts(t, "Carve", "Track", "Snowboard"), 240, 244),
            ("input", t => Starts(t, "Control", "Trigger", "Touch", "Input"), 245, 249),
            ("animals", t => InNamespace(t, "Shredsquatch.Wildlife"), 280, 284),
            ("shared", t => true, 250, 255)
        };

        private static bool InNamespace(Type t, string ns)
        {
            return t.Namespace == ns || (t.Namespace != null && t.Namespace.StartsWith(ns + ".", StringComparison.Ordinal));
        }

        private static bool Starts(Type t, params string[] prefixes)
        {
            Type outer = t;
            while (outer.DeclaringType != null) outer = outer.DeclaringType;
            foreach (string p in prefixes)
            {
                if (outer.Name.StartsWith(p, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static List<Salt> AllSalts()
        {
            Type[] types;
            try
            {
                types = typeof(CourseMap).Assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                types = e.Types.Where(t => t != null).ToArray();
            }

            var salts = new List<Salt>();
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (Type t in types)
            {
                foreach (FieldInfo f in t.GetFields(flags))
                {
                    if (!f.IsLiteral || f.FieldType != typeof(int) || !f.Name.StartsWith("Salt", StringComparison.Ordinal)) continue;
                    salts.Add(new Salt { Owner = t, Name = f.Name, Value = (int)f.GetRawConstantValue() });
                }
            }
            return salts;
        }

        [Test]
        public void TheSaltsAreFound()
        {
            List<Salt> salts = AllSalts();
            Assert.That(salts.Any(s => s.Owner == typeof(CourseMap)), "CourseMap's salts are not found");
            Assert.That(salts.Count, Is.GreaterThan(100));
        }

        [Test]
        public void EverySaltIsUsedOnce()
        {
            var clashes = AllSalts().GroupBy(s => s.Value).Where(g => g.Count() > 1)
                .Select(g => string.Join(", ", g.Select(s => s.ToString()))).ToList();
            Assert.That(clashes, Is.Empty, "Salts used twice:\n" + string.Join("\n", clashes));
        }

        [Test]
        public void EverySaltIsInAnOldRangeOrTheNewBlocks()
        {
            var stray = AllSalts().Where(s => !(s.Value >= NewFirst && s.Value <= NewLast)
                && !OldRanges.Any(r => s.Value >= r[0] && s.Value <= r[1])).Select(s => s.ToString()).ToList();
            Assert.That(stray, Is.Empty, "Salts outside the old ranges and " + NewFirst + "-" + NewLast + ":\n" + string.Join("\n", stray));
        }

        [Test]
        public void EveryNewSaltIsInItsOwnersBlock()
        {
            var wrong = new List<string>();
            foreach (Salt s in AllSalts())
            {
                if (s.Value < NewFirst || s.Value > NewLast) continue;
                var block = Blocks.First(b => b.Match(s.Owner));
                if (s.Value < block.First || s.Value > block.Last)
                {
                    wrong.Add(s + " (owner " + block.Owner + ": " + block.First + "-" + block.Last + ")");
                }
            }
            Assert.That(wrong, Is.Empty, "Salts outside their owner's block:\n" + string.Join("\n", wrong));
        }

        [Test]
        public void TheBlocksDoNotOverlap()
        {
            for (int i = 0; i < Blocks.Length; i++)
            {
                Assert.That(Blocks[i].First, Is.GreaterThanOrEqualTo(NewFirst));
                Assert.That(Blocks[i].Last, Is.LessThanOrEqualTo(NewLast));
                Assert.That(Blocks[i].First, Is.LessThanOrEqualTo(Blocks[i].Last));
                for (int j = i + 1; j < Blocks.Length; j++)
                {
                    bool apart = Blocks[i].Last < Blocks[j].First || Blocks[j].Last < Blocks[i].First;
                    Assert.That(apart, Blocks[i].Owner + " and " + Blocks[j].Owner + " overlap");
                }
            }
        }
    }
}
