using System;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// What keeps Storm Mode's wind off the rider, engine-free. Indoors there is none: its share eases
    /// to nothing within EaseSeconds of the door and back once the rider has been out for AfterSeconds.
    /// Between houses, rock walls and trees there is less of it than on the open mountain (Section).
    /// </summary>
    public sealed class WindShelter
    {
        public const float EaseSeconds = 0.5f;
        /// <summary>Seconds after the exit before gusts and boulders come again.</summary>
        public const float AfterSeconds = 3f;

        private readonly IndoorHold _hold = new IndoorHold(AfterSeconds);

        /// <summary>How much of the wind reaches the rider: 1 out on the mountain, 0 indoors.</summary>
        public float Share { get; private set; } = 1f;

        /// <summary>Indoors, or out for less than AfterSeconds: no gust is announced.</summary>
        public bool Sheltered => _hold.Held;

        /// <summary>One frame: returns Share.</summary>
        public float Step(bool indoors, float dt)
        {
            float target = _hold.Step(indoors, dt) ? 0f : 1f;
            if (dt > 0f)
            {
                float most = dt / EaseSeconds;
                float change = target - Share;
                Share += Math.Max(-most, Math.Min(most, change));
            }
            return Share;
        }

        /// <summary>Seconds for all of a change from one section's share to the next's.</summary>
        public const float SectionEase = 2f;

        /// <summary>How much of the wind the section the rider is in lets through, eased: 1 on the open mountain.</summary>
        public float Section { get; private set; } = 1f;

        /// <summary>The wind's share in a section of the course.</summary>
        public static float SectionShare(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.Town:
                case CourseSection.Resort:
                case CourseSection.Couloir: return 0.6f;    // walls on both sides, and cars in two of them
                case CourseSection.Glacier: return 0.7f;    // the board slides wide there, and a crevasse ends the run
                case CourseSection.LightShow:               // arches and hedges
                case CourseSection.TreeLine:
                case CourseSection.TrickPark: return 0.8f;
                default: return 1f;
            }
        }

        /// <summary>One frame in a section: returns Section.</summary>
        public float StepSection(CourseSection section, float dt)
        {
            if (dt > 0f)
            {
                float most = dt / SectionEase;
                Section += Math.Max(-most, Math.Min(most, SectionShare(section) - Section));
            }
            return Section;
        }

        public void Reset()
        {
            _hold.Reset();
            Share = 1f;
            Section = 1f;
        }
    }
}
