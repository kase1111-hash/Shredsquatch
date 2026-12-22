namespace Shredsquatch.Sasquatch
{
    /// <summary>Something happened in the chase. Raised by SasquatchAI (and SteppedUp by SweatBonus) through ChaseEvents.</summary>
    public readonly struct ChaseNews
    {
        /// <summary>Spawned (the run's first), Escaped, GaveUp, Respawned or SteppedUp.</summary>
        public readonly ChaseMoment Moment;

        /// <summary>The Sasquatch it is about: 0 the run's first, +1 each after.</summary>
        public readonly int Generation;

        /// <summary>Escaped, GaveUp and SteppedUp: the points already added (GameManager.AddBonusScore); else 0.</summary>
        public readonly int Points;

        /// <summary>The course gap (m) at the moment: the rider's z minus the Sasquatch's (0 with none about).</summary>
        public readonly float Gap;

        /// <summary>The run's escapes after this moment.</summary>
        public readonly int Escapes;

        /// <summary>The run's give-ups after this moment.</summary>
        public readonly int GiveUps;

        /// <summary>News of one moment.</summary>
        public ChaseNews(ChaseMoment moment, int generation, int points, float gap, int escapes, int giveUps)
        {
            Moment = moment;
            Generation = generation;
            Points = points;
            Gap = gap;
            Escapes = escapes;
            GiveUps = giveUps;
        }
    }
}
