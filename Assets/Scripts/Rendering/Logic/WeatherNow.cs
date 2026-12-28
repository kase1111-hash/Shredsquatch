namespace Shredsquatch.Rendering
{
    /// <summary>What the weather makes of the air at one place of a run (WeatherRules). No UnityEngine.</summary>
    public struct WeatherNow
    {
        /// <summary>How far the rider sees (m): never further than the hour alone would let them.</summary>
        public float Visibility;

        /// <summary>How far the sky is closed over with cloud and fog, 0-1.</summary>
        public float Overcast;

        /// <summary>How much of it looks like Storm Mode's blizzard, 0-1. Only the look: nothing here pushes a rider.</summary>
        public float Storm;

        /// <summary>How heavily it snows on top of the flakes that always fall, 0-1.</summary>
        public float Snow;

        /// <summary>How fast the snow and the smoke drift sideways (m/s, + to the right).</summary>
        public float Drift;
    }
}
