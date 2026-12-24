using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// What the water of a hot spring does to a board going through it (SnowboardPhysics, HotSpringWatcher). It is a real drag:
    /// the faster the board, the more it loses every second, whatever the slope pulls; and never below FloorKmh, so that a spring alone
    /// hands nobody to the Sasquatch. Jumped over, it costs nothing. Engine-free.
    /// </summary>
    public static class HotSpringRules
    {
        /// <summary>The water takes no speed from a board slower than this (km/h).</summary>
        public const float FloorKmh = 25f;

        /// <summary>The share of what a board has over the floor that goes in a second, compounded: through a spring's 12 m at 80 km/h it comes out at about 53.</summary>
        public const float Drag = 1f;

        /// <summary>The board's top speed in the water (SpeedSource.Water).</summary>
        public const float TopScale = 0.6f;

        /// <summary>Metres between two rings on the water behind the board, and seconds between two splashes heard.</summary>
        public const float RingEvery = 1.5f, SplashEvery = 0.26f;

        /// <summary>The speed (m/s) after dt seconds in the water.</summary>
        public static float Speed(float speed, float dt)
        {
            const float floor = FloorKmh / 3.6f;
            if (!(speed > floor) || !(dt > 0f)) return speed;
            return floor + (speed - floor) * MathF.Exp(-Drag * dt);
        }

        /// <summary>How hard a board going this fast (km/h) hits the water, 0.25 to 1: the size and the sound of its splash.</summary>
        public static float Splash(float kmh) => 0.25f + 0.75f * MathF.Max(0f, MathF.Min(1f, (kmh - 15f) / 75f));
    }
}
