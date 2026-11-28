using System;

namespace Shredsquatch.Audio.Synth
{
    /// <summary>
    /// Renders every sound effect and ambience loop procedurally. Pure math: no engine types,
    /// no mutable shared state, and the same samples on every call.
    /// </summary>
    public static partial class SoundSynth
    {
        /// <summary>Sample rate of every buffer <see cref="Render"/> returns.</summary>
        public const int SampleRate = 44100;

        /// <summary>Number of <see cref="SoundId"/> values, for iterating 0..Count-1 without Enum.GetValues.</summary>
        public const int Count = (int)SoundId.StormLoop + 1;

        /// <summary>True for the *Loop ids, whose buffers repeat seamlessly.</summary>
        public static bool IsLoop(SoundId id)
        {
            return id >= SoundId.WindLoop && id <= SoundId.StormLoop;
        }

        /// <summary>
        /// Renders one sound as mono samples in [-1, 1] at <see cref="SampleRate"/>.
        /// Allocates a new buffer each call, so cache the result.
        /// </summary>
        public static float[] Render(SoundId id)
        {
            // Each sound draws from its own stream, so retuning one never changes another
            var rng = new Rng((uint)id * 7919u + 17u);

            switch (id)
            {
                case SoundId.Jump: return Jump(ref rng);
                case SoundId.LandSoft: return LandSoft(ref rng);
                case SoundId.LandHard: return LandHard(ref rng);
                case SoundId.Crash: return Crash(ref rng);
                case SoundId.Recover: return Recover(ref rng);
                case SoundId.NearMiss: return NearMiss(ref rng);

                case SoundId.GrabStart: return GrabStart(ref rng);
                case SoundId.TrickSmall: return TrickSmall();
                case SoundId.TrickBig: return TrickBig(ref rng);
                case SoundId.ComboUp: return ComboUp(ref rng);
                case SoundId.GrindStart: return GrindStart(ref rng);
                case SoundId.GrindEnd: return GrindEnd(ref rng);
                case SoundId.GrindFail: return GrindFail(ref rng);

                case SoundId.Coin: return Coin();
                case SoundId.GoldenBoardOn: return GoldenBoardOn();
                case SoundId.NitroOn: return NitroOn(ref rng);
                case SoundId.RepellentOn: return RepellentOn(ref rng);
                case SoundId.PowerupExpire: return PowerupExpire();

                case SoundId.SasquatchRoar: return SasquatchRoar(ref rng);
                case SoundId.SasquatchGrowl: return SasquatchGrowl(ref rng);
                case SoundId.SasquatchFootstep: return SasquatchFootstep(ref rng);
                case SoundId.SasquatchCatch: return SasquatchCatch(ref rng);
                case SoundId.Heartbeat: return Heartbeat(ref rng);

                case SoundId.UiMove: return UiMove(ref rng);
                case SoundId.UiSelect: return UiSelect();
                case SoundId.UiBack: return UiBack();
                case SoundId.UiPause: return UiPause();
                case SoundId.RunStart: return RunStart(ref rng);
                case SoundId.GameOver: return GameOver(ref rng);
                case SoundId.NewBest: return NewBest();
                case SoundId.Achievement: return Achievement();

                case SoundId.BoulderWarning: return BoulderWarning();
                case SoundId.BoulderImpact: return BoulderImpact(ref rng);
                case SoundId.GustWarning: return GustWarning(ref rng);

                case SoundId.WindLoop: return WindLoop(ref rng);
                case SoundId.SnowLoop: return SnowLoop(ref rng);
                case SoundId.GrindLoop: return GrindLoop(ref rng);
                case SoundId.BreathLoop: return BreathLoop(ref rng);
                case SoundId.RumbleLoop: return RumbleLoop(ref rng);
                case SoundId.StormLoop: return StormLoop(ref rng);

                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
        }
    }
}
