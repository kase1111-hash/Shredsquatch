using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// When the board meets the snow, and when a crest throws it off (decision 3): engine-free so the
    /// numbers can be pinned. A grounded board is held to the snow by SnowboardPhysics' ground band
    /// (1.0 m); in the air it is down only on touching down: the controller touched something below,
    /// or the snow is within TouchdownReach and the board is closing on it. At speed, a crest whose far
    /// side falls away faster than the board can follow pops it into a short air that falls at
    /// PopGravity times gravity (moguls give hops, not flights).
    /// </summary>
    public static class CrestPop
    {
        /// <summary>km/h: no pops below this.</summary>
        public const float MinKmh = 45f;

        /// <summary>The face under the board must turn down from the board's motion by at least this slope (rise per metre).</summary>
        public const float BreakSlope = 0.02f;

        /// <summary>Metres ahead the snow is looked at.</summary>
        public const float Reach = 4f;

        /// <summary>Metres: the snow Reach ahead must lie at least this far under the board's path for a pop.</summary>
        public const float FarLift = 0.25f;

        /// <summary>A popped air falls at this many times the board's gravity (60 m/s^2 with gravity 20).</summary>
        public const float PopGravity = 3f;

        /// <summary>The look ahead starts this far above the higher of the snow here and the path, and reaches ProbeDown below it.</summary>
        public const float ProbeUp = 1f;
        public const float ProbeDown = 6f;

        /// <summary>Metres: the touchdown reach is never less than this, and is the rest gap plus TouchdownSlack on steep faces.</summary>
        public const float TouchdownMin = 0.35f;
        public const float TouchdownSlack = 0.05f;

        /// <summary>
        /// The mountain's own snow steeper than 60 degrees (a normal whose up part is under this) is a wall,
        /// never ground: riding, the ray would hold the board to a cliff's face all the way down it, and in
        /// the air it would put the board down on it.
        /// </summary>
        public const float StandMinUp = 0.5f;

        /// <summary>True on snow whose normal's up part is ny when it is too steep to stand or ride on.</summary>
        public static bool TooSteep(float ny) => ny < StandMinUp;

        /// <summary>Fast enough to pop.</summary>
        public static bool Fast(float speedKmh) => speedKmh >= MinKmh;

        /// <summary>
        /// The board crossed a crest: the slope of its motion (rise per horizontal metre) is above the
        /// slope of the face now under it, along the same way, by BreakSlope or more.
        /// </summary>
        public static bool Crossed(float motionSlope, float faceSlope) => motionSlope - faceSlope >= BreakSlope;

        /// <summary>
        /// How far the board's path rises (negative: falls) over Reach metres flown from here at
        /// horizontal speed vh (m/s) leaving at motionSlope, under PopGravity times gravity.
        /// </summary>
        public static float PathRise(float motionSlope, float vh, float gravity)
        {
            if (!(vh > 0f)) return 0f;
            float t = Reach / vh;
            return motionSlope * Reach - 0.5f * PopGravity * gravity * t * t;
        }

        /// <summary>The snow Reach ahead lies at least FarLift under the path: the board leaves it.</summary>
        public static bool Lifts(float snowHere, float pathRise, float snowAhead) => snowHere + pathRise - snowAhead > FarLift;

        /// <summary>
        /// Height of a resting capsule's foot above the snow straight under it on snow whose normal's
        /// up part is ny: the bottom sphere (radius) touches the slope off-centre, plus the skin.
        /// </summary>
        public static float RestGap(float radius, float skin, float ny)
        {
            if (!(ny > 0.05f)) ny = 0.05f;
            if (ny > 1f) ny = 1f;
            return (radius + skin) / ny - radius;
        }

        /// <summary>How near (m) the snow must be under an airborne board for a closing board to be down.</summary>
        public static float TouchdownReach(float radius, float skin, float ny)
        {
            float reach = RestGap(radius, skin, ny) + TouchdownSlack;
            return reach > TouchdownMin ? reach : TouchdownMin;
        }

        /// <summary>
        /// An airborne board is down when the controller touched something below in its last move, or
        /// the snow under it is within reach and the board moves into it (velocity . normal below 0).
        /// </summary>
        public static bool Touchdown(bool touchedBelow, float gap, float reach, float intoSnow)
        {
            return touchedBelow || (gap <= reach && intoSnow < 0f);
        }
    }
}
