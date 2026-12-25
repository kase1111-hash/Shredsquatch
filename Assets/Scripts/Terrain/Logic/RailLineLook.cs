namespace Shredsquatch.Terrain
{
    /// <summary>What a long rail is made of (RailLineSpec.Look): the model it is drawn with, its height and its pay.</summary>
    public enum RailLineLook
    {
        /// <summary>Big spruces blown down end to end (the tree line).</summary>
        FallenTrees = 0,
        /// <summary>A split-rail fence (the mountain).</summary>
        SplitRailFence = 1,
        /// <summary>A tall orange slatted snow fence (the moguls).</summary>
        SnowFence = 2,
        /// <summary>A thick rope on posts, hung with pennants (the glacier).</summary>
        RopeLine = 3,
        /// <summary>A jagged fin of blue ice (the glacier).</summary>
        IceFin = 4,
        /// <summary>A steel cable stretched over trestles (the couloir).</summary>
        SteelCable = 5,
        /// <summary>A fat steel pipe on legs (the trick park).</summary>
        Pipe = 6,
        /// <summary>A handrail with a second bar and close posts (the lodge's hall).</summary>
        Handrail = 7,
        /// <summary>The ridge of a long, low roof (the lodge).</summary>
        RoofRidge = 8,
        /// <summary>Logs laid from boulder to boulder (the boulder field).</summary>
        BoulderLogs = 9,
        /// <summary>One rail of a mine's track, on a timber beam (the mine shafts, which have two side by side).</summary>
        MineRail = 10
    }
}
