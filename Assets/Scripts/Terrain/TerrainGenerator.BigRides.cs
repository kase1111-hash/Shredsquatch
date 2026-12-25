using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The canyons' and the mine shafts' share of building a chunk (BigRideLayout). A strip is longer than a chunk, so each
    /// chunk builds the part of it that is its own. The canyon's cut is in the snow already (TerrainFeatures.HeightOffset); what is built on it and
    /// the whole of a mine shaft come from two other files of this class, TerrainGenerator.Canyons.cs and
    /// TerrainGenerator.Mines.cs: solids in _AddChunk, on the chunk's own frame, decoration in _Continue, one piece a
    /// frame. The coins that lead in are laid here.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>A canyon's strip meets the chunk's square: build what stands in the square.</summary>
        partial void Canyon_AddChunk(TerrainChunk chunk, Vector2Int coord, in BigRide ride);

        /// <summary>One piece of the canyons' leftover work, on a frame that built no chunk.</summary>
        partial void Canyon_Continue();

        /// <summary>Drops whatever the canyons still meant to do for a chunk that is going away, and what they hold for it (before it is cleared).</summary>
        partial void Canyon_ForgetChunk(TerrainChunk chunk);

        /// <summary>A mine shaft's strip meets the chunk's square: build what stands in the square.</summary>
        partial void Mine_AddChunk(TerrainChunk chunk, Vector2Int coord, in BigRide ride);

        /// <summary>One piece of the mine shafts' leftover work, on a frame that built no chunk.</summary>
        partial void Mine_Continue();

        /// <summary>Drops whatever the mine shafts still meant to do for a chunk that is going away, and what they hold for it (before it is cleared).</summary>
        partial void Mine_ForgetChunk(TerrainChunk chunk);

        // The big rides that meet the chunk being built
        private readonly List<BigRide> _bigRides = new List<BigRide>();
        private bool _canyonsFailed, _minesFailed;

        private void BigRides_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || !BigRideLayout.Enabled(_features)) return;

            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            _bigRides.Clear();
            BigRideLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _bigRides);
            if (_bigRides.Count == 0) return;

            for (int i = 0; i < _bigRides.Count; i++)
            {
                BigRide ride = _bigRides[i];
                bool canyon = ride.Kind == BigRideKind.Canyon;
                if (canyon ? _canyonsFailed : _minesFailed) continue;
                try
                {
                    if (canyon) Canyon_AddChunk(chunk, coord, in ride);
                    else Mine_AddChunk(chunk, coord, in ride);
                }
                catch (Exception ex)
                {
                    BigRides_Fail(canyon, ex);
                }
            }

            _cragCoins.Clear();
            if (_coinPrefab != null) BigRideLayout.CoinsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _cragCoins);
            Crags_LayCoins(chunk);
        }

        private void BigRides_Continue()
        {
            if (!_canyonsFailed)
            {
                try { Canyon_Continue(); }
                catch (Exception ex) { BigRides_Fail(true, ex); }
            }

            if (!_minesFailed)
            {
                try { Mine_Continue(); }
                catch (Exception ex) { BigRides_Fail(false, ex); }
            }
        }

        // Both are asked even when switched off: what they built before must be let go
        private void BigRides_ForgetChunk(TerrainChunk chunk)
        {
            try { Canyon_ForgetChunk(chunk); }
            catch (Exception ex) { BigRides_Fail(true, ex); }

            try { Mine_ForgetChunk(chunk); }
            catch (Exception ex) { BigRides_Fail(false, ex); }
        }

        private void BigRides_Fail(bool canyon, Exception ex)
        {
            if (canyon) _canyonsFailed = true;
            else _minesFailed = true;
            Debug.LogWarning("[TerrainGenerator] " + (canyon ? "Canyons" : "Mine shafts") + " switched off: " + ex.Message);
        }
    }
}
