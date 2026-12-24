using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Props;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        private readonly List<PropPlan> _propPlans = new List<PropPlan>();
        private System.Func<double, double, double> _propCover;
        private System.Func<double, double, bool> _propBlocked;
        private TerrainChunk _propChunk;
        private bool _propsFailed;

        /// <summary>
        /// Puts this chunk's props on the snow: snowmen, warning and trail signs, decorated trees
        /// and balloons. It runs after the park features and before the trees, rocks, coins and
        /// rails, so it can reserve its spots (add chunk-local entries to _reservations) and they
        /// keep clear. It never draws from _seededRandom: where the props stand is PropLayout's
        /// pure function of the seed and the position.
        /// </summary>
        private void SpawnChunkProps(TerrainChunk chunk, Vector2Int coord, TerrainZone zone)
        {
            if (_propsFailed || chunk == null) return;

            try
            {
                PlaceProps(chunk, coord);
            }
            catch (System.Exception ex)
            {
                // The slope is complete without them: say so once and stop trying
                _propsFailed = true;
                Debug.LogWarning("[TerrainGenerator] Props switched off: " + ex.Message);
            }
            finally
            {
                _propChunk = null;
            }
        }

        private void PlaceProps(TerrainChunk chunk, Vector2Int coord)
        {
            if (_propCover == null) _propCover = PropCover;
            if (_propBlocked == null) _propBlocked = PropBlocked;
            _propChunk = chunk;

            double originX = coord.x * (double)_chunkSize;
            double originZ = coord.y * (double)_chunkSize;
            double half = _chunkSize * 0.5;

            _propPlans.Clear();
            PropLayout.Plan(_seed, _features, originX - half, originZ - half, originX + half, originZ + half,
                _propCover, _propBlocked, _propPlans);

            for (int i = 0; i < _propPlans.Count; i++)
            {
                PropPlan plan = _propPlans[i];
                float x = (float)(plan.X - originX);
                float z = (float)(plan.Z - originZ);

                GameObject prop = PropFactory.Build(plan, PlainMaterial);
                if (prop == null) continue;

                float y = PropFactory.BaseHeight(plan, chunk, x, z);
                chunk.AdoptObject(prop, new Vector3(x, y, z), Quaternion.Euler(0f, plan.Yaw, 0f));

                // A square of ground of its own: the trees, rocks, coins and rails keep off it
                float r = PropLayout.ReserveRadius(plan);
                _reservations.Add(new ParkReservation
                {
                    Origin = new Vector2(x, z - r),
                    Dir = new Vector2(0f, 1f),
                    Length = 2f * r,
                    HalfWidthStart = r,
                    HalfWidthEnd = r
                });
            }
        }

        /// <summary>How thickly the trees stand at a world point (0 glade to 1 grove); for the hiker's hiding places too (HikerLayout).</summary>
        internal double PropCover(double worldX, double worldZ)
        {
            return GroveCover((float)worldX, (float)worldZ);
        }

        // Ground this chunk's park features have taken (props keep off it)
        private bool PropBlocked(double worldX, double worldZ)
        {
            if (_propChunk == null) return false;

            float x = (float)(worldX - _propChunk.ChunkCoord.x * (double)_chunkSize);
            float z = (float)(worldZ - _propChunk.ChunkCoord.y * (double)_chunkSize);
            for (int i = 0; i < _reservations.Count; i++)
            {
                if (_reservations[i].Contains(x, z)) return true;
            }
            return false;
        }
    }
}
