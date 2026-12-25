namespace Shredsquatch.Terrain
{
    /// <summary>What stands in the trick park (TrickParkItem.Kind).</summary>
    public enum TrickParkItemKind
    {
        /// <summary>The entry arch with the park's name, across the lane's middle.</summary>
        Arch,
        /// <summary>The gate at the head of one of the three lines, with its name on it.</summary>
        Gate,
        /// <summary>A shaped jump with a coloured lip.</summary>
        Kicker,
        /// <summary>A box to slide.</summary>
        Box,
        /// <summary>A steel rail.</summary>
        Rail,
        /// <summary>A bank of boards along the fall line with an upright back.</summary>
        Wallride,
        /// <summary>Two banks back to back, their ridge along the fall line.</summary>
        Spine,
        /// <summary>A length of one lip of the half pipe.</summary>
        PipeLip,
        /// <summary>One panel of the fences that lead every rider to the lodge.</summary>
        Fence,
        /// <summary>The board with arrows where two lanes' fences meet.</summary>
        Arrows,
        /// <summary>A lamp on a tall post behind the fence.</summary>
        Lamp,
        /// <summary>A tall flag beside a feature.</summary>
        Flag,
        /// <summary>A dash of dye on the snow: pairs of them lead a rider down each line.</summary>
        Dash,
        /// <summary>A tree stump behind the fences, or a snag: the trunk of a broken tree.</summary>
        Stump,
        /// <summary>A padded barrel to tap with the board in the air. Ridden into it goes over; it stops nobody.</summary>
        Bonk,
        /// <summary>A parked snow cat with a ramp up its nose and one down its tail, to slide over.</summary>
        SnowCat
    }
}
