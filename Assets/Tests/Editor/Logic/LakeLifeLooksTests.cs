using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Npc;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How the skaters, the players and the rink look, sound and talk: the palette's colours alone and within their
    /// triangles, two teams nobody mixes up, a rink with its goals where the game has them, short kind lines,
    /// and their sounds.
    /// </summary>
    [TestFixture]
    public class LakeLifeLooksTests
    {
        private static readonly LakeCast[] Casts = (LakeCast[])Enum.GetValues(typeof(LakeCast));
        private static readonly LakeMoment[] Moments = (LakeMoment[])Enum.GetValues(typeof(LakeMoment));

        [Test]
        public void EveryShape_IsOneMeshOfThePalettesColours_AndWorn()
        {
            string[] tones = Enum.GetNames(typeof(PersonTone));
            Assert.AreEqual(Enum.GetValues(typeof(RinkShape)).Length, RinkLooks.ShapeCount);
            Assert.LessOrEqual(RinkLooks.Count, 32, "a row each on the palette");
            for (int s = 0; s < RinkLooks.ShapeCount; s++)
            {
                var shape = (RinkShape)s;
                ArtModel[] body = NpcArt.BuildSkater(shape);
                Assert.AreEqual(NpcRig.BoneCount, body.Length);
                Assert.That(body.Sum(b => b.TriangleCount), Is.InRange(800, 1500), shape.ToString());
                foreach (ArtPart part in body.SelectMany(b => b.Parts)) Assert.Contains(part.Name, tones, shape + ": no column for it");
                bool plays = shape == RinkShape.Centre || shape == RinkShape.LeftWing || shape == RinkShape.RightWing || shape == RinkShape.Goalie;
                Assert.AreEqual(plays, body[(int)NpcBone.PoleR].TriangleCount > 0, shape + ": a stick");
                Assert.AreEqual(shape == RinkShape.Learner, body[(int)NpcBone.Board].TriangleCount > 0, shape + ": the penguin");
                Assert.That(Enumerable.Range(0, RinkLooks.Count).Any(l => RinkLooks.Get(l).Shape == shape), shape + " is worn by nobody");
            }
        }

        [Test]
        public void TwoTeams_RedAndBlue_FromHelmetToSocks()
        {
            for (int slot = 0; slot < 4; slot++)
            {
                bool keeper = slot == 3;
                RinkLooks.Look red = RinkLooks.Get(RinkLooks.OfPlayer(0, slot, keeper)), blue = RinkLooks.Get(RinkLooks.OfPlayer(1, slot, keeper));
                Assert.AreEqual(red.Shape, blue.Shape);
                Assert.AreEqual(keeper, red.Shape == RinkShape.Goalie);
                ArtColor r = red.Tone(PersonTone.Top), b = blue.Tone(PersonTone.Top);
                Assert.Greater(r.R, r.B + 0.3f, "red");
                Assert.Greater(b.B, b.R + 0.3f, "blue");
            }
        }

        [Test]
        public void EachRole_HasItsLook_AndNobodyInARowIsDressedAlike()
        {
            foreach (SkaterRole role in (SkaterRole[])Enum.GetValues(typeof(SkaterRole)))
            {
                for (int seed = 0; seed < 1024; seed += 13)
                {
                    int look = RinkLooks.OfSkater(role, 1, seed);
                    Assert.That(look, Is.InRange(0, RinkLooks.Count - 1));
                    RinkLooks.Look l = RinkLooks.Get(look);
                    bool small = new Skater { Role = role }.IsSmall;
                    Assert.AreEqual(small, l.Size < 0.85f, role + " " + look);
                    Assert.That(l.Voice, Is.InRange(0, 7));
                }
            }
            for (int seed = 0; seed < 1024; seed += 7)
            {
                var row = new HashSet<int>();
                for (int i = 1; i <= 4; i++) Assert.IsTrue(row.Add(RinkLooks.OfSkater(SkaterRole.Pupil, i, seed)));
                Assert.AreNotEqual(RinkLooks.OfSkater(SkaterRole.Parent, 0, seed), RinkLooks.OfSkater(SkaterRole.Parent, 2, seed));
            }
            Assert.AreEqual(RinkLooks.Get(0).Shape, RinkLooks.Get(999).Shape, "an unknown look is somebody");
        }

        [Test]
        public void TheRink_IsFourDraws_WithItsGoalsAndHeapsWhereTheGameHasThem()
        {
            ArtModel rink = RinkArt.Rink();
            Assert.LessOrEqual(rink.Parts.Count, 4);
            Assert.That(rink.TriangleCount, Is.InRange(400, 1600));
            Assert.IsTrue(rink.Bounds(out Vec3 min, out Vec3 max));
            Assert.That(max.X, Is.InRange(HockeyRules.HalfWidth - 0.5f, HockeyRules.HalfWidth + 1.2f));
            Assert.That(max.Z, Is.InRange(HockeyRules.HalfLength - 0.5f, HockeyRules.HalfLength + 1f));
            Assert.AreEqual(HockeyRules.GoalHeight, max.Y, 0.12f, "nothing stands higher than the goals");
            Assert.Greater(min.Y, -0.6f);

            // Both goals: red posts at the line, a mouth's width apart
            ArtPart red = rink.Parts.First(p => p.Name == "Red");
            foreach (float end in new[] { -1f, 1f })
            {
                Vec3[] high = red.Vertices.Where(v => v.Y > 0.6f && v.Z * end > 0f).ToArray();
                Assert.Greater(high.Length, 0, "a goal at each end");
                Assert.AreEqual(HockeyRules.GoalHalfWidth, high.Max(v => v.X), 0.12f);
                Assert.AreEqual(HockeyRules.GoalLine, high.Min(v => v.Z * end), 0.12f);
            }

            // The lines are drawn on the ice, not in it
            Assert.Greater(rink.Parts.First(p => p.Name == "Blue").Vertices.Min(v => v.Y), 0.005f);
            // The heaps leave the ends open in the middle
            foreach (ArtPart part in rink.Parts.Where(p => p.Name == "Snow"))
            {
                foreach (Vec3 v in part.Vertices)
                {
                    if (v.Y > 0.15f) Assert.IsFalse(Math.Abs(v.X) < RinkArt.GapHalf - 0.5f, "a heap in the gateway");
                }
            }
        }

        [Test]
        public void ThePuckAndTheBoard_AreReadable()
        {
            Assert.IsTrue(RinkArt.Puck().Bounds(out Vec3 min, out Vec3 max));
            Assert.That(max.X - min.X, Is.InRange(HockeyRules.PuckRadius * 1.8f, HockeyRules.PuckRadius * 5f), "larger than a real one, or nobody sees it");
            Assert.IsTrue(RinkArt.Streak().Bounds(out min, out max));
            Assert.AreEqual(1f, max.Z - min.Z, 0.05f, "a metre of it, to be drawn out");
            Assert.LessOrEqual(max.Z, 0.2f, "behind the puck");

            ArtModel board = RinkArt.Scoreboard();
            Assert.LessOrEqual(board.Parts.Count, 4);
            Assert.LessOrEqual(board.TriangleCount, 400);
            var counts = new HashSet<string>();
            for (int n = 0; n < 10; n++)
            {
                ArtModel digit = RinkArt.Digit(n);
                Assert.That(digit.TriangleCount, Is.InRange(2, 400), n.ToString());
                Assert.IsTrue(counts.Add(string.Join(",", digit.Parts.SelectMany(p => p.Vertices).Select(v => $"{v.X:0.00}/{v.Y:0.00}"))), n + " looks like another");
            }
        }

        [Test]
        public void Lines_AreShort_Kind_AndTheirOwn()
        {
            string[] never =
            {
                "coffee", "ghost", "secret", "best run", "espresso", "latte", "receipt", "credits", "die", "dead", "kill", "hate", "stupid", "idiot", "damn", "hell ", "hell!", "beer", "wine", "drunk",
                "yeti", "dude", "sasquatch", "gun", "blood"
            };
            var all = new HashSet<string>();
            Assert.AreEqual(LakeLines.CastCount, Casts.Length);
            Assert.AreEqual(LakeLines.MomentCount, Moments.Length);
            foreach (LakeCast cast in Casts)
            {
                foreach (LakeMoment moment in Moments)
                {
                    // Skaters score nothing; everybody says something when they are up again
                    bool plays = cast == LakeCast.Player || cast == LakeCast.Goalie;
                    if (moment == LakeMoment.Bumped || moment == LakeMoment.Up || moment == LakeMoment.Snowball) Assert.GreaterOrEqual(LakeLines.Count(cast, moment), 3, $"{cast} {moment}");
                    if (moment == LakeMoment.Goal && plays) Assert.GreaterOrEqual(LakeLines.Count(cast, moment), 1);
                    for (int i = 0; i < LakeLines.Count(cast, moment); i++)
                    {
                        string line = LakeLines.Line(cast, moment, i);
                        Assert.That(line.Length, Is.InRange(3, NpcLines.MaxLength), line);
                        Assert.IsTrue(all.Add(line), "said twice: " + line);
                        foreach (char c in line) Assert.That(c >= ' ' && c < 127, "a letter the font may not have: " + line);
                        string lower = " " + line.ToLowerInvariant();
                        foreach (string word in never) Assert.IsFalse(lower.Contains(" " + word), $"\"{line}\" has \"{word}\"");
                    }
                }
            }
            foreach (string callout in new[] { LakeLifeText.Ahead(false, 0), LakeLifeText.Ahead(true, 0), LakeLifeText.Ahead(false, -1), LakeLifeText.Ahead(true, -1), LakeLifeText.Ahead(false, 1), LakeLifeText.Ahead(true, 1), LakeLifeText.Through, LakeLifeText.Goal, LakeLifeText.Bumped })
            {
                Assert.AreEqual(callout.ToUpperInvariant(), callout);
                Assert.LessOrEqual(callout.Length, 20);
            }
        }

        [Test]
        public void ThePoints_AreOnTheReceiptAndTheRoll()
        {
            Assert.AreEqual(27, (int)ScoreSource.HockeyPass);
            Assert.AreEqual(28, (int)ScoreSource.HockeyGoal);
            var run = new RunStats();
            run.AddPoints(ScoreSource.HockeyPass, HockeyRules.PassPoints);
            run.AddPoints(ScoreSource.HockeyGoal, HockeyRules.GoalPoints);
            run.AddPoints(ScoreSource.HockeyGoal, HockeyRules.GoalPoints);
            var labels = new List<string>();
            var values = new List<string>();
            ReceiptText.BuildCounts(run, labels, values);
            Assert.AreEqual("1", values[labels.IndexOf("Hockey games crossed")]);
            Assert.AreEqual("2", values[labels.IndexOf("Hockey goals")]);
            Assert.AreEqual(HockeyRules.GoalPoints * 2, run.PointsFrom(ScoreSource.HockeyGoal));
        }

        [Test]
        public void TheirSounds_AreRenderedOnTheirOwn_AndAreShort()
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                bool lake = id == SoundId.SkateScrape || id == SoundId.StickTap || id == SoundId.PuckHit || id == SoundId.GoalHorn;
                Assert.AreEqual(lake, LakeLifeSounds.IsLakeLifeClip(id), id.ToString());
                if (!lake) continue;
                Assert.IsFalse(SoundSynth.IsLoop(id));
                float[] sound = SoundSynth.Render(id);
                Assert.LessOrEqual((float)sound.Length / SoundSynth.SampleRate, 1.6f, id.ToString());
                Assert.IsFalse(sound.Any(float.IsNaN));
            }
        }
    }
}
