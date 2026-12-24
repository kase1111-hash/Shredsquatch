using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Hands = Shredsquatch.Tests.Editor.WindRide.Hands;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Whether Storm Mode's wind is a fight and a fair one, by riding through it (WindRide): let go and
    /// it takes you well off your line, hold against it and you stay on it with steering to spare for a
    /// tree, on every difficulty, at every speed, with a stick, keys or a thumb.
    /// </summary>
    [TestFixture]
    public class WindFightTests
    {
        private const int Seeds = 8;
        private static readonly float[] Speeds = { 40f, 80f, 120f };
        private static readonly Difficulty[] All = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        /// <summary>m off the line after so long in a gust with the stick let go, on average.</summary>
        private static float LetGo(Difficulty difficulty, float kmh, float seconds, out float nose)
        {
            float sum = 0f;
            nose = 0f;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var ride = new WindRide(seed, difficulty, kmh, Hands.Off) { Calm = true };
                Assert.IsTrue(ride.ToTheNextGust());
                ride.Calm = false;
                float from = ride.X;
                ride.Ride(seconds);
                Assert.AreEqual(ride.Wind.Direction, Math.Sign(ride.X - from), "the way the wind blows");
                sum += Math.Abs(ride.X - from);
                nose = Math.Max(nose, Math.Abs(ride.Heading));
            }
            return sum / Seeds;
        }

        [Test]
        public void LettingGo_TakesYouOffYourLine([Values(40f, 80f, 120f)] float kmh)
        {
            float easy = LetGo(Difficulty.Easy, kmh, 4f, out float easyNose);
            float normal = LetGo(Difficulty.Normal, kmh, 4f, out float normalNose);
            float hard = LetGo(Difficulty.Hard, kmh, 4f, out float hardNose);
            float extreme = LetGo(Difficulty.Extreme, kmh, 4f, out float extremeNose);

            // Easy can be felt and is no more than a slant; Normal has to be fought
            Assert.That(easy, Is.InRange(10f, 45f), "Easy");
            Assert.Greater(normal, 30f, "Normal");
            Assert.Greater(normal, 1.6f * easy);
            Assert.Greater(hard, 1.1f * normal, "Hard");
            Assert.Greater(extreme, 1.05f * hard, "Extreme");

            // The wind sets a board aslant and never spins it round
            Assert.LessOrEqual(easyNose, WindTuning.Easy.NoseLimit);
            Assert.LessOrEqual(normalNose, WindTuning.Normal.NoseLimit);
            Assert.LessOrEqual(hardNose, WindTuning.Hard.NoseLimit);
            Assert.LessOrEqual(extremeNose, WindTuning.Extreme.NoseLimit);
        }

        [Test]
        public void EvenBetweenGusts_AHandIsNeeded()
        {
            foreach (Difficulty difficulty in All)
            {
                var ride = new WindRide(3, difficulty, 80f, Hands.Off, km: 0f) { Calm = true };
                ride.Ride(WindModel.StartStill + WindModel.StartBuild);
                ride.Calm = false;
                float from = ride.X;
                ride.Ride(2f);
                Assert.Greater(Math.Abs(ride.X - from), difficulty == Difficulty.Easy ? 3f : 8f, difficulty + ", at the top of the mountain");
            }
        }

        [Test]
        public void AHandOnTheStick_KeepsTheLine_AndHasSteeringLeft(
            [Values(Hands.Stick, Hands.Keys, Hands.Touch, Hands.Thumb)] Hands hands, [Values] bool tuck)
        {
            foreach (float kmh in Speeds)
            {
                float easier = 0f;
                foreach (Difficulty difficulty in All)
                {
                    float worst = 0f, held = 0f;
                    int frames = 0;
                    for (int seed = 1; seed <= Seeds; seed++)
                    {
                        var ride = new WindRide(seed, difficulty, kmh, hands, tuck);
                        ride.Ride(60f, () =>
                        {
                            worst = Math.Max(worst, Math.Abs(ride.X));
                            held += Math.Abs(ride.Steer);
                            frames++;
                        });
                    }
                    held /= frames;
                    string who = $"{hands} at {kmh} km/h on {difficulty}, tucked: {tuck}";

                    // Taps and a thumb at the rim are coarser than a stick, and a fast board goes further in the
                    // quarter of a second before a rider answers
                    float reach = hands == Hands.Stick || hands == Hands.Touch ? 2f + kmh / 32f : 2.5f + kmh / 17f;
                    Assert.Less(worst, reach, who + ": off the line");
                    Assert.Greater(held, 0.05f, who + ": it must be fought");
                    Assert.Less(held, 0.40f, who + ": and not all the time");
                    Assert.Greater(held, easier, who + ": harder than the one before");
                    easier = held;
                }
            }
        }

        [Test]
        public void AtLeastAThirdOfTheSteering_IsAlwaysLeft()
        {
            foreach (Difficulty difficulty in All)
            {
                for (int seed = 0; seed < 20; seed++)
                {
                    var wind = new WindModel(seed, WindTuning.For(difficulty));
                    for (float t = 0f; t < 120f; t += WindRide.Dt)
                    {
                        wind.Step(WindRide.Dt, 20f);
                        Assert.LessOrEqual(Math.Abs(wind.Turn()), 0.64f + 1e-4f);
                    }
                }
            }
        }

        /// <summary>m of slope a rider holding a line at the height of a gust uses to get 2.5 m aside with the stick hard over.</summary>
        private static float ToDodge(Difficulty difficulty, float kmh, bool tuck, int seed, int side, bool calm)
        {
            var ride = new WindRide(seed, difficulty, kmh, Hands.Stick, tuck) { Calm = calm };
            Assert.IsTrue(ride.ToTheNextGust());
            ride.Ride(1.5f);
            Assert.AreEqual(1f, ride.Wind.Strength, 1e-3f);
            float x = ride.X, z = ride.Z;
            side *= ride.Wind.Direction;
            ride.Held = side;
            for (int i = 0; i < 180 && (ride.X - x) * side < 2.5f; i++) ride.Step();
            Assert.Greater((ride.X - x) * side, 2.49f, "it can be done");
            return ride.Z - z;
        }

        [Test]
        public void ATree_CanBeSteeredRound_EitherWay_InTheHardestGust([Values(Difficulty.Hard, Difficulty.Extreme)] Difficulty difficulty,
            [Values(40f, 80f, 120f)] float kmh, [Values] bool tuck)
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                float calm = ToDodge(difficulty, kmh, tuck, seed, 1, true);
                Assert.Less(calm, 12f);
                foreach (int side in new[] { -1, 1 })
                {
                    // A storm shows 50 m of the slope
                    float needs = ToDodge(difficulty, kmh, tuck, seed, side, false);
                    Assert.Less(needs, calm + 3f, side < 0 ? "into the wind" : "with it");
                }
            }
        }

        [Test]
        public void BothSides_AreTheSame()
        {
            WindRide left = null, right = null;
            for (int seed = 0; seed < 20 && (left == null || right == null); seed++)
            {
                var ride = new WindRide(seed, Difficulty.Normal, 80f, Hands.Off);
                if (ride.Wind.Direction < 0) left ??= ride;
                else right ??= ride;
            }
            // The steady wind has built and no gust has come yet: the two differ in nothing but the side
            left.Ride(7f);
            right.Ride(7f);
            Assert.Greater(right.X, 5f);
            Assert.AreEqual(-right.X, left.X, 1e-3f);
            Assert.AreEqual(-right.Heading, left.Heading, 1e-3f);
        }

        [Test]
        public void ADeepCarve_HoldsAgainstAGust()
        {
            // The answer to a gust: set on its edge into the wind, the board catches half of it
            var edge = new WindRider { SpeedMs = 25f, Carve = 1f };
            var flat = new WindRider { SpeedMs = 25f };
            Assert.AreEqual(0.5f * WindModel.PushShare(flat), WindModel.PushShare(edge), 1e-5f);
            Assert.Greater(CarveRules.DeepRate(90f), 2f * WindTuning.Extreme.GustTurn * WindModel.CarveFactor * 100f);
        }

        [Test]
        public void HousesRockAndTrees_TakeSomeOfIt()
        {
            Assert.AreEqual(1f, WindShelter.SectionShare(CourseSection.Mountain));
            Assert.AreEqual(1f, WindShelter.SectionShare(CourseSection.Moguls));
            foreach (CourseSection section in (CourseSection[])Enum.GetValues(typeof(CourseSection)))
                Assert.That(WindShelter.SectionShare(section), Is.InRange(0.6f, 1f), section.ToString());
            Assert.Less(WindShelter.SectionShare(CourseSection.Town), 1f);
            Assert.Less(WindShelter.SectionShare(CourseSection.Couloir), 1f);
            Assert.AreEqual(WindShelter.SectionShare(CourseSection.Town), WindShelter.SectionShare(CourseSection.Resort), "streets are streets");
            Assert.Less(WindShelter.SectionShare(CourseSection.LightShow), 1f);
            Assert.Less(WindShelter.SectionShare(CourseSection.Glacier), 1f, "a crevasse ends the run");

            // By degrees, over the border
            var shelter = new WindShelter();
            Assert.AreEqual(1f, shelter.StepSection(CourseSection.Mountain, WindRide.Dt));
            float last = 1f, seconds = 0f;
            while (last > 0.6f + 1e-4f && seconds < 10f)
            {
                float share = shelter.StepSection(CourseSection.Town, WindRide.Dt);
                Assert.Less(last - share, 0.01f);
                last = share;
                seconds += WindRide.Dt;
            }
            Assert.That(seconds, Is.InRange(0.5f, WindShelter.SectionEase));
            shelter.Reset();
            Assert.AreEqual(1f, shelter.Section);
        }
    }
}
