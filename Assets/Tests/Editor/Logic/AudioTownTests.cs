using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The town's bells and this batch's sounds.</summary>
    [TestFixture]
    public class AudioTownTests
    {
        private static readonly SoundId[] NewSounds =
        {
            SoundId.EscapeRoar, SoundId.Stomp, SoundId.PerfectPop, SoundId.GatePass,
            SoundId.GateMiss, SoundId.CarHorn, SoundId.PlowScrape, SoundId.TownBells
        };

        [Test]
        public void TheBells_RingEverySevenToTwelveSeconds_TheSameEachRun()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                for (int count = 0; count < 40; count++)
                {
                    float gap = TownSounds.NextBellGap(seed, count);
                    Assert.That(gap, Is.InRange(7f, 12f));
                    Assert.AreEqual(gap, TownSounds.NextBellGap(seed, count));
                }
            }
            Assert.AreNotEqual(TownSounds.NextBellGap(1, 0), TownSounds.NextBellGap(1, 1));
        }

        [Test]
        public void TheNewSounds_AreOneShotsBeforeTheLoops()
        {
            for (int i = 0; i < NewSounds.Length; i++)
            {
                Assert.IsFalse(SoundSynth.IsLoop(NewSounds[i]), NewSounds[i].ToString());
                Assert.Less((int)NewSounds[i], (int)SoundId.WindLoop);
                if (i > 0) Assert.AreEqual((int)NewSounds[i - 1] + 1, (int)NewSounds[i]);
            }
        }

        [Test]
        public void OnlyTheTownsClips_WaitForTheTown()
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                bool town = id == SoundId.CarHorn || id == SoundId.PlowScrape || id == SoundId.TownBells;
                Assert.AreEqual(town, TownSounds.IsTownClip(id), id.ToString());
            }
        }
    }
}
