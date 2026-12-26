using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What the ski jump's board knows (SkiJumpLog), says (SkiJumpWords) and shows (SkiJumpFont, SkiJumpScreen).</summary>
    [TestFixture]
    public class SkiJumpBoardTests
    {
        private const float Dt = 1f / 60f;
        private static readonly SkiJumpPlace Place = SkiJumpLayout.At(42, 0, 0);

        private static LastTrick Air(int points, int serial = 1, string name = "360 Indy", int smooth = 0, LandingGrade grade = LandingGrade.Clean)
        {
            return new LastTrick { Serial = serial, Kind = LastTrickKind.Air, Name = name, Points = points, SmoothPoints = smooth, Grade = grade, Multiplier = 1f };
        }

        // Rides from before the edge to so many metres past it, in the air from the edge on
        private static void Fly(SkiJumpLog log, double metres, double across = 0)
        {
            for (double m = -20; m < 0; m += 0.5) log.Step(in Place, Place.X + across, Place.LipZ + m, true, Dt);
            for (double m = 0.2; m <= metres; m += 0.5) log.Step(in Place, Place.X + across, Place.LipZ + m, false, Dt);
        }

        // ---- The log ----------------------------------------------------------------------------------

        [Test]
        public void AJump_CountsItsMetres_ThenShowsItsPoints()
        {
            var log = new SkiJumpLog();
            Assert.AreEqual(SkiJumpState.Idle, log.State);
            Fly(log, 80);
            Assert.AreEqual(SkiJumpState.Flying, log.State);
            Assert.AreEqual(79, log.Metres, 1);
            Assert.AreEqual(log.Metres + " M", SkiJumpWords.Top(log));

            Assert.IsTrue(log.Land(Place.LipZ + 142.7, Air(24750, smooth: 500)));
            Assert.AreEqual(SkiJumpState.Landed, log.State);
            Assert.AreEqual(142, log.Metres);
            Assert.AreEqual("24,750", SkiJumpWords.Top(log));
            string line = SkiJumpWords.Line(log);
            StringAssert.StartsWith("360 INDY", line);
            StringAssert.Contains("24,750 POINTS", line);
            StringAssert.Contains("142 M", line);
            StringAssert.Contains("SMOOTH", line);
            StringAssert.Contains("NEW BEST OF THE RUN!", line);

            // It stays up while they ride on, whatever they do next
            Assert.IsFalse(log.Land(Place.LipZ + 200, Air(999999, 2)));
            for (double m = 143; m < 279; m += 0.5) log.Step(in Place, Place.X, Place.LipZ + m, true, Dt);
            log.Away();
            Assert.AreEqual("24,750", SkiJumpWords.Top(log));
        }

        [Test]
        public void TheBestOfTheRun_Stays_AndANewRunForgetsIt()
        {
            var log = new SkiJumpLog();
            Fly(log, 100);
            log.Land(Place.LipZ + 100, Air(9000));
            Fly(log, 60);
            log.Land(Place.LipZ + 60, Air(3000, 2));
            Assert.IsFalse(log.IsBest);
            Assert.AreEqual(9000, log.BestPoints);
            Assert.AreEqual(100, log.BestMetres);
            Assert.AreEqual(2, log.Jumps);
            StringAssert.Contains("BEST OF THE RUN 9,000", SkiJumpWords.Line(log));

            log.Reset();
            Assert.AreEqual(0, log.BestPoints);
            Assert.AreEqual(SkiJumpState.Idle, log.State);
            StringAssert.StartsWith("BIG AIR, BIG POINTS!", SkiJumpWords.Line(log));
        }

        [Test]
        public void ABail_ShowsNought_WithAKindWord_AndIsNoBest()
        {
            var log = new SkiJumpLog();
            for (int serial = 1; serial < 8; serial++)
            {
                Fly(log, 90);
                Assert.IsTrue(log.Land(Place.LipZ + 90.5, new LastTrick { Serial = serial, Kind = LastTrickKind.Bail, Grade = LandingGrade.Crash, Name = "720" }));
                Assert.AreEqual(SkiJumpState.Bailed, log.State);
                Assert.AreEqual("0", SkiJumpWords.Top(log));
                StringAssert.Contains("90 M", SkiJumpWords.Line(log));
                Assert.IsTrue(SkiJumpFont.CanWrite(SkiJumpWords.Line(log)));
            }
            Assert.AreEqual(0, log.BestMetres);
            Assert.AreEqual(0, log.Jumps);
        }

        [Test]
        public void OnlyAJumpOffTheTable_IsOne()
        {
            // The lane beside it, a landing before the edge, one with no jump at all
            var log = new SkiJumpLog();
            Fly(log, 60, 40);
            Assert.AreEqual(SkiJumpState.Idle, log.State);
            Assert.IsFalse(log.Land(Place.LipZ + 60, Air(5000)));

            for (double m = -30; m < -5; m += 0.5) log.Step(in Place, Place.X, Place.LipZ + m, false, Dt);
            Assert.IsFalse(log.Land(Place.LipZ - 5, Air(5000)));

            // A rail ridden on the way is no landing
            Fly(log, 30);
            Assert.IsFalse(log.Land(Place.LipZ + 30, new LastTrick { Kind = LastTrickKind.Grind, Points = 900 }));
            Assert.AreEqual(SkiJumpState.Flying, log.State);
        }

        [Test]
        public void AFlightThatEndsNowhere_IsForgotten()
        {
            // Carried off (a rescue, a new run), gone from the section, or on the snow without a word of a landing
            var log = new SkiJumpLog();
            Fly(log, 30);
            log.Step(in Place, Place.X, Place.LipZ - 300, true, Dt);
            Assert.AreEqual(SkiJumpState.Idle, log.State);

            Fly(log, 30);
            log.Away();
            Assert.AreEqual(SkiJumpState.Idle, log.State);

            Fly(log, 30);
            for (int i = 0; i < 60; i++) log.Step(in Place, Place.X, Place.LipZ + 31 + i * 0.1, true, Dt);
            Assert.AreEqual(SkiJumpState.Idle, log.State);

            // A jump over the edge that began on the snow above it is one all the same
            for (double m = -8; m < 5; m += 0.5) log.Step(in Place, Place.X, Place.LipZ + m, false, Dt);
            Assert.AreEqual(SkiJumpState.Flying, log.State);
        }

        [Test]
        public void Changes_TellsOfEveryNewThing_ButNotOfTheMetres()
        {
            var log = new SkiJumpLog();
            int before = log.Changes;
            Fly(log, 1);
            int flying = log.Changes;
            Assert.AreEqual(before + 1, flying);
            for (double m = 1; m < 50; m += 0.5) log.Step(in Place, Place.X, Place.LipZ + m, false, Dt);
            Assert.AreEqual(flying, log.Changes);
            log.Land(Place.LipZ + 50, Air(1000));
            Assert.AreEqual(flying + 1, log.Changes);
        }

        // ---- The words and the letters --------------------------------------------------------------------

        [Test]
        public void EveryTrickName_CanBeWritten_AndGoesIn()
        {
            // The spins and grabs as TrickDatabase names them (which this suite does not have)
            var names = new List<string> { "Air", "180", "1080", "Nose Grab", "Indy", "Melon", "Stalefish", "Ski Grab", "Seat Grab", "No Hands", "Flyer" };
            for (int flips = 1; flips <= 5; flips++)
            {
                foreach (int way in new[] { -1, 1 })
                {
                    names.Add(FlipRules.FlipName(flips, way));
                    names.Add(FlipRules.RodeoName(flips, way, 9));
                }
            }
            Assert.Greater(names.Count, 25);
            foreach (string name in names)
            {
                Assert.IsTrue(SkiJumpFont.CanWrite(name), name);
                var log = new SkiJumpLog();
                Fly(log, 150);
                log.Land(Place.LipZ + 150, Air(1234567, name: "1080 " + name + " Indy", smooth: 5, grade: LandingGrade.Stomp));
                string line = SkiJumpWords.Line(log);
                Assert.IsTrue(SkiJumpFont.CanWrite(line), line);
                Assert.LessOrEqual(SkiJumpFont.Width(line), SkiJumpScreen.MaxLine, line);
                StringAssert.Contains("POINTS", line);
            }
        }

        [Test]
        public void EveryLetter_IsSevenRows_AllAsWide()
        {
            Assert.IsTrue(SkiJumpFont.CanWrite("ABCDEFGHIJKLMNOPQRSTUVWXYZ 0123456789!?.,':-+/&*"));
            Assert.IsFalse(SkiJumpFont.CanWrite("\u2603"));
            for (char c = ' '; c < 'a'; c++)
            {
                if (!SkiJumpFont.Knows(c)) continue;
                int width = SkiJumpFont.Width(c);
                Assert.That(width, Is.InRange(1, 5), c.ToString());
                for (int row = 0; row < SkiJumpFont.Height; row++)
                {
                    for (int column = 0; column < width; column++) SkiJumpFont.IsLit(c, column, row);
                    Assert.Throws<IndexOutOfRangeException>(() => SkiJumpFont.IsLit(c, width, row), c + " row " + row + " is wider than the first");
                }
            }
            Assert.AreEqual(0, SkiJumpFont.Width(""));
            Assert.AreEqual(5 + 1 + 3, SkiJumpFont.Width("AI"));
        }

        [Test]
        public void TheTop_HoldsItsText_InTheLargestFiguresThatGoIn()
        {
            var lamps = new bool[SkiJumpScreen.Columns * SkiJumpScreen.TopRows];
            foreach (string text in new[] { "GO BIG!", "0", "7 M", "268 M", "24,750", "888,888", "1,234,567", "88,888,888" })
            {
                SkiJumpScreen.WriteTop(text, lamps);
                int lit = 0, wanted = 0, left = 0, right = 0;
                for (int row = 0; row < SkiJumpScreen.TopRows; row++)
                {
                    for (int c = 0; c < SkiJumpScreen.Columns; c++) if (lamps[row * SkiJumpScreen.Columns + c]) lit++;
                    if (lamps[row * SkiJumpScreen.Columns]) left++;
                    if (lamps[row * SkiJumpScreen.Columns + SkiJumpScreen.Columns - 1]) right++;
                }
                foreach (char c in text)
                {
                    for (int row = 0; row < SkiJumpFont.Height; row++) for (int k = 0; k < SkiJumpFont.Width(c); k++) if (SkiJumpFont.IsLit(c, k, row)) wanted++;
                }
                int size = lit / wanted;
                Assert.AreEqual(size * wanted, lit, "nothing is cut off: " + text);
                Assert.AreEqual(text.Length <= 6 ? 4 : text.Length <= 7 ? size : 2, size, text);
                Assert.AreEqual(0, left + right, "it does not touch the frame");
            }
        }

        [Test]
        public void TheLine_ClosesOnItself_AndRunsInWholeLamps()
        {
            var lamps = new bool[SkiJumpScreen.Loop * SkiJumpScreen.LineRows];
            foreach (string text in new[] { "FLY!", "BIG AIR, BIG POINTS! * TUCK IN, JUMP AT THE EDGE, SPIN AND GRAB!" })
            {
                SkiJumpScreen.WriteLine(text, lamps);
                // The longest dark stretch of the ring is no longer than two pauses, and there is one: words do not run into each other
                int longest = 0, dark = 0;
                for (int c = 0; c < 2 * SkiJumpScreen.Loop; c++)
                {
                    bool any = false;
                    for (int row = 0; row < SkiJumpScreen.LineRows; row++) any |= lamps[row * SkiJumpScreen.Loop + c % SkiJumpScreen.Loop];
                    dark = any ? 0 : dark + 1;
                    longest = Math.Max(longest, dark);
                }
                Assert.GreaterOrEqual(longest, SkiJumpScreen.Pause, text);
                Assert.Less(longest, SkiJumpScreen.Loop / 2, text);
            }
            float lamp = 1f / SkiJumpScreen.Loop;
            foreach (double t in new[] { 0, 0.3, 7.77, 12345.6 })
            {
                float shift = SkiJumpScreen.Shift(t);
                Assert.That(shift, Is.InRange(0f, 1f - lamp));
                Assert.AreEqual(Math.Round(shift / lamp), shift / lamp, 1e-3);
            }
            Assert.AreEqual(0f, SkiJumpScreen.Shift(0));
        }

        [Test]
        public void ThePicture_HasALampForEveryLamp_AndOnlyLitOnesShine([Values(2, 4)] int dots)
        {
            var lamps = new bool[6];        // three across, two down
            lamps[1] = true;                // the middle one above
            var bytes = new byte[6 * dots * dots * 4];
            SkiJumpScreen.Paint(lamps, 3, 2, dots, bytes);
            int bright = 0;
            for (int y = 0; y < 2 * dots; y++)
            {
                for (int x = 0; x < 3 * dots; x++)
                {
                    int at = (y * 3 * dots + x) * 4;
                    Assert.AreEqual(255, bytes[at + 3]);
                    if (bytes[at] < 100) continue;
                    bright++;
                    Assert.AreEqual(1, x / dots);
                    Assert.AreEqual(1, y / dots, "the upper row comes last in a texture");
                }
            }
            Assert.AreEqual(dots * dots, bright);
        }
    }
}
