using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Lake
{
    /// <summary>
    /// The rink's measures and what the rider gets out of a hockey game. The rink lies along the hill, its middle
    /// at the origin, +Z down the hill: metres on the ice. Its long sides are heaps of snow nobody is stopped
    /// by, its two ends are open, so a rider comes in at the top and goes out at the bottom.
    /// </summary>
    public static class HockeyRules
    {
        public const int SaltGame = 435;

        /// <summary>Half its width and its length, from heap to heap and end to end.</summary>
        public const float HalfWidth = 13f, HalfLength = 28f;

        /// <summary>A goal's mouth this far from the middle of the rink, how wide and high it is inside its posts, and how deep behind.</summary>
        public const float GoalLine = 23f, GoalHalfWidth = 1.05f, GoalHeight = 1.25f, GoalDepth = 0.95f;

        /// <summary>Between the two blue lines and the middle, the ring in the middle, and the half ring before each goal.</summary>
        public const float BlueLine = 8f, RingRadius = 3.6f, CreaseRadius = 2f;

        /// <summary>Players a side besides the goalie; with the light tree line (a phone, Low quality) one less.</summary>
        public const int Skaters = 3, LightSkaters = 2;

        /// <summary>The puck, a good deal bigger than life so it can be seen.</summary>
        public const float PuckRadius = 0.17f, PuckHeight = 0.1f;

        /// <summary>The rider sends the puck off from this near, at this much of their own speed, between these (m/s).</summary>
        public const float KickReach = 0.95f, KickShare = 1.1f, KickLeast = 8f, KickMost = 22f;

        /// <summary>...and into a goal's mouth when that is no further than this off the way it goes (radians).</summary>
        public const float KickHelp = 0.24f;

        /// <summary>A board higher over the ice than this goes over the puck (m).</summary>
        public const float KickHeight = 0.6f;

        /// <summary>The puck in a goal off the rider's board, and all the way through the game without touching anybody: once a lake each.</summary>
        public const int GoalPoints = 500, PassPoints = 250;

        /// <summary>A pass through longer than this is no pass through (s): the rider stood about in there.</summary>
        public const float PassMostSeconds = 25f;

        /// <summary>The scoreboard stands this far outside the rink, on the side away from the safe way, and this far down it from its middle (m).</summary>
        public const float BoardOut = 3.4f, BoardAlong = -8f;

        /// <summary>The seed of the game on one lake: the same one every time this course is ridden.</summary>
        public static int SeedOf(int seed, int cycle, int lane)
        {
            return 1 + (int)(TerrainFeatures.U01(seed, cycle * 64 + lane, 0, SaltGame) * 1e9);
        }

        /// <summary>On the rink's ice, metres from its middle.</summary>
        public static bool Inside(float x, float z)
        {
            return Math.Abs(x) <= HalfWidth && Math.Abs(z) <= HalfLength;
        }
    }

    /// <summary>Watches the rider go through a game: in over the top end, out over the bottom one, nobody touched.</summary>
    public struct HockeyPassage
    {
        private bool _in, _clean, _had;
        private float _seconds, _z;

        public void Reset()
        {
            _in = _clean = _had = false;
        }

        /// <summary>They touched a player, fell or stopped riding: this time does not count.</summary>
        public void Spoil()
        {
            _clean = false;
        }

        /// <summary>One frame: where the rider is on the rink's own ice. True as they come out at the bottom, clean.</summary>
        public bool Step(float x, float z, float dt)
        {
            float before = _z;
            bool had = _had;
            _z = z;
            _had = true;
            bool inside = HockeyRules.Inside(x, z);
            if (!_in)
            {
                // Coming in from anywhere but the top end is watching, not passing
                if (had && before < -HockeyRules.HalfLength && z >= -HockeyRules.HalfLength && Math.Abs(x) <= HockeyRules.HalfWidth)
                {
                    _in = _clean = true;
                    _seconds = 0f;
                }
                return false;
            }

            _seconds += dt;
            if (inside) return false;
            _in = false;
            return _clean && z > HockeyRules.HalfLength && Math.Abs(x) <= HockeyRules.HalfWidth + 1f && _seconds <= HockeyRules.PassMostSeconds;
        }
    }
}
