using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What is there to be found stays there to be found: neither the papers nor any word the game can show gives
    /// away the old button sequence, what it brings, or how the board with the lime eye is come by (as
    /// ExtremeSecrecyTests of the last difficulty).
    /// </summary>
    [TestFixture]
    public class SecretsSecrecyTests
    {
        private const RegexOptions Any = RegexOptions.IgnoreCase;

        // What it brings, and what such a thing is called
        private static readonly string[] Told =
        {
            @"banana", @"\bpeels?\b|\bpeeled\b", @"glitter", @"\bcheats?\b", @"\bcheat ?codes?\b", @"secret ?codes?\b", @"\bbutton sequence\b"
        };

        // The sequence itself, however it is written: with words, letters or arrows
        private static readonly string[] Sequence =
        {
            @"up\W{1,6}up\W{1,6}down", @"\bu\W{0,3}u\W{0,3}d\W{0,3}d\W{0,3}l\W{0,3}r", "\u2191\\W{0,4}\u2191", @"left\W{1,6}right\W{1,6}left\W{1,6}right"
        };

        [Test]
        public void Papers_DoNotTell()
        {
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the papers are not beside the tests");
            foreach (string name in new[] { "README.md", "CHANGELOG.md" })
            {
                string text = File.ReadAllText(Path.Combine(root, name));
                foreach (string secret in Told) AssertNot(text, secret, name);
                foreach (string secret in Sequence) AssertNot(text, secret, name);
                AssertNot(text, "alibi", name);
            }
        }

        [Test]
        public void NoWordInTheGame_Tells()
        {
            int read = 0;
            foreach (Said said in Literals())
            {
                read++;
                foreach (string secret in Sequence) AssertNot(said.Text, secret, said.File);
                if (IsCodesOwn(said.Text)) continue;
                foreach (string secret in Told) AssertNot(said.Text, secret, said.File);
            }
            Assert.Greater(read, 1000, "the game's words were found");
        }

        /// <summary>The board and its base have the name where a player sees it once it is theirs, and nothing else has.</summary>
        [Test]
        public void TheOldBoard_IsNamedByItsTwoRowsOnly()
        {
            int rows = 0;
            foreach (Said said in Literals())
            {
                if (said.Text.IndexOf("alibi", StringComparison.OrdinalIgnoreCase) < 0) continue;
                Assert.AreEqual("Gear.cs", said.File, said.Text);
                Assert.AreEqual("ALIBI", said.Text);
                rows++;
            }
            Assert.AreEqual(2, rows, "the top's name and the base's");
        }

        /// <summary>
        /// The writing in the snow, the dog beside it and the dot in the tunnels are for whoever comes upon them. The papers name
        /// the one it thanks only where they always have, as the maker of the game this one was inspired by.
        /// </summary>
        [Test]
        public void TheWritingInTheSnow_IsToldOfNowhere()
        {
            string[] told = { "robinett", "branham", @"yellow (snow|writing|letters)", @"\bgr[ea]y dot", @"(?<!hot[ -])\bdogs?\b", @"\bwoof", @"(written|writing|names?) in the snow" };
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the papers are not beside the tests");
            foreach (string name in new[] { "README.md", "CHANGELOG.md" })
            {
                string text = File.ReadAllText(Path.Combine(root, name));
                foreach (string secret in told) AssertNot(text, secret, name);
                Assert.AreEqual(name == "README.md" ? 1 : 0, Regex.Matches(text, "pirih", Any).Count, name);
            }

            // And the names stand in the game's code where they are drawn from, and in no other word a player reads
            var names = new List<string>();
            foreach (Said said in Literals())
            {
                if (Regex.IsMatch(said.Text, "robinett|branham|pirih|warren", Any)) names.Add(said.File + " " + said.Text);
                else if (!IsCodesOwn(said.Text)) foreach (string secret in told) if (!secret.Contains("dog") && !secret.Contains("woof")) AssertNot(said.Text, secret, said.File);
            }
            CollectionAssert.AreEquivalent(new[] { "SnowWriting.cs CHRIS PIRIH", "SnowWriting.cs KASE BRANHAM", "SnowTunnelDot.cs WARREN", "SnowTunnelDot.cs ROBINETT" }, names);
        }

        /// <summary>The rules this goes by catch what they should, and let the game's ordinary words be.</summary>
        [Test]
        public void TheRules_CatchWhatTheyShould()
        {
            foreach (string bad in new[] { "UP UP DOWN DOWN LEFT RIGHT LEFT RIGHT B A", "up, up, down, down", "Up-Up-Down", "u u d d l r l r", "UUDDLRLRBA" })
            {
                Assert.IsTrue(Tells(bad, Sequence), bad);
            }
            foreach (string bad in new[] { "THROW BANANAS!", "Mind the peel.", "PEEL OUT", "GLITTER", "Enter the cheat code", "BANANA", "Slipped on 3 peels", "Bananas" })
            {
                Assert.IsTrue(Tells(bad, Told) && !IsCodesOwn(bad), bad);
            }
            foreach (string fine in new[] { "SecretCode.Changed", "ToyEvents.PeelDropped", "Props/Peel" }) Assert.IsTrue(IsCodesOwn(fine), fine);
            foreach (string fine in new[] { "Up and down the slope", "TURN LEFT OR RIGHT", "Held up, let down.", "[Throwing] one failed: " })
            {
                Assert.IsFalse(Tells(fine, Sequence) || Tells(fine, Told), fine);
            }
        }

        private struct Said
        {
            public string File, Text;
        }

        // Names the code gives its own things, which no page, sign or toast shows: a member (Type.Member), a key
        // with a path in it, and an object's or a part's name in one word of two humps or more
        private static bool IsCodesOwn(string text)
        {
            return Regex.IsMatch(text, @"^[A-Z]\w*\.[A-Z]\w*$") || Regex.IsMatch(text, @"^[A-Z]\w*/[\w/ ]*$") || Regex.IsMatch(text, @"^(_?[A-Z][a-z]+){2,}$");
        }

        private static bool Tells(string text, string[] secrets)
        {
            foreach (string secret in secrets) if (Regex.IsMatch(text, secret, Any)) return true;
            return false;
        }

        private static void AssertNot(string text, string secret, string where)
        {
            Match match = Regex.Match(text, secret, Any);
            Assert.IsFalse(match.Success, where + ": " + match.Value);
        }

        private static IEnumerable<Said> Literals()
        {
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the game's code is not beside the tests");
            foreach (string file in Directory.GetFiles(Path.Combine(root, "Assets", "Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                foreach (string line in File.ReadAllLines(file))
                {
                    if (line.TrimStart().StartsWith("//", StringComparison.Ordinal)) continue;
                    foreach (Match text in Regex.Matches(line, "\"((?:[^\"\\\\]|\\\\.)*)\""))
                    {
                        int comment = line.IndexOf("// ", StringComparison.Ordinal);
                        if (comment >= 0 && comment < text.Index) continue;

                        // The class that writes a line in the log puts its own name before it
                        yield return new Said { File = Path.GetFileName(file), Text = Regex.Replace(text.Groups[1].Value, @"^\[\w+\]", "") };
                    }
                }
            }
        }
    }
}
