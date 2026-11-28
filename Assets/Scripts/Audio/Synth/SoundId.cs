namespace Shredsquatch.Audio.Synth
{
    /// <summary>
    /// Every synthesized sound effect and ambience loop. Values are contiguous from zero so
    /// callers can iterate 0..SoundSynth.Count-1. The loops come last: SoundSynth.IsLoop and
    /// SoundSynth.Count rely on WindLoop..StormLoop closing the list.
    /// </summary>
    public enum SoundId
    {
        // Rider one-shots
        Jump,
        LandSoft,
        LandHard,
        Crash,
        Recover,
        NearMiss,

        // Tricks
        GrabStart,
        TrickSmall,
        TrickBig,
        ComboUp,
        GrindStart,
        GrindEnd,
        GrindFail,

        // Pickups
        Coin,
        GoldenBoardOn,
        NitroOn,
        RepellentOn,
        PowerupExpire,

        // Sasquatch
        SasquatchRoar,
        SasquatchGrowl,
        SasquatchFootstep,
        SasquatchCatch,
        Heartbeat,

        // UI / flow
        UiMove,
        UiSelect,
        UiBack,
        UiPause,
        RunStart,
        GameOver,
        NewBest,
        Achievement,

        // Mode hazards
        BoulderWarning,
        BoulderImpact,
        GustWarning,

        // Loops (seamless)
        WindLoop,
        SnowLoop,
        GrindLoop,
        BreathLoop,
        RumbleLoop,
        StormLoop
    }

    /// <summary>The three music loops. All are in A minor so they can be crossfaded.</summary>
    public enum MusicTrack
    {
        Menu,
        Ride,
        Chase
    }
}
