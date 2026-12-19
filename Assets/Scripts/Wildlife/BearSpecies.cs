namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The bear the rider chases: a few times a run one waits ahead, breaks into a run down the
    /// slope as the rider comes, and is as hard for the rider to catch as the rider is for the
    /// Sasquatch. Ride into it to tag it (points); a throw trips it for a moment.
    /// </summary>
    public sealed class BearSpecies : WildlifeSpecies
    {
        internal BearSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Bear";

        public override int ActiveCount => 0;

        /// <summary>The chase as the HUD shows it (default: no chase).</summary>
        public BearStatus Status => default;

        internal override void Tick(float dt)
        {
        }

        internal override void DespawnAll()
        {
        }
    }
}
