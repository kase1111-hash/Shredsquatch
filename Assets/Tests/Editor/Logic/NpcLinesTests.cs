using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the riders on the slope shout: short enough for one bubble, never twice the same,
    /// original and family-friendly, with lines for every archetype in every mood, and the
    /// business mogul's shout once he has been mugged; and what the ski patrol calls out at its posts
    /// and to the Sasquatch.
    /// </summary>
    [TestFixture]
    public class NpcLinesTests
    {
        private static readonly NpcMood[] Moods = { NpcMood.Chatter, NpcMood.Cheer, NpcMood.Angry, NpcMood.Scared };

        // Names that belong to others (films, games, toys, books) and words a family game avoids
        private static readonly string[] BannedPhrases = { "army men", "final fantasy", "where's" };
        private static readonly string[] BannedWords =
        {
            "cloud", "strife", "amped", "ssx", "waldo", "wally", "hell", "damn", "stupid", "idiot",
            "dumb", "kill", "dead", "die", "sucks", "loser", "shut", "hate"
        };

        private static IEnumerable<NpcArchetype> Archetypes()
        {
            for (int i = 0; i < NpcArchetypes.Count; i++) yield return (NpcArchetype)i;
        }

        private static IEnumerable<string> AllLines()
        {
            foreach (NpcArchetype archetype in Archetypes())
            {
                foreach (NpcMood mood in Moods)
                {
                    int count = NpcLines.Count(archetype, mood);
                    for (int i = 0; i < count; i++) yield return NpcLines.Get(archetype, mood, i);
                }
            }

            // The business mogul's mugged shout keeps every rule the other lines keep
            for (int i = 0; i < NpcLines.MuggedCount; i++) yield return NpcLines.GetMugged(i);

            // And so do the patrol's
            for (int i = 0; i < NpcLines.DistractCount; i++) yield return NpcLines.GetDistract(i);
            for (int post = 0; post < NpcLines.PostCount; post++)
            {
                for (int i = 0; i < NpcLines.PostLineCount; i++) yield return NpcLines.GetPost(post, i);
            }
        }

        private static IEnumerable<string> Words(string text)
        {
            var word = new System.Text.StringBuilder();
            foreach (char c in text.ToLowerInvariant())
            {
                if (char.IsLetter(c))
                {
                    word.Append(c);
                    continue;
                }
                if (word.Length > 0) yield return word.ToString();
                word.Clear();
            }
            if (word.Length > 0) yield return word.ToString();
        }

        [Test]
        public void EveryArchetype_HasLinesInEveryMood()
        {
            Assert.AreEqual(NpcArchetypes.Count, Enum.GetValues(typeof(NpcArchetype)).Length);
            Assert.AreEqual(NpcLines.MoodCount, Enum.GetValues(typeof(NpcMood)).Length);

            foreach (NpcArchetype archetype in Archetypes())
            {
                int total = 0;
                foreach (NpcMood mood in Moods)
                {
                    int count = NpcLines.Count(archetype, mood);
                    Assert.GreaterOrEqual(count, 2, $"{archetype} needs a choice of {mood} lines");
                    total += count;
                }

                Assert.GreaterOrEqual(total, 8, archetype.ToString());
                Assert.LessOrEqual(total, 12, archetype.ToString());
            }
        }

        [Test]
        public void Lines_FitOneBubble_AndAreTidy()
        {
            foreach (string line in AllLines())
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(line));
                Assert.LessOrEqual(line.Length, NpcLines.MaxLength, line);
                Assert.LessOrEqual(NpcLines.MaxLength, 40);
                Assert.AreEqual(line.Trim(), line, "no stray spaces: " + line);
                Assert.IsFalse(line.Contains("  "), "no double spaces: " + line);
                foreach (char c in line)
                {
                    Assert.IsTrue(c >= ' ' && c <= '~', "plain characters only (no curly quotes): " + line);
                }
            }
        }

        [Test]
        public void NoLine_IsUsedTwice()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in AllLines())
            {
                Assert.IsTrue(seen.Add(line), "said twice: " + line);
            }
            Assert.GreaterOrEqual(seen.Count, NpcArchetypes.Count * 8);
        }

        [Test]
        public void Lines_AndNames_StayOriginal_AndFamilyFriendly()
        {
            var texts = new List<string>(AllLines());
            foreach (NpcArchetype archetype in Archetypes()) texts.Add(NpcArchetypes.Get(archetype).Title);

            var banned = new HashSet<string>(BannedWords);
            foreach (string text in texts)
            {
                string lower = text.ToLowerInvariant();
                foreach (string phrase in BannedPhrases)
                {
                    Assert.IsFalse(lower.Contains(phrase), $"\"{text}\" has \"{phrase}\"");
                }
                foreach (string word in Words(text))
                {
                    Assert.IsFalse(banned.Contains(word), $"\"{text}\" has \"{word}\"");
                }
            }
        }

        [Test]
        public void Pick_NeverRepeatsTheLastLine_AndReachesEveryOther()
        {
            for (int count = 1; count <= 5; count++)
            {
                for (int avoid = -1; avoid <= count; avoid++)
                {
                    var reached = new bool[count];
                    for (int r = 0; r <= 1000; r++)
                    {
                        int pick = NpcLines.Pick(count, r / 1000.0, avoid);
                        Assert.GreaterOrEqual(pick, 0);
                        Assert.Less(pick, count);
                        if (count > 1) Assert.AreNotEqual(avoid, pick, $"count {count}");
                        reached[pick] = true;
                    }

                    for (int i = 0; i < count; i++)
                    {
                        if (count > 1 && i == avoid) continue;
                        Assert.IsTrue(reached[i], $"count {count} avoid {avoid}: line {i} never picked");
                    }
                }
            }

            Assert.AreEqual(-1, NpcLines.Pick(0, 0.5, -1), "no lines, nothing to say");
            Assert.AreEqual(0, NpcLines.Pick(1, 0.9, 0), "one line is said again rather than nothing");
            Assert.AreEqual(0, NpcLines.Pick(3, -2.0, -1));
            Assert.AreEqual(2, NpcLines.Pick(3, 5.0, -1));
        }

        [Test]
        public void Get_WrapsTheIndex_AndAnUnknownSlotSaysNothing()
        {
            foreach (NpcArchetype archetype in Archetypes())
            {
                foreach (NpcMood mood in Moods)
                {
                    int count = NpcLines.Count(archetype, mood);
                    Assert.AreEqual(NpcLines.Get(archetype, mood, 0), NpcLines.Get(archetype, mood, count));
                    Assert.AreEqual(NpcLines.Get(archetype, mood, count - 1), NpcLines.Get(archetype, mood, -1));
                }
            }

            Assert.AreEqual(0, NpcLines.Count((NpcArchetype)99, NpcMood.Chatter));
            Assert.AreEqual(string.Empty, NpcLines.Get((NpcArchetype)99, NpcMood.Chatter, 0));
            Assert.AreEqual(string.Empty, NpcLines.Get(NpcArchetype.HotDogger, (NpcMood)9, 0));
        }

        [Test]
        public void ThePatrol_WarnsAtEveryPost_AndHasAChoiceOfShoutsForTheSasquatch()
        {
            Assert.AreEqual(PatrolRules.PostCount, NpcLines.PostCount, "a warning for every post");
            Assert.GreaterOrEqual(NpcLines.PostLineCount, 2);
            for (int post = 0; post < NpcLines.PostCount; post++)
            {
                Assert.AreEqual(NpcLines.GetPost(post, 0), NpcLines.GetPost(post, NpcLines.PostLineCount), "wraps, so each has as many");
                Assert.AreEqual(NpcLines.GetPost(post, NpcLines.PostLineCount - 1), NpcLines.GetPost(post, -1));
            }
            Assert.AreEqual(string.Empty, NpcLines.GetPost(-1, 0));
            Assert.AreEqual(string.Empty, NpcLines.GetPost(99, 0));

            Assert.GreaterOrEqual(NpcLines.DistractCount, 3);
            Assert.AreEqual(NpcLines.GetDistract(0), NpcLines.GetDistract(NpcLines.DistractCount), "wraps");
        }

        [Test]
        public void TheMuggedShout_HasAChoiceOfLines_AndWraps()
        {
            Assert.GreaterOrEqual(NpcLines.MuggedCount, 3);
            Assert.AreEqual(NpcLines.GetMugged(0), NpcLines.GetMugged(NpcLines.MuggedCount), "wraps");
            Assert.AreEqual(NpcLines.GetMugged(NpcLines.MuggedCount - 1), NpcLines.GetMugged(-1), "negatives too");
            Assert.AreEqual(NpcLines.GetMugged(1), NpcLines.GetMugged(1 - 2 * NpcLines.MuggedCount));
        }
    }
}
