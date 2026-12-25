using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The seams through which the course's built sections dress a chunk: the boulder field, the cliff
    /// section, the trick park, the Alpine Lodge, the frozen lake, the light show, the resort and the ice river, each with its own partial file
    /// (TerrainGenerator.Boulders.cs and so on) and its own layout. As the town's seams
    /// (Town_AddDressing): X_AddChunk runs last in a chunk's own frame and should only plan,
    /// X_Continue does one piece of what was planned on a frame that built no chunk, and X_ForgetChunk
    /// drops a chunk that is going away. Each section is called through a guard of its own: its first
    /// exception is logged once and that section is not called again this session, so a fault there
    /// never stops the terrain streaming or another section.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>The boulder field's share of building a chunk (boulders, creek banks and ice ramps). Runs after the lifts and the slalom, while the chunk's reservations and coin spots are in place.</summary>
        partial void Boulders_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>One piece of the boulder field's leftover work, on a frame that built no chunk.</summary>
        partial void Boulders_Continue();

        /// <summary>Drops whatever the boulder field still meant to do for a chunk that is going away, and what it holds for it (before it is cleared).</summary>
        partial void Boulders_ForgetChunk(TerrainChunk chunk);

        /// <summary>The cliff section's share of building a chunk (rock faces, boulders, cabins, trees and lane markers). Runs after the lifts and the slalom, while the chunk's reservations and coin spots are in place.</summary>
        partial void Cliffs_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>One piece of the cliff section's leftover work, on a frame that built no chunk.</summary>
        partial void Cliffs_Continue();

        /// <summary>Drops whatever the cliff section still meant to do for a chunk that is going away, and what it holds for it (before it is cleared).</summary>
        partial void Cliffs_ForgetChunk(TerrainChunk chunk);

        /// <summary>The trick park's share of building a chunk (features, fences, signs and flags). Runs after the lifts and the slalom, while the chunk's reservations and coin spots are in place.</summary>
        partial void TrickPark_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>One piece of the trick park's leftover work, on a frame that built no chunk.</summary>
        partial void TrickPark_Continue();

        /// <summary>Drops whatever the trick park still meant to do for a chunk that is going away, and what it holds for it (before it is cleared).</summary>
        partial void TrickPark_ForgetChunk(TerrainChunk chunk);

        /// <summary>The Alpine Lodge's share of building a chunk (floors, walls, roofs, furniture and indoor zones). Runs after the lifts and the slalom, while the chunk's reservations and coin spots are in place.</summary>
        partial void Lodge_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>One piece of the Alpine Lodge's leftover work, on a frame that built no chunk.</summary>
        partial void Lodge_Continue();

        /// <summary>Drops whatever the Alpine Lodge still meant to do for a chunk that is going away, and what it holds for it (before it is cleared).</summary>
        partial void Lodge_ForgetChunk(TerrainChunk chunk);

        /// <summary>The frozen lake's share of building a chunk (shacks, poles, signs, trees and what is drawn on the ice). Runs after the lifts and the slalom, while the chunk's reservations and coin spots are in place.</summary>
        partial void Lake_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>One piece of the frozen lake's leftover work, on a frame that built no chunk.</summary>
        partial void Lake_Continue();

        /// <summary>Drops whatever the frozen lake still meant to do for a chunk that is going away, and what it holds for it (before it is cleared).</summary>
        partial void Lake_ForgetChunk(TerrainChunk chunk);

        /// <summary>The light show's share of building a chunk (arches, lights, trees and buildings). Runs after the lifts and the slalom, while the chunk's reservations and coin spots are in place.</summary>
        partial void LightShow_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>One piece of the light show's leftover work, on a frame that built no chunk.</summary>
        partial void LightShow_Continue();

        /// <summary>Drops whatever the light show still meant to do for a chunk that is going away, and what it holds for it (before it is cleared).</summary>
        partial void LightShow_ForgetChunk(TerrainChunk chunk);

        /// <summary>The resort's share of building a chunk (buildings, streets, pools and signs). Runs after the lifts and the slalom, while the chunk's reservations and coin spots are in place.</summary>
        partial void Resort_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>One piece of the resort's leftover work, on a frame that built no chunk.</summary>
        partial void Resort_Continue();

        /// <summary>Drops whatever the resort still meant to do for a chunk that is going away, and what it holds for it (before it is cleared).</summary>
        partial void Resort_ForgetChunk(TerrainChunk chunk);

        /// <summary>The ice river's share of building a chunk (the ice, its holes and logs, and what hangs and stands in the tunnel). Runs after the lifts and the slalom, while the chunk's reservations and coin spots are in place.</summary>
        partial void IceRiver_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>One piece of the ice river's leftover work, on a frame that built no chunk.</summary>
        partial void IceRiver_Continue();

        /// <summary>Drops whatever the ice river still meant to do for a chunk that is going away, and what it holds for it (before it is cleared).</summary>
        partial void IceRiver_ForgetChunk(TerrainChunk chunk);

        private bool _sectionBouldersFailed;
        private bool _sectionCliffsFailed;
        private bool _sectionTrickParkFailed;
        private bool _sectionLodgeFailed;
        private bool _sectionLakeFailed;
        private bool _sectionLightShowFailed;
        private bool _sectionResortFailed;
        private bool _sectionIceRiverFailed;

        /// <summary>Every section's share of a chunk that has just been built.</summary>
        private void Sections_Add(TerrainChunk chunk, Vector2Int coord)
        {
            if (!_sectionBouldersFailed)
            {
                try { Boulders_AddChunk(chunk, coord); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionBouldersFailed, "boulder field", e); }
            }

            if (!_sectionCliffsFailed)
            {
                try { Cliffs_AddChunk(chunk, coord); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionCliffsFailed, "cliff section", e); }
            }

            if (!_sectionTrickParkFailed)
            {
                try { TrickPark_AddChunk(chunk, coord); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionTrickParkFailed, "trick park", e); }
            }

            if (!_sectionLodgeFailed)
            {
                try { Lodge_AddChunk(chunk, coord); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLodgeFailed, "Alpine Lodge", e); }
            }

            if (!_sectionLakeFailed)
            {
                try { Lake_AddChunk(chunk, coord); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLakeFailed, "frozen lake", e); }
            }

            if (!_sectionLightShowFailed)
            {
                try { LightShow_AddChunk(chunk, coord); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLightShowFailed, "light show", e); }
            }

            if (!_sectionResortFailed)
            {
                try { Resort_AddChunk(chunk, coord); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionResortFailed, "resort", e); }
            }

            if (!_sectionIceRiverFailed)
            {
                try { IceRiver_AddChunk(chunk, coord); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionIceRiverFailed, "ice river", e); }
            }
            Icicles_AddChunk(chunk, coord);
        }

        /// <summary>One piece of every section's leftover work.</summary>
        private void Sections_Continue()
        {
            if (!_sectionBouldersFailed)
            {
                try { Boulders_Continue(); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionBouldersFailed, "boulder field", e); }
            }

            if (!_sectionCliffsFailed)
            {
                try { Cliffs_Continue(); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionCliffsFailed, "cliff section", e); }
            }

            if (!_sectionTrickParkFailed)
            {
                try { TrickPark_Continue(); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionTrickParkFailed, "trick park", e); }
            }

            if (!_sectionLodgeFailed)
            {
                try { Lodge_Continue(); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLodgeFailed, "Alpine Lodge", e); }
            }

            if (!_sectionLakeFailed)
            {
                try { Lake_Continue(); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLakeFailed, "frozen lake", e); }
            }

            if (!_sectionLightShowFailed)
            {
                try { LightShow_Continue(); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLightShowFailed, "light show", e); }
            }

            if (!_sectionResortFailed)
            {
                try { Resort_Continue(); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionResortFailed, "resort", e); }
            }

            if (!_sectionIceRiverFailed)
            {
                try { IceRiver_Continue(); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionIceRiverFailed, "ice river", e); }
            }
            Icicles_Continue();
        }

        /// <summary>Lets every section forget a chunk that is going away.</summary>
        private void Sections_Forget(TerrainChunk chunk)
        {
            if (!_sectionBouldersFailed)
            {
                try { Boulders_ForgetChunk(chunk); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionBouldersFailed, "boulder field", e); }
            }

            if (!_sectionCliffsFailed)
            {
                try { Cliffs_ForgetChunk(chunk); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionCliffsFailed, "cliff section", e); }
            }

            if (!_sectionTrickParkFailed)
            {
                try { TrickPark_ForgetChunk(chunk); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionTrickParkFailed, "trick park", e); }
            }

            if (!_sectionLodgeFailed)
            {
                try { Lodge_ForgetChunk(chunk); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLodgeFailed, "Alpine Lodge", e); }
            }

            if (!_sectionLakeFailed)
            {
                try { Lake_ForgetChunk(chunk); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLakeFailed, "frozen lake", e); }
            }

            if (!_sectionLightShowFailed)
            {
                try { LightShow_ForgetChunk(chunk); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionLightShowFailed, "light show", e); }
            }

            if (!_sectionResortFailed)
            {
                try { Resort_ForgetChunk(chunk); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionResortFailed, "resort", e); }
            }

            if (!_sectionIceRiverFailed)
            {
                try { IceRiver_ForgetChunk(chunk); }
                catch (System.Exception e) { Ws0_SeamFailed(ref _sectionIceRiverFailed, "ice river", e); }
            }
            Icicles_ForgetChunk(chunk);
        }
    }
}
