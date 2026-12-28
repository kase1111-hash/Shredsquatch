using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The HUD's small moving parts: the last trick's row, the score's jump, the ride's own line and the unlock
    /// pop-up's timing.
    /// </summary>
    [TestFixture]
    public class HudLinesTests
    {
        private const float Dt = 1f / 60f;

        private static LastTrick Trick(LastTrickKind kind, int points, int smooth = 0)
        {
            return new LastTrick { Kind = kind, Points = points, SmoothPoints = smooth };
        }

        [Test]
        public void ATrick_ReplacesTheLast_AFallDimsIt_AndAHopLeavesItBe()
        {
            var line = new LastTrickLine();
            line.Reset();
            Assert.IsFalse(line.On(Trick(LastTrickKind.Bail, 0)), "nothing to dim yet");
            Assert.IsTrue(line.On(Trick(LastTrickKind.Air, 900, 100)));
            Assert.AreEqual(900, line.Points);
            Assert.IsTrue(line.Smooth);
            Assert.IsFalse(line.On(Trick(LastTrickKind.PlainAir, 60)), "a hop between two tricks");
            Assert.AreEqual(900, line.Points);
            Assert.IsTrue(line.On(Trick(LastTrickKind.Bail, 0)));
            Assert.IsTrue(line.Dimmed);
            Assert.AreEqual(900, line.Points, "it was still the last");
            Assert.IsTrue(line.On(Trick(LastTrickKind.Grind, 300)));
            Assert.IsFalse(line.Dimmed);
            Assert.IsFalse(line.Smooth);
            Assert.AreEqual(300, line.Points);
        }

        [Test]
        public void OnlyABestOfTheRun_GoesGold_AndNotTheFirst()
        {
            var line = new LastTrickLine();
            line.Reset();
            line.On(Trick(LastTrickKind.Air, 900));
            Assert.AreEqual(0f, line.Gold, "the first of a run beats nothing");
            line.On(Trick(LastTrickKind.Air, 800));
            Assert.AreEqual(0f, line.Gold);
            line.On(Trick(LastTrickKind.Air, 901));
            Assert.AreEqual(1f, line.Gold);
            float largest = 1f;
            for (float t = 0f; t < LastTrickLine.FlashSeconds + 0.1f; t += Dt)
            {
                line.Update(Dt);
                largest = Math.Max(largest, line.Scale);
            }
            Assert.AreEqual(0f, line.Gold);
            Assert.AreEqual(1f, line.Scale);
            Assert.Greater(largest, 1.05f);
            Assert.Less(largest, 1.15f, "small");
            Assert.IsFalse(line.Update(Dt), "and then it stands still");

            // A run that was cut off goes on with the best it had
            line.Reset(5000);
            line.On(Trick(LastTrickKind.Air, 4000));
            Assert.AreEqual(0f, line.Gold);
            line.On(Trick(LastTrickKind.Air, 5001));
            Assert.AreEqual(1f, line.Gold);
        }

        [TestCase(0, false, "-")]
        [TestCase(3094, false, "+3,094")]
        [TestCase(1234567, false, "+1,234,567")]
        [TestCase(99999, true, "+99,999")]
        [TestCase(123999, true, "+123K")]
        [TestCase(999999, true, "+999K")]
        [TestCase(1290000, true, "+1.2M")]
        public void ItsPoints_AreShorterOnAPhone(int points, bool narrow, string text)
        {
            Assert.AreEqual(text, LastTrickLine.Text(points, narrow));
        }

        [Test]
        public void TheScore_JumpsForPoints_NotForATrickleOrTheRunsStart()
        {
            var pulse = new ScorePulse();
            pulse.On(-1, 50000);
            Assert.IsFalse(pulse.Update(Dt), "a run that goes on has its score at once");
            pulse.On(100, 100 + ScorePulse.LeastGain - 1);
            Assert.IsFalse(pulse.Update(Dt));
            pulse.On(100, 100 + ScorePulse.LeastGain);
            float largest = 1f;
            int frames = 0;
            while (pulse.Update(Dt))
            {
                largest = Math.Max(largest, pulse.Scale);
                Assert.Less(++frames, 60);
            }
            Assert.AreEqual(1f, pulse.Scale);
            Assert.Greater(largest, 1.02f);
            Assert.Less(largest, 1.08f);
        }

        [Test]
        public void TwoNotesAtOnce_AreShownOneAfterTheOther_EachLongEnoughToRead()
        {
            var line = new RideNoteLine();
            Assert.IsFalse(line.Update(Dt));
            line.Add(new RideNote(RideNoteKind.GapCleared, "ROOFTOP GAP", 400));
            line.Add(new RideNote(RideNoteKind.MooseDodged, "MOOSE DODGED"));
            Assert.IsTrue(line.Update(Dt));
            Assert.AreEqual("ROOFTOP GAP  +400", RideNoteLine.Text(line.Current));

            float first = 0f;
            while (!line.Update(Dt)) first += Dt;
            Assert.AreEqual("MOOSE DODGED", RideNoteLine.Text(line.Current));
            Assert.That(first, Is.InRange(RideNoteLine.HurriedSeconds - 0.1f, RideNoteLine.HurriedSeconds + 0.1f));

            float second = 0f;
            while (!line.Update(Dt))
            {
                second += Dt;
                Assert.That(line.Alpha, Is.InRange(0f, 1f));
            }
            Assert.IsFalse(line.Visible);
            Assert.AreEqual(0f, line.Alpha);
            Assert.Greater(second, first);
        }

        // The longest name with the longest thing to land on
        [Test]
        public void AGapThatWasLandedOn_FitsItsLine()
        {
            foreach (string name in JumpGapLayout.AllNames())
            {
                foreach (JumpGapLandingKind kind in Enum.GetValues(typeof(JumpGapLandingKind)))
                {
                    var gap = new JumpGap { Name = name, Landing = new JumpGapLanding { Kind = kind } };
                    Assert.AreEqual(name, JumpGapRules.Line(in gap, false));
                    string line = JumpGapRules.Line(in gap, true);
                    Assert.AreEqual(kind != JumpGapLandingKind.None, line != name);
                    Assert.AreEqual(line.ToUpperInvariant(), line);
                    // Only what is built has something to land on
                    if (IsBuilt(name)) Assert.LessOrEqual(line.Length, RideNews.LongestText, line);
                }
            }
        }

        private static bool IsBuilt(string name)
        {
            foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Lake, CourseSection.Couloir, CourseSection.TreeLine })
            {
                for (int i = 0; i < JumpGapLayout.PerLane; i++) if (JumpGapLayout.NameOf(section, i) == name) return true;
            }
            return name == JumpGapLayout.NameOf(CourseSection.Cliffs, 0);
        }

        [Test]
        public void ACrowdOfNotes_IsNotShownLongAfterItsMoment_AndAnEmptyOneNever()
        {
            var line = new RideNoteLine();
            Assert.IsFalse(line.Add(new RideNote(RideNoteKind.AnimalSpotted, null)));
            int taken = 0;
            for (int i = 0; i < 10; i++) if (line.Add(new RideNote(RideNoteKind.AnimalSpotted, "ELK"))) taken++;
            Assert.AreEqual(RideNoteLine.MostWaiting, taken);
            line.Update(Dt);
            line.Clear();
            Assert.IsFalse(line.Visible);
            Assert.IsFalse(line.Update(Dt), "a new run has none of the last one's");
        }

        [Test]
        public void ALineOfTheHudsOwn_KeepsItsColour_InItsTurn()
        {
            var line = new RideNoteLine();
            Assert.IsFalse(line.Add(null, UiColors.Gold));
            Assert.IsTrue(line.Add("PAST JUNIPER!", UiColors.Gold));
            Assert.IsTrue(line.Add(new RideNote(RideNoteKind.MooseDodged, "MOOSE DODGED")));
            Assert.IsTrue(line.Add("BRAM GOES BY", UiColors.Ice));
            foreach ((string words, uint colour) in new[]
            {
                ("PAST JUNIPER!", UiColors.Gold), ("MOOSE DODGED", RideNoteLine.Colour(RideNoteKind.MooseDodged)), ("BRAM GOES BY", UiColors.Ice)
            })
            {
                int steps = 0;
                while (!line.Update(Dt)) Assert.Less(steps++, 1000);
                Assert.AreEqual(words, RideNoteLine.Text(line.Current));
                Assert.AreEqual(colour, line.CurrentColour);
            }
        }

        [Test]
        public void EveryKindOfNote_HasAColourThatShows()
        {
            foreach (RideNoteKind kind in Enum.GetValues(typeof(RideNoteKind))) Assert.AreEqual(0xFFu, RideNoteLine.Colour(kind) & 0xFF, kind.ToString());
        }

        [Test]
        public void AnUnlock_ComesIn_TurnsOverOnce_AndGoes_InAboutFiveSeconds()
        {
            var popup = new UnlockPopup();
            Assert.AreEqual(UnlockStep.None, popup.Update(Dt));
            popup.Add();
            var steps = new List<UnlockStep>();
            float seconds = 0f;
            int still = 0;
            for (int i = 0; i < 1200; i++)
            {
                float slide = popup.Slide, turn = popup.Turn, medal = popup.Medal;
                UnlockStep step = popup.Update(Dt);
                if (step != UnlockStep.None) steps.Add(step);
                if (step == UnlockStep.Turned)
                {
                    Assert.Less(popup.Turn, 0.2f, "the words change while it is edge on");
                    Assert.IsTrue(popup.ShowsNext);
                }
                if (!popup.Visible) break;
                seconds += Dt;
                Assert.That(popup.Slide, Is.InRange(0f, 1.06f));
                Assert.That(popup.Turn, Is.InRange(0f, 1f));
                Assert.That(popup.Medal, Is.InRange(1f, 1.2f));
                if (slide == popup.Slide && turn == popup.Turn && medal == popup.Medal) still++;
            }
            CollectionAssert.AreEqual(new[] { UnlockStep.Shown, UnlockStep.Turned, UnlockStep.Hidden }, steps);
            Assert.That(seconds, Is.InRange(4.5f, 6f));
            Assert.Greater(still * Dt, seconds * 0.75f, "it is there to be read, not watched");
            Assert.AreEqual(UnlockStep.None, popup.Update(Dt));
        }

        [Test]
        public void ThreeAtOnce_TurnFromOneToTheNext_AndOnlyTheLastNamesAGoal()
        {
            var popup = new UnlockPopup();
            for (int i = 0; i < 3; i++) popup.Add();
            var steps = new List<UnlockStep>();
            for (int i = 0; i < 2400; i++)
            {
                UnlockStep step = popup.Update(Dt);
                if (step != UnlockStep.None) steps.Add(step);
            }
            CollectionAssert.AreEqual(new[] { UnlockStep.Shown, UnlockStep.Shown, UnlockStep.Shown, UnlockStep.Turned, UnlockStep.Hidden }, steps);
        }

        [Test]
        public void OneThatComesWhileTheGoalIsUp_TurnsBackToItself()
        {
            var popup = new UnlockPopup();
            popup.Add();
            while (popup.Update(Dt) != UnlockStep.Turned) { }
            popup.Add();
            UnlockStep step;
            do step = popup.Update(Dt); while (step == UnlockStep.None);
            Assert.AreEqual(UnlockStep.Shown, step);
            Assert.IsFalse(popup.ShowsNext);
        }

        [Test]
        public void AClearedPopup_IsGone_WithWhatWaited()
        {
            var popup = new UnlockPopup();
            popup.Add();
            popup.Add();
            popup.Update(Dt);
            popup.Clear();
            Assert.IsFalse(popup.Visible);
            Assert.AreEqual(UnlockStep.None, popup.Update(Dt));
        }

        [Test]
        public void ThePopupsMove_IsTheSame_AtTenFramesASecond()
        {
            var popup = new UnlockPopup();
            popup.Add();
            var steps = new List<UnlockStep>();
            for (int i = 0; i < 100; i++)
            {
                UnlockStep step = popup.Update(0.1f);
                if (step != UnlockStep.None) steps.Add(step);
            }
            CollectionAssert.AreEqual(new[] { UnlockStep.Shown, UnlockStep.Turned, UnlockStep.Hidden }, steps);
        }

        [Test]
        public void TheChasesTicks_AreWhereItTurnsAmberAndRed_OnEveryDifficulty()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                ChaseGaps gaps = ChaseGaps.For(difficulty);
                float warn = gaps.FillOf(gaps.Warn), danger = gaps.FillOf(gaps.Danger);
                Assert.That(warn, Is.InRange(0.2f, 0.6f), difficulty.ToString());
                Assert.That(danger, Is.InRange(warn + 0.1f, 0.9f), difficulty.ToString());
            }
        }

        [Test]
        public void TheChasesHead_StaysInItsPanel_FromOneEndOfTheBarToTheOther()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in new[] { false, true })
            foreach (float along in new[] { 0f, 1f })
            {
                UiScreen hud = HudLayout.Build(format, phone);
                UiNode head = hud.Find(HudLayout.ChaseHead);
                head.AnchorMinX = head.AnchorMaxX = along;
                Dictionary<string, UiRect> at = UiLayoutSolver.Solve(hud, format == UiFormat.Wide ? 1920f : 979f, format == UiFormat.Wide ? 1080f : 1700f);
                string where = format + (phone ? " phone " : " ") + along;
                Assert.IsTrue(at[HudLayout.ChaseHead].Inside(at[HudLayout.ChasePanel]), where);
                Assert.AreEqual(at[HudLayout.ChaseBar].Y + at[HudLayout.ChaseBar].H * 0.5f,
                    at[HudLayout.ChaseHead].Y + at[HudLayout.ChaseHead].H * 0.5f, 0.6f, where + ": on the bar's middle");
                Assert.AreEqual(at[HudLayout.ChaseBar].X, at[HudLayout.ChaseRun].X, 0.01f, where);
                Assert.AreEqual(at[HudLayout.ChaseBar].W, at[HudLayout.ChaseRun].W, 0.01f, where);
            }
        }
    }
}
