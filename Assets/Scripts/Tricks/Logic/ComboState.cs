namespace Shredsquatch.Tricks
{
    /// <summary>A combo in progress (default: none).</summary>
    public struct ComboState
    {
        /// <summary>Links in the combo (0: none).</summary>
        public int Count;
        /// <summary>When the last link landed (game seconds).</summary>
        public float LastLinkTime;
        /// <summary>The last link's name, for the repeat rule.</summary>
        public string LastLinkName;
        /// <summary>A combo is on.</summary>
        public bool Active => Count > 0;
    }
}
