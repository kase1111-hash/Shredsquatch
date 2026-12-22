namespace Shredsquatch.Art
{
    /// <summary>
    /// The bindings of both feet as one model in the Board socket's space (the feet never leave them).
    /// Each stands over its ankle: BindingHeelward towards the heel edge, StanceHalfLength from the
    /// middle, turned by BindingAngle (RiderProportions). The parts wear GearLook's materials. Nothing
    /// is modelled yet.
    /// </summary>
    public static class BindingArt
    {
        /// <summary>The parts by name.</summary>
        public const string BindingPart = "Binding", StrapPart = "Strap", MetalPart = "Metal";

        public static ArtModel Build()
        {
            var b = new ModelBuilder("Bindings");
            b.Paint(BindingPart, new ArtColor(0.14f, 0.15f, 0.18f), 0.4f);
            b.Paint(StrapPart, new ArtColor(0.23f, 0.25f, 0.29f), 0.35f);
            b.Paint(MetalPart, new ArtColor(0.62f, 0.65f, 0.7f), 0.55f, 0.4f);
            return b.Build();
        }
    }
}
