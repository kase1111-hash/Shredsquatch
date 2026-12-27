using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The words of those with advice at the start: they fit a bubble, are nobody else's, name the controls in use and are true of the run.</summary>
    [TestFixture]
    public class LiftAdviceTests
    {
        private static readonly AdviceVoice[] Voices = (AdviceVoice[])Enum.GetValues(typeof(AdviceVoice));

        private static IEnumerable<string> Said(LiftAdvice.Line line) => line.Touch == null ? new[] { line.Keys } : new[] { line.Keys, line.Touch };

        [Test]
        public void Lines_FitABubble_AndAreNobodyElses()
        {
            var all = new HashSet<string>();
            for (int speaker = 0; speaker < PersonLines.SpeakerCount; speaker++)
            {
                foreach (PersonMoment moment in Enum.GetValues(typeof(PersonMoment)))
                {
                    for (int i = 0; i < PersonLines.Count(speaker, moment); i++) all.Add(PersonLines.Get(speaker, moment, i));
                }
            }
            foreach (LiftAdvice.Line line in LiftAdvice.Lines)
            {
                foreach (string words in Said(line))
                {
                    Assert.That(words.Length, Is.InRange(4, NpcLines.MaxLength), words);
                    foreach (char c in words) Assert.That(c >= ' ' && c < 127, "a letter the font may not have: " + words);
                    Assert.AreEqual(words.Trim(), words);
                    Assert.IsFalse(words.Contains("  "), words);
                    Assert.IsTrue(all.Add(words), "said twice: " + words);
                }
            }
        }

        [Test]
        public void OnTouch_NoKeyAndNoButtonIsNamed()
        {
            string[] keys = { "SPACE", "(A)", "(X)", "LB", "LT", "RT", "D-pad", "Q/E", "W/S", "F or", "Hold W", "S or" };
            foreach (LiftAdvice.Line line in LiftAdvice.Lines)
            {
                foreach (string key in keys) Assert.IsFalse(line.Words(true).Contains(key), line.Words(true) + " names " + key);
                Assert.AreEqual(line.Keys, line.Words(false));
            }
        }

        [Test]
        public void EveryVoice_HasSomethingToSay_OnAnyRun_RoundAndRound()
        {
            foreach (AdviceVoice voice in Voices)
            {
                int lines = LiftAdvice.Lines.Count(l => l.Voice == voice && l.Needs == AdviceNeeds.Always);
                Assert.Greater(lines, 0, voice.ToString());
                for (int turn = -30; turn < 30; turn++)
                {
                    foreach (bool touch in new[] { false, true })
                    {
                        string words = LiftAdvice.Get(voice, AdviceNeeds.Always, turn, touch);
                        Assert.IsNotNull(words, voice + " " + turn);
                        Assert.AreEqual(words, LiftAdvice.Get(voice, AdviceNeeds.Always, turn + lines, touch));
                    }
                }
            }
        }

        [Test]
        public void NothingUntrue_IsSaid()
        {
            const AdviceNeeds all = AdviceNeeds.Chase | AdviceNeeds.Moose | AdviceNeeds.Snowballs | AdviceNeeds.NoBike | AdviceNeeds.NoSled;
            void Never(AdviceNeeds without, string word)
            {
                bool elsewhere = false;
                foreach (AdviceVoice voice in Voices)
                {
                    for (int turn = 0; turn < 12; turn++)
                    {
                        foreach (bool touch in new[] { false, true })
                        {
                            Assert.IsFalse(LiftAdvice.Get(voice, all & ~without, turn, touch).ToLowerInvariant().Contains(word), $"\"{word}\" without {without}");
                            elsewhere |= LiftAdvice.Get(voice, all, turn, touch).ToLowerInvariant().Contains(word);
                        }
                    }
                }
                Assert.IsTrue(elsewhere, "and it is said when it is so: " + word);
            }
            Never(AdviceNeeds.Chase, "hairy");
            Never(AdviceNeeds.Moose, "moose");
            Never(AdviceNeeds.Snowballs, "throw");
            Never(AdviceNeeds.Snowballs, "snowball");
            Never(AdviceNeeds.NoBike, "bike");
            Never(AdviceNeeds.NoSled, "tumbled");
        }
    }
}
