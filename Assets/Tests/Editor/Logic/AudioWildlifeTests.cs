using System;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The animals' sounds: every piece of wildlife news has a short call that carries like the
    /// toy sounds, the chased bear breathes from its roar until the chase ends, and only a bear
    /// tag makes the rider cheer.
    /// </summary>
    [TestFixture]
    public class AudioWildlifeTests
    {
        private const float LongestCall = 1.2f;   // s: every animal sound is a short toy call

        private static readonly SoundId[] AnimalSounds =
        {
            SoundId.BirdFlush, SoundId.ElkSnort, SoundId.ElkBugle, SoundId.ElkHooves, SoundId.BearHuff,
            SoundId.BearGrowl, SoundId.BearRoar, SoundId.BearStumble, SoundId.FoxYip, SoundId.FoxHide
        };

        /// <summary>The rabbits came in a later batch: theirs stand apart from the block above.</summary>
        private static readonly SoundId[] RabbitSounds = { SoundId.RabbitThump, SoundId.RabbitDash };
        private static readonly SoundId[] OwlSounds = { SoundId.OwlHoot, SoundId.OwlWings, SoundId.DogBark };

        /// <summary>...and the moose after them.</summary>
        private static readonly SoundId[] MooseSounds = { SoundId.MooseSnort, SoundId.MooseHooves, SoundId.MooseHit };

        private static bool IsAnimalSound(SoundId id)
        {
            return Array.IndexOf(AnimalSounds, id) >= 0 || Array.IndexOf(RabbitSounds, id) >= 0 || Array.IndexOf(MooseSounds, id) >= 0
                || Array.IndexOf(OwlSounds, id) >= 0;
        }

        private static WildlifeMoment[] Moments()
        {
            return (WildlifeMoment[])Enum.GetValues(typeof(WildlifeMoment));
        }

        private static AnimalCall Call(WildlifeMoment moment)
        {
            Assert.IsTrue(WildlifeSounds.TryGet(moment, out AnimalCall call), moment + " has no call");
            return call;
        }

        private static bool IsBearMoment(WildlifeMoment moment)
        {
            return moment.ToString().StartsWith("Bear");
        }

        private static void AssertCarriesLikeAToySound(CueSound sound, string what)
        {
            Assert.IsTrue((int)sound.Id >= 0 && (int)sound.Id < SoundSynth.Count, what);
            Assert.IsFalse(SoundSynth.IsLoop(sound.Id), what);

            Assert.Greater(sound.Volume, 0f, what);
            Assert.LessOrEqual(sound.Volume, 1f, what);

            Assert.LessOrEqual(sound.PitchLow, 1f, what);
            Assert.GreaterOrEqual(sound.PitchHigh, 1f, what);
            Assert.GreaterOrEqual(sound.PitchLow, 0.85f, what);
            Assert.LessOrEqual(sound.PitchHigh, 1.2f, what);

            Assert.Greater(sound.Near, 0f, what);
            Assert.Greater(sound.Far, sound.Near, what);
            Assert.GreaterOrEqual(sound.Gap, 0f, what);
            Assert.Less(sound.Gap, 1f, what);
        }

        // ------------------------------------------------------------------ the sounds

        [Test]
        public void EveryAnimalSound_IsAShortOneShot()
        {
            foreach (SoundId id in AnimalSounds.Concat(RabbitSounds).Concat(MooseSounds).Concat(OwlSounds))
            {
                Assert.IsFalse(SoundSynth.IsLoop(id), id.ToString());
                float seconds = (float)SoundSynth.Render(id).Length / SoundSynth.SampleRate;
                Assert.LessOrEqual(seconds, LongestCall, id + " is " + seconds.ToString("0.00") + " s");
            }
        }

        [Test]
        public void TheAnimalSounds_FollowTheGlacierAndPrecedeTheLoops()
        {
            // Appended after the last one-shot before them, so no earlier sound was re-seeded
            Assert.AreEqual((int)SoundId.CrevasseSquash + 1, (int)SoundId.BirdFlush);
            for (int i = 1; i < AnimalSounds.Length; i++)
            {
                Assert.AreEqual((int)AnimalSounds[i - 1] + 1, (int)AnimalSounds[i], AnimalSounds[i].ToString());
            }
            // The next batch's one-shots follow them, and still precede the loops
            Assert.AreEqual((int)SoundId.FoxHide + 1, (int)SoundId.EscapeRoar);
            Assert.AreEqual((int)SoundId.TillRing + 1, (int)SoundId.ChargeFull);
            Assert.AreEqual((int)SoundId.ChargeFull + 1, (int)SoundId.IceGroan);
            Assert.AreEqual((int)SoundId.WaterBob + 1, (int)SoundId.SkateScrape);
            Assert.AreEqual((int)SoundId.GoalHorn + 1, (int)SoundId.StoneClack);
            Assert.AreEqual((int)SoundId.StonePush + 1, (int)SoundId.BikeBell);
            Assert.AreEqual((int)SoundId.BikeClatter + 1, (int)SoundId.BeltOn);
            Assert.AreEqual((int)SoundId.BeltOn + 1, (int)SoundId.RabbitThump);
            Assert.AreEqual((int)SoundId.RabbitThump + 1, (int)SoundId.RabbitDash);
            // Then the plants' rustle and the hot springs' splash
            Assert.AreEqual((int)SoundId.RabbitDash + 1, (int)SoundId.PlantRustle);
            Assert.AreEqual((int)SoundId.PlantRustle + 1, (int)SoundId.SpringSplash);
            // The Sasquatch's meal, the jingle, the splat and the slip
            Assert.AreEqual((int)SoundId.SpringSplash + 1, (int)SoundId.SasquatchMunch);
            Assert.AreEqual((int)SoundId.SasquatchMunch + 1, (int)SoundId.SecretJingle);
            Assert.AreEqual((int)SoundId.SecretJingle + 1, (int)SoundId.BananaSplat);
            Assert.AreEqual((int)SoundId.BananaSplat + 1, (int)SoundId.PeelSlip);
            // The sleighs, the icicles, the mini games, the horn and a cleared gap
            Assert.AreEqual((int)SoundId.PeelSlip + 1, (int)SoundId.SleighBells);
            Assert.AreEqual((int)SoundId.SleighBells + 1, (int)SoundId.IcicleCrack);
            Assert.AreEqual((int)SoundId.IcicleCrack + 1, (int)SoundId.IcicleShatter);
            Assert.AreEqual((int)SoundId.IcicleShatter + 1, (int)SoundId.DartThrow);
            Assert.AreEqual((int)SoundId.DartThrow + 1, (int)SoundId.DartThud);
            Assert.AreEqual((int)SoundId.DartThud + 1, (int)SoundId.FishBite);
            Assert.AreEqual((int)SoundId.FishBite + 1, (int)SoundId.ReelClick);
            Assert.AreEqual((int)SoundId.ReelClick + 1, (int)SoundId.FishSplash);
            Assert.AreEqual((int)SoundId.FishSplash + 1, (int)SoundId.LineSnap);
            Assert.AreEqual((int)SoundId.LineSnap + 1, (int)SoundId.ToastFlare);
            Assert.AreEqual((int)SoundId.ToastFlare + 1, (int)SoundId.PuckSlide);
            Assert.AreEqual((int)SoundId.PuckSlide + 1, (int)SoundId.PuckKnock);
            Assert.AreEqual((int)SoundId.PuckKnock + 1, (int)SoundId.GauntletHorn);
            Assert.AreEqual((int)SoundId.GauntletHorn + 1, (int)SoundId.GapCleared);
            // The moose and the owls, and only then the loops
            Assert.AreEqual((int)SoundId.GapCleared + 1, (int)SoundId.MooseSnort);
            Assert.AreEqual((int)SoundId.MooseSnort + 1, (int)SoundId.MooseHooves);
            Assert.AreEqual((int)SoundId.MooseHooves + 1, (int)SoundId.MooseHit);
            Assert.AreEqual((int)SoundId.MooseHit + 1, (int)SoundId.OwlHoot);
            Assert.AreEqual((int)SoundId.OwlHoot + 1, (int)SoundId.OwlWings);
            Assert.AreEqual((int)SoundId.OwlWings + 1, (int)SoundId.DogBark);
            // ...the avalanche between them
            Assert.AreEqual((int)SoundId.DogBark + 1, (int)SoundId.AvalancheRush);
            Assert.AreEqual((int)SoundId.AvalancheRush + 1, (int)SoundId.WindLoop);
        }

        // ------------------------------------------------------------------ the news -> sound table

        [Test]
        public void EveryMoment_HasACall()
        {
            Assert.AreEqual(Moments().Length, WildlifeSounds.Count);
            foreach (WildlifeMoment moment in Moments())
            {
                Call(moment);
            }
        }

        [TestCase(WildlifeMoment.FlockFlushed, SoundId.BirdFlush)]
        [TestCase(WildlifeMoment.HerdAlerted, SoundId.ElkSnort)]
        [TestCase(WildlifeMoment.HerdScattered, SoundId.ElkHooves)]
        [TestCase(WildlifeMoment.FoxAlerted, SoundId.FoxYip)]
        [TestCase(WildlifeMoment.FoxHidden, SoundId.FoxHide)]
        [TestCase(WildlifeMoment.FoxBolted, SoundId.FoxYip)]
        [TestCase(WildlifeMoment.BearAppeared, SoundId.BearRoar)]
        [TestCase(WildlifeMoment.BearStumbled, SoundId.BearStumble)]
        [TestCase(WildlifeMoment.BearTagged, SoundId.BearGrowl)]
        [TestCase(WildlifeMoment.BearGotAway, SoundId.BearHuff)]
        [TestCase(WildlifeMoment.RabbitAlerted, SoundId.RabbitThump)]
        [TestCase(WildlifeMoment.RabbitBolted, SoundId.RabbitDash)]
        [TestCase(WildlifeMoment.RabbitVanished, SoundId.RabbitDash)]
        [TestCase(WildlifeMoment.MooseWarned, SoundId.MooseSnort)]
        [TestCase(WildlifeMoment.MooseCharged, SoundId.MooseHooves)]
        [TestCase(WildlifeMoment.MooseHit, SoundId.MooseHit)]
        [TestCase(WildlifeMoment.MooseLeft, SoundId.MooseHooves)]
        [TestCase(WildlifeMoment.OwlFlew, SoundId.OwlWings)]
        [TestCase(WildlifeMoment.OwlHooted, SoundId.OwlHoot)]
        [TestCase(WildlifeMoment.DogWoofed, SoundId.DogBark)]
        public void EachMoment_PlaysItsAnimalsCall(WildlifeMoment moment, SoundId expected)
        {
            Assert.AreEqual(expected, Call(moment).Sound.Id);
            Assert.IsTrue(IsAnimalSound(expected), expected + " is an animal sound");
        }

        [Test]
        public void EveryCall_CarriesLikeAToySound()
        {
            foreach (WildlifeMoment moment in Moments())
            {
                AnimalCall call = Call(moment);
                AssertCarriesLikeAToySound(call.Sound, moment.ToString());
                if (call.HasExtra) AssertCarriesLikeAToySound(call.Extra, moment + " (second call)");
            }
            AssertCarriesLikeAToySound(WildlifeSounds.Panting, "the bear's breathing");
            Assert.AreEqual(SoundId.BearHuff, WildlifeSounds.Panting.Id);
        }

        [Test]
        public void OnlyTheHerdsAlert_SometimesBringsTheBullsBugle()
        {
            foreach (WildlifeMoment moment in Moments())
            {
                AnimalCall call = Call(moment);
                if (moment != WildlifeMoment.HerdAlerted)
                {
                    Assert.IsFalse(call.HasExtra, moment.ToString());
                    continue;
                }

                // Sometimes, not always, after the snort, and rarely
                Assert.AreEqual(SoundId.ElkBugle, call.Extra.Id);
                Assert.Greater(call.ExtraChance, 0f);
                Assert.Less(call.ExtraChance, 1f);
                Assert.Greater(call.ExtraDelay, 0f);
                Assert.Greater(call.ExtraRest, 5f);
            }
        }

        [Test]
        public void TheBearsCalls_AreSaidByItsOwnVoice_AndTheOthersShareTheWorldVoices()
        {
            foreach (WildlifeMoment moment in Moments())
            {
                Assert.AreEqual(IsBearMoment(moment), Call(moment).OnBear, moment.ToString());
            }
        }

        [Test]
        public void RunningAnimals_TakeTheirCallsWithThem()
        {
            Assert.IsTrue(Call(WildlifeMoment.HerdScattered).Follows, "the hooves run off with the herd");
            Assert.IsTrue(Call(WildlifeMoment.FoxBolted).Follows, "the yip goes with the fox");
            Assert.IsFalse(Call(WildlifeMoment.FoxHidden).Follows, "a hidden fox lies still");
            Assert.IsTrue(Call(WildlifeMoment.RabbitBolted).Follows, "the scurry goes with the rabbit");
            Assert.IsFalse(Call(WildlifeMoment.RabbitVanished).Follows, "a rabbit in the snow is gone");
            Assert.IsTrue(Call(WildlifeMoment.MooseCharged).Follows, "the hooves come with the moose");
            Assert.IsTrue(Call(WildlifeMoment.MooseLeft).Follows, "... and go with it");
            Assert.IsFalse(Call(WildlifeMoment.MooseWarned).Follows, "it stands where it stamps");
        }

        [Test]
        public void TheMoosesWarning_CarriesAsFarAsItIsGiven()
        {
            // At the speeds that are ridden: whoever is warned hears it, on every difficulty
            CueSound warned = Call(WildlifeMoment.MooseWarned).Sound;
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                Assert.Greater(warned.Far, 1.8f * MooseRules.WarnRange(MooseLevel.For(difficulty), 35f), difficulty.ToString());
            }
            Assert.Greater(Call(WildlifeMoment.MooseCharged).Sound.Volume, Call(WildlifeMoment.MooseLeft).Sound.Volume, "coming is louder than going");
        }

        [Test]
        public void TheMoosesStamps_AreHeardWhenItsFootComesDown()
        {
            float[] snort = SoundSynth.Render(SoundId.MooseSnort);
            float first = CritterPose.StampSeconds * CritterPose.StampDown;
            for (int i = 0; i < 2; i++)
            {
                int at = (int)((first + i * CritterPose.StampSeconds) * SoundSynth.SampleRate);
                int span = SoundSynth.SampleRate / 25;
                Assert.Greater(Loudest(snort, at, span), 2f * Loudest(snort, at - span - 100, span), "stamp " + i);
            }
        }

        private static float Loudest(float[] sound, int from, int count)
        {
            float most = 0f;
            for (int i = from; i < from + count; i++) most = Math.Max(most, Math.Abs(sound[i]));
            return most;
        }

        [Test]
        public void TheRabbits_AreQuiet_AndHeardOnlyCloseBy()
        {
            foreach (WildlifeMoment moment in new[] { WildlifeMoment.RabbitAlerted, WildlifeMoment.RabbitBolted, WildlifeMoment.RabbitVanished })
            {
                CueSound sound = Call(moment).Sound;
                Assert.LessOrEqual(sound.Volume, 0.5f, moment.ToString());
                Assert.LessOrEqual(sound.Far, 45f, moment.ToString());
            }
            Assert.Less(Call(WildlifeMoment.RabbitVanished).Sound.PitchLow, Call(WildlifeMoment.RabbitBolted).Sound.PitchLow, "lower, into the snow");
        }

        [Test]
        public void AnOwlLeaves_AllButUnheard_AndItsHootCarriesFromItsBough()
        {
            AnimalCall flew = Call(WildlifeMoment.OwlFlew), hoot = Call(WildlifeMoment.OwlHooted);
            Assert.LessOrEqual(flew.Sound.Volume, 0.35f);
            Assert.LessOrEqual(flew.Sound.Far, 30f, "right under it, or not at all");
            Assert.IsTrue(flew.Follows);
            Assert.IsFalse(hoot.Follows);
            Assert.Greater(hoot.Sound.Far, 100f);
            Assert.LessOrEqual(hoot.Sound.Volume, 0.6f, "a soft one");
        }

        [Test]
        public void TheMoments_KeepTheirNumbers()
        {
            Assert.AreEqual(10, (int)WildlifeMoment.RabbitAlerted);
            Assert.AreEqual(11, (int)WildlifeMoment.RabbitBolted);
            Assert.AreEqual(12, (int)WildlifeMoment.RabbitVanished);
            Assert.AreEqual(13, (int)WildlifeMoment.MooseWarned);
            Assert.AreEqual(14, (int)WildlifeMoment.MooseCharged);
            Assert.AreEqual(15, (int)WildlifeMoment.MooseHit);
            Assert.AreEqual(16, (int)WildlifeMoment.MooseLeft);
            Assert.AreEqual(17, (int)WildlifeMoment.OwlFlew);
            Assert.AreEqual(18, (int)WildlifeMoment.OwlHooted);
            Assert.AreEqual(19, (int)WildlifeMoment.DogWoofed);
        }

        [Test]
        public void TheBearsStartleAndStumble_AreNeverDetuned()
        {
            // Scripted moments, like the dazed Sasquatch
            Assert.IsFalse(Call(WildlifeMoment.BearAppeared).Sound.Varies);
            Assert.IsFalse(Call(WildlifeMoment.BearStumbled).Sound.Varies);
        }

        [Test]
        public void OnlyABearTag_MakesTheRiderCheer()
        {
            foreach (WildlifeMoment moment in Moments())
            {
                Assert.AreEqual(moment == WildlifeMoment.BearTagged, Call(moment).Cheers, moment.ToString());
            }
        }

        [Test]
        public void TryGet_RejectsAValueThatIsNoMoment()
        {
            Assert.IsFalse(WildlifeSounds.TryGet((WildlifeMoment)(-1), out AnimalCall before));
            Assert.AreEqual(0f, before.Sound.Volume, "nothing to play");
            Assert.IsFalse(before.HasExtra);
            Assert.IsFalse(WildlifeSounds.TryGet((WildlifeMoment)WildlifeSounds.Count, out AnimalCall after));
            Assert.AreEqual(0f, after.Sound.Volume, "nothing to play");
            Assert.IsFalse(after.Cheers);
        }

        // ------------------------------------------------------------------ the bear's breathing

        [Test]
        public void Breathing_StartsWithTheChase_AfterTheRoar()
        {
            var panting = new BearPanting();
            Assert.IsFalse(panting.Update(0f, 10f, out _), "no chase, no breath");

            panting.Heard(WildlifeMoment.BearAppeared, 10f);
            Assert.IsTrue(panting.IsRunning);
            Assert.IsFalse(panting.Update(10f, 10f, out _), "the roar is heard out first");
            Assert.IsFalse(panting.Update(10f + BearPanting.RoarHold - 0.01f, 10f, out _));
            Assert.IsTrue(panting.Update(10f + BearPanting.RoarHold, 10f, out float volume));
            Assert.Greater(volume, 0f);
        }

        [TestCase(WildlifeMoment.BearTagged)]
        [TestCase(WildlifeMoment.BearGotAway)]
        public void Breathing_EndsWithTheChase(WildlifeMoment end)
        {
            var panting = new BearPanting();
            panting.Heard(WildlifeMoment.BearAppeared, 0f);
            Assert.IsTrue(panting.Update(5f, 30f, out _));

            Assert.IsTrue(BearPanting.Ends(end));
            panting.Heard(end, 5.5f);
            Assert.IsFalse(panting.IsRunning);
            Assert.IsFalse(panting.Update(100f, 30f, out _));
        }

        [Test]
        public void Breathing_IgnoresTheOtherAnimals()
        {
            var panting = new BearPanting();
            foreach (WildlifeMoment moment in Moments())
            {
                if (IsBearMoment(moment)) continue;

                Assert.IsFalse(BearPanting.Ends(moment), moment.ToString());
                panting.Heard(moment, 0f);
                Assert.IsFalse(panting.IsRunning, moment + " started the bear's breathing");
            }

            panting.Heard(WildlifeMoment.BearAppeared, 0f);
            foreach (WildlifeMoment moment in Moments())
            {
                if (!IsBearMoment(moment)) panting.Heard(moment, 1f);
            }
            Assert.IsTrue(panting.IsRunning, "the other animals ended the chase");
            Assert.IsTrue(panting.Update(BearPanting.RoarHold, 30f, out _), "the other animals moved the first breath");
        }

        [Test]
        public void Breathing_RepeatsEveryHalfSecondToASecond_QuickerAndLouderWhenClose()
        {
            float far = BearPanting.Interval(BearPanting.Closeness(500f));
            float near = BearPanting.Interval(BearPanting.Closeness(0f));
            Assert.AreEqual(1f, far, 1e-4f);
            Assert.AreEqual(0.6f, near, 1e-4f);

            float lastInterval = float.MaxValue;
            float lastVolume = 0f;
            for (float distance = 120f; distance >= 0f; distance -= 5f)
            {
                float closeness = BearPanting.Closeness(distance);
                float interval = BearPanting.Interval(closeness);
                float volume = BearPanting.Volume(closeness);

                Assert.GreaterOrEqual(interval, 0.6f - 1e-4f);
                Assert.LessOrEqual(interval, 1f + 1e-4f);
                Assert.LessOrEqual(interval, lastInterval, "slower as the rider closed in, at " + distance + " m");
                Assert.GreaterOrEqual(volume, lastVolume, "quieter as the rider closed in, at " + distance + " m");
                Assert.Greater(volume, 0f);
                Assert.LessOrEqual(volume, 1f);
                lastInterval = interval;
                lastVolume = volume;
            }
            Assert.Greater(BearPanting.Volume(1f), BearPanting.Volume(0f));
        }

        [Test]
        public void Breathing_KeepsItsPaceThroughTheChase()
        {
            var panting = new BearPanting();
            panting.Heard(WildlifeMoment.BearAppeared, 0f);

            // A frame every 1/60 s for 20 s, the rider closing from 100 m to 0
            float last = float.NaN;
            int huffs = 0;
            for (int frame = 0; frame < 1200; frame++)
            {
                float time = frame / 60f;
                float distance = 100f - 5f * time;
                if (!panting.Update(time, distance, out float volume)) continue;

                if (!float.IsNaN(last))
                {
                    float gap = time - last;
                    Assert.GreaterOrEqual(gap, 0.6f - 1e-3f, "huffs at " + last + " and " + time + " s");
                    Assert.LessOrEqual(gap, 1f + 1f / 60f + 1e-3f, "huffs at " + last + " and " + time + " s");
                }
                last = time;
                huffs++;
            }
            Assert.Greater(huffs, 18);
            Assert.Less(huffs, 33);
        }

        [Test]
        public void Breathing_WaitsForAStumbleToBeHeard()
        {
            var panting = new BearPanting();
            panting.Heard(WildlifeMoment.BearAppeared, 0f);
            Assert.IsTrue(panting.Update(BearPanting.RoarHold, 50f, out _));

            panting.Heard(WildlifeMoment.BearStumbled, 1.2f);
            Assert.IsFalse(panting.Update(1.2f + BearPanting.StumbleHold - 0.01f, 50f, out _));
            Assert.IsTrue(panting.Update(1.2f + BearPanting.StumbleHold, 50f, out _));

            // A stumble with no chase on starts nothing
            var idle = new BearPanting();
            idle.Heard(WildlifeMoment.BearStumbled, 0f);
            Assert.IsFalse(idle.IsRunning);
        }

        [Test]
        public void Breathing_StopsWhenTheBearIsGone_AndANewChaseStartsAfresh()
        {
            var panting = new BearPanting();
            panting.Heard(WildlifeMoment.BearAppeared, 0f);
            panting.Stop();
            Assert.IsFalse(panting.Update(10f, 10f, out _));

            panting.Heard(WildlifeMoment.BearAppeared, 20f);
            Assert.IsFalse(panting.Update(20f, 10f, out _));
            Assert.IsTrue(panting.Update(20f + BearPanting.RoarHold, 10f, out _));
        }

        [Test]
        public void Breathing_EndsWithAChaseThatEndsWithNoNews()
        {
            Assert.IsTrue(BearPanting.StillChased(true, true));
            Assert.IsFalse(BearPanting.StillChased(false, true), "the bear was put away");
            Assert.IsFalse(BearPanting.StillChased(true, false), "the bear is on the slope with no chase on");
            Assert.IsFalse(BearPanting.StillChased(false, false));

            // As GameAudioDirector follows it, a frame every 1/60 s: a chase from 0 s; at 5 s a
            // scripted bear takes the chased one's place (the same pooled bear, on the slope again
            // at once, waiting: no news); at 8 s it startles
            var panting = new BearPanting();
            bool following = false;
            var huffs = new int[3];     // in the first chase, while the new bear waits, in its chase
            for (int frame = 0; frame < 720; frame++)
            {
                float time = frame / 60f;
                int part = time < 5f ? 0 : (time < 8f ? 1 : 2);
                if (frame == 0 || frame == 480)
                {
                    panting.Heard(WildlifeMoment.BearAppeared, time);
                    following = true;
                }

                if (following && !BearPanting.StillChased(true, part != 1)) following = false;
                if (!following)
                {
                    panting.Stop();
                    continue;
                }

                if (panting.Update(time, 20f, out _)) huffs[part]++;
            }

            Assert.Greater(huffs[0], 0, "the first chase breathes");
            Assert.AreEqual(0, huffs[1], "the bear waiting in the chased one's place breathed");
            Assert.Greater(huffs[2], 0, "the new bear breathes once it startles");
        }

        [Test]
        public void Closeness_HandlesAMissingDistance()
        {
            Assert.AreEqual(0f, BearPanting.Closeness(float.NaN));
            Assert.AreEqual(0f, BearPanting.Closeness(float.MaxValue));
            Assert.AreEqual(0f, BearPanting.Closeness(float.PositiveInfinity));
            Assert.AreEqual(1f, BearPanting.Closeness(-5f));
        }

        // ------------------------------------------------------------------ the rider's cheer

        [Test]
        public void ABearTag_MakesTheRiderCheerBig_AfterTheGrowlStarts()
        {
            var mood = new RiderMood();
            mood.BearTagged(10f);
            Assert.AreEqual(RiderLine.None, mood.Update(10f));
            Assert.AreEqual(RiderLine.BigCheer, mood.Update(10f + RiderMood.CheerDelay));
            Assert.AreEqual(RiderLine.None, mood.Update(20f), "once");
        }

        [Test]
        public void ABearTag_IsCheeredEvenRightAfterATrick()
        {
            var mood = new RiderMood();
            mood.TrickLanded(0f, "Backflip", 800, 1);
            Assert.AreEqual(RiderLine.SmallCheer, mood.Update(RiderMood.CheerDelay));

            mood.BearTagged(1f);
            Assert.AreEqual(RiderLine.BigCheer, mood.Update(1f + RiderMood.CheerDelay));

            // ... and the trick cheers rest after it as after any cheer
            mood.TrickLanded(2f, "Frontflip", 9000, 5);
            Assert.AreEqual(RiderLine.None, mood.Update(3f));
        }

        [Test]
        public void ABearTag_ReplacesAWaitingSmallCheer_ButNotAGasp()
        {
            var mood = new RiderMood();
            mood.TrickLanded(0f, "Backflip", 800, 1);
            mood.BearTagged(0.05f);
            Assert.AreEqual(RiderLine.BigCheer, mood.Update(1f));

            mood.Reset();
            mood.SasquatchAppeared(0f);
            mood.BearTagged(0.1f);
            Assert.AreEqual(RiderLine.Gasp, mood.Update(RiderMood.RoarGaspDelay));
        }

        [Test]
        public void ABearTag_IsNotCheeredDownACrevasse()
        {
            var mood = new RiderMood();
            mood.Fell();
            mood.BearTagged(1f);
            Assert.AreEqual(RiderLine.None, mood.Update(2f));
        }
    }
}
