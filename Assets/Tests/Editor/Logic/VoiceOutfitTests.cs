using System;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Every outfit has a voice of its own: its own cheers where it has them, and the shared
    /// lines (gasp, yelp, oof, phew, scream) at a pitch far enough from every other outfit's to
    /// tell them apart, whatever plastic the toy soldier is moulded in.
    /// </summary>
    [TestFixture]
    public class VoiceOutfitTests
    {
        // The smallest step the ear reliably hears as a different voice rather than the same one
        private static readonly double Semitone = Math.Pow(2.0, 1.0 / 12.0);

        private static readonly RiderLine[] SharedLines =
        {
            RiderLine.Phew, RiderLine.Oof, RiderLine.Gasp, RiderLine.Yelp, RiderLine.FallScream
        };

        private static RiderSkinType[] Skins()
        {
            return (RiderSkinType[])Enum.GetValues(typeof(RiderSkinType));
        }

        private static ToyColor[] Colors()
        {
            return (ToyColor[])Enum.GetValues(typeof(ToyColor));
        }

        private static RiderLine[] Lines()
        {
            return (RiderLine[])Enum.GetValues(typeof(RiderLine));
        }

        private static double Ratio(float a, float b)
        {
            return Math.Max(a, b) / Math.Min(a, b);
        }

        // Two clips sound like different voices: different recordings, or one played far enough apart
        private static bool SoundApart(VoiceClip a, VoiceClip b)
        {
            return a.Id != b.Id || Ratio(a.Pitch, b.Pitch) >= Semitone - 1e-4;
        }

        [Test]
        public void EveryOutfit_HasAVoice_InOutfitOrder()
        {
            RiderSkinType[] skins = Skins();
            Assert.AreEqual(skins.Length, RiderVoices.Profiles.Length);
            for (int i = 0; i < skins.Length; i++)
            {
                Assert.AreEqual(skins[i], RiderVoices.Profiles[i].Skin, "profile " + i);
                Assert.AreSame(RiderVoices.Profiles[i], RiderVoices.For(skins[i]));
            }
        }

        [Test]
        public void EveryLine_IsAOneShotAtAVoiceLikePitch()
        {
            foreach (RiderSkinType skin in Skins())
            {
                foreach (ToyColor color in Colors())
                {
                    foreach (RiderLine line in Lines())
                    {
                        if (line == RiderLine.None) continue;

                        VoiceClip clip = RiderVoices.Line(skin, color, line);
                        string what = skin + " " + color + " " + line;
                        Assert.IsFalse(clip.IsEmpty, what + " says nothing");
                        Assert.IsTrue((int)clip.Id >= 0 && (int)clip.Id < SoundSynth.Count, what + " plays no sound");
                        Assert.IsFalse(SoundSynth.IsLoop(clip.Id), what + " plays a loop");

                        // Far beyond this a playback-rate shift stops sounding like a person
                        Assert.GreaterOrEqual(clip.Pitch, 0.7f, what);
                        Assert.LessOrEqual(clip.Pitch, 1.4f, what);
                    }
                }
            }
        }

        [Test]
        public void None_SaysNothing()
        {
            foreach (RiderSkinType skin in Skins())
            {
                Assert.IsTrue(RiderVoices.Line(skin, ToyColor.Green, RiderLine.None).IsEmpty, skin.ToString());
                Assert.IsTrue(RiderVoices.For(skin).Line(RiderLine.None).IsEmpty, skin.ToString());
            }
            Assert.IsTrue(default(VoiceClip).IsEmpty);
        }

        [Test]
        public void SharedLines_TellEveryOutfitApart_WhateverTheToyColour()
        {
            RiderSkinType[] skins = Skins();
            foreach (RiderLine line in SharedLines)
            {
                foreach (ToyColor color in Colors())
                {
                    for (int a = 0; a < skins.Length; a++)
                    {
                        for (int b = a + 1; b < skins.Length; b++)
                        {
                            VoiceClip first = RiderVoices.Line(skins[a], color, line);
                            VoiceClip second = RiderVoices.Line(skins[b], color, line);
                            Assert.IsTrue(SoundApart(first, second),
                                skins[a] + " and " + skins[b] + " sound alike saying " + line + " (" + color + ")");
                        }
                    }
                }
            }
        }

        [Test]
        public void Cheers_AreEachOutfitsOwn()
        {
            RiderSkinType[] skins = Skins();
            foreach (ToyColor color in Colors())
            {
                for (int a = 0; a < skins.Length; a++)
                {
                    for (int b = a + 1; b < skins.Length; b++)
                    {
                        string pair = skins[a] + " and " + skins[b] + " (" + color + ")";
                        Assert.IsTrue(SoundApart(RiderVoices.Line(skins[a], color, RiderLine.SmallCheer),
                            RiderVoices.Line(skins[b], color, RiderLine.SmallCheer)), pair + " cheer alike");
                        Assert.IsTrue(SoundApart(RiderVoices.Line(skins[a], color, RiderLine.BigCheer),
                            RiderVoices.Line(skins[b], color, RiderLine.BigCheer)), pair + " cheer big alike");
                    }
                }
            }
        }

        [Test]
        public void EachOutfit_CheersInCharacter()
        {
            Assert.AreEqual(SoundId.CheerSmall, RiderVoices.For(RiderSkinType.Classic).SmallCheer.Id);
            Assert.AreEqual(SoundId.CheerBig, RiderVoices.For(RiderSkinType.Classic).BigCheer.Id);

            Assert.AreEqual(SoundId.SoldierHup, RiderVoices.For(RiderSkinType.ToySoldier).SmallCheer.Id);
            Assert.AreEqual(SoundId.SoldierHooAh, RiderVoices.For(RiderSkinType.ToySoldier).BigCheer.Id);
            Assert.AreEqual(SoundId.HeroHyah, RiderVoices.For(RiderSkinType.SpikyMerc).SmallCheer.Id);
            Assert.AreEqual(SoundId.BunnySqueak, RiderVoices.For(RiderSkinType.SnowBunny).SmallCheer.Id);
            Assert.AreEqual(SoundId.HikerYooHoo, RiderVoices.For(RiderSkinType.LostHiker).BigCheer.Id);
            Assert.AreEqual(SoundId.NeonWhoo, RiderVoices.For(RiderSkinType.NeonRad).BigCheer.Id);

            // The gruff soldier speaks lowest, the bunny highest
            foreach (RiderSkinType skin in Skins())
            {
                float pitch = RiderVoices.For(skin).Pitch;
                if (skin != RiderSkinType.ToySoldier) Assert.Greater(pitch, RiderVoices.For(RiderSkinType.ToySoldier).Pitch, skin.ToString());
                if (skin != RiderSkinType.SnowBunny) Assert.Less(pitch, RiderVoices.For(RiderSkinType.SnowBunny).Pitch, skin.ToString());
            }
        }

        [Test]
        public void SharedLines_PlayTheSharedClipsAtTheOutfitsPitch()
        {
            foreach (RiderSkinType skin in Skins())
            {
                RiderVoiceProfile profile = RiderVoices.For(skin);
                Assert.AreEqual(new VoiceClip(SoundId.Phew, profile.Pitch), profile.Line(RiderLine.Phew), skin.ToString());
                Assert.AreEqual(new VoiceClip(SoundId.Oof, profile.Pitch), profile.Line(RiderLine.Oof), skin.ToString());
                Assert.AreEqual(new VoiceClip(SoundId.FearGasp, profile.Pitch), profile.Line(RiderLine.Gasp), skin.ToString());
                Assert.AreEqual(new VoiceClip(SoundId.FearYelp, profile.Pitch), profile.Line(RiderLine.Yelp), skin.ToString());
                Assert.AreEqual(new VoiceClip(SoundId.FallScream, profile.Pitch), profile.Line(RiderLine.FallScream), skin.ToString());
                Assert.AreEqual(profile.SmallCheer, profile.Line(RiderLine.SmallCheer), skin.ToString());
                Assert.AreEqual(profile.BigCheer, profile.Line(RiderLine.BigCheer), skin.ToString());
            }
        }

        [Test]
        public void ToyColour_TunesOnlyTheOutfitsThatUseIt()
        {
            ToyColor[] colors = Colors();
            foreach (RiderSkinType skin in Skins())
            {
                bool usesColor = Cosmetics.RiderSkin(skin).UsesToyColor;
                foreach (RiderLine line in Lines())
                {
                    if (line == RiderLine.None) continue;

                    VoiceClip green = RiderVoices.Line(skin, ToyColor.Green, line);
                    for (int i = 0; i < colors.Length; i++)
                    {
                        VoiceClip clip = RiderVoices.Line(skin, colors[i], line);
                        Assert.AreEqual(green.Id, clip.Id, skin + " " + colors[i] + " " + line);
                        if (!usesColor) Assert.AreEqual(green.Pitch, clip.Pitch, skin + " " + colors[i] + " " + line);
                    }
                }

                if (!usesColor) continue;

                // Each plastic gives its soldier a voice of its own, a little apart from the others
                for (int a = 0; a < colors.Length; a++)
                {
                    for (int b = a + 1; b < colors.Length; b++)
                    {
                        float first = RiderVoices.Line(skin, colors[a], RiderLine.Gasp).Pitch;
                        float second = RiderVoices.Line(skin, colors[b], RiderLine.Gasp).Pitch;
                        Assert.Greater(Ratio(first, second), 1.01, colors[a] + " and " + colors[b]);
                    }
                }
            }
        }

        [Test]
        public void ValuesThatAreNoOutfitOrColour_FallBackToTheDefaults()
        {
            var unknownSkin = (RiderSkinType)99;
            var unknownColor = (ToyColor)99;

            Assert.AreSame(RiderVoices.For(RiderSkinType.Classic), RiderVoices.For(unknownSkin));
            Assert.AreSame(RiderVoices.For(RiderSkinType.Classic), RiderVoices.For((RiderSkinType)(-1)));
            Assert.AreEqual(RiderVoices.Line(RiderSkinType.Classic, ToyColor.Green, RiderLine.Gasp),
                RiderVoices.Line(unknownSkin, ToyColor.Green, RiderLine.Gasp));

            Assert.AreEqual(1f, RiderVoices.ColorPitch(unknownColor));
            Assert.AreEqual(1f, RiderVoices.ColorPitch((ToyColor)(-1)));
            Assert.AreEqual(RiderVoices.Line(RiderSkinType.ToySoldier, ToyColor.Green, RiderLine.Yelp),
                RiderVoices.Line(RiderSkinType.ToySoldier, unknownColor, RiderLine.Yelp), "an unknown plastic is green");
        }
    }
}
