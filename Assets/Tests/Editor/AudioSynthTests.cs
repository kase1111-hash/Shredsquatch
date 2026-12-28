using System;
using System.Text;
using NUnit.Framework;
using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The procedural audio library. Nothing here can be checked by ear in CI, so every sound
    /// effect, loop and music track is rendered and held to numeric criteria: mix level,
    /// length, click-free edges, seamless wrap and bit-exact repeatability.
    /// </summary>
    [TestFixture]
    public class AudioSynthTests
    {
        private sealed class Spec
        {
            public readonly SoundId Id;
            public readonly float MinSeconds;
            public readonly float MaxSeconds;
            public readonly float Peak;

            public Spec(SoundId id, float minSeconds, float maxSeconds, float peak)
            {
                Id = id;
                MinSeconds = minSeconds;
                MaxSeconds = maxSeconds;
                Peak = peak;
            }
        }

        // The mix table: allowed length in seconds and peak level of every sound, in enum order.
        // Loops have one exact length.
        private static readonly Spec[] Specs =
        {
            new Spec(SoundId.Jump, 0.25f, 0.35f, 0.7f),
            new Spec(SoundId.LandSoft, 0.3f, 0.4f, 0.75f),
            new Spec(SoundId.LandHard, 0.4f, 0.55f, 0.9f),
            new Spec(SoundId.Crash, 0.9f, 1.2f, 0.95f),
            new Spec(SoundId.Recover, 0.35f, 0.5f, 0.5f),
            new Spec(SoundId.NearMiss, 0.3f, 0.45f, 0.6f),

            new Spec(SoundId.GrabStart, 0.08f, 0.14f, 0.5f),
            new Spec(SoundId.TrickSmall, 0.3f, 0.45f, 0.6f),
            new Spec(SoundId.TrickBig, 0.6f, 0.9f, 0.7f),
            new Spec(SoundId.ComboUp, 0.15f, 0.25f, 0.55f),
            new Spec(SoundId.GrindStart, 0.2f, 0.3f, 0.7f),
            new Spec(SoundId.GrindEnd, 0.2f, 0.35f, 0.55f),
            new Spec(SoundId.GrindFail, 0.35f, 0.5f, 0.65f),

            new Spec(SoundId.Coin, 0.12f, 0.2f, 0.45f),
            new Spec(SoundId.GoldenBoardOn, 0.6f, 0.9f, 0.65f),
            new Spec(SoundId.NitroOn, 0.6f, 0.9f, 0.75f),
            new Spec(SoundId.RepellentOn, 0.5f, 0.8f, 0.6f),
            new Spec(SoundId.PowerupExpire, 0.2f, 0.35f, 0.45f),

            new Spec(SoundId.SasquatchRoar, 1.8f, 2.4f, 0.95f),
            new Spec(SoundId.SasquatchGrowl, 0.7f, 1f, 0.8f),
            new Spec(SoundId.SasquatchFootstep, 0.25f, 0.4f, 0.85f),
            new Spec(SoundId.SasquatchCatch, 1.3f, 1.8f, 0.98f),
            new Spec(SoundId.Heartbeat, 0.45f, 0.6f, 0.7f),

            new Spec(SoundId.UiMove, 0.03f, 0.06f, 0.3f),
            new Spec(SoundId.UiSelect, 0.12f, 0.2f, 0.45f),
            new Spec(SoundId.UiBack, 0.1f, 0.18f, 0.4f),
            new Spec(SoundId.UiPause, 0.15f, 0.25f, 0.4f),
            new Spec(SoundId.RunStart, 0.6f, 0.9f, 0.7f),
            new Spec(SoundId.GameOver, 1.2f, 1.8f, 0.75f),
            new Spec(SoundId.NewBest, 0.9f, 1.3f, 0.7f),
            new Spec(SoundId.Achievement, 0.6f, 0.9f, 0.6f),

            new Spec(SoundId.BoulderWarning, 0.35f, 0.5f, 0.7f),
            new Spec(SoundId.BoulderImpact, 0.8f, 1.2f, 0.95f),
            new Spec(SoundId.GustWarning, 0.6f, 0.9f, 0.6f),

            new Spec(SoundId.CheerSmall, 0.35f, 0.5f, 0.55f),
            new Spec(SoundId.CheerBig, 0.7f, 0.9f, 0.65f),
            new Spec(SoundId.FearGasp, 0.3f, 0.4f, 0.5f),
            new Spec(SoundId.FearYelp, 0.28f, 0.4f, 0.6f),
            new Spec(SoundId.Oof, 0.18f, 0.26f, 0.6f),
            new Spec(SoundId.FallScream, 1.4f, 1.8f, 0.7f),
            new Spec(SoundId.Phew, 0.4f, 0.55f, 0.45f),
            new Spec(SoundId.SoldierHup, 0.16f, 0.24f, 0.55f),
            new Spec(SoundId.SoldierHooAh, 0.55f, 0.7f, 0.65f),
            new Spec(SoundId.BunnySqueak, 0.28f, 0.36f, 0.5f),
            new Spec(SoundId.HikerYooHoo, 0.7f, 0.85f, 0.6f),
            new Spec(SoundId.HeroHyah, 0.25f, 0.35f, 0.6f),
            new Spec(SoundId.NeonWhoo, 0.5f, 0.7f, 0.6f),

            new Spec(SoundId.SnowballThrow, 0.18f, 0.26f, 0.45f),
            new Spec(SoundId.ToyGunPop, 0.1f, 0.16f, 0.5f),
            new Spec(SoundId.SnowballHit, 0.25f, 0.35f, 0.6f),
            new Spec(SoundId.PelletHit, 0.07f, 0.12f, 0.45f),
            new Spec(SoundId.ScorePop, 0.12f, 0.2f, 0.5f),
            new Spec(SoundId.BalloonPop, 0.25f, 0.4f, 0.8f),
            new Spec(SoundId.SnowmanTopple, 0.9f, 1.2f, 0.75f),
            new Spec(SoundId.SignClang, 0.6f, 0.9f, 0.65f),
            new Spec(SoundId.SignKnock, 0.25f, 0.4f, 0.6f),
            new Spec(SoundId.LightsOut, 0.6f, 0.9f, 0.55f),
            new Spec(SoundId.AimIn, 0.06f, 0.12f, 0.35f),
            new Spec(SoundId.ViewSwitch, 0.2f, 0.3f, 0.35f),

            // Babble lengths follow the syllables the seed picks, so their ranges are wide
            new Spec(SoundId.NpcChatterLow, 0.5f, 1f, 0.6f),
            new Spec(SoundId.NpcChatterHigh, 0.5f, 1f, 0.6f),
            new Spec(SoundId.NpcCheerLow, 0.5f, 1f, 0.6f),
            new Spec(SoundId.NpcCheerHigh, 0.5f, 1f, 0.6f),
            new Spec(SoundId.NpcAngryLow, 0.4f, 0.9f, 0.7f),
            new Spec(SoundId.NpcAngryHigh, 0.4f, 0.9f, 0.7f),
            new Spec(SoundId.NpcScaredLow, 0.4f, 0.9f, 0.6f),
            new Spec(SoundId.NpcScaredHigh, 0.4f, 0.9f, 0.6f),
            new Spec(SoundId.NpcWhoosh, 0.4f, 0.6f, 0.55f),

            new Spec(SoundId.SasquatchDazed, 1.3f, 1.6f, 0.85f),
            new Spec(SoundId.CrevasseCreak, 1f, 1.4f, 0.7f),
            new Spec(SoundId.CrevasseFall, 1.8f, 2.2f, 0.8f),
            new Spec(SoundId.CrevasseSquash, 0.8f, 1.1f, 0.95f),

            // The animals: short, so they can play often out in the world
            new Spec(SoundId.BirdFlush, 0.75f, 0.95f, 0.6f),
            new Spec(SoundId.ElkSnort, 0.36f, 0.48f, 0.6f),
            new Spec(SoundId.ElkBugle, 1.05f, 1.2f, 0.7f),
            new Spec(SoundId.ElkHooves, 0.72f, 0.88f, 0.75f),
            new Spec(SoundId.BearHuff, 0.4f, 0.5f, 0.6f),
            new Spec(SoundId.BearGrowl, 0.75f, 0.95f, 0.75f),
            new Spec(SoundId.BearRoar, 1f, 1.2f, 0.9f),
            new Spec(SoundId.BearStumble, 0.75f, 0.95f, 0.75f),
            new Spec(SoundId.FoxYip, 0.32f, 0.4f, 0.5f),
            new Spec(SoundId.FoxHide, 0.32f, 0.4f, 0.4f),
            new Spec(SoundId.EscapeRoar, 2.3f, 2.5f, 0.7f),
            new Spec(SoundId.Stomp, 0.3f, 0.4f, 0.9f),
            new Spec(SoundId.PerfectPop, 0.24f, 0.32f, 0.6f),
            new Spec(SoundId.GatePass, 0.2f, 0.25f, 0.55f),
            new Spec(SoundId.GateMiss, 0.27f, 0.33f, 0.5f),
            new Spec(SoundId.CarHorn, 0.5f, 0.6f, 0.8f),
            new Spec(SoundId.PlowScrape, 1.5f, 1.7f, 0.7f),
            new Spec(SoundId.TownBells, 2.1f, 2.3f, 0.5f),
            new Spec(SoundId.TillPrint, 0.1f, 0.14f, 0.35f),
            new Spec(SoundId.TillRing, 0.8f, 1f, 0.5f),
            new Spec(SoundId.ChargeFull, 0.05f, 0.09f, 0.25f),
            new Spec(SoundId.IceGroan, 0.8f, 1f, 0.6f),
            new Spec(SoundId.IceCrack, 0.12f, 0.25f, 0.6f),
            new Spec(SoundId.IceBreak, 0.7f, 0.9f, 0.8f),
            new Spec(SoundId.WaterBob, 0.7f, 0.9f, 0.5f),

            new Spec(SoundId.SkateScrape, 0.3f, 0.34f, 0.45f),
            new Spec(SoundId.StickTap, 0.14f, 0.18f, 0.6f),
            new Spec(SoundId.PuckHit, 0.28f, 0.32f, 0.8f),
            new Spec(SoundId.GoalHorn, 1.4f, 1.6f, 0.7f),
            new Spec(SoundId.StoneClack, 0.35f, 0.45f, 0.8f),
            new Spec(SoundId.StonePush, 0.5f, 0.65f, 0.5f),
            new Spec(SoundId.BikeBell, 0.45f, 0.55f, 0.45f),
            new Spec(SoundId.BikeClatter, 0.4f, 0.5f, 0.55f),
            new Spec(SoundId.BeltOn, 0.5f, 0.6f, 0.45f),
            new Spec(SoundId.RabbitThump, 0.2f, 0.28f, 0.5f),
            new Spec(SoundId.RabbitDash, 0.32f, 0.4f, 0.45f),
            new Spec(SoundId.PlantRustle, 0.25f, 0.35f, 0.4f),
            new Spec(SoundId.SpringSplash, 0.55f, 0.7f, 0.65f),
            new Spec(SoundId.SasquatchMunch, 2.8f, 3.1f, 0.85f),
            new Spec(SoundId.SecretJingle, 1.4f, 1.6f, 0.5f),
            new Spec(SoundId.BananaSplat, 0.28f, 0.34f, 0.65f),
            new Spec(SoundId.PeelSlip, 0.65f, 0.75f, 0.42f),
            new Spec(SoundId.SleighBells, 1.6f, 1.75f, 0.5f),
            new Spec(SoundId.IcicleCrack, 0.8f, 0.9f, 0.7f),
            new Spec(SoundId.IcicleShatter, 1f, 1.2f, 0.8f),
            new Spec(SoundId.DartThrow, 0.15f, 0.2f, 0.35f),
            new Spec(SoundId.DartThud, 0.2f, 0.28f, 0.7f),
            new Spec(SoundId.FishBite, 0.5f, 0.65f, 0.6f),
            new Spec(SoundId.ReelClick, 0.04f, 0.06f, 0.35f),
            new Spec(SoundId.FishSplash, 0.8f, 1f, 0.7f),
            new Spec(SoundId.LineSnap, 0.45f, 0.55f, 0.6f),
            new Spec(SoundId.ToastFlare, 0.9f, 1f, 0.6f),
            new Spec(SoundId.PuckSlide, 1.1f, 1.2f, 0.4f),
            new Spec(SoundId.PuckKnock, 0.3f, 0.4f, 0.7f),
            new Spec(SoundId.GauntletHorn, 1.85f, 2.05f, 0.75f),
            new Spec(SoundId.GapCleared, 0.6f, 0.8f, 0.4f),
            new Spec(SoundId.MooseSnort, 0.95f, 1.15f, 0.7f),
            new Spec(SoundId.MooseHooves, 0.95f, 1.15f, 0.75f),
            new Spec(SoundId.MooseHit, 0.55f, 0.65f, 0.8f),
            new Spec(SoundId.OwlHoot, 1.1f, 1.2f, 0.5f),
            new Spec(SoundId.OwlWings, 0.7f, 0.8f, 0.22f),
            new Spec(SoundId.DogBark, 0.6f, 0.75f, 0.6f),
            new Spec(SoundId.AvalancheRush, 2.8f, 3.2f, 0.9f),

            new Spec(SoundId.WindLoop, 4f, 4f, 0.5f),
            new Spec(SoundId.SnowLoop, 2f, 2f, 0.5f),
            new Spec(SoundId.GrindLoop, 2f, 2f, 0.6f),
            new Spec(SoundId.BreathLoop, 2.4f, 2.4f, 0.6f),
            new Spec(SoundId.RumbleLoop, 3f, 3f, 0.7f),
            new Spec(SoundId.IceLoop, 2f, 2f, 0.5f),
            new Spec(SoundId.StoneLoop, 2f, 2f, 0.5f),
            new Spec(SoundId.SweepLoop, 2f, 2f, 0.5f),
            new Spec(SoundId.BeltLoop, 2f, 2f, 0.5f),
            new Spec(SoundId.StormLoop, 6f, 6f, 0.6f)
        };

        private const float PeakTolerance = 0.03f;
        private const float MusicPeakTolerance = 0.05f;
        private const float MaxDcOffset = 0.01f;
        private const float OnsetSeconds = 0.01f;
        private const float OnsetFraction = 0.05f;
        private const int TailSamples = 32;
        private const float TailLevel = 0.004f;
        private const float SeamStepRatio = 3f;
        private const float SeamWindowSeconds = 0.05f;
        private const float SeamLevelDb = 6f;

        // Rendering is deterministic (asserted below), so each sound is rendered once and shared
        private static readonly float[][] SoundCache = new float[SoundSynth.Count][];
        private static readonly float[][] MusicCache = new float[Enum.GetValues(typeof(MusicTrack)).Length][];

        private static float[] Sound(SoundId id)
        {
            int index = (int)id;
            if (SoundCache[index] == null) SoundCache[index] = SoundSynth.Render(id);
            return SoundCache[index];
        }

        private static float[] Music(MusicTrack track)
        {
            int index = (int)track;
            if (MusicCache[index] == null) MusicCache[index] = RenderMusic(track, 64);
            return MusicCache[index];
        }

        private static float[] RenderMusic(MusicTrack track, int budget)
        {
            var renderer = new MusicRenderer(track);
            while (!renderer.Step(budget))
            {
            }
            return renderer.Samples;
        }

        // ------------------------------------------------------------------ measurements

        private static float Peak(float[] samples)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }
            return peak;
        }

        private static double RmsDb(float[] samples, int start, int count)
        {
            double sum = 0.0;
            for (int i = start; i < start + count; i++)
            {
                sum += (double)samples[i] * samples[i];
            }
            return 10.0 * Math.Log10(sum / count + 1e-20);
        }

        private static bool AllFiniteAndInRange(float[] samples)
        {
            for (int i = 0; i < samples.Length; i++)
            {
                float value = samples[i];
                if (float.IsNaN(value) || float.IsInfinity(value) || value < -1f || value > 1f) return false;
            }
            return true;
        }

        private static bool Identical(float[] a, float[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }

        /// <summary>
        /// The jump from the last sample back to the first, relative to the 99th-percentile
        /// jump between neighbouring samples inside the buffer. A seamless loop scores about 1 or less.
        /// </summary>
        private static double WrapStepRatio(float[] samples)
        {
            var steps = new float[samples.Length - 1];
            for (int i = 1; i < samples.Length; i++)
            {
                steps[i - 1] = Math.Abs(samples[i] - samples[i - 1]);
            }
            Array.Sort(steps);

            float typical = steps[(int)(0.99 * (steps.Length - 1))];
            return Math.Abs(samples[0] - samples[samples.Length - 1]) / (typical + 1e-9);
        }

        /// <summary>Level of the first 50 ms relative to the last 50 ms, in dB.</summary>
        private static double HeadToTailDb(float[] samples, int sampleRate)
        {
            int window = (int)(SeamWindowSeconds * sampleRate);
            return RmsDb(samples, 0, window) - RmsDb(samples, samples.Length - window, window);
        }

        private static string DescribeSeam(float[] samples, int sampleRate)
        {
            double step = WrapStepRatio(samples);
            if (step > SeamStepRatio) return "wrap step is " + step.ToString("0.00") + "x the typical step";

            double level = HeadToTailDb(samples, sampleRate);
            if (Math.Abs(level) > SeamLevelDb) return "start is " + level.ToString("0.0") + " dB above the end";
            return null;
        }

        private static void AssertNoFailures(StringBuilder failures)
        {
            Assert.IsTrue(failures.Length == 0, failures.ToString());
        }

        // ------------------------------------------------------------------ sound effects

        [Test]
        public void Count_CoversEveryContiguousSoundId()
        {
            Assert.AreEqual(Enum.GetValues(typeof(SoundId)).Length, SoundSynth.Count);
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                Assert.IsTrue(Enum.IsDefined(typeof(SoundId), i), "no SoundId has the value " + i);
            }
        }

        [Test]
        public void MixTable_ListsEverySoundInEnumOrder()
        {
            Assert.AreEqual(SoundSynth.Count, Specs.Length);
            for (int i = 0; i < Specs.Length; i++)
            {
                Assert.AreEqual((SoundId)i, Specs[i].Id);
            }
        }

        [Test]
        public void IsLoop_IsTrueExactlyForTheLoopIds()
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                Assert.AreEqual(id.ToString().EndsWith("Loop"), SoundSynth.IsLoop(id), id.ToString());
            }
        }

        [Test]
        public void Render_RejectsAnUnknownId()
        {
            bool threw = false;
            try
            {
                SoundSynth.Render((SoundId)SoundSynth.Count);
            }
            catch (ArgumentOutOfRangeException)
            {
                threw = true;
            }
            Assert.IsTrue(threw);
        }

        [Test]
        public void Render_ProducesFiniteSamplesWithinFullScale()
        {
            var failures = new StringBuilder();
            foreach (Spec spec in Specs)
            {
                float[] samples = Sound(spec.Id);
                if (samples == null || samples.Length == 0)
                {
                    failures.AppendLine(spec.Id + ": empty");
                }
                else if (!AllFiniteAndInRange(samples))
                {
                    failures.AppendLine(spec.Id + ": has NaN, infinite or out-of-range samples");
                }
            }
            AssertNoFailures(failures);
        }

        [Test]
        public void Render_PeaksAtTheMixTableLevel()
        {
            var failures = new StringBuilder();
            foreach (Spec spec in Specs)
            {
                float peak = Peak(Sound(spec.Id));
                if (Math.Abs(peak - spec.Peak) > PeakTolerance)
                {
                    failures.AppendLine(spec.Id + ": peak " + peak.ToString("0.000") + ", expected " + spec.Peak);
                }
            }
            AssertNoFailures(failures);
        }

        [Test]
        public void Render_LengthIsWithinTheMixTable()
        {
            var failures = new StringBuilder();
            foreach (Spec spec in Specs)
            {
                int length = Sound(spec.Id).Length;
                if (SoundSynth.IsLoop(spec.Id))
                {
                    int expected = (int)Math.Round((double)spec.MinSeconds * SoundSynth.SampleRate);
                    if (length != expected)
                    {
                        failures.AppendLine(spec.Id + ": " + length + " samples, expected exactly " + expected);
                    }
                    continue;
                }

                // Half a sample of slack: lengths are whole samples, the table is in seconds
                double seconds = (double)length / SoundSynth.SampleRate;
                double slack = 0.5 / SoundSynth.SampleRate;
                if (seconds < spec.MinSeconds - slack || seconds > spec.MaxSeconds + slack)
                {
                    failures.AppendLine(spec.Id + ": " + seconds.ToString("0.000") + " s, expected "
                        + spec.MinSeconds + " to " + spec.MaxSeconds);
                }
            }
            AssertNoFailures(failures);
        }

        [Test]
        public void Render_HasNoDcOffset()
        {
            var failures = new StringBuilder();
            foreach (Spec spec in Specs)
            {
                float[] samples = Sound(spec.Id);
                double sum = 0.0;
                for (int i = 0; i < samples.Length; i++)
                {
                    sum += samples[i];
                }

                double mean = sum / samples.Length;
                if (Math.Abs(mean) >= MaxDcOffset) failures.AppendLine(spec.Id + ": mean " + mean.ToString("0.0000"));
            }
            AssertNoFailures(failures);
        }

        [Test]
        public void OneShots_SpeakWithinTenMilliseconds()
        {
            var failures = new StringBuilder();
            foreach (Spec spec in Specs)
            {
                if (SoundSynth.IsLoop(spec.Id)) continue;

                float[] samples = Sound(spec.Id);
                float threshold = OnsetFraction * Peak(samples);
                int window = Math.Min(samples.Length, (int)(OnsetSeconds * SoundSynth.SampleRate));
                bool heard = false;
                for (int i = 0; i < window && !heard; i++)
                {
                    heard = Math.Abs(samples[i]) > threshold;
                }
                if (!heard) failures.AppendLine(spec.Id + ": still below 5% of its peak after 10 ms");
            }
            AssertNoFailures(failures);
        }

        [Test]
        public void OneShots_EndInSilence()
        {
            var failures = new StringBuilder();
            foreach (Spec spec in Specs)
            {
                if (SoundSynth.IsLoop(spec.Id)) continue;

                float[] samples = Sound(spec.Id);
                float loudest = 0f;
                for (int i = Math.Max(0, samples.Length - TailSamples); i < samples.Length; i++)
                {
                    loudest = Math.Max(loudest, Math.Abs(samples[i]));
                }
                if (loudest >= TailLevel) failures.AppendLine(spec.Id + ": ends at " + loudest.ToString("0.0000"));
            }
            AssertNoFailures(failures);
        }

        // The rider's lines and the other riders' babble
        private static readonly SoundId[] Voices =
        {
            SoundId.CheerSmall, SoundId.CheerBig, SoundId.FearGasp, SoundId.FearYelp, SoundId.Oof,
            SoundId.FallScream, SoundId.Phew, SoundId.SoldierHup, SoundId.SoldierHooAh, SoundId.BunnySqueak,
            SoundId.HikerYooHoo, SoundId.HeroHyah, SoundId.NeonWhoo,
            SoundId.NpcChatterLow, SoundId.NpcChatterHigh, SoundId.NpcCheerLow, SoundId.NpcCheerHigh,
            SoundId.NpcAngryLow, SoundId.NpcAngryHigh, SoundId.NpcScaredLow, SoundId.NpcScaredHigh
        };

        [Test]
        public void Voices_SpeakAtOneLevel()
        {
            // A voice's loudest 50 ms (RMS) sits in one band, so no outfit or mood is lost under the
            // effects or shouts over them; peaks alone say little about a sustained vowel
            const double quietestDb = -16.0;
            const double loudestDb = -4.0;

            var failures = new StringBuilder();
            int window = (int)(SeamWindowSeconds * SoundSynth.SampleRate);
            foreach (SoundId id in Voices)
            {
                float[] samples = Sound(id);
                double level = double.MinValue;
                for (int start = 0; start + window <= samples.Length; start += window / 4)
                {
                    level = Math.Max(level, RmsDb(samples, start, window));
                }
                if (level < quietestDb || level > loudestDb)
                {
                    failures.AppendLine(id + ": loudest 50 ms at " + level.ToString("0.0") + " dBFS");
                }
            }
            AssertNoFailures(failures);
        }

        [Test]
        public void Render_IsDeterministicAndAllocatesANewBuffer()
        {
            var failures = new StringBuilder();
            foreach (Spec spec in Specs)
            {
                float[] first = Sound(spec.Id);
                float[] second = SoundSynth.Render(spec.Id);
                if (ReferenceEquals(first, second)) failures.AppendLine(spec.Id + ": returned the same buffer twice");
                if (!Identical(first, second)) failures.AppendLine(spec.Id + ": two renders differ");
            }
            AssertNoFailures(failures);
        }

        [Test]
        public void Loops_WrapSeamlessly()
        {
            var failures = new StringBuilder();
            int loops = 0;
            foreach (Spec spec in Specs)
            {
                if (!SoundSynth.IsLoop(spec.Id)) continue;

                loops++;
                string problem = DescribeSeam(Sound(spec.Id), SoundSynth.SampleRate);
                if (problem != null) failures.AppendLine(spec.Id + ": " + problem);
            }
            Assert.AreEqual(10, loops);
            AssertNoFailures(failures);
        }

        // ------------------------------------------------------------------ music

        [TestCase(MusicTrack.Menu, 90, 8)]
        [TestCase(MusicTrack.Ride, 124, 16)]
        [TestCase(MusicTrack.Chase, 150, 16)]
        [TestCase(MusicTrack.Morning, 112, 16)]
        [TestCase(MusicTrack.Evening, 116, 16)]
        [TestCase(MusicTrack.Night, 96, 16)]
        [TestCase(MusicTrack.Carol, 192, 32)]
        public void Music_LengthIsAWholeNumberOfBarsAtTheTempo(MusicTrack track, int bpm, int bars)
        {
            int expected = (int)Math.Round(bars * 4 * 60.0 / bpm * MusicRenderer.SampleRate);

            Assert.AreEqual(expected, new MusicRenderer(track).TotalSamples);
            Assert.AreEqual(expected, Music(track).Length);
        }

        [TestCase(MusicTrack.Menu)]
        [TestCase(MusicTrack.Ride)]
        [TestCase(MusicTrack.Chase)]
        [TestCase(MusicTrack.Morning)]
        [TestCase(MusicTrack.Evening)]
        [TestCase(MusicTrack.Night)]
        [TestCase(MusicTrack.Carol)]
        public void Music_StepRunsToCompletionReportingProgress(MusicTrack track)
        {
            var renderer = new MusicRenderer(track);
            Assert.IsFalse(renderer.IsDone);
            Assert.AreEqual(0f, renderer.Progress);
            Assert.IsTrue(renderer.Samples == null, "Samples must not be exposed before the render is done");

            float progress = 0f;
            int steps = 0;
            bool done = false;
            while (!done)
            {
                done = renderer.Step(64);
                steps++;
                Assert.Less(steps, 100000, "Step never finished");
                Assert.GreaterOrEqual(renderer.Progress, progress, "Progress went backwards");
                Assert.LessOrEqual(renderer.Progress, 1f);
                Assert.AreEqual(done, renderer.IsDone);
                progress = renderer.Progress;
            }

            // A budget of 64 must actually slice the work, or the caller cannot spread it over frames
            Assert.Greater(steps, 4);
            Assert.AreEqual(1f, renderer.Progress);
            Assert.AreEqual(renderer.TotalSamples, renderer.Samples.Length);

            float[] finished = renderer.Samples;
            float firstSample = finished[0];
            Assert.IsTrue(renderer.Step(64), "Step after completion must keep returning true");
            Assert.IsTrue(ReferenceEquals(finished, renderer.Samples));
            Assert.AreEqual(firstSample, finished[0]);
        }

        [TestCase(MusicTrack.Menu)]
        [TestCase(MusicTrack.Ride)]
        [TestCase(MusicTrack.Chase)]
        [TestCase(MusicTrack.Morning)]
        [TestCase(MusicTrack.Evening)]
        [TestCase(MusicTrack.Night)]
        [TestCase(MusicTrack.Carol)]
        public void Music_TerminatesWithANonPositiveBudget(MusicTrack track)
        {
            var renderer = new MusicRenderer(track);
            int steps = 0;
            while (!renderer.Step(0))
            {
                steps++;
                Assert.Less(steps, 1000000, "Step(0) never finished");
            }
            Assert.IsTrue(Identical(Music(track), renderer.Samples), "a different budget changed the audio");
        }

        [TestCase(MusicTrack.Menu, 0.6f)]
        [TestCase(MusicTrack.Ride, 0.7f)]
        [TestCase(MusicTrack.Chase, 0.75f)]
        [TestCase(MusicTrack.Morning, 0.65f)]
        [TestCase(MusicTrack.Evening, 0.7f)]
        [TestCase(MusicTrack.Night, 0.62f)]
        [TestCase(MusicTrack.Carol, 0.66f)]
        public void Music_SitsAtItsMixLevel(MusicTrack track, float peak)
        {
            float[] samples = Music(track);
            Assert.IsTrue(AllFiniteAndInRange(samples), "NaN, infinite or out-of-range samples");
            Assert.AreEqual(peak, Peak(samples), MusicPeakTolerance);

            // Music sits under the effects: an RMS between -22 and -13 dBFS
            double rms = RmsDb(samples, 0, samples.Length);
            Assert.GreaterOrEqual(rms, -22.0);
            Assert.LessOrEqual(rms, -13.0);
        }

        [TestCase(MusicTrack.Menu)]
        [TestCase(MusicTrack.Ride)]
        [TestCase(MusicTrack.Chase)]
        [TestCase(MusicTrack.Morning)]
        [TestCase(MusicTrack.Evening)]
        [TestCase(MusicTrack.Night)]
        [TestCase(MusicTrack.Carol)]
        public void Music_WrapsSeamlessly(MusicTrack track)
        {
            string problem = DescribeSeam(Music(track), MusicRenderer.SampleRate);
            Assert.IsTrue(problem == null, problem);
        }

        [TestCase(MusicTrack.Menu)]
        [TestCase(MusicTrack.Ride)]
        [TestCase(MusicTrack.Chase)]
        [TestCase(MusicTrack.Morning)]
        [TestCase(MusicTrack.Evening)]
        [TestCase(MusicTrack.Night)]
        [TestCase(MusicTrack.Carol)]
        public void Music_IsDeterministicWhateverTheStepBudget(MusicTrack track)
        {
            float[] reference = Music(track);
            Assert.IsTrue(Identical(reference, RenderMusic(track, 64)), "two renders differ");
            Assert.IsTrue(Identical(reference, RenderMusic(track, 7)), "a different budget changed the audio");
        }

        [TestCase(MusicTrack.Menu)]
        [TestCase(MusicTrack.Ride)]
        [TestCase(MusicTrack.Chase)]
        [TestCase(MusicTrack.Morning)]
        [TestCase(MusicTrack.Evening)]
        [TestCase(MusicTrack.Night)]
        [TestCase(MusicTrack.Carol)]
        public void Music_HasNoSilentGap(MusicTrack track)
        {
            float[] samples = Music(track);
            int window = MusicRenderer.SampleRate / 2;
            for (int start = 0; start + window <= samples.Length; start += window / 4)
            {
                double rms = RmsDb(samples, start, window);
                Assert.Greater(rms, -45.0, "half-second window at sample " + start + " is nearly silent");
            }
        }

        [TestCase(MusicTrack.Morning)]
        [TestCase(MusicTrack.Evening)]
        [TestCase(MusicTrack.Night)]
        [TestCase(MusicTrack.Carol)]
        public void Music_TheDaysTracksSitWithTheRidingTrack(MusicTrack track)
        {
            // They take over from one another over seconds: a jump in loudness would show
            float[] ride = Music(MusicTrack.Ride);
            float[] samples = Music(track);
            double difference = RmsDb(samples, 0, samples.Length) - RmsDb(ride, 0, ride.Length);
            Assert.That(difference, Is.InRange(-3.0, 3.0), "dB against the riding track");
        }

        [TestCase(MusicTrack.Menu, false)]
        [TestCase(MusicTrack.Ride, false)]
        [TestCase(MusicTrack.Chase, true)]
        [TestCase(MusicTrack.Morning, false)]
        [TestCase(MusicTrack.Evening, false)]
        [TestCase(MusicTrack.Night, false)]
        [TestCase(MusicTrack.Carol, false)]
        public void Music_KeepsToTheKey(MusicTrack track, bool gSharp)
        {
            // A minor's white keys, so any two can be crossfaded, and the pitch ladders and
            // stingers fit over all of them; the chase alone has its E major chord's G sharp
            int[] pitches = MusicRenderer.Pitches(track);
            Assert.Greater(pitches.Length, 5);
            bool seenGSharp = false;
            foreach (int pitch in pitches)
            {
                int pitchClass = pitch % 12;
                bool white = pitchClass == 0 || pitchClass == 2 || pitchClass == 4 || pitchClass == 5
                    || pitchClass == 7 || pitchClass == 9 || pitchClass == 11;
                if (pitchClass == 8 && gSharp)
                {
                    seenGSharp = true;
                    continue;
                }
                Assert.IsTrue(white, $"MIDI note {pitch} is off the white keys");
            }
            Assert.AreEqual(gSharp, seenGSharp);
        }
    }
}
