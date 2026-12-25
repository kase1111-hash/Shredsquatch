using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The one place to ask what somebody at a height stands on, where the mountain has two floors one over the other. On the ice
    /// river the height field is the bed and the ice is a deck over it (IceRiverLayout): who is on top gets the
    /// ice, who is under it the bed. In a tunnel of snow or a mine the height field is the floor, and what is heaped over it
    /// is a deck of its own (TryMound). Everywhere else it is the height field, whatever the height.
    ///
    /// Heights come from the layout and the snow, not from colliders, so they are right at any distance and before anything is
    /// built. World space.
    /// </summary>
    public static class RideLevels
    {
        // Over somebody's head that a heap of snow over a tunnel is looked for, and how far under their feet (m)
        private const float MoundUp = 2f, MoundDown = 4f, MoundBeside = 24f;

        // Feet no higher over the snow than this are on it (m)
        private const float OnAHeap = 0.3f;

        private static TerrainGenerator s_terrain;
        private static float s_nextLook;

        /// <summary>Which way down the river the rider is on, looked up once a frame (Follow). None everywhere but on or under the ice.</summary>
        public static RiverLevel RiderLevel { get; private set; }

        /// <summary>The same as RiderLevel, and Under on the ramp in, Top on the banks beside the ice (RiverFloors.WayAt).</summary>
        public static RiverLevel RiderWay { get; private set; }

        /// <summary>True while the rider has the river's ice over them, or one of its holes: what falls or blows out in the open does not reach them.</summary>
        public static bool RiderUnderIce => RiderLevel == RiverLevel.Under;

        /// <summary>Look up the rider's own level: IndoorWatcher, once a frame before anybody asks.</summary>
        public static void Follow(Vector3 feet)
        {
            TerrainGenerator terrain = Terrain();
            RiderLevel = At(terrain, feet.x, feet.y, feet.z);
            RiderWay = RiderLevel != RiverLevel.None ? RiderLevel : WayAt(terrain, feet.x, feet.y, feet.z);
        }

        /// <summary>No rider to look up: on no level.</summary>
        public static void Forget()
        {
            RiderLevel = RiderWay = RiverLevel.None;
        }

        #region Which floor

        /// <summary>Which way down the river somebody with their feet at (x, y, z) is on. None off the ice, and with no terrain.</summary>
        public static RiverLevel At(TerrainGenerator terrain, float x, float y, float z)
        {
            if (!OnRiver(terrain, z, out double courseZ)) return RiverLevel.None;
            return IceRiverLayout.LevelAt(terrain.Seed, terrain.Features, x, y, courseZ, terrain.GroundHeightAt(x, z));
        }

        /// <summary>RiverFloors.WayAt in the world: At, and which way those take who are on the ramp or the banks.</summary>
        public static RiverLevel WayAt(TerrainGenerator terrain, float x, float y, float z)
        {
            if (!OnRiver(terrain, z, out double courseZ)) return RiverLevel.None;
            return RiverFloors.WayAt(terrain.Seed, terrain.Features, x, y, courseZ, terrain.GroundHeightAt(x, z));
        }

        // Whether z is in an ice river's section at all: the cheap question first, for the asker is nearly always somewhere else
        private static bool OnRiver(TerrainGenerator terrain, float z, out double courseZ)
        {
            courseZ = 0;
            if (terrain == null || !IceRiverLayout.On(terrain.Features)) return false;
            courseZ = CourseOrigin.CourseZ(z);
            return IceRiverLayout.TryGetPlace(courseZ, out _, out _);
        }

        #endregion

        #region The floors

        /// <summary>
        /// The floor under somebody with their feet at (x, y, z): the river's ice, or its bed for one under the ice or over a hole, the snow
        /// over a tunnel for one on top of it, else the mountain's snow. False where no chunk is loaded.
        /// </summary>
        public static bool TryFloor(float x, float y, float z, out float floorY) => TryFloor(Terrain(), x, y, z, out floorY);

        /// <summary>The same on a terrain the caller has.</summary>
        public static bool TryFloor(TerrainGenerator terrain, float x, float y, float z, out float floorY)
        {
            if (terrain == null || !terrain.TryGetGroundHeight(x, z, out floorY))
            {
                floorY = 0f;
                return false;
            }
            if (OnRiver(terrain, z, out double courseZ))
            {
                RiverLevel level = IceRiverLayout.LevelAt(terrain.Seed, terrain.Features, x, y, courseZ, floorY);
                floorY += RiverFloors.Rise(terrain.Seed, terrain.Features, level, x, courseZ);
            }
            else if (y - floorY > OnAHeap && TryMound(x, y, z, MoundUp, out float mound)) floorY = mound;
            return true;
        }

        /// <summary>
        /// The snow as it is drawn at (x, z) (TryGetSurfaceHeight), but on the river the top of the ice, its holes counted as ice: for
        /// what is always out in the open and goes over them (the riders on the slope, the avalanche). False where no chunk is loaded.
        /// </summary>
        public static bool TryOpen(TerrainGenerator terrain, float x, float z, out float y)
        {
            y = 0f;
            if (terrain == null) return false;

            // The bed's walls are one cell wide: under the ice its smooth height is asked, whose slope the ice's top is measured from
            if (OnRiver(terrain, z, out double courseZ) && RiverFloors.TryPlane(terrain.Seed, terrain.Features, x, courseZ, out float rise))
            {
                if (!terrain.TryGetGroundHeight(x, z, out y)) return false;
                y += rise;
                return true;
            }
            return terrain.TryGetSurfaceHeight(x, z, out y);
        }

        /// <summary>
        /// The surface as it is drawn at (x, z) for something at height y there: TryOpen on top of the ice, the drawn snow (the bed)
        /// everywhere else. For what is put down flat. False where no chunk is loaded.
        /// </summary>
        public static bool TryDrawn(TerrainGenerator terrain, float x, float y, float z, out float drawn)
        {
            return TryDrawnOn(terrain, At(terrain, x, y, z), x, z, out drawn);
        }

        /// <summary>The same on a level found somewhere else.</summary>
        public static bool TryDrawnOn(TerrainGenerator terrain, RiverLevel level, float x, float z, out float drawn)
        {
            if (level == RiverLevel.Top) return TryOpen(terrain, x, z, out drawn);
            drawn = 0f;
            return terrain != null && terrain.TryGetSurfaceHeight(x, z, out drawn);
        }

        /// <summary>
        /// True when a place on the snow at (x, y, z) is not for the rider to be put on, for the ice lies between: at the bottom of a
        /// hole for one on top of it, up on the banks for one under it.
        /// </summary>
        public static bool IceBetween(TerrainGenerator terrain, float x, float y, float z)
        {
            if (RiderLevel == RiverLevel.None) return false;
            RiverLevel there = WayAt(terrain, x, y, z);
            return there != RiverLevel.None && there != RiderLevel;
        }

        /// <summary>
        /// The x of a place on the bank level with the ice at (x, z), clear of its edge, on the nearer side: where somebody on top of it is stood on
        /// the mountain's own snow. x itself off the river.
        /// </summary>
        public static float BankX(TerrainGenerator terrain, float x, float z)
        {
            if (terrain == null || !IceRiverLayout.TryAt(terrain.Seed, terrain.Features, x, CourseOrigin.CourseZ(z), out RiverPlace p)) return x;
            float clear = IceRiverLayout.SheetHalf + BesideIce;
            return Mathf.Abs(p.U) >= clear ? x : p.CentreX + (p.U < 0f ? -clear : clear);
        }

        private const float BesideIce = 6f;

        /// <summary>How far the ice's top is over the height field at (x, z), a hole counted as ice (RiverFloors.TryPlane). False off the ice.</summary>
        public static bool TryIce(TerrainGenerator terrain, float x, float z, out float rise)
        {
            rise = 0f;
            return OnRiver(terrain, z, out double courseZ) && RiverFloors.TryPlane(terrain.Seed, terrain.Features, x, courseZ, out rise);
        }

        /// <summary>True for feet at y that rest on the river's ice at (x, z), within near metres, and not on a hole's air.</summary>
        public static bool OnIce(TerrainGenerator terrain, float x, float y, float z, float near)
        {
            return OnRiver(terrain, z, out double courseZ)
                && IceRiverLayout.TryTop(terrain.Seed, terrain.Features, x, courseZ, out float rise)
                && Mathf.Abs(y - terrain.GroundHeightAt(x, z) - rise) <= near;
        }

        /// <summary>True where the top of the river's ice is packed snow and not bare: the snow gauntlet's stretch.</summary>
        public static bool IsPackedSnow(float z)
        {
            return IceRiverLayout.TryGetPlace(CourseOrigin.CourseZ(z), out _, out double v) && v >= IceRiverLayout.GauntletFrom && v < IceRiverLayout.GauntletTo;
        }

        #endregion

        #region Heaped over a tunnel

        /// <summary>
        /// The top of the snow heaped over a tunnel (a deck that pulls like snow) at (x, z), looked for from up metres over y. Only beside
        /// and over a tunnel's own zones: no car's or cabin's roof is anybody's floor. False where there is none.
        /// </summary>
        public static bool TryMound(float x, float y, float z, float up, out float top)
        {
            top = 0f;
            var at = new Vector3(x, y, z);
            if (!IndoorZone.NearTunnel(at, MoundBeside) || IndoorZone.InTunnel(at)) return false;
            if (!RoofUnder(new Vector3(x, y + up, z), up + MoundDown, out RaycastHit hit)) return false;
            top = hit.point.y;
            return true;
        }

        // The hump's flanks across the couloir's slope are steeper than any floor, and are ridden: only less than this is a wall (the upward part of its normal)
        private const float LeastUp = 0.5f;

        // The first thing below that is ridden on, when it is a deck. The snow of a tunnel's hump is a soft wall as well
        private static bool RoofUnder(Vector3 from, float reach, out RaycastHit hit)
        {
            return Physics.Raycast(from, Vector3.down, out hit, reach, 1 << ParkFeatureBuilder.GroundLayer, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<SignedDeck>() != null && hit.normal.y > LeastUp;
        }

        #endregion

        /// <summary>The mountain that is ridden on (TerrainGenerator, as it wakes).</summary>
        public static void Meet(TerrainGenerator terrain) => s_terrain = terrain;

        // For those who have none at hand. Looked for once a second while there is none
        private static TerrainGenerator Terrain()
        {
            if (s_terrain == null && Time.unscaledTime >= s_nextLook)
            {
                s_nextLook = Time.unscaledTime + 1f;
                s_terrain = Object.FindAnyObjectByType<TerrainGenerator>();
            }
            return s_terrain;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_terrain = null;
            s_nextLook = 0f;
            Forget();
        }
    }
}
