namespace Shredsquatch.Tricks
{
    /// <summary>What a landing did to the combo.</summary>
    public enum ComboStep
    {
        /// <summary>A plain air (or a crash): no link, the combo untouched, its window not refreshed.</summary>
        None = 0,
        /// <summary>The first link of a new combo.</summary>
        Started = 1,
        /// <summary>A new link: the count goes up.</summary>
        Extended = 2,
        /// <summary>The same trick as the last link: no new link, but the chain stays alive.</summary>
        Repeated = 3
    }
}
