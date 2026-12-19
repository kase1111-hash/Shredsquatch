namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// White snow foxes that see the rider coming, lie down and curl up, and blend into the
    /// snow until the rider is past (or breaks cover when the rider comes too close).
    /// </summary>
    public sealed class FoxSpecies : WildlifeSpecies
    {
        internal FoxSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Foxes";

        public override int ActiveCount => 0;

        internal override void Tick(float dt)
        {
        }

        internal override void DespawnAll()
        {
        }
    }
}
