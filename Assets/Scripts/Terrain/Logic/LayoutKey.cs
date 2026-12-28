using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A seed and all the settings that decide where the other layouts put things, as they stood when asked: what a layout
    /// that is placed after them (CragLayout, AFrameLayout, SnowBeltLayout) keeps its answers under.
    /// </summary>
    internal struct LayoutKey : IEquatable<LayoutKey>
    {
        private int _seed, _flags;
        private float _chute, _dropForest, _dropExtreme, _cliffForest, _cliffExtreme, _park, _cabin, _lodge;

        public static LayoutKey For(int seed, TerrainFeatureSettings s)
        {
            return new LayoutKey
            {
                _seed = seed,
                _flags = (s.Rollers ? 1 : 0) | (s.Chutes ? 2 : 0) | (s.Drops ? 4 : 0) | (s.ParkLines ? 8 : 0) | (s.Cliffs ? 16 : 0)
                    | (s.Runs ? 32 : 0) | (s.Glacier ? 64 : 0) | (s.Structures ? 128 : 0) | (s.Relief ? 256 : 0) | (s.Sections ? 512 : 0)
                    | (s.RollerGrowth ? 1024 : 0) | (s.Lifts ? 2048 : 0) | (s.Slalom ? 4096 : 0) | (s.RailLines ? 8192 : 0) | (s.AFrames ? 16384 : 0)
                    | (s.Crags ? 32768 : 0) | (s.GreatRocks ? 65536 : 0) | (s.BigRides ? 131072 : 0) | (s.SnowTunnels ? 262144 : 0)
                    | (s.Moraine ? 524288 : 0) | (s.Hills ? 1048576 : 0),
                _chute = s.ChuteLaneChance, _dropForest = s.DropChanceForest, _dropExtreme = s.DropChanceExtreme,
                _cliffForest = s.CliffChanceForest, _cliffExtreme = s.CliffChanceExtreme, _park = s.ParkLineChance,
                _cabin = s.CabinChance, _lodge = s.LodgeChance
            };
        }

        public bool Equals(LayoutKey o)
        {
            return _seed == o._seed && _flags == o._flags && _chute == o._chute && _dropForest == o._dropForest
                && _dropExtreme == o._dropExtreme && _cliffForest == o._cliffForest && _cliffExtreme == o._cliffExtreme
                && _park == o._park && _cabin == o._cabin && _lodge == o._lodge;
        }

        public override bool Equals(object obj) => obj is LayoutKey o && Equals(o);

        public override int GetHashCode() => unchecked(_seed * 397 ^ _flags);
    }
}
