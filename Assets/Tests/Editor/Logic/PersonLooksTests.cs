using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How the people of the town and the lodge look and what they say: every shape is built of the palette's
    /// colours alone and within its triangles, each cast has its own looks, sizes and lines, and the lines are
    /// short, kind and give nothing away.
    /// </summary>
    [TestFixture]
    public class PersonLooksTests
    {
        private static readonly PersonCast[] Casts = (PersonCast[])Enum.GetValues(typeof(PersonCast));
        private static readonly PersonMoment[] Moments = (PersonMoment[])Enum.GetValues(typeof(PersonMoment));

        [Test]
        public void EveryShape_IsOneMeshOfThePalettesColours()
        {
            string[] tones = Enum.GetNames(typeof(PersonTone));
            for (int s = 0; s < PersonLooks.ShapeCount; s++)
            {
                ArtModel[] body = NpcArt.BuildPerson((PersonShape)s);
                Assert.AreEqual(NpcRig.BoneCount, body.Length);
                Assert.That(body.Sum(b => b.TriangleCount), Is.InRange(700, 1000), ((PersonShape)s).ToString());
                foreach (ArtPart part in body.SelectMany(b => b.Parts)) Assert.Contains(part.Name, tones, ((PersonShape)s) + ": no column for it");
                foreach (NpcBone bone in new[] { NpcBone.PoleL, NpcBone.PoleR, NpcBone.Board }) Assert.AreEqual(0, body[(int)bone].TriangleCount, "nothing in their hands or under their boots");
                Assert.That(Enumerable.Range(0, PersonLooks.Count).Any(l => PersonLooks.Get(l).Shape == (PersonShape)s), (PersonShape)s + " is worn by nobody");
            }
        }

        [Test]
        public void EachCast_HasItsOwnLooks()
        {
            foreach (PersonCast cast in Casts)
            {
                var seen = new HashSet<int>();
                for (int i = 0; i <= 200; i++)
                {
                    int look = PersonLooks.Pick(cast, i / 200.0);
                    Assert.AreEqual(cast, PersonLooks.Get(look).Cast, $"{cast} got look {look}");
                    seen.Add(look);
                }
                Assert.GreaterOrEqual(seen.Count, 4, cast.ToString());
                // The desk, the robe and the tub are asked for, never picked
                Assert.IsFalse(seen.Contains(PersonLooks.Concierge) || seen.Contains(PersonLooks.Robe) || seen.Contains(PersonLooks.FirstBather));
                Assert.IsFalse(seen.Contains(PersonLooks.Hiker), "there is only one of him, and he hides");
            }
            Assert.AreEqual(PersonShape.Concierge, PersonLooks.Get(PersonLooks.Concierge).Shape);
            Assert.AreEqual(PersonShape.Robe, PersonLooks.Get(PersonLooks.Robe).Shape);
            Assert.AreEqual(PersonShape.Hiker, PersonLooks.Get(PersonLooks.Hiker).Shape);
            Assert.AreEqual(1, Enumerable.Range(0, PersonLooks.Count).Count(l => PersonLooks.Get(l).Shape == PersonShape.Hiker));
            for (int b = 0; b < PersonLooks.Bathers; b++) Assert.AreEqual(PersonShape.Bather, PersonLooks.Get(PersonLooks.FirstBather + b).Shape);

            for (int i = 0; i < PersonLooks.Count; i++)
            {
                PersonLooks.Look look = PersonLooks.Get(i);
                Assert.AreEqual(look.Cast == PersonCast.Kid, look.Size < 0.8f, "look " + i);
                Assert.That(look.Size, Is.InRange(0.65f, 1.05f));
                Assert.That(look.Voice, Is.InRange(0, 7));
                for (int j = 0; j < i; j++)
                {
                    PersonLooks.Look other = PersonLooks.Get(j);
                    if (other.Shape != look.Shape) continue;
                    ArtColor a = look.Tone(PersonTone.Top), b = other.Tone(PersonTone.Top);
                    Assert.Greater(Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B), 0.3f, $"looks {j} and {i} are the same coat twice");
                }
            }
            Assert.AreEqual(0, PersonLooks.Get(-1).Voice);
            Assert.AreEqual(PersonLooks.Get(0).Shape, PersonLooks.Get(999).Shape, "an unknown look is somebody");
        }

        [Test]
        public void Lines_AreShort_Kind_AndTheirOwn()
        {
            // Nothing here may hint that anything but a drink comes of the coffee bar, or at what is found later
            string[] never =
            {
                "coffee", "ghost", "secret", "best run", "espresso", "latte", "receipt", "credits", "die", "dead", "kill", "hate", "stupid", "idiot", "damn", "hell ", "hell!", "beer", "wine", "drunk",
                "yeti", "dude", "sasquatch", "gun", "blood"
            };
            var all = new HashSet<string>();
            // The casts, and the fishers and the hiker after them
            for (int cast = 0; cast < PersonLines.SpeakerCount; cast++)
            {
                Assert.GreaterOrEqual(PersonLines.Count(cast, PersonMoment.Hello), 8, "speaker " + cast);
                foreach (PersonMoment moment in Moments)
                {
                    Assert.GreaterOrEqual(PersonLines.Count(cast, moment), 5);
                    for (int i = 0; i < PersonLines.Count(cast, moment); i++)
                    {
                        string line = PersonLines.Get(cast, moment, i);
                        Assert.That(line.Length, Is.InRange(4, NpcLines.MaxLength), line);
                        Assert.IsTrue(all.Add(line), "said twice: " + line);
                        foreach (char c in line) Assert.That(c >= ' ' && c < 127, "a letter the font may not have: " + line);
                        foreach (string word in never)
                        {
                            string lower = " " + line.ToLowerInvariant();
                            Assert.IsFalse(lower.Contains(" " + word), $"\"{line}\" has \"{word}\"");
                        }
                    }
                    Assert.AreEqual(PersonLines.Get(cast, moment, 0), PersonLines.Get(cast, moment, PersonLines.Count(cast, moment)), "wraps");
                    Assert.AreNotEqual(NpcMood.Angry, PersonLines.Mood(moment), "nobody is ever cross");
                }
            }
            foreach (PersonCast cast in Casts)
            {
                Assert.AreEqual((int)cast, PersonLines.SpeakerOf(new PersonSpot { Cast = cast }));
                Assert.AreEqual(PersonLines.Fishers, PersonLines.SpeakerOf(new PersonSpot { Cast = cast, Fishing = true }), "a fisher first");
                Assert.AreEqual(PersonLines.Hiker, PersonLines.SpeakerOf(new PersonSpot { Cast = cast, Fishing = true, Hiker = true }), "himself, whoever's place he has");
                Assert.AreEqual(PersonLines.Get(cast, PersonMoment.Hello, 1), PersonLines.Get((int)cast, PersonMoment.Hello, 1));
            }
            Assert.AreEqual(PersonLines.CastCount, Casts.Length);
            Assert.AreEqual(PersonLines.MomentCount, Moments.Length);
        }
    }
}
