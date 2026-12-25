using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Film
{
    /// <summary>
    /// Is there anything in the way? Asks every layout there is. No layout may ask this: it asks the ones
    /// that must not ask each other.
    /// </summary>
    public sealed class SasquatchFilmGround
    {
        /// <summary>Metres to either side of a reel's line that the two of them use, arms and boards included.</summary>
        public const double HalfWidth = 7;

        /// <summary>Clear snow beyond that, all along, but among the lights.</summary>
        public const double Room = 2.5;

        /// <summary>Rows this far apart are looked at (m), and places in a row.</summary>
        public const double RowStep = 4;
        private const double Across = 3.5;

        // Boards hold on ice, but not over thin ice, nor near a crevasse
        private const double CrevasseRoom = 5;

        private readonly int _seed;
        private readonly TerrainFeatureSettings _settings;
        private readonly List<TreeLineTree> _trees = new List<TreeLineTree>(64);

        public SasquatchFilmGround(int seed, TerrainFeatureSettings settings)
        {
            _seed = seed;
            _settings = settings;
        }

        public int Seed => _seed;

        /// <summary>The whole row across the line at z is clear.</summary>
        public bool RowClear(in SasquatchFilmReel reel, double z)
        {
            double x = reel.LineX(_seed, z);

            // Among the lights there is a drive to go down, or it is not worth the way
            bool lights = reel.Place == SasquatchFilmPlace.LightShow;
            if (lights && LightShowLayout.Packed(_seed, x, z) < 0.9) return false;

            // They stand close along it, for that is what they are for, and the show itself keeps its drive free
            double room = lights ? 0 : Room;
            for (double u = -HalfWidth; u <= HalfWidth + 0.01; u += Across)
            {
                if (!Clear(x + u, z, room)) return false;
            }
            return true;
        }

        public bool Clear(double x, double z) => Clear(x, z, Room);

        private bool Clear(double x, double z, double room)
        {
            if (CragLayout.BlocksWithGap(_seed, _settings, x, z, room) || AFrameLayout.Blocks(_seed, _settings, x, z, room)
                || BigRideLayout.Blocks(_seed, _settings, x, z, room) || SnowBeltLayout.Blocks(_seed, _settings, x, z, room)
                || JumpGapLips.Blocks(_seed, _settings, x, z, room)) return false;
            if (!Free(x, z) || !Free(x - room, z) || !Free(x + room, z)) return false;
            if (z < CourseMap.HighCountryZ) return true;

            if (GlacierLayout.NearCrevasse(_seed, _settings, x, z, CrevasseRoom)) return false;
            switch (CourseMap.SectionAt(z))
            {
                case CourseSection.TreeLine: return !(CourseMap.NearestTree(_seed, x, z, room + 1, _trees) < room + 1);
                case CourseSection.Lake: return !LakeLayout.ThinAt(_seed, x, z);
                default: return true;
            }
        }

        private bool Free(double x, double z)
        {
            if (StructureLayout.Blocks(_seed, _settings, x, z) || LiftLayout.IsReserved(_seed, _settings, x, z)
                || RailLineLayout.IsReserved(_seed, _settings, x, z) || SlalomLayout.IsReserved(_seed, _settings, x, z)) return false;

            // Above the high country the woods are everywhere but on the runs
            if (z < CourseMap.HighCountryZ) return RunLayout.ClearsTrees(_seed, _settings, x, z);
            return !SectionLayouts.BlocksRider(_seed, _settings, x, z) && !SectionLayouts.Blocks(_seed, _settings, x, z);
        }
    }
}
