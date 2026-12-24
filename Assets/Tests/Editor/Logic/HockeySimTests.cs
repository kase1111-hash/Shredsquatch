using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Lake;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The hockey game on the lake: it plays like a game (passes, shots, saves, a goal now and then), stays on its
    /// ice, is the same one every time, opens up for a rider as far as the difficulty says, and takes a kick, a bump
    /// and a knock from one.
    /// </summary>
    [TestFixture]
    public class HockeySimTests
    {
        private const float Dt = 1f / 60f;
        private static readonly SkateWorld Nobody = new SkateWorld();

        [Test]
        public void AGame_HasPassesShotsSavesAndGoals_AndNeverStandsStill([Values(false, true)] bool light)
        {
            var told = new Dictionary<HockeyMoment, int>();
            foreach (HockeyMoment m in (HockeyMoment[])Enum.GetValues(typeof(HockeyMoment))) told[m] = 0;
            const int games = 6, minutes = 3;
            for (int g = 0; g < games; g++)
            {
                var game = new HockeySim(g * 101 + 7, light);
                Assert.AreEqual(((light ? HockeyRules.LightSkaters : HockeyRules.Skaters) + 1) * 2, game.Players.Length);
                float still = 0f;
                int red = game.Red, blue = game.Blue;
                for (int i = 0; i < 60 * 60 * minutes; i++)
                {
                    game.Step(Dt, Nobody);
                    foreach (HockeyNews news in game.News)
                    {
                        told[news.Moment]++;
                        Assert.IsFalse(news.Rider);
                        if (news.Moment != HockeyMoment.Goal) continue;
                        if (news.Team == 0) red++;
                        else blue++;
                    }
                    Assert.AreEqual(red, game.Red, "the board says what was scored");
                    Assert.AreEqual(blue, game.Blue);
                    Assert.IsTrue(HockeyRules.Inside(game.PuckX, game.PuckZ), $"puck at {game.PuckX}, {game.PuckZ}");
                    foreach (HockeyPlayer p in game.Players)
                    {
                        Assert.IsTrue(HockeyRules.Inside(p.Body.X, p.Body.Z), $"a player at {p.Body.X}, {p.Body.Z}");
                        Assert.Less(p.Body.Speed, 7.5f);
                    }
                    still = game.PuckSpeed < 0.3f && game.Carrier < 0 ? still + Dt : 0f;
                    Assert.Less(still, 12f, "somebody plays on");
                }
            }
            float per = 1f / (games * minutes);
            Assert.That(told[HockeyMoment.Goal] * per, Is.InRange(0.6f, 3f), "goals a minute");
            Assert.That(told[HockeyMoment.Pass] * per, Is.InRange(12f, 45f), "passes a minute");
            Assert.That(told[HockeyMoment.Shot] * per, Is.InRange(3f, 12f), "shots a minute");
            Assert.Greater(told[HockeyMoment.Save] * per, 1f, "saves a minute");
            Assert.Greater(told[HockeyMoment.Catch], told[HockeyMoment.Pass] / 2);
            Assert.AreEqual(0, told[HockeyMoment.Kick]);
        }

        [Test]
        public void TheGoalies_StayAtHome_AndTheTeamsAreApart()
        {
            var game = new HockeySim(5, false);
            for (int i = 0; i < 60 * 120; i++)
            {
                game.Step(Dt, Nobody);
                foreach (HockeyPlayer p in game.Players)
                {
                    if (!p.Keeper) continue;
                    float own = -HockeySim.Forward(p.Team) * HockeyRules.GoalLine;
                    Assert.Less(Math.Abs(p.Body.X), 4f);
                    Assert.Less(Math.Abs(p.Body.Z - own), 5f, "in front of their own goal");
                }
            }
        }

        [Test]
        public void TheSameLake_HasTheSameGame_AndAnotherAnother()
        {
            Assert.AreEqual(HockeyRules.SeedOf(42, 0, 0), HockeyRules.SeedOf(42, 0, 0));
            Assert.AreNotEqual(HockeyRules.SeedOf(42, 0, 0), HockeyRules.SeedOf(42, 1, 0));
            Assert.AreNotEqual(HockeyRules.SeedOf(42, 0, 0), HockeyRules.SeedOf(43, 0, 0));
            var a = new HockeySim(HockeyRules.SeedOf(42, 0, 0), false);
            var b = new HockeySim(HockeyRules.SeedOf(42, 0, 0), false);
            var c = new HockeySim(HockeyRules.SeedOf(42, 1, 0), false);
            for (int i = 0; i < 1800; i++)
            {
                a.Step(Dt, Nobody);
                b.Step(Dt, Nobody);
                c.Step(Dt, Nobody);
                Assert.AreEqual(a.PuckX, b.PuckX);
                Assert.AreEqual(a.PuckZ, b.PuckZ);
            }
            Assert.IsTrue(Math.Abs(a.PuckX - c.PuckX) + Math.Abs(a.PuckZ - c.PuckZ) > 1e-3f);
        }

        // Rides straight down the middle; how often a player was touched, of a hundred
        private static int Touched(Difficulty difficulty, bool towing, float speed)
        {
            int touched = 0;
            for (int ride = 0; ride < 100; ride++)
            {
                var game = new HockeySim(ride * 31 + 3, false);
                for (int i = 0; i < 300 + ride * 7; i++) game.Step(Dt, Nobody);
                float x = -8f + ride % 9 * 2f, z = -70f;
                // Round the nets, not over them
                if (Math.Abs(x) < 2f) x = 3f;
                bool hit = false;
                while (z < 32f && !hit)
                {
                    var was = new float[game.Players.Length * 2];
                    for (int p = 0; p < game.Players.Length; p++)
                    {
                        was[p * 2] = x - game.Players[p].Body.X;
                        was[p * 2 + 1] = z - game.Players[p].Body.Z;
                    }
                    game.Step(Dt, new SkateWorld { Riding = true, RiderX = x, RiderZ = z, RiderVZ = speed, Difficulty = difficulty, Towing = towing });
                    z += speed * Dt;
                    for (int p = 0; p < game.Players.Length; p++)
                    {
                        SkateBody b = game.Players[p].Body;
                        hit |= SkaterRules.Touched(was[p * 2], 0f, was[p * 2 + 1], x - b.X, 0f, z - b.Z, Dt, out _);
                    }
                }
                if (hit) touched++;
            }
            return touched;
        }

        [Test]
        public void ALaneOpensForTheRider_RightAcrossOnEasy_LessOnNormal_LeastOnHard()
        {
            Assert.LessOrEqual(Touched(Difficulty.Easy, false, 18f), 3, "on Easy anybody gets through");
            Assert.LessOrEqual(Touched(Difficulty.Hard, true, 18f), 3, "and with a hurt skier in tow");
            int normal = Touched(Difficulty.Normal, false, 18f), hard = Touched(Difficulty.Hard, false, 18f);
            Assert.That(normal, Is.InRange(3, 40), "Normal: mostly, even without steering");
            Assert.That(hard, Is.InRange(10, 60), "Hard: pick your way");
            Assert.That(Touched(Difficulty.Extreme, false, 18f), Is.InRange(hard, 75), "Extreme: no better, and there is still a way");
            Assert.LessOrEqual(Touched(Difficulty.Extreme, true, 18f), 3, "with a hurt skier in tow it is as anywhere");
        }

        // A game with the puck loose or held, some way from both goals
        private static HockeySim InPlay(int seed)
        {
            var game = new HockeySim(seed, false);
            for (int i = 0; i < 6000; i++)
            {
                game.Step(Dt, Nobody);
                if (i > 120 && !game.PuckInNet && game.Cheering < 0 && Math.Abs(game.PuckZ) < 5f && game.Carrier >= 0) return game;
            }
            Assert.Fail("never in play");
            return null;
        }

        [Test]
        public void TheRidersBoard_SendsThePuckOff_AndIntoTheGoalWhenItIsAimedThere()
        {
            int goals = 0, kicks = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                HockeySim game = InPlay(seed * 17 + 1);
                float x = game.PuckX, z = game.PuckZ;
                Assert.IsFalse(game.Kick(x + 3f, z - 1f, x + 3f, z + 1f, 0f, 18f), "too far off");
                Assert.IsFalse(game.Kick(x, z, x, z, 0f, 1f), "standing still kicks nothing");
                // Toward the goal's mouth, more or less
                float dx = -x, dz = HockeyRules.GoalLine - z, d = MathF.Sqrt(dx * dx + dz * dz);
                float vx = dx / d * 20f, vz = dz / d * 20f;
                Assert.IsTrue(game.Kick(x - vx * 0.05f, z - vz * 0.05f, x + vx * 0.05f, z + vz * 0.05f, vx, vz));
                kicks++;
                Assert.AreEqual(-1, game.Carrier, "nobody's now");
                Assert.That(game.PuckSpeed, Is.InRange(HockeyRules.KickLeast - 0.1f, HockeyRules.KickMost + 0.1f));
                Assert.Greater(game.PuckVZ, 0f, "on the way the rider goes");
                Assert.IsFalse(game.Kick(x, z, x, z, vx, vz), "once is once");
                for (int i = 0; i < 180; i++)
                {
                    game.Step(Dt, Nobody);
                    foreach (HockeyNews news in game.News)
                    {
                        if (news.Moment != HockeyMoment.Goal) continue;
                        if (news.Rider) goals++;
                        i = 180;
                    }
                }
            }
            Assert.That(goals * 100 / kicks, Is.InRange(50, 97), "whoever lines it up is let score, mostly");
        }

        [Test]
        public void KnockedOver_ThePuckIsLoose_AndTheGameGoesOnWithoutThem()
        {
            HockeySim game = InPlay(12);
            int carrier = game.Carrier;
            HockeyPlayer p = game.Players[carrier];
            game.Knock(carrier, 0f, 6f);
            Assert.AreNotEqual(carrier, game.Carrier);
            Assert.IsTrue(p.Body.IsDown);
            bool up = false;
            for (int i = 0; i < 60 * 6; i++)
            {
                game.Step(Dt, Nobody);
                up |= p.Body.JustUp;
                if (p.Body.IsDown) Assert.AreNotEqual(carrier, game.Carrier, "no playing sitting down");
            }
            Assert.IsTrue(up);
            Assert.IsTrue(p.Body.InControl);

            game = InPlay(12);
            game.Bump(carrier, 1f, 0f);
            Assert.AreEqual(-1, game.Carrier, "a bump shakes it loose too");
            Assert.IsFalse(game.Players[carrier].Body.IsDown);
        }

        [Test]
        public void TheSasquatch_EmptiesTheRinkOfPlay_AndTheyComeBack()
        {
            HockeySim game = InPlay(4);
            var beast = new SkateWorld { Beast = true, BeastX = 0f, BeastZ = 0f };
            for (int i = 0; i < 180; i++) game.Step(Dt, beast);
            Assert.IsTrue(game.IsScared);
            foreach (HockeyPlayer p in game.Players)
            {
                // The goalies hold their nets, come what may
                Assert.AreEqual(p.Keeper, p.Act != HockeyAct.Flee);
                Assert.IsTrue(HockeyRules.Inside(p.Body.X, p.Body.Z));
            }
            int passes = 0;
            for (int i = 0; i < 60 * 30; i++)
            {
                game.Step(Dt, Nobody);
                foreach (HockeyNews news in game.News) if (news.Moment == HockeyMoment.Pass) passes++;
            }
            Assert.IsFalse(game.IsScared);
            Assert.Greater(passes, 3, "on with the game");
        }

        // ---- Right through ---------------------------------------------------------------------------

        private static int Passes(float x, float from, float to, float speed, int spoilAt = -1)
        {
            var watch = new HockeyPassage();
            watch.Reset();
            int paid = 0, i = 0;
            for (float z = from; z < to; z += speed * Dt, i++)
            {
                if (i == spoilAt) watch.Spoil();
                if (watch.Step(x, z, Dt)) paid++;
            }
            return paid;
        }

        [Test]
        public void RightThrough_IsInAtTheTopAndOutAtTheBottom_WithNobodyTouched()
        {
            Assert.AreEqual(1, Passes(4f, -40f, 40f, 15f));
            Assert.AreEqual(1, Passes(-12.5f, -40f, 40f, 40f));
            Assert.AreEqual(0, Passes(14f, -40f, 40f, 15f), "past it is not through it");
            Assert.AreEqual(0, Passes(4f, -10f, 40f, 15f), "put down in the middle of it");
            Assert.AreEqual(0, Passes(4f, -40f, 40f, 15f, 200), "somebody was touched");
            Assert.AreEqual(1, Passes(4f, -40f, 40f, 15f, 5), "before the rink nothing counts yet");
            Assert.AreEqual(0, Passes(4f, -30f, 30f, 1.5f), "no picnic on the ice");
        }
    }
}
