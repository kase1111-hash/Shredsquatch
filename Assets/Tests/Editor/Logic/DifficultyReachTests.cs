using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Lake.Curling;
using Shredsquatch.MiniGames;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Everything that asks which difficulty it is, walked for every difficulty there is: whoever knows Hard but
    /// not what lies past it would quietly ride it as Normal ("default: return Normal"), and nobody would notice.
    /// A difficulty added later fails here until each of these has an answer for it.
    /// </summary>
    [TestFixture]
    public class DifficultyReachTests
    {
        // What differs on Easy alone, by design
        private static readonly HashSet<string> EasyAlone = new HashSet<string> { "Difficulties.TricksCannotWreck", "GrindTilt.Applies", "JumpGapRules.LandingReach" };

        // What this machine has saved, and no rule: with no run ridden on it, there is nothing for any of them.
        // Where each is kept (GhostTapeStore.KeyFor) is asked like the rest
        private static readonly HashSet<string> Saved = new HashSet<string> { "GhostTapeStore.Load" };

        /// <summary>From Normal on each is harder than the one before in all of these, and Easy is in none of them harder than Normal.</summary>
        [Test]
        public void EachIsHarderThanTheOneBefore_Everywhere()
        {
            var harderIsMore = new (string What, Func<Difficulty, float> Of)[]
            {
                ("the chase's settling, nearer", d => -ChaseTuning.For(d).MatchGap),
                ("the chase's start, nearer", d => -ChaseTuning.For(d).FirstGap),
                ("the meter's red, nearer, as the chase is", d => -ChaseGaps.For(d).Danger),
                ("a fence that wrecks sooner", d => -BounceFenceRules.WreckKmh(d)),
                ("ice that asks for more speed", d => ThinIceRules.Holds(d)),
                ("ice that cracks sooner", d => ThinIceRules.CracksBelow(d)),
                ("ice that breaks sooner", d => -ThinIceRules.SecondsToBreak(d)),
                ("skaters who put one down sooner", d => -SkaterRules.WipeoutKmh(d, false)),
                ("the wind's lean", d => WindTuning.For(d).SteadyPush),
                ("the gusts' push", d => WindTuning.For(d).GustPush),
                ("the gusts' turn", d => WindTuning.For(d).GustTurn),
                ("the nose's give", d => WindTuning.For(d).NoseLimit),
                ("a bar that fills faster", d => -CurlingLevel.For(d).FillSeconds),
                ("a Keeper who aims better", d => -CurlingLevel.For(d).KeeperAim),
                ("a hand at the darts that sways wider", d => DartsLevel.For(d).Wander),
                ("...and quicker", d => DartsLevel.For(d).Pace),
                ("a regular who throws closer", d => -DartsLevel.For(d).Spread),
                ("a gap whose far edge forgives less", d => (float)-JumpGapRules.MetresForgiven(d)),
                ("a landing past it that asks for a longer ride", d => (float)JumpGapRules.LandingRide(d)),
                ("a moose that warns shorter", d => -MooseLevel.For(d).WarnSeconds),
                ("...minds more", d => MooseLevel.For(d).TooClose),
                ("...charges faster", d => MooseLevel.For(d).ChargeSpeed),
                ("...further", d => MooseLevel.For(d).ChargeLength),
                ("...and turns quicker", d => MooseLevel.For(d).TurnRate)
            };
            Assert.AreEqual(Enum.GetValues(typeof(Difficulty)).Length, Difficulties.Order.Length);
            for (int i = 1; i < Difficulties.Order.Length; i++)
            {
                foreach ((string what, Func<Difficulty, float> of) in harderIsMore)
                {
                    Difficulty before = Difficulties.Order[i - 1], after = Difficulties.Order[i];
                    if (before == Difficulty.Easy) Assert.GreaterOrEqual(of(after), of(before), $"{what}: {after} after {before}");
                    else Assert.Greater(of(after), of(before), $"{what}: {after} after {before}");
                }
            }
        }

        [Test]
        public void WhatHardHasAndNormalHasNot_IsThereFromHardOn()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                bool hard = Array.IndexOf(Difficulties.Order, difficulty) >= Array.IndexOf(Difficulties.Order, Difficulty.Hard);
                Assert.AreEqual(hard, Difficulties.IsHardOrMore(difficulty), difficulty.ToString());
                Assert.AreEqual(hard, GameModes.HasSasquatch(GameMode.Rescue, difficulty), difficulty.ToString());
                Assert.AreEqual(hard, GameModes.HasRockfall(GameMode.Rescue, difficulty), difficulty.ToString());
                Assert.AreEqual(hard, GameModes.HasIcicles(GameMode.Rescue, difficulty), difficulty.ToString());
                Assert.AreEqual(!hard, PatrolRules.Distracts(difficulty, 1, 0, 1f), difficulty + ": a patroller in its way");
            }
        }

        /// <summary>Every method of the game that answers for a difficulty alone, whoever wrote it.</summary>
        [Test]
        public void WhoeverAnswersForADifficulty_TellsEachFromNormal()
        {
            const BindingFlags All = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            int asked = 0;
            foreach (Type type in Types())
            {
                foreach (MethodInfo method in type.GetMethods(All))
                {
                    ParameterInfo[] takes = method.GetParameters();
                    if (takes.Length != 1 || takes[0].ParameterType != typeof(Difficulty) || method.ReturnType == typeof(void)) continue;
                    if (method.Name.StartsWith("<", StringComparison.Ordinal)) continue;     // a lambda or a local function
                    string name = type.Name + "." + method.Name;
                    if (EasyAlone.Contains(name) || Saved.Contains(name)) continue;

                    asked++;
                    object normal = method.Invoke(null, new object[] { Difficulty.Normal });
                    if (method.ReturnType == typeof(string[]))
                    {
                        // The credits' note: Easy shares Normal's
                        Assert.AreNotSame(normal, method.Invoke(null, new object[] { Difficulty.Extreme }), name);
                        continue;
                    }
                    Assert.AreNotEqual(normal, method.Invoke(null, new object[] { Difficulty.Hard }), name + " falls back to Normal on Hard");
                    Assert.AreNotEqual(normal, method.Invoke(null, new object[] { Difficulty.Extreme }), name + " falls back to Normal on Extreme");
                }
            }
            Assert.GreaterOrEqual(asked, 12, "the walk finds them");
        }

        [Test]
        public void EachKeepsItsOwnBests_AndItsOwnFinish()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                var progress = new PlayerProgress();
                progress.RecordRun(new RunStats { Distance = 12f, TrickScore = 500 }, RunEndReason.Coffee, difficulty);
                progress.RecordRun(new RunStats { Rescued = 2, RescueScore = 900 }, RunEndReason.PatientHurt, difficulty, GameMode.Rescue);
                foreach (Difficulty other in Difficulties.Order)
                {
                    bool same = other == difficulty;
                    string at = difficulty + ", asked for " + other;
                    Assert.AreEqual(same ? 12f : 0f, progress.BestDistanceOn(other), at);
                    Assert.AreEqual(same ? 500 : 0, progress.BestTrickScoreOn(other), at);
                    Assert.AreEqual(same, progress.BestRescueScoreOn(other) > 0, at);
                    Assert.AreEqual(same ? 2 : 0, progress.BestRescuedOn(other), at);
                    Assert.AreEqual(same, progress.HasBeaten(other), at);
                }
            }
        }

        /// <summary>And in the code itself: whoever names Hard names Extreme as well, or asks for both at once.</summary>
        [Test]
        public void WhoeverNamesHard_KnowsWhatIsPastIt()
        {
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the game's code is not beside the tests");

            int looked = 0;
            foreach (string file in Directory.GetFiles(Path.Combine(root, "Assets", "Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                // (The Editor's own tools are not the game: they ride at the one they need)
                if (file.Contains(Path.DirectorySeparatorChar + "Editor" + Path.DirectorySeparatorChar)) continue;
                string code = File.ReadAllText(file);
                if (!code.Contains("Difficulty.Hard")) continue;
                looked++;
                Assert.IsTrue(code.Contains("Difficulty.Extreme") || code.Contains("IsHardOrMore"), Path.GetFileName(file) + " stops at Hard");
            }
            Assert.GreaterOrEqual(looked, 12);
        }

        // The game's assembly, or, in the engine-free build, these tests' own with the game's code in it
        private static IEnumerable<Type> Types()
        {
            Type[] types;
            try
            {
                types = typeof(Difficulty).Assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                types = e.Types;
            }
            foreach (Type type in types)
            {
                if (type == null || type.ContainsGenericParameters || type.Name.EndsWith("Tests", StringComparison.Ordinal)) continue;
                yield return type;
            }
        }
    }
}
