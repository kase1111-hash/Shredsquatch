namespace Shredsquatch.Progression
{
    /// <summary>
    /// Achievement identifiers. Saved as their numbers and reported to the leaderboard by name:
    /// add new ones at the end, and never rename or reorder one.
    /// </summary>
    public enum AchievementId
    {
        // Distance
        FirstRun,
        Distance5K,
        Distance10K,
        Distance20K,
        Distance30K,

        // Tricks
        TrickNovice,
        TrickMaster,
        ComboKing,

        // Rails
        RailRider,

        // Game Modes
        NightOwl,
        AvalancheSurvivor,
        StormChaser,

        // Skill
        SpeedDemon,
        CloseCall,

        // Unlocks
        OldFriend,
        GoldenLegend,

        // Easter Egg
        GetMeOff,

        // Wildlife
        BearTag,        // tag a running bear
        BearTracker,    // tag five, over any number of runs
        Birdwatcher,    // flush 25 flocks from the trees, over any number of runs
        FoxSpotter,     // find a fox hidden in the snow

        // Characters
        HostileTakeover, // mug the business mogul

        // The chase and the slopes
        EscapeArtist,   // get 1000 m clear of the Sasquatch
        SlalomAce,      // ride a slalom course without missing a gate

        // The patrol
        SkiPatrol,      // bring in three hurt skiers in one ski rescue

        // The lake
        CurlingWin = 25, // beat the Keeper of the ice at curling

        // The shop at the lodge
        SnowBike = 26,  // get the snow bike

        // The long rails
        WholeRail = 27, // ride a 250 m rail from one end to the other

        // Somebody who hides
        NotWaldo = 28,  // tag the hiker in red and white stripes

        // The ice river
        SnowGauntlet = 29, // win a snow gauntlet

        // The games on the lake and in the lodge
        GoneFishing = 30,  // land a fish of 5 kg or more
        Bullseye = 31,     // hit the middle of the dartboard
        HouseChampion = 32, // win all three games in one lodge

        // Under the mountain
        UnderTheIce = 33,  // ride the ice river's tunnel from its head to its foot
        SecondRail = 34,   // be caught by the second rail in a mine shaft

        // High scores: the points of one run (HighScoreAchievements)
        Score100K = 35,
        Score500K = 36,
        Score1M = 37,

        // Every kind of animal seen, over any number of runs (WildlifeAchievements)
        WildlifeSpotter = 38
    }
}
