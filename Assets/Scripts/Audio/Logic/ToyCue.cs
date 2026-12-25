namespace Shredsquatch.Audio
{
    /// <summary>
    /// The sounds the toy-box features ask for, by what happened rather than by clip. ToyAudio
    /// turns each into a synthesized sound. Add new cues at the end.
    /// </summary>
    public enum ToyCue
    {
        SnowballThrow,      // the rider throws (a whoosh of the arm)
        PelletShot,         // the toy soldier fires (a plastic pop)
        SnowballHit,        // a snowball bursts on anything
        PelletHit,          // a pellet ticks off anything
        BalloonPop,
        SnowmanTopple,      // a snowman goes over (a soft crump, the head thuds after)
        SignClang,          // a metal warning sign is hit
        SignKnock,          // a wooden trail or info sign is hit
        LightsOut,          // a Christmas tree's lights fizz out
        ScorePop,           // points pop up above something
        SasquatchDazed,     // the Sasquatch is stunned
        NpcWhoosh,          // an NPC rider passes close
        CrevasseCreak,      // the ice groans near a crevasse
        CrevasseFall,       // the rider drops into a crevasse
        CrevasseSquash,     // ... and is squashed at the bottom, in the dark
        AimIn,              // the crosshair comes up
        ViewSwitch,         // the camera swaps between the rider's eyes and behind them
        IceGroan,           // thin ice ahead on the frozen lake
        IceCrack,           // ... it cracks round the board
        IceBreak,           // ... and gives way: into the water
        WaterBob,           // the rider bobbing in it
        SpringSplash,       // a board through the water of a hot spring
        BananaSplat,        // a banana bursts on anything
        PeelSlip            // somebody's feet go from under them on a peel
    }
}
