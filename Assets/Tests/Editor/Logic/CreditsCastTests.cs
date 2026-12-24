using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests
{
    /// <summary>
    /// The people of the slope on the credits: everybody is there with a line that is really theirs and
    /// words of their own about afterwards, the roll keeps room for their cards, the words fit in every
    /// version of the page, and the pictures freeze while the card is in sight.
    /// </summary>
    [TestFixture]
    public class CreditsCastTests
    {
        private const float CharWidth = 0.56f;
        private const float BoldWidth = 0.6f;
        private static readonly UiFormat[] Formats = { UiFormat.Wide, UiFormat.Tall };
        private static readonly bool[] Versions = { false, true };

        [Test]
        public void EverybodyOnTheSlope_IsThere_InOrder_AndTheSasquatchLast()
        {
            Assert.AreEqual(NpcArchetypes.Count + 1, CreditsCast.Count);
            for (int i = 0; i < NpcArchetypes.Count; i++)
            {
                CastMember member = CreditsCast.Get(i);
                Assert.IsFalse(member.IsSasquatch);
                Assert.AreEqual((NpcArchetype)i, member.Kind, "a new archetype needs an epilogue");
                Assert.AreEqual(NpcArchetypes.Get(member.Kind).Title.ToUpperInvariant(), member.Name);
            }
            Assert.IsTrue(CreditsCast.Get(CreditsCast.Count - 1).IsSasquatch);
        }

        [Test]
        public void WhatTheySay_IsOneOfTheirOwnLines()
        {
            for (int i = 0; i < NpcArchetypes.Count; i++)
            {
                CastMember member = CreditsCast.Get(i);
                bool found = false;
                for (int line = 0; line < NpcLines.Count(member.Kind, member.Mood); line++)
                {
                    found |= NpcLines.Get(member.Kind, member.Mood, line) == member.Caption;
                }
                Assert.IsTrue(found, member.Name + ": " + member.Caption);
            }
        }

        [Test]
        public void EveryEpilogue_IsASentence_AndNobodyElses()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < CreditsCast.Count; i++)
            {
                CastMember member = CreditsCast.Get(i);
                Assert.IsNotEmpty(member.Caption, member.Name);
                Assert.IsTrue(seen.Add(member.Epilogue), member.Epilogue);
                Assert.IsTrue(char.IsUpper(member.Epilogue[0]), member.Epilogue);
                StringAssert.EndsWith(".", member.Epilogue);
                StringAssert.DoesNotContain("ghost", (member.Caption + member.Epilogue).ToLowerInvariant(), "that is only told by the results");
            }
        }

        [Test]
        public void TheRoll_KeepsTheirCardsLinesEmpty()
        {
            foreach (RunStats run in new[] { null, new RunStats() })
            {
                var credits = new CreditsText(run);
                foreach (string column in new[] { credits.Centre, credits.Labels, credits.Counts, credits.Values })
                {
                    string[] lines = column.Split('\n');
                    for (int i = 0; i < CreditsCast.Count * CreditsCast.BlockLines; i++)
                    {
                        Assert.IsEmpty(lines[credits.CastLine + i]);
                    }
                }
                Assert.AreEqual(CreditsCast.Heading, credits.Centre.Split('\n')[credits.CastLine - 2]);
                Assert.Greater(CreditsCast.BlockLines, CreditsCast.CardLines, "a gap between two cards");
            }
        }

        [Test]
        public void TheirWords_FitTheirCards_InEveryVersion()
        {
            foreach (UiFormat format in Formats)
            {
                foreach (bool phone in Versions)
                {
                    foreach (bool mirrored in new[] { false, true })
                    {
                        MenuLayout.CastCardSize(format, phone, out float width, out float height);
                        UiScreen card = MenuLayout.BuildCastCard(format, phone, mirrored);
                        Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(card, width, height);
                        string at = $"{format} phone {phone} mirrored {mirrored}";
                        var whole = new UiRect(0f, 0f, width, height);

                        UiRect frame = rects[MenuLayout.CastFrame], name = rects[MenuLayout.CastName];
                        UiRect bubble = rects[MenuLayout.CastBubble], tale = rects[MenuLayout.CastEpilogue];
                        foreach (UiRect rect in new[] { frame, name, bubble, tale }) Assert.IsTrue(rect.Inside(whole), at);
                        foreach (UiRect rect in new[] { name, bubble, tale, rects[MenuLayout.CastTail] }) Assert.IsFalse(rect.Overlaps(frame), at);
                        Assert.IsFalse(name.Overlaps(bubble), at);
                        Assert.IsFalse(bubble.Overlaps(tale), at);
                        Assert.AreEqual(mirrored, frame.X > bubble.X, at);
                        MenuLayout.CastBubbleSize(format, phone, out float bubbleWide, out float bubbleHigh);
                        Assert.AreEqual(bubble.W, bubbleWide, 0.01f, at);
                        Assert.AreEqual(bubble.H, bubbleHigh, 0.01f, at);

                        for (int i = 0; i < CreditsCast.Count; i++)
                        {
                            CastMember member = CreditsCast.Get(i);
                            string who = at + ": " + member.Name;
                            UiNode caption = card.Find(MenuLayout.CastCaption), epilogue = card.Find(MenuLayout.CastEpilogue);
                            Assert.LessOrEqual(member.Name.Length * BoldWidth * 1.15f * card.Find(MenuLayout.CastName).FontSize, name.W, who);
                            Assert.LessOrEqual(Lines(member.Caption, caption.FontSize * BoldWidth, bubble.W - MenuLayout.CastCaptionPad)
                                * caption.FontSize * MenuLayout.LineHeight, bubble.H - 8f, who);
                            Assert.LessOrEqual(Lines(member.Epilogue, epilogue.FontSize * CharWidth, tale.W)
                                * epilogue.FontSize * MenuLayout.LineHeight, tale.H + 0.01f, who);
                        }
                    }
                }
            }
        }

        // As many lines as words of this many units a character take, broken at the spaces
        private static int Lines(string text, float character, float width)
        {
            int lines = 1;
            float used = 0f;
            foreach (string word in text.Split(' '))
            {
                float w = word.Length * character;
                Assert.LessOrEqual(w, width, word);
                if (used > 0f && used + character + w > width)
                {
                    lines++;
                    used = 0f;
                }
                used += (used > 0f ? character : 0f) + w;
            }
            return lines;
        }

        [Test]
        public void ACard_IsWhollyInSight_AsItsPictureFreezes_AndLongEnoughToRead()
        {
            foreach (UiFormat format in Formats)
            {
                foreach (bool phone in Versions)
                {
                    // The least a screen of each shape is high, in lines of the roll
                    UiScreen page = MenuLayout.BuildCredits(format, phone);
                    float high = format == UiFormat.Wide ? UiLayoutSolver.WideMinHeight : 1080f;
                    Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(page, format == UiFormat.Wide ? 2000f : 1080f, high);
                    MenuLayout.CastCardSize(format, phone, out _, out float card);
                    float line = card / CreditsCast.CardLines;
                    float half = rects[MenuLayout.CreditsRoll].H * 0.5f / line;

                    Assert.LessOrEqual(CreditsCast.FreezeBelow + CreditsCast.CardLines * 0.5f, half, $"{format} phone {phone}");
                    float seconds = (half + CreditsCast.FreezeBelow - CreditsCast.CardLines * 0.5f) / CreditRoll.LinesPerSecond;
                    Assert.Greater(seconds - CreditsCast.EpilogueFrom, 4.5f, $"{format} phone {phone}");
                }
            }
        }

        [Test]
        public void OneAtATime_TheyRideIn()
        {
            int first = new CreditsText(null).CastLine;
            Assert.Less(CreditsCast.SecondsSinceFreeze(0.0, first), -CreditsCast.EnterSeconds * 0.5f, "the first rides in too");
            for (double line = 0.0; line < CreditsCast.Count * CreditsCast.BlockLines; line += 0.1)
            {
                int riding = 0;
                for (int i = 0; i < CreditsCast.Count; i++)
                {
                    float t = CreditsCast.SecondsSinceFreeze(line, first + i * CreditsCast.BlockLines);
                    if (t >= -CreditsCast.EnterSeconds && t < 0f) riding++;
                }
                Assert.LessOrEqual(riding, 1);
            }
        }

        [Test]
        public void ThePose_StaysAsItFroze()
        {
            for (int i = 0; i < NpcArchetypes.Count; i++)
            {
                CastMember member = CreditsCast.Get(i);
                bool mirrored = CreditsCast.IsMirrored(i);
                NpcPoseInput at = CreditsCast.PoseAt(member, 0f, mirrored);
                Assert.AreEqual(at, CreditsCast.PoseAt(member, 5f, mirrored));
                Assert.AreEqual(NpcArchetypes.Get(member.Kind).Style, at.Style);
                Assert.AreEqual(member.Gesture == NpcGesture.None ? 0f : 1f, at.GestureWeight, 1e-5f);
                Assert.AreEqual(mirrored, at.Goofy);
                Assert.AreEqual(0f, CreditsCast.PoseAt(member, -1f, mirrored).GestureWeight, "they wave when they get there");
            }
            Assert.AreEqual(0f, CreditsCast.Flash(-0.01f));
            Assert.AreEqual(1f, CreditsCast.Flash(0f));
            Assert.AreEqual(0f, CreditsCast.Flash(CreditsCast.FlashSeconds));
        }
    }
}
