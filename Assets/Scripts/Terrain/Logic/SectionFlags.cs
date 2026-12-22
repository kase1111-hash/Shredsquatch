using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What is true of a course section, for the code that would otherwise keep a list of sections by
    /// hand (CourseMap.HasFlag, HasFlagAt, AnyHasFlag). CourseMap's table gives each section its own.
    /// </summary>
    [Flags]
    public enum SectionFlags
    {
        /// <summary>Nothing special: the ground is dressed as on the mountain.</summary>
        None = 0,
        /// <summary>No scattered trees, rocks, ramps or rails: the section places its own.</summary>
        NoScatter = 1,
        /// <summary>No forest bands, thickets or outcrops.</summary>
        NoForest = 2,
        /// <summary>No seeded coin lines: the section lays its own trails.</summary>
        NoCoins = 4,
        /// <summary>The rollers fade out before it and back in after it (CourseMap.RollerRoom).</summary>
        NoRollers = 8,
        /// <summary>It shapes the snow itself: CourseMap.SectionHeight asks it for a height, and CellHole for cells to leave out.</summary>
        OwnGround = 16,
        /// <summary>People have built here (walls, decks, streets): nothing wild belongs in it.</summary>
        Built = 32,
        /// <summary>No scattered snowmen, signs or other props.</summary>
        NoProps = 64,
        /// <summary>The ground shows no forest floor or thicket litter (GroundTint), as none of the mountain's trees stand on it.</summary>
        Treeless = 128,
        /// <summary>It is announced: a row of signs before it (PropLayout.SectionRowZ) and a banner on the way in (CourseBanner).</summary>
        Banner = 256
    }
}
