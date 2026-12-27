using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The words of the mountain guide: a card for every term, short enough for its place, in letters the font has,
    /// plain enough for a reader of about nine, and true of the course.
    /// </summary>
    [TestFixture]
    public class GlossaryTextTests
    {
        [Test]
        public void EveryTerm_HasItsCard_InOrder()
        {
            var terms = (MountainTerm[])Enum.GetValues(typeof(MountainTerm));
            Assert.AreEqual(20, terms.Length);
            Assert.AreEqual(terms.Length, GlossaryText.Cards.Length);
            for (int i = 0; i < terms.Length; i++)
            {
                Assert.AreEqual(i, (int)terms[i]);
                Assert.AreEqual(terms[i], GlossaryText.Cards[i].Term);
                Assert.AreEqual(GlossaryText.Cards[i].Name, GlossaryText.Of(terms[i]).Name);
            }
        }

        [Test]
        public void Cards_AreInTheOrderOfTheAlphabet()
        {
            for (int i = 1; i < GlossaryText.Cards.Length; i++)
            {
                Assert.Less(string.CompareOrdinal(Letters(GlossaryText.Cards[i - 1].Name), Letters(GlossaryText.Cards[i].Name)), 0, GlossaryText.Cards[i].Name);
            }
        }

        // A name as a word book sorts it: its letters alone
        private static string Letters(string name) => name.Replace(" ", "").Replace("-", "");

        [Test]
        public void Names_FitTheirButtons()
        {
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                Assert.LessOrEqual(card.Name.Length, GlossaryText.MaxName, card.Name);
                Assert.AreEqual(card.Name.ToUpperInvariant(), card.Name);
                Assert.AreEqual(card.Term.ToString().ToUpperInvariant(), Letters(card.Name), "it is called what it is");
            }
        }

        [Test]
        public void Words_FitTheirRoom()
        {
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                AssertRoom(card, card.Say, GlossaryText.MaxSay);
                AssertRoom(card, card.What, GlossaryText.MaxWhat);
                AssertRoom(card, card.Meet, GlossaryText.MaxMeet);
                if (card.Care != null) AssertRoom(card, card.Care, GlossaryText.MaxCare);
            }
        }

        private static void AssertRoom(GlossaryCard card, string text, int most)
        {
            Assert.IsNotEmpty(text, card.Name);
            Assert.LessOrEqual(text.Length, most, card.Name + ": " + text);
        }

        [Test]
        public void Words_ArePlainLetters_AndWholeSentences()
        {
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                foreach (string text in new[] { card.Name, card.Say, card.What, card.Meet, card.Care })
                {
                    if (text == null) continue;
                    foreach (char letter in text) Assert.IsTrue(letter >= ' ' && letter <= '~', card.Name + ": " + text);
                    StringAssert.DoesNotContain("  ", text);
                    Assert.AreEqual(text.Trim(), text);
                }
                foreach (string text in new[] { card.What, card.Meet, card.Care })
                {
                    if (text != null) Assert.IsTrue(Regex.IsMatch(text, "^[A-Z].*[.!]$"), card.Name + ": " + text);
                }
            }
        }

        [Test]
        public void Words_AreForAReaderOfNine()
        {
            int allLetters = 0, allWords = 0;
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                int letters = 0, words = 0;
                foreach (string sentence in card.What.Split(new[] { '.', '!', '?', ':' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    MatchCollection said = Regex.Matches(sentence, "[A-Za-z']+");
                    Assert.LessOrEqual(said.Count, 22, card.Name + ": " + sentence);
                    foreach (Match word in said)
                    {
                        words++;
                        letters += word.Length;
                        Assert.LessOrEqual(word.Length, 12, card.Name + ": " + word.Value);
                    }
                }
                Assert.LessOrEqual(letters / (float)words, 4.7f, card.Name);
                allLetters += letters;
                allWords += words;
            }
            Assert.LessOrEqual(allLetters / (float)allWords, 4.5f, "short words, taken together");
        }

        [Test]
        public void EveryCard_SaysSomethingOfItsOwn()
        {
            var said = new HashSet<string>();
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                foreach (string text in new[] { card.Name, card.What, card.Meet }) Assert.IsTrue(said.Add(text), text);
            }
        }

        [Test]
        public void ThingsThatCanHurt_SayTakeCare()
        {
            foreach (MountainTerm term in new[]
            {
                MountainTerm.Arete, MountainTerm.Bergschrund, MountainTerm.Chimney, MountainTerm.Cornice, MountainTerm.Couloir, MountainTerm.Crevasse,
                MountainTerm.Hoarfrost, MountainTerm.Moat, MountainTerm.ObjectiveHazard, MountainTerm.Scree, MountainTerm.Serac, MountainTerm.Talus,
                MountainTerm.Verglas, MountainTerm.WindSlab
            })
            {
                Assert.IsNotNull(GlossaryText.Of(term).Care, term.ToString());
            }
        }

        [Test]
        public void MixUps_AreToldRight()
        {
            StringAssert.Contains("small", GlossaryText.Of(MountainTerm.Scree).What);
            StringAssert.Contains("big", GlossaryText.Of(MountainTerm.Talus).What);
            StringAssert.Contains("scree", GlossaryText.Of(MountainTerm.Talus).What);
            StringAssert.Contains("rock", GlossaryText.Of(MountainTerm.Moat).What);
            StringAssert.Contains("melts", GlossaryText.Of(MountainTerm.Moat).What);
            StringAssert.Contains("moving ice", GlossaryText.Of(MountainTerm.Bergschrund).What);
            StringAssert.DoesNotContain("rime", GlossaryText.Of(MountainTerm.Hoarfrost).What);
        }

        /// <summary>A section named on a card is called that on the course, and is as far down as the card says.</summary>
        [Test]
        public void Places_AreWhereTheCardsSay()
        {
            AssertPlace(CourseSection.Couloir, MountainTerm.Cornice, MountainTerm.Couloir, MountainTerm.ObjectiveHazard, MountainTerm.Scree);
            AssertPlace(CourseSection.Boulders, MountainTerm.Talus);
            AssertPlace(CourseSection.Lake, MountainTerm.Hoarfrost);

            AssertKm(CourseSection.Couloir, MountainTerm.Couloir);
            AssertKm(CourseSection.Boulders, MountainTerm.Talus);
            AssertKm(CourseSection.Glacier, MountainTerm.Crevasse);
            AssertKm(CourseSection.Glacier, MountainTerm.Serac);
        }

        private static void AssertPlace(CourseSection section, params MountainTerm[] terms)
        {
            foreach (MountainTerm term in terms) StringAssert.Contains(CourseMap.Title(section), GlossaryText.Of(term).Meet, term.ToString());
        }

        private static void AssertKm(CourseSection section, MountainTerm term)
        {
            CourseSpan span = CourseMap.Span(section, 0);
            string meet = GlossaryText.Of(term).Meet;
            Match km = Regex.Match(meet, @"(\d+) km down");
            Assert.IsTrue(km.Success, meet);
            double at = int.Parse(km.Groups[1].Value) * 1000.0;
            Assert.Less(at, span.End, meet);
            Assert.Greater(at + 1000.0, span.Start, meet);
        }

        [Test]
        public void GivesNothingAway()
        {
            var texts = new List<string> { GlossaryText.PageTitle, GlossaryText.SayHead, GlossaryText.MeetHead, GlossaryText.CareHead, TouchText.GlossaryNav, TouchText.CardNav };
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                texts.Add(card.What);
                texts.Add(card.Meet);
                if (card.Care != null) texts.Add(card.Care);
            }
            foreach (string text in texts)
            {
                Assert.IsFalse(Regex.IsMatch(text, "coffee|ghost|secret|hidden|extreme|credits|unlock|code|writing", RegexOptions.IgnoreCase), text);
            }
        }

        [Test]
        public void OnlyThreeDifficulties_AreNamed()
        {
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                foreach (string text in new[] { card.What, card.Meet, card.Care ?? string.Empty })
                {
                    foreach (Match level in Regex.Matches(text, @"\b[A-Z]{4,}\b")) Assert.AreNotEqual("EXTREME", level.Value, text);
                }
            }
        }
    }
}
