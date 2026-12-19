namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Small flocks perched in the trees near the rider, which burst out and fly off when the
    /// rider passes close (or a throw lands by the tree, or the Sasquatch goes by).
    /// </summary>
    public sealed class BirdSpecies : WildlifeSpecies
    {
        internal BirdSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Birds";

        public override int ActiveCount => 0;

        internal override void Tick(float dt)
        {
        }

        internal override void DespawnAll()
        {
        }
    }
}
