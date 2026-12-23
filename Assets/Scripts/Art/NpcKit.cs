namespace Shredsquatch.Art
{
    /// <summary>What a rider's body is built with (NpcArt.BuildBody).</summary>
    public enum NpcKit
    {
        /// <summary>Everything it rides with: skis and poles, a board, or a snowmobile.</summary>
        Riding,

        /// <summary>A skier's poles but no skis (the business mogul once he has been mugged). The others keep all they have.</summary>
        NoSkis,

        /// <summary>Boots and nothing else: no skis, poles, board or machine. For anyone standing, walking, sitting or lying (NpcStyle.OnFoot).</summary>
        OnFoot,

        /// <summary>Boots on ice skates (NpcArt.BuildSkater).</summary>
        Skates
    }
}
