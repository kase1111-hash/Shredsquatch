namespace Shredsquatch.Audio.Synth
{
    /// <summary>
    /// Every synthesized sound effect and ambience loop. Values are contiguous from zero so
    /// callers can iterate 0..SoundSynth.Count-1. The loops come last: SoundSynth.IsLoop and
    /// SoundSynth.Count rely on WindLoop..StormLoop closing the list, so new one-shots go before
    /// the loops and a new loop goes before StormLoop. Nothing saves these numbers.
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

        // Rider voice: said through one mouth, at the outfit's pitch (RiderVoices)
        CheerSmall,         // "yeah!"
        CheerBig,           // "woo-HOO!"
        FearGasp,           // a sharp in-breath when the Sasquatch closes in
        FearYelp,           // "eep!"
        Oof,                // a wipeout
        FallScream,         // "aaah..." down a crevasse
        Phew,               // the Sasquatch dazed right behind
        SoldierHup,         // the toy soldier's small cheer, through a toy speaker
        SoldierHooAh,       // ... and its big one
        BunnySqueak,        // the bunny's squeaky toy
        HikerYooHoo,        // the lost hiker's yodel
        HeroHyah,           // the spiky merc's "hyah!"
        NeonWhoo,           // the neon rider's rising "whooo!"

        // Toys: throwing, shooting and what gets hit
        SnowballThrow,
        ToyGunPop,          // the toy soldier's pellet shot
        SnowballHit,
        PelletHit,
        ScorePop,           // points popping up over a target
        BalloonPop,
        SnowmanTopple,
        SignClang,          // metal warning sign
        SignKnock,          // wooden trail sign
        LightsOut,          // a Christmas tree's lights dying
        AimIn,              // the crosshair comes up
        ViewSwitch,         // the camera changes view

        // Other riders on the slope: gibberish in a low and a high voice, per mood
        NpcChatterLow,
        NpcChatterHigh,
        NpcCheerLow,
        NpcCheerHigh,
        NpcAngryLow,
        NpcAngryHigh,
        NpcScaredLow,
        NpcScaredHigh,
        NpcWhoosh,          // one of them carving past

        // The dazed Sasquatch and the glacier
        SasquatchDazed,
        CrevasseCreak,      // the ice groaning near a crevasse
        CrevasseFall,
        CrevasseSquash,

        // The animals, heard where they are (GameAudioDirector plays them from WildlifeSounds)
        BirdFlush,          // a flock bursting out of a tree: wings and alarm chirps
        ElkSnort,           // a herd's heads come up to watch the rider
        ElkBugle,           // ... and now and then the bull calls
        ElkHooves,          // the herd galloping off
        BearHuff,           // the chased bear panting, and its huff as it gets away
        BearGrowl,          // the bear grumbling as the rider tags it
        BearRoar,           // the bear's startle: the chase is on
        BearStumble,        // a throw trips it: a bonk, an "oof" and a thump
        FoxYip,             // a fox sees the rider, or bolts
        FoxHide,            // a fox curls up and vanishes into the snow

        // This batch: the chase lost, landings, takeoffs, slalom and the town
        EscapeRoar,         // the Sasquatch's howl, far off and fading: it has lost the trail
        Stomp,              // a stomped landing: a deep board slap and a bright snap
        PerfectPop,         // a perfect pop off a lip: a crisp rising whoop
        GatePass,           // a slalom gate: a flag's flap and a bell tick (pitched by the ladder)
        GateMiss,           // a missed gate: a low two-note buzz
        CarHorn,            // a car's two-tone toot, heard where it is
        PlowScrape,         // a plow's blade grinding the road, heard where it is
        TownBells,          // sleigh and church bells drifting over the town

        // The coffee bar's till
        TillPrint,          // one line of a receipt
        TillRing,           // the receipt is done: the bell and the drawer

        // The rider's jump, held
        ChargeFull,         // it is as big as it gets: a soft tick

        // The frozen lake's thin ice
        IceGroan,           // thin ice ahead: the sheet sags with a low "wow"
        IceCrack,           // it cracks round the board: a snap that runs off as a falling "pew"
        IceBreak,           // it gives way: a crack and a splash
        WaterBob,           // bobbing in the hole: three bloops

        // The skaters and the hockey game on the lake
        SkateScrape,        // a push of a blade over the ice
        StickTap,           // a puck taken or passed on
        PuckHit,            // a shot, a save, the puck off the boards
        GoalHorn,           // a goal: a small friendly horn

        // The curling on the lake
        StoneClack,         // two stones meet: a deep, round knock
        StonePush,          // a stone let go: a scrape and a sigh over the ice

        // The snow bike
        BikeBell,           // its bell, twice: bought, picked, and off at the start of a run
        BikeClatter,        // it falls over without its rider

        // The snow belt
        BeltOn,             // hopping on: two soft notes and a motor picking up

        // The rabbits, heard where they are (WildlifeSounds)
        RabbitThump,        // a hind foot drumming twice on the snow: it has heard the board
        RabbitDash,         // little feet scurrying off

        // The small plants
        PlantRustle,        // the board runs through one: a dry swish

        // The resort's hot springs
        SpringSplash,       // a board into knee-deep water: a slap, a sheet of water and its drops

        // The end of a chase, and the slippery things
        SasquatchMunch,     // the Sasquatch at its meal: cracks and crunches, unevenly, a few seconds
        SecretJingle,       // two square voices and a tick of noise: something has been found
        BananaSplat,        // a banana that has hit something: a wet slap
        PeelSlip,           // somebody on a peel: a slide whistle going up, and a squeak

        // The sleighs, heard where they are
        SleighBells,        // four steps of a trot in bells: played end to end it runs on (SoundSynth.TrotSeconds)

        // Under the ice river's ceiling
        IcicleCrack,        // an icicle about to let go: ticks running up to a snap, up in the vault
        IcicleShatter,      // it has hit the floor: a thump, and splinters ringing away

        // The mini games on the lake and in the lodge
        DartThrow,          // a dart leaving the hand: a short flick of air
        DartThud,           // it sticks: a tight knock in a bristle board
        FishBite,           // the float goes under and the little bell on the rod rings
        ReelClick,          // one click of the reel, played in a run
        FishSplash,         // a fish comes up through the hole, flapping
        LineSnap,           // the line breaks: a twang that falls and whips away
        ToastFlare,         // a marshmallow catches fire: "fwoomp"
        PuckSlide,          // a puck let go on the long table: a hiss over sand and wood
        PuckKnock,          // two steel pucks meet

        // The snow gauntlet
        GauntletHorn,       // it is on: a shell horn, low and then a fifth up

        // The jump gaps
        GapCleared,         // over and down on the far side: three glass notes, quick and light

        // The moose
        MooseSnort,         // it has had enough: a deep blast through the nose, and a forefoot stamped twice into the snow
        MooseHooves,        // it comes, or goes: few hooves, and heavy ones
        MooseHit,           // it has run somebody down: a thump, and the snow it threw up

        // The owls
        OwlHoot,            // a brown owl from its bough: one long low hoo, and a broken one after it
        OwlWings,           // an owl leaving: two breaths of air, next to nothing
        DogBark,            // a dog that is pleased with itself: a woof, and another

        // The avalanche
        AvalancheRush,      // a whole slope of snow letting go, and going over: a low roar that swells, hisses and settles

        // Loops (seamless)
        WindLoop,
        SnowLoop,
        GrindLoop,
        BreathLoop,
        RumbleLoop,
        IceLoop,            // the board skittering on glacier ice
        StoneLoop,          // a curling stone sliding: a low purr over pebbled ice
        SweepLoop,          // a broom scrubbing to and fro in front of it
        BeltLoop,           // a snow belt's motor and rollers under the board
        StormLoop
    }

    /// <summary>
    /// The music loops. All are in A minor so they can be crossfaded. The day rides to Morning
    /// (dawn), Ride (midday), Evening (dusk) and Night; Chase is for the Sasquatch, Carol for the
    /// light show, and made only on the way there. Appended only: AudioManager keeps one source per value, in this order. Nothing saves these numbers.
    /// </summary>
    public enum MusicTrack
    {
        Menu,
        Ride,
        Chase,
        Morning,
        Evening,
        Night,
        Carol
    }
}
