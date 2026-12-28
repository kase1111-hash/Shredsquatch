using System;

namespace Shredsquatch.Core
{
    /// <summary>
    /// A run as it stood a moment ago, written down while it is ridden so that a closed page, a reload or a
    /// crash does not lose it: the title offers to ride on from it, and a new run banks it first. JsonUtility
    /// writes it, so everything here is a public field. Places are on the course (CourseOrigin), not in the world.
    /// </summary>
    [Serializable]
    public sealed class KeptRun
    {
        /// <summary>Raise it when an older one can no longer be ridden on. One of another version is only banked.
        /// 2: the light show and the resort moved every section below the first glacier. 3: so did the ice river, below the first boulder field.</summary>
        public const int CurrentVersion = 4;

        public int Version = CurrentVersion;

        /// <summary>One of its own for every run, and how many times it was written: tells two copies of one run apart.</summary>
        public string RunId = string.Empty;
        public int Serial;

        public GameMode Mode;
        public Difficulty Difficulty;

        /// <summary>The course it was ridden on. On another one the place means nothing, so the run is only banked.</summary>
        public int Seed;

        /// <summary>
        /// The run is lost already (falling down a crevasse, a patient hurt) or over: it can only be banked, as EndReason.
        /// </summary>
        public bool Over;
        public RunEndReason EndReason = RunEndReason.Quit;

        /// <summary>Where the run started, and the last open snow the rider stood on: the place to ride on from (m).</summary>
        public double StartCourseZ;
        public double CourseZ;
        public float X;

        /// <summary>When it was over (DateTime.Ticks, local time), 0 while it is not: the boards tell runs apart by it.</summary>
        public long EndedTicks;

        /// <summary>How far the run had come (m), which can be a little further than that place.</summary>
        public double Metres;

        /// <summary>A copy: whoever puts a part in can change it without changing the run being ridden.</summary>
        public RunStats Stats = new RunStats();

        /// <summary>The run's points and counts by ScoreSource, which RunStats keeps to itself.</summary>
        public int[] Points = Array.Empty<int>();
        public int[] Times = Array.Empty<int>();

        public bool BestBeaten;
        public bool GoldSkis;

        /// <summary>What the run's weather is rolled from (EnvironmentController), 0 in one from before there was any.</summary>
        public int WeatherSeed;

        /// <summary>The run's pace so far (GhostCodec, base64), empty when the mode keeps none.</summary>
        public string Tape = string.Empty;

        // The chase (ChaseCycle)
        public bool Hunted;             // one had come out already
        public bool HuntActive;         // and was after the rider
        public float HuntGap;           // m behind
        public int HuntGeneration;
        public int HuntEscapes;
        public int HuntGiveUps;
        public float HuntSeconds;
        public float GoneSeconds;
        public float RespawnDelay;

        // Ski Rescue (RescueRun): the skiers brought in are in Stats; a tow is given up, not its points so far
        public int RescueLeg;

        // What has been visited on this cycle of the course, so that it does not pay twice (-1: nothing)
        public int CurledCycle = -1;
        public int CurledLane = -1;
        public int CoffeeCycle = -1;
        public int CoffeeLane;
        public int MogulCycle = -1;             // the business mogul mugged there
        public long HockeyPassLake = -1;        // LakeLifeDirector's own numbers of the lakes
        public long HockeyGoalLake = -1;
        public long YukigassenRiver = -1;       // YukigassenPay.River's number of the ice river whose gauntlet has paid
        public int FishedCycle = -1;            // the lake that has been fished on, and the lodge whose games have been played (MiniGameVisit)
        public int FishedLane;
        public int LodgeGameCycle = -1;
        public int LodgeGameLane;
        public int LodgeGameMask;

        // The lifetime counts as they stood (AchievementSaveData), which can be ahead of the file by some seconds of riding
        public int LifeTricks;
        public int LifeBears;
        public int LifeFlocks;
        public float LifeRailMeters;

        // The results page's news
        public int BearsTagged;
        public int MogulsMugged;
        public int Escapes;
        public int GiveUps;
        public string[] Achievements = Array.Empty<string>();   // the names of those unlocked on this run

        // The dogsled race (DogRaceDirector)
        public KeptRace Race = new KeptRace();
    }
}
