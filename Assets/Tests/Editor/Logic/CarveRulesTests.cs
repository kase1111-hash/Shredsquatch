using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Carving (CarveRules): with no bumper and no long hard turn the board steers exactly as it
    /// always has. A bumper held keeps a deep carve that holds its arc with the stick let go, and
    /// letting go of it ends the carve with a short run-out and the board quickly up off its edge; a
    /// tap is a small flick. The stick pushed in tightens the arc, a counter-steer held 0.15 s gets
    /// out with the bumper still down, the other bumper changes edge at once, and braking, a slow
    /// board, the ice or a long air let go at once; held on the heading limit it lets go by itself. A second of hard steer one way
    /// stores a pull of about 20 degrees that the board keeps turning by once the stick eases. On
    /// bare ice none of it happens: the steering is the old steering, bit for bit.
    /// </summary>
    [TestFixture]
    public class CarveRulesTests
    {
        private const float Turn = 100f;      // SnowboardPhysics._turnSpeed
        private const float Limit = 80f;      // SnowboardPhysics._maxHeadingAngle
        private const float Frame = 1f / 60f;

        /// <summary>A board held at a speed on snow of a grip, its heading kept within the limit as KeepHeadingDownhill does.</summary>
        private sealed class Board
        {
            public CarveState State;
            public float Heading;
            public float Kmh = 80f;
            public float Grip = 1f;
            public CarveStep Last;

            /// <summary>The bumper held: a press holds its own, until Hold is set again.</summary>
            public int Hold;
            /// <summary>The board's lean, eased as SnowboardPhysics eases it.</summary>
            public float Lean;

            public void Ride(float steer, int press = 0, bool braking = false, float dt = Frame)
            {
                if (press != 0) Hold = press;
                Heading = Math.Clamp(Heading, -Limit, Limit);
                var input = new CarveInput
                {
                    Steer = steer, Press = press, Hold = Hold, Braking = braking, SpeedKmh = Kmh, Grip = Grip,
                    Heading = Heading, MaxHeading = Limit, TurnSpeed = Turn, Dt = dt,
                };
                Last = CarveRules.Step(ref State, input);
                Heading += Last.Yaw;
                Lean += (Last.TargetLean - Lean) * Math.Min(1f, dt * Last.LeanRate);
            }

            public void For(float seconds, float steer, float dt = Frame)
            {
                int frames = (int)MathF.Round(seconds / dt);
                for (int i = 0; i < frames; i++) Ride(steer, 0, false, dt);
            }
        }

        // SnowboardPhysics.HandleCarving's turn and lean before this batch, line for line
        private static float OldYaw(float steer, float grip, float dt) => steer * IceGrip.Turn(Turn, grip) * dt;
        private static float OldLean(float steer) => steer * Constants.Carving.CarveMaxAngle;

        [Test]
        public void NoBumperAndNoLongTurn_SteersExactlyAsBefore()
        {
            var b = new Board { Heading = 0f };
            var random = new Random(3);
            for (int i = 0; i < 600; i++)
            {
                // Never hard for long enough to store a pull: hard steer at most 0.35 s at a time
                float steer = (i / 20) % 2 == 0 ? (float)(random.NextDouble() * 2.0 - 1.0) : ((i / 20) % 4 == 1 ? 1f : -1f);
                b.Ride(steer);
                Assert.AreEqual(OldYaw(steer, 1f, Frame), b.Last.Yaw, 0f, $"frame {i}: the turn");
                Assert.AreEqual(OldLean(steer), b.Last.TargetLean, 0f, $"frame {i}: the lean");
                Assert.AreEqual(0f, b.Last.Scrub, 0f, "no speed cost");
                Assert.AreEqual(5f, b.Last.LeanRate, 0f, "the lean eases as it always has");
            }
        }

        [Test]
        public void BareIce_IsTheOldSteering_BitForBit_WhateverIsPressed()
        {
            var b = new Board { Grip = IceGrip.BareIceGrip, Heading = -20f };
            var random = new Random(11);
            float steer = 0f;
            for (int i = 0; i < 4000; i++)
            {
                if (random.NextDouble() < 0.05) steer = (float)(random.NextDouble() * 2.0 - 1.0);
                if (random.NextDouble() < 0.02) steer = random.NextDouble() < 0.5 ? 1f : -1f;
                int press = random.NextDouble() < 0.03 ? (random.NextDouble() < 0.5 ? 1 : -1) : 0;
                float dt = (float)(1.0 / (20 + random.Next(130)));
                b.Kmh = 30f + (float)random.NextDouble() * 100f;
                b.Ride(steer, press, random.NextDouble() < 0.02, dt);
                Assert.AreEqual(OldYaw(steer, IceGrip.BareIceGrip, dt), b.Last.Yaw, 0f, $"frame {i}: the turn");
                Assert.AreEqual(OldLean(steer), b.Last.TargetLean, 0f, $"frame {i}: the lean");
                Assert.AreEqual(0f, b.Last.Scrub, 0f);
                Assert.AreEqual(5f, b.Last.LeanRate, 0f, "nor any quicker lean");
                Assert.AreEqual(0, b.State.Side, "no deep carve on bare ice");
                Assert.AreEqual(0f, b.State.Pull, 0f, "no pull on bare ice");
            }
        }

        [Test]
        public void ABumperHeld_KeepsADeepCarve_ThatHoldsItsArc_WithTheStickLetGo()
        {
            var b = new Board { Heading = -60f, Kmh = 80f };
            b.Ride(0f, 1);
            Assert.AreEqual(1, b.State.Side, "a right press carves right");
            b.For(CarveRules.DepthIn, 0f);
            Assert.AreEqual(1f, b.State.Depth, 1e-4f, "fully set on the edge within DepthIn");

            float before = b.Heading;
            b.For(0.5f, 0f);
            float rate = (b.Heading - before) / 0.5f;
            Assert.AreEqual(CarveRules.DeepRate(80f), rate, 0.5f, "the arc turns on its own at the deep rate");
            float radius = 80f / 3.6f / (rate * MathF.PI / 180f);
            Assert.AreEqual(CarveRules.DeepRadius, radius, 0.3f, "about 12 m at 80 km/h");
            Assert.AreEqual(CarveRules.DeepLean(80f), b.Last.TargetLean, 1e-3f, "leaning deeper than a plain carve");
            Assert.Greater(b.Last.TargetLean, Constants.Carving.EdgeCatchAngle);
            Assert.IsTrue(CarveRules.HoldsEdge(b.State, b.Last.TargetLean), "no edge catch while carving deep");
            Assert.AreEqual(CarveRules.Scrub, b.Last.Scrub, 1e-6f, "a small speed cost");
        }

        [Test]
        public void LettingGo_EndsTheCarve_WithAShortRunOut_AndTheBoardQuicklyUpOffItsEdge()
        {
            foreach (float kmh in new[] { 40f, 70f, 100f })
            {
                var b = new Board { Heading = -60f, Kmh = kmh };
                b.Ride(0f, 1);
                b.For(0.5f, 0f);
                Assert.AreEqual(1, b.State.Side, "held");
                Assert.Greater(b.Lean, 35f, "well over on its edge");

                b.Hold = 0;
                float at = b.Heading;
                b.Ride(0f);
                Assert.AreEqual(0, b.State.Side, "it lets go in the very frame the bumper does");
                Assert.AreEqual(CarveEnd.Released, b.State.LastEnd);

                b.For(CarveRules.Linger + Frame, 0f);
                Assert.AreEqual(0f, b.State.Depth, 0f, "run out within Linger");
                Assert.AreEqual(0f, b.Last.Yaw, 0f, "going straight");
                Assert.Less(b.Heading - at, 8f, $"it turns only a few degrees more, at {kmh} km/h");
                b.For(0.12f, 0f);
                Assert.Less(b.Lean, 10f, "and is nearly flat again within 0.3 s");

                b.For(0.5f, 0f);
                Assert.AreEqual(5f, b.Last.LeanRate, 0f, "after that the lean eases as it always has");
            }
        }

        [Test]
        public void ATap_IsASmallFlick_TheSameAtAnyFrameRate()
        {
            float Turned(float fps, int framesDown)
            {
                float dt = 1f / fps;
                var b = new Board { Heading = -20f, Kmh = 70f };
                b.Ride(0f, 1, false, dt);
                for (int i = 1; i < framesDown; i++) b.Ride(0f, 0, false, dt);
                b.Hold = 0;
                b.For(1f, 0f, dt);
                Assert.AreEqual(0, b.State.Side);
                Assert.AreEqual(CarveEnd.Released, b.State.LastEnd);
                return b.Heading + 20f;
            }

            float usual = Turned(60f, 3);
            Assert.That(usual, Is.InRange(5f, 15f), "a small flick");
            Assert.AreEqual(usual, Turned(60f, 1), 0.01f, "however short the tap");
            Assert.AreEqual(usual, Turned(30f, 1), 3f, "on a slow machine");
            Assert.AreEqual(usual, Turned(144f, 7), 3f, "on a fast one");
        }

        [Test]
        public void OnceTheCarveHasEnded_ABumperStillHeldDoesNotStartAnother()
        {
            var b = new Board { Heading = -60f, Kmh = 80f };
            b.Ride(0f, 1);
            b.For(0.2f, 0f);
            b.For(CarveRules.ExitHold + 2f * Frame, -1f);
            Assert.AreEqual(CarveEnd.CounterSteer, b.State.LastEnd, "steered out of, the bumper still down");
            b.For(1f, 0f);
            Assert.AreEqual(0, b.State.Side, "it takes a fresh press");
            b.Ride(0f, 1);
            Assert.AreEqual(1, b.State.Side);
        }

        [Test]
        public void ABumperLetGoOnAHop_EndsTheCarveAsTheBoardComesDown()
        {
            var b = new Board { Heading = -40f };
            b.Ride(0f, 1);
            b.For(0.3f, 0f);
            CarveRules.InTheAir(ref b.State, 0.1f);
            b.Hold = 0;
            Assert.AreEqual(1, b.State.Side, "held over the hop");
            b.Ride(0f);
            Assert.AreEqual(CarveEnd.Released, b.State.LastEnd);
        }

        [Test]
        public void DeepRate_IsTwelveMetres_WithinItsLimits()
        {
            Assert.AreEqual(CarveRules.DeepMinRate, CarveRules.DeepRate(30f), 1e-4f);
            Assert.AreEqual(CarveRules.DeepMaxRate, CarveRules.DeepRate(130f), 1e-4f);
            for (float kmh = 55f; kmh <= 98f; kmh += 1f)
            {
                float r = kmh / 3.6f / (CarveRules.DeepRate(kmh) * MathF.PI / 180f);
                Assert.AreEqual(CarveRules.DeepRadius, r, 0.05f, $"{kmh} km/h");
            }
            Assert.AreEqual(CarveRules.DeepLeanMin, CarveRules.DeepLean(20f), 1e-4f);
            Assert.AreEqual(CarveRules.DeepLeanMax, CarveRules.DeepLean(120f), 1e-4f);
        }

        [Test]
        public void TheStickIntoTheCarve_TightensIt_AwayDoesNotWidenIt()
        {
            float Rate(float steer)
            {
                var b = new Board { Heading = -70f, Kmh = 80f };
                b.Ride(0f, 1);
                b.For(0.2f, 0f);
                float before = b.Heading;
                b.For(0.2f, steer);
                return (b.Heading - before) / 0.2f;
            }

            float free = Rate(0f);
            Assert.AreEqual(free + CarveRules.DeepTrim, Rate(1f), 0.5f, "fully in: DeepTrim more");
            Assert.AreEqual(free + 0.5f * CarveRules.DeepTrim, Rate(0.5f), 0.5f);
            Assert.AreEqual(free, Rate(-0.4f), 0.01f, "a little the other way neither widens it nor gets out");
        }

        [Test]
        public void ACounterSteer_GetsOut_OnlyWhenHeldForExitHold_ThenTheArcRunsOut()
        {
            var b = new Board { Heading = -70f, Kmh = 80f };
            b.Ride(0f, 1);
            b.For(0.2f, 0f);

            b.For(CarveRules.ExitHold - 3f * Frame, -1f);
            b.For(0.1f, 0f);
            Assert.AreEqual(1, b.State.Side, "a short counter-steer does not get out");

            b.Heading = -70f;
            b.For(CarveRules.ExitHold - 2 * Frame, -1f);
            Assert.AreEqual(1, b.State.Side, "still carving while the counter-steer is held");
            b.For(4 * Frame, -1f);
            Assert.AreEqual(0, b.State.Side, "held long enough, it lets go");
            Assert.AreEqual(CarveEnd.CounterSteer, b.State.LastEnd);
            Assert.Greater(b.State.Linger, 0f, "and the arc runs out");
            Assert.Greater(b.Last.Yaw, 0f, "still turning right just after");

            b.For(CarveRules.Linger + 2 * Frame, -1f);
            Assert.AreEqual(0f, b.State.Depth, 0f, "run out within Linger");
            Assert.AreEqual(OldYaw(-1f, 1f, Frame), b.Last.Yaw, 1e-6f, "then the plain steer");
        }

        [Test]
        public void TheOtherBumper_ChangesEdgeAtOnce()
        {
            var b = new Board { Heading = -30f, Kmh = 80f };
            b.Ride(0f, 1);
            b.For(0.3f, 0f);
            b.Ride(0f, -1);
            Assert.AreEqual(-1, b.State.Side);
            Assert.AreEqual(1f, b.State.Depth, 1e-4f, "no run-out: straight onto the other edge");
            Assert.AreEqual(-CarveRules.DeepRate(80f) * Frame, b.Last.Yaw, 1e-4f, "turning left at once");
            b.Ride(0f, -1);
            Assert.AreEqual(-1, b.State.Side, "the same bumper again changes nothing");
        }

        [Test]
        public void Braking_Slowing_OrTheIce_LetGoAtOnce()
        {
            Board Carving(float kmh = 80f)
            {
                var b = new Board { Heading = -60f, Kmh = kmh };
                b.Ride(0f, -1);
                b.For(0.2f, 0f);
                return b;
            }

            Board braked = Carving();
            braked.Ride(0f, 0, braking: true);
            Assert.AreEqual(0, braked.State.Side);
            Assert.AreEqual(0f, braked.State.Linger, 0f, "no run-out");
            Assert.AreEqual(CarveEnd.Brake, braked.State.LastEnd);
            Assert.AreEqual(CarveRules.SettleLeanRate, braked.Last.LeanRate, 0f, "and the board comes up quickly");

            Board slow = Carving();
            slow.Kmh = CarveRules.EndKmh - 0.1f;
            slow.Ride(0f);
            Assert.AreEqual(CarveEnd.Slow, slow.State.LastEnd);

            Board icy = Carving();
            icy.Grip = 1f - CarveRules.IceCutoff * (1f - IceGrip.BareIceGrip) - 0.01f;
            icy.Ride(0f);
            Assert.AreEqual(CarveEnd.Ice, icy.State.LastEnd);
            Assert.AreEqual(0, icy.State.Side);
        }

        [Test]
        public void APress_DoesNotLatch_SlowOnIceOrBraking()
        {
            var slow = new Board { Kmh = CarveRules.StartKmh - 0.5f };
            slow.Ride(0f, 1);
            Assert.AreEqual(0, slow.State.Side, "too slow");

            var icy = new Board { Grip = 1f - 0.6f * (1f - IceGrip.BareIceGrip) };
            icy.Ride(0f, 1);
            Assert.AreEqual(0, icy.State.Side, "too icy");

            var braking = new Board();
            braking.Ride(0f, 1, braking: true);
            Assert.AreEqual(0, braking.State.Side, "braking");
        }

        [Test]
        public void HeldOnTheHeadingLimit_ItLetsGoByItself()
        {
            var b = new Board { Heading = 70f, Kmh = 80f };
            b.Ride(0f, 1);
            b.For(0.3f, 0f);
            Assert.AreEqual(1, b.State.Side, "on the limit and still carving");
            b.For(CarveRules.PinnedRelease, 0f);
            Assert.AreEqual(0, b.State.Side);
            Assert.AreEqual(CarveEnd.Pinned, b.State.LastEnd);
            Assert.AreEqual(0f, b.State.Pull, 0f, "the deep carve leaves no pull behind");
        }

        [Test]
        public void ALongAir_LetsGo_AShortHopDoesNot()
        {
            var b = new Board { Heading = -40f };
            b.Ride(0f, 1);
            CarveRules.InTheAir(ref b.State, CarveRules.AirKeep - 0.05f);
            Assert.AreEqual(1, b.State.Side, "a mogul hop keeps the carve");
            CarveRules.InTheAir(ref b.State, CarveRules.AirKeep);
            Assert.AreEqual(0, b.State.Side);
            Assert.AreEqual(CarveEnd.Air, b.State.LastEnd);
        }

        [Test]
        public void OnlyAFreshPress_Latches()
        {
            // The caller passes a press only on the frame the bumper goes down: held on (as through a landing) it does nothing more
            var b = new Board();
            b.Ride(0f, 1);
            CarveRules.Release(ref b.State, CarveEnd.Air, true);
            Assert.AreEqual(1, b.Hold, "still held");
            for (int i = 0; i < 30; i++) b.Ride(0f, 0);
            Assert.AreEqual(0, b.State.Side, "no press, no carve");
        }

        [Test]
        public void ThePull_StoresAboutTwentyDegrees_AfterASecondOfHardSteer()
        {
            // From the far left, so the heading limit never stops the turn
            float Extra(float hold, float steer = 1f)
            {
                var b = new Board { Heading = -80f, Kmh = 70f };
                b.For(hold, steer);
                float at = b.Heading;
                b.For(5f, 0f);
                return b.Heading - at;
            }

            Assert.AreEqual(0f, Extra(0.3f), 1e-4f, "a quick turn stores nothing");
            Assert.AreEqual(0.5f * CarveRules.PullSpan, Extra(0.7f), 0.6f, "half way at 0.7 s");
            Assert.AreEqual(CarveRules.PullSpan, Extra(1.0f), 0.1f, "all of it at 1 s");
            Assert.AreEqual(CarveRules.PullSpan, Extra(1.5f, CarveRules.PullHard), 0.1f, "and no more after, at the least hard steer");

            var first = new Board { Heading = -75f, Kmh = 70f };
            first.For(1f, 1f);
            float before = first.Heading;
            first.Ride(0f);
            Assert.AreEqual(CarveRules.PullRate, (first.Heading - before) / Frame, 0.5f, "let go, it turns on at about 25 degrees a second");
            Assert.AreEqual(CarveRules.PullLean, first.Last.TargetLean, 0.2f, "still a little on its edge");
        }

        [Test]
        public void ThePull_IsClearedByACounterSteer_AndNeverFightsIt()
        {
            var b = new Board { Heading = -75f, Kmh = 70f };
            b.For(1f, 1f);
            float before = b.Heading;
            b.For(0.25f, -0.5f);
            Assert.AreEqual(0f, b.State.Pull, 0f, "cleared in a quarter second");
            Assert.AreEqual(OldYaw(-0.5f, 1f, 0.25f), b.Heading - before, 0.01f, "the counter-steer turns as it always did");
        }

        [Test]
        public void ThePull_EasedStick_TurnsMoreThanThePlainSteer_ButNeverPastFullLock()
        {
            for (float steer = 0f; steer < CarveRules.PullHard; steer += 0.05f)
            {
                var b = new Board { Heading = -75f, Kmh = 70f };
                b.For(1f, 1f);
                b.Ride(steer);
                Assert.GreaterOrEqual(b.Last.Yaw, OldYaw(steer, 1f, Frame), $"steer {steer}");
                Assert.Less(b.Last.Yaw, OldYaw(1f, 1f, Frame), $"steer {steer}");
                Assert.Less(Math.Abs(b.Last.TargetLean), Constants.Carving.EdgeCatchAngle, "never to an edge catch");
            }
        }

        [Test]
        public void ThePull_IsScaledByTheIce()
        {
            float Extra(float slip)
            {
                float grip = 1f - slip * (1f - IceGrip.BareIceGrip);
                var b = new Board { Heading = -75f, Kmh = 70f, Grip = grip };
                b.For(1f, 1f);
                float at = b.Heading;
                b.For(5f, 0f);
                return b.Heading - at;
            }

            Assert.AreEqual(CarveRules.PullSpan, Extra(0f), 0.1f);
            Assert.AreEqual(CarveRules.PullSpan * 0.5f, Extra(0.5f), 0.2f, "half on half-ice");
            Assert.AreEqual(0f, Extra(1f), 0f, "none on bare ice");
        }

        [Test]
        public void TheDeepCarve_IsScaledByTheIce_BelowTheCutoff()
        {
            float slip = 0.3f;
            float grip = 1f - slip * (1f - IceGrip.BareIceGrip);
            var b = new Board { Heading = -60f, Kmh = 80f, Grip = grip };
            b.Ride(0f, 1);
            b.For(0.2f, 0f);
            Assert.AreEqual(1, b.State.Side);
            Assert.AreEqual(1f - slip, CarveRules.Share(b.State, grip), 1e-4f);
            Assert.AreEqual((1f - slip) * CarveRules.DeepRate(80f) * Frame, b.Last.Yaw, 1e-4f, "the edge's share of the arc");
            Assert.AreEqual((1f - slip) * CarveRules.Scrub, b.Last.Scrub, 1e-6f);
        }

        [Test]
        public void LeftAndRight_AreMirrorImages()
        {
            var right = new Board { Heading = -50f };
            var left = new Board { Heading = 50f };
            var random = new Random(5);
            for (int i = 0; i < 400; i++)
            {
                float steer = (float)(random.NextDouble() * 2.0 - 1.0);
                if (i % 50 < 30) steer = i % 100 < 50 ? 1f : 0f;
                int press = i == 0 || i == 200 ? 1 : (i == 300 ? -1 : 0);
                if (i == 90 || i == 350) right.Hold = left.Hold = 0;
                right.Ride(steer, press);
                left.Ride(-steer, -press);
                Assert.AreEqual(-right.Heading, left.Heading, 1e-3f, $"frame {i}");
                Assert.AreEqual(-right.Last.TargetLean, left.Last.TargetLean, 1e-3f, $"frame {i}");
            }
        }

        [TestCase(30f)]
        [TestCase(60f)]
        [TestCase(144f)]
        public void TheFrameRate_ChangesLittle(float fps)
        {
            float dt = 1f / fps;
            var b = new Board { Heading = -60f, Kmh = 80f };
            b.Ride(0f, 1, false, dt);
            b.For(1f - dt, 0f, dt);
            Assert.AreEqual(39.0f, b.Heading, 1.0f, "a second of deep carve from -60 at 80 km/h ends near +39");

            var exit = new Board { Heading = -70f, Kmh = 80f };
            exit.Ride(0f, 1, false, dt);
            int frames = 0;
            while (exit.State.Side != 0 && frames < 1000) { exit.Ride(-1f, 0, false, dt); frames++; }
            Assert.AreEqual(CarveRules.ExitHold, frames * dt, dt + 1e-4f, "the counter-steer gets out after ExitHold");

            var pull = new Board { Heading = -75f, Kmh = 70f };
            pull.For(1f, 1f, dt);
            float at = pull.Heading;
            pull.For(5f, 0f, dt);
            Assert.AreEqual(CarveRules.PullSpan, pull.Heading - at, 0.15f, "the pull gives the same turn at any frame rate");
        }

        [Test]
        public void HoldsEdge_UntilTheDeepLeanHasDrainedBack()
        {
            var s = new CarveState();
            Assert.IsFalse(CarveRules.HoldsEdge(s, 44f), "a plain carve at its deepest");
            Assert.IsTrue(CarveRules.HoldsEdge(s, 50f), "a deep lean draining away after a carve let go");
            s.Side = -1;
            Assert.IsTrue(CarveRules.HoldsEdge(s, 0f));
        }
    }
}
