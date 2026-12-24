using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Film
{
    /// <summary>
    /// The last look at a reel, at the mountain as it stands: the layouts know the big things
    /// (SasquatchFilmGround), but jumps, rails and props are put down as the snow is, and only their
    /// colliders say where. It looks along the band the two of them ride in, a box at a time, as far as
    /// the snow has been made, and once more a little way ahead of them as they come, for what was put up late.
    /// </summary>
    internal sealed class SasquatchFilmBelt
    {
        private const float BoxLength = 8f;
        private const float HalfWidth = (float)SasquatchFilmGround.HalfWidth - 1f;
        private const float Low = 0.45f, High = 3.6f;       // over the snow: a drift is ridden over, an arch under
        private const double SecondLook = 110;              // metres ahead of the first of them

        // What is hit (OpenSnow), and what is ridden: a kicker or a box is on the ground's layer, a rail on its own
        private const int Mask = OpenSnow.SolidMask | (1 << 8) | (1 << 11);

        private readonly TerrainGenerator _terrain;
        private readonly Transform _ignored;
        private readonly Collider[] _hits = new Collider[24];
        private SasquatchFilmReel _reel;
        private double _seen, _seenAgain;

        /// <param name="ignored">Whose colliders do not count: the player's.</param>
        public SasquatchFilmBelt(TerrainGenerator terrain, Transform ignored)
        {
            _terrain = terrain;
            _ignored = ignored;
        }

        public void Begin(in SasquatchFilmReel reel)
        {
            _reel = reel;
            _seen = _seenAgain = reel.StartZ;
        }

        /// <summary>
        /// Look at so many more boxes, as far as there is snow, and at the one coming up to front (course z).
        /// True when something is in the way: at is then its place.
        /// </summary>
        public bool Look(int boxes, double front, out double at)
        {
            for (; boxes > 0 && _seen < _reel.EndZ; boxes--)
            {
                if (!Box(_seen, out bool solid)) break;
                if (solid)
                {
                    at = _seen;
                    return true;
                }
                _seen += BoxLength;
            }

            while (_seenAgain < front + SecondLook && _seenAgain < _seen)
            {
                if (Box(_seenAgain, out bool solid) && solid)
                {
                    at = _seenAgain;
                    return true;
                }
                _seenAgain += BoxLength;
            }
            at = 0;
            return false;
        }

        /// <summary>False where there is no snow yet.</summary>
        private bool Box(double z, out bool solid)
        {
            solid = false;
            double end = z + BoxLength;
            float x0 = (float)_reel.LineX(_terrain.Seed, z), x1 = (float)_reel.LineX(_terrain.Seed, end);
            float z0 = CourseOrigin.WorldZ(z), z1 = CourseOrigin.WorldZ(end);
            if (!_terrain.TryGetSurfaceHeight(x0, z0, out float y0) || !_terrain.TryGetSurfaceHeight(x1, z1, out float y1)) return false;

            var from = new Vector3(x0, y0, z0);
            var to = new Vector3(x1, y1, z1);
            Quaternion along = Quaternion.LookRotation(to - from, Vector3.up);
            var half = new Vector3(HalfWidth, 0.5f * (High - Low), 0.5f * (to - from).magnitude);
            Vector3 middle = 0.5f * (from + to) + along * Vector3.up * (0.5f * (High + Low));
            int count = Physics.OverlapBoxNonAlloc(middle, half, _hits, along, Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];
                if (hit == null || hit.transform.IsChildOf(_ignored) || hit.TryGetComponent(out TerrainChunk _)) continue;
                solid = true;
            }
            return true;
        }
    }
}
