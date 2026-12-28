using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// What the rest of the mountain asks a dogsled race before it puts somebody somewhere. All of it is no in every other mode, and where the way is
    /// not worked out yet: nobody waits for that.
    /// </summary>
    public partial class DogRaceDirector
    {
        // Other riders start no nearer to the way than this (m)
        private const double RidersOff = 8;

        /// <summary>Whether something at course x, z is nearer than room metres to where a sled of the race may run.</summary>
        public static bool NeedsRoom(double x, double z, double room)
        {
            if (!TryGetRace(out DogRaceDirector me)) return false;
            int lane = IceRiverLayout.LaneOf(x), seed = me._terrain.Seed;
            TerrainFeatureSettings s = me._terrain.Features;
            return DogRaceLine.IsReady(seed, s, lane, z) && x > DogRaceLine.XAt(seed, s, lane, z, DogRaceWay.FirstColumn) - room
                && x < DogRaceLine.XAt(seed, s, lane, z, DogRaceWay.LastColumn) + room;
        }

        /// <summary>Whether no other rider may start there: near the way, and wherever the snow is too narrow for a race and them.</summary>
        public static bool KeepsRidersOff(double x, double z)
        {
            if (!TryGetRace(out _)) return false;
            switch (CourseMap.SectionAt(z))
            {
                case CourseSection.IceRiver:
                case CourseSection.Couloir:
                case CourseSection.TreeLine:
                case CourseSection.Lodge: return true;
                default: return NeedsRoom(x, z, RidersOff);
            }
        }

        /// <summary>Heading change that keeps another rider off the rivals' teams, as NpcSteering.GiveWay.</summary>
        public static float GiveWay(float x, float z, float preferSide)
        {
            if (!TryGetRace(out DogRaceDirector me)) return 0f;
            float most = 0f;
            for (int i = 0; i < me._teams.Length; i++)
            {
                DogRaceTeamBody team = me._teams[i];
                if (team == null || !team.IsShown) continue;
                float dx = team.At.x - x, dz = team.At.z - z;
                // They come from behind as well: from twenty metres on
                if (dz > 32f || dz < -22f || Mathf.Abs(dx) > 5f) continue;
                float bias = NpcSteering.GiveWay(dx, Mathf.Abs(dz), 3.6f, 26f, preferSide);
                if (Mathf.Abs(bias) > Mathf.Abs(most)) most = bias;
            }
            return most;
        }

        private static bool TryGetRace(out DogRaceDirector race)
        {
            race = Instance;
            return race != null && !race._failed && race._terrain != null && race._manager != null && race._manager.CurrentMode == GameMode.DogSled;
        }
    }
}
