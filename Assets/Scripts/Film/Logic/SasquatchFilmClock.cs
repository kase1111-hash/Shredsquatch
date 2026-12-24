using System;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Film
{
    /// <summary>The hour, as kilometres into the mountain's day (DayCycle): it runs on by itself, from the end of an afternoon.</summary>
    public sealed class SasquatchFilmClock
    {
        /// <summary>Kilometres of the day to a second: a whole one in about thirteen minutes.</summary>
        public const double KmPerSecond = 1.0 / 60;

        // The sun low, a minute and a bit before dusk begins
        private const double StartKm = DayCycle.DuskStartKm - 1.1;

        // Dark enough for the lights a little after night begins, until a little before dawn
        private const double DarkFrom = DayCycle.NightStartKm + 0.3, DarkTo = DayCycle.DayKm - 0.4;

        public double Km { get; private set; } = StartKm;

        public void Step(double dt)
        {
            Km += Math.Max(0, dt) * KmPerSecond;

            // From the second day to the second day: the sky of the first morning has no night before it
            if (Km >= 2 * DayCycle.DayKm) Km -= DayCycle.DayKm;
        }

        public TimeOfDay Phase => DayCycle.PhaseAt((float)Km);

        /// <summary>It will be dark this many seconds from now, and for a whole reel after that.</summary>
        public bool DarkIn(double seconds)
        {
            double km = (Km + seconds * KmPerSecond) % DayCycle.DayKm;
            return km > DarkFrom && km < DarkTo;
        }
    }
}
