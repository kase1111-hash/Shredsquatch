using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Film
{
    /// <summary>
    /// Where a reel may be shot: stretches of the mountain that are worth seeing, each with a few lines down
    /// it to try. Which of them are clear only SasquatchFilmScout knows: whatever gets built on this
    /// mountain, a line that something stands on is never ridden.
    /// </summary>
    public static class SasquatchFilmSpots
    {
        private struct Spot
        {
            public SasquatchFilmPlace Place;
            public CourseSection Section;
            public int Which;       // a run's track, or the section's cycle
            public double From, To; // a run's stretch (course z)
        }

        private static readonly Spot[] All =
        {
            Section(SasquatchFilmPlace.LightShow, CourseSection.LightShow, 0), Section(SasquatchFilmPlace.LightShow, CourseSection.LightShow, 1),
            Section(SasquatchFilmPlace.Glacier, CourseSection.Glacier, 0), Section(SasquatchFilmPlace.Glacier, CourseSection.Glacier, 1),
            Section(SasquatchFilmPlace.Lake, CourseSection.Lake, 0), Section(SasquatchFilmPlace.Lake, CourseSection.Lake, 1),
            Section(SasquatchFilmPlace.Resort, CourseSection.Resort, 0), Section(SasquatchFilmPlace.Resort, CourseSection.Resort, 1),
            Section(SasquatchFilmPlace.Moguls, CourseSection.Moguls, 0), Section(SasquatchFilmPlace.Moguls, CourseSection.Moguls, 1),
            Section(SasquatchFilmPlace.TrickPark, CourseSection.TrickPark, 0), Section(SasquatchFilmPlace.TrickPark, CourseSection.TrickPark, 1),
            Run(-1, 2200, 4300), Run(1, 1850, 4300), Run(0, 4200, 5800), Run(-3, 5350, 7350), Run(2, 7250, 8500)
        };

        public static int Count => All.Length;

        private const double LineStep = 20;
        private const int LinesEachWay = 10, ShowsEachWay = 1;

        /// <summary>Lines there are to try down a spot.</summary>
        public static int LinesOf(int spot)
        {
            switch (All[spot].Place)
            {
                case SasquatchFilmPlace.Run: return 1;
                case SasquatchFilmPlace.LightShow: return 2 * ShowsEachWay + 1;
                default: return 2 * LinesEachWay + 1;
            }
        }

        public static SasquatchFilmPlace PlaceOf(int spot) => All[spot].Place;

        /// <summary>
        /// Line n of a spot, over all of its length. The first is the one the roll points at. Every
        /// lane of a light show has a drive of its own, and the lines there are those.
        /// </summary>
        public static SasquatchFilmReel Line(int spot, int n, double roll)
        {
            Spot at = All[spot];
            var reel = new SasquatchFilmReel { Place = at.Place, Spot = spot };
            if (at.Place == SasquatchFilmPlace.Run)
            {
                reel.Track = at.Which;
                reel.StartZ = at.From;
                reel.EndZ = at.To;
                return reel;
            }

            int lines = LinesOf(spot);
            int step = (n + (int)(roll * lines)) % lines;
            reel.X = (step % 2 == 0 ? -(step / 2) : step / 2 + 1) * (at.Place == SasquatchFilmPlace.LightShow ? LightShowLayout.LanePitch : LineStep);
            reel.StartZ = CourseMap.SectionStart(at.Section, at.Which);
            reel.EndZ = CourseMap.SectionEnd(at.Section, at.Which);
            return reel;
        }

        private static Spot Section(SasquatchFilmPlace place, CourseSection section, int cycle)
        {
            return new Spot { Place = place, Section = section, Which = cycle };
        }

        private static Spot Run(int track, double from, double to)
        {
            return new Spot { Place = SasquatchFilmPlace.Run, Which = track, From = from, To = to };
        }
    }
}
