namespace Shredsquatch.Tricks
{
    public enum LastTrickKind
    {
        None,
        /// <summary>An air that paid a spin, a grab or a flip.</summary>
        Air,
        /// <summary>An air without a trick in it, paid as a jump or not at all.</summary>
        PlainAir,
        Grind,
        /// <summary>A landing that went wrong: no points.</summary>
        Bail
    }

    /// <summary>
    /// What the rider did last, with everything that was paid for it. TrickController fills one at every
    /// landing and at the end of every grind, and says so once the points are in the run's score
    /// (OnTrickScored): the line under the score and the ski jump's board read the same one. No engine.
    /// </summary>
    public struct LastTrick
    {
        /// <summary>One more for each of them, from 1: whoever waits for a landing knows it by this.</summary>
        public int Serial;
        public LastTrickKind Kind;
        public string Name;
        /// <summary>Paid, every multiplier in.</summary>
        public int Points;
        /// <summary>The part of Points that was for turning smoothly (StyleMeter); 0 when it was not.</summary>
        public int SmoothPoints;
        public LandingGrade Grade;
        /// <summary>Combo, Golden Board and coins together, as paid; for a grind the transfer too.</summary>
        public float Multiplier;
        /// <summary>The combo as it stands with this one; 0 for a grind too short to be a link.</summary>
        public int ComboCount;
        /// <summary>The share it was paid of, as a move done over and over (ComboRules.RepeatFactor): 1 in full. 0 when nothing was paid.</summary>
        public float Repeat;
        /// <summary>Seconds; 0 for a grind.</summary>
        public float AirTime;

        /// <summary>There was a spin, a flip or a rodeo in it.</summary>
        public bool Turned;

        public bool Smooth => SmoothPoints > 0;
        /// <summary>Marked down for being the same move again.</summary>
        public bool MarkedDown => Repeat > 0f && Repeat < 1f;
        /// <summary>It takes the place of the trick before it: a hop between two tricks does not.</summary>
        public bool IsTrick => Points > 0 && (Kind == LastTrickKind.Air || Kind == LastTrickKind.Grind);
    }
}
