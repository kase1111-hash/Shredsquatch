using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Which music a run rides to, and how long one track takes to fade into the next. The day's
    /// four tracks follow the time of day (Morning at dawn, Ride at midday, Evening at dusk,
    /// Night at night) at the furthest point the run has reached (DayProgress), so being put
    /// back up the slope never switches the music back; the light show has its carol for as long as
    /// one is in it; the chase overrides them all, for as long as ChaseMusicRule gives it. A change
    /// of the time of day fades slowly, as the light does, and so does the carol, into the lights and
    /// out of them; everything else at the usual pace.
    /// </summary>
    public static class MusicChoice
    {
        /// <summary>Seconds one of the day's tracks takes to fade into the next as the time of day changes.</summary>
        public const float DayFadeSeconds = 4f;

        /// <summary>Seconds every other change of track takes: into and out of the chase, the menu, a new run.</summary>
        public const float FadeSeconds = 1.5f;

        /// <summary>The track for a time of day.</summary>
        public static MusicTrack ForPhase(TimeOfDay phase)
        {
            switch (phase)
            {
                case TimeOfDay.Dawn: return MusicTrack.Morning;
                case TimeOfDay.Dusk: return MusicTrack.Evening;
                case TimeOfDay.Night: return MusicTrack.Night;
                default: return MusicTrack.Ride;
            }
        }

        /// <summary>
        /// The track to ride to: the chase's while the Sasquatch is close, otherwise the one for
        /// the time of day the run has reached (DayProgress.Phase, not the time of day where the
        /// rider happens to be).
        /// </summary>
        public static MusicTrack ForRide(TimeOfDay reached, bool chase)
        {
            return chase ? MusicTrack.Chase : ForPhase(reached);
        }

        /// <summary>The same, with the light show's carol in place of the time of day's while the rider is in it (LightShowSounds.Hears).</summary>
        public static MusicTrack ForRide(TimeOfDay reached, bool chase, bool lightShow)
        {
            return lightShow && !chase ? MusicTrack.Carol : ForRide(reached, chase);
        }

        /// <summary>True for a track that is not made with the rest but only once the rider is on the way to where it is heard: one who never gets there never pays for it.</summary>
        public static bool IsMadeOnTheWay(MusicTrack track) => track == MusicTrack.Carol;

        /// <summary>True for the four tracks the day rides to: Morning, Ride, Evening and Night.</summary>
        public static bool IsDayTrack(MusicTrack track)
        {
            return track == MusicTrack.Morning || track == MusicTrack.Ride
                || track == MusicTrack.Evening || track == MusicTrack.Night;
        }

        /// <summary>
        /// Seconds to fade from one track to another: DayFadeSeconds from one of the day's tracks
        /// into another of them or into and out of the light show's carol, FadeSeconds for anything
        /// else, including from silence (null) and a track to itself.
        /// </summary>
        public static float FadeFor(MusicTrack? from, MusicTrack to)
        {
            if (from.HasValue && from.Value != to && Gentle(from.Value) && Gentle(to)) return DayFadeSeconds;
            return FadeSeconds;
        }

        private static bool Gentle(MusicTrack track) => IsDayTrack(track) || track == MusicTrack.Carol;

        /// <summary>
        /// How loud a track plays against the others (1 = as rendered). The menu theme has no
        /// drums, so at the same level it sounds as loud as the riding track; it sits under it.
        /// </summary>
        public static float Gain(MusicTrack track)
        {
            return track == MusicTrack.Menu ? 0.85f : 1f;
        }
    }
}
