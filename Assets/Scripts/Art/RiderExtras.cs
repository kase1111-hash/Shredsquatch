using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The goggles, the gloves and the hair the player put on (GoggleArt, GloveArt, HairArt). The default is
    /// the outfit's own of all three, which is also all a costume ever wears (RiderOutfitArt.ExtrasWorn).
    /// </summary>
    public readonly struct RiderExtras : IEquatable<RiderExtras>
    {
        public readonly GoggleStyle Goggles;
        public readonly GloveStyle Gloves;
        public readonly HairStyle Hair;

        public RiderExtras(GoggleStyle goggles, GloveStyle gloves, HairStyle hair)
        {
            Goggles = Gear.Resolve(goggles);
            Gloves = Gear.Resolve(gloves);
            Hair = Gear.Resolve(hair);
        }

        /// <summary>
        /// Whether a piece of the outfit's own gear stays off because something was picked in its place. NONE
        /// takes the outfit's eyewear off as well: the face has eyes under it.
        /// </summary>
        public bool Replaces(RiderLayer layer)
        {
            return layer == RiderLayer.Eyewear ? Goggles != GoggleStyle.OutfitsOwn
                : layer == RiderLayer.Hair && Hair != HairStyle.OutfitsOwn;
        }

        public bool Equals(RiderExtras other) => Goggles == other.Goggles && Gloves == other.Gloves && Hair == other.Hair;
        public override bool Equals(object obj) => obj is RiderExtras other && Equals(other);
        public override int GetHashCode() => ((int)Goggles * 31 + (int)Gloves) * 31 + (int)Hair;
        public override string ToString() => Goggles + "/" + Gloves + "/" + Hair;
    }
}
