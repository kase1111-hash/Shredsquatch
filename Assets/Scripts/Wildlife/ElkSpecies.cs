namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Elk herds standing in the open snow beside the rider's line: they graze, lift their heads
    /// and watch the rider go by, and scatter when the rider comes near.
    /// </summary>
    public sealed class ElkSpecies : WildlifeSpecies
    {
        internal ElkSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Elk";

        public override int ActiveCount => 0;

        internal override void Tick(float dt)
        {
        }

        internal override void DespawnAll()
        {
        }
    }
}
