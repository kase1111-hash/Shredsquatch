using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The course sections' share of building a chunk (CourseMap): the couloir's rock (planned here,
    /// built in TerrainGenerator.Couloir) and the tree line's tall forest (TreeLineArt) with a trunk to
    /// hit under every tree; and the wood on the ice river's banks (IceRiverWood) in the same way. A chunk's own frame only plans: which of its trees stand (they keep off
    /// its reserved ground and its coins, which are in place only then) and which gullies' rock it needs.
    /// The rest waits for frames that built no chunk (ContinueCourseDressing), one piece a frame:
    /// the couloir's rock, then a chunk's tree models, then drawing them, and otherwise
    /// CourseTrunksPerFrame trunk capsules. Chunks are built well ahead of the rider, so all of it
    /// is in place long before they get there. Nothing here draws from the shared seeded stream.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Trunk capsules added on a frame that built no chunk.</summary>
        private const int CourseTrunksPerFrame = 48;

        /// <summary>A chunk is looked at for a section every this far down it (m), and at its last metre.</summary>
        private const double CourseLook = 32;

        // The wood by the ice river is drawn from this near a chunk's edge (m), and on the light tree line: past the fog of its night
        private const float RiverWoodShow = 250f, RiverWoodLightShow = 200f;

        // The trees of the chunk being built
        private readonly List<TreeLineTree> _courseTrees = new List<TreeLineTree>();

        // Chunks whose trees are still to be built and drawn, the nearest first, then those still
        // being given trunks, first come, first served
        private readonly List<CourseTreeWork> _courseTreeWork = new List<CourseTreeWork>();
        private readonly List<CourseTreeWork> _courseTrunkWork = new List<CourseTreeWork>();

        // Switches the dressing off with one warning if it ever throws (as AddForest)
        private bool _courseFailed;

        /// <summary>One chunk's tree line, or wood by the river, on its way: the trees that stand, their models, then the trunks still to come.</summary>
        private sealed class CourseTreeWork
        {
            public TerrainChunk Chunk;
            public bool River;
            public List<TreeLineTree> Trees;
            public TreeLineArt.ChunkTrees Built;
            public List<ForestArt.Trunk> Trunks;
            public GameObject Holder;
            public int Next;
        }

        /// <summary>
        /// Plans the chunk's share of the course sections while its reservations and coin spots
        /// are in place: its trees of the tree line or the river's wood that stand (none on reserved ground or by a coin) and
        /// the couloir's gullies whose rock it will build. Builds nothing.
        /// </summary>
        partial void AddCourseDressing(TerrainChunk chunk, Vector2Int coord)
        {
            if (_courseFailed || chunk == null || _features == null || !_features.Enabled || !_features.Sections) return;

            try
            {
                double originX = coord.x * (double)_chunkSize;
                double originZ = coord.y * (double)_chunkSize;
                double half = _chunkSize * 0.5;

                Couloir_Plan(chunk, originX, originZ);
                bool treeLine = CourseReaches(CourseSection.TreeLine, originZ - half, originZ + half);
                if (!treeLine && !IceRiverLayout.Reaches(originZ - half, originZ + half)) return;

                // (the two sections are kilometres apart: a chunk never has both)
                _courseTrees.Clear();
                if (treeLine) CourseMap.TreesInRect(_seed, originX - half, originZ - half, originX + half, originZ + half, _courseTrees);
                else IceRiverWood.TreesInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _courseTrees);
                if (_courseTrees.Count == 0) return;

                // A sign, a structure or a coin wins over a tree (none in practice: the coin
                // trails keep to the clear lines)
                var standing = new List<TreeLineTree>(_courseTrees.Count);
                for (int i = 0; i < _courseTrees.Count; i++)
                {
                    float localX = (float)(_courseTrees[i].X - originX);
                    float localZ = (float)(_courseTrees[i].Z - originZ);
                    if (IsReserved(chunk, localX, localZ) || NearCoin(chunk, localX, localZ)) continue;
                    standing.Add(_courseTrees[i]);
                }

                if (standing.Count > 0) _courseTreeWork.Add(new CourseTreeWork { Chunk = chunk, River = !treeLine, Trees = standing });
            }
            catch (Exception ex)
            {
                CourseFail(ex);
            }
            finally
            {
                _courseTrees.Clear();
            }
        }

        /// <summary>
        /// One piece of the dressing still to do, on a frame that built no chunk: a piece of the couloir's
        /// rock, or a chunk's tree models, or drawing them, or else up to CourseTrunksPerFrame trunk capsules.
        /// </summary>
        partial void ContinueCourseDressing()
        {
            if (_courseFailed) return;

            try
            {
                if (Couloir_Continue() || CourseNextTrees()) return;
                CourseAddTrunks(CourseTrunksPerFrame);
            }
            catch (Exception ex)
            {
                CourseFail(ex);
            }
        }

        /// <summary>
        /// Forgets what was still to do for a chunk that is going away (the chunk destroys the objects it
        /// adopted).
        /// </summary>
        partial void ForgetCourseDressing(TerrainChunk chunk)
        {
            try
            {
                CourseForget(_courseTreeWork, chunk);
                CourseForget(_courseTrunkWork, chunk);
                Couloir_Forget(chunk);
            }
            catch (Exception ex)
            {
                CourseFail(ex);
            }
        }

        private static void CourseForget(List<CourseTreeWork> work, TerrainChunk chunk)
        {
            for (int i = work.Count - 1; i >= 0; i--)
            {
                if (work[i].Chunk == chunk || work[i].Chunk == null) work.RemoveAt(i);
            }
        }

        private void CourseFail(Exception ex)
        {
            _courseFailed = true;
            _courseTreeWork.Clear();
            _courseTrunkWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Course dressing switched off: " + ex.Message);
        }

        // True when any of [minZ, maxZ) is the section
        private static bool CourseReaches(CourseSection section, double minZ, double maxZ)
        {
            for (double z = minZ; z < maxZ; z += CourseLook)
            {
                if (CourseMap.SectionAt(z) == section) return true;
            }
            return CourseMap.SectionAt(maxZ - 1) == section;
        }

        /// <summary>
        /// The light tree line (lighter trees on a smaller budget, drawn less far, no canopy shadows): on
        /// the Low quality level, or in a browser whose main pointer is a finger (a phone or a tablet,
        /// WebPage.TouchFirst, asked once). The web build runs Medium on phones too, so the quality level
        /// alone would miss them.
        /// </summary>
        public static bool LightTreeLine
        {
            get
            {
                if (QualitySettings.GetQualityLevel() == 0) return true;
                if (_courseTouchFirst < 0) _courseTouchFirst = Shredsquatch.Core.WebPage.TouchFirst ? 1 : 0;
                return _courseTouchFirst == 1;
            }
        }

        private static int _courseTouchFirst = -1;

        private static bool CourseLowQuality() => LightTreeLine;

        #region Tree line

        // The next chunk's trees one step on: their models built, or drawn. False when there is none to do
        private bool CourseNextTrees()
        {
            int next = CourseNextTreeWork();
            if (next < 0) return false;

            CourseTreeWork work = _courseTreeWork[next];
            if (work.Built == null)
            {
                // On Low, the lighter shapes on the smaller budget
                TerrainChunk chunk = work.Chunk;
                bool low = CourseLowQuality();
                work.Built = TreeLineArt.Build(work.Trees,
                    chunk.ChunkCoord.x * (double)_chunkSize, chunk.ChunkCoord.y * (double)_chunkSize,
                    (x, z) => chunk.SampleSurfaceHeight(x, z),
                    low ? TreeLineArt.LowMaxTriangles : TreeLineArt.MaxTriangles, low);
                work.Trees = null;
                return true;
            }

            _courseTreeWork.RemoveAt(next);
            CourseDrawTrees(work);
            return true;
        }

        // Which chunk's trees come next: one whose models wait to be drawn, else the nearest to the rider (the
        // first come with no rider yet). The river's wood waits for the ice to ride on. -1 when none can go on
        private int CourseNextTreeWork()
        {
            for (int i = _courseTreeWork.Count - 1; i >= 0; i--)
            {
                if (_courseTreeWork[i].Chunk == null) _courseTreeWork.RemoveAt(i);
            }

            int next = -1;
            float nearest = float.MaxValue;
            bool riverDue = _courseTreeWork.Count > 0 && CourseRiverDue();
            for (int i = 0; i < _courseTreeWork.Count; i++)
            {
                CourseTreeWork work = _courseTreeWork[i];
                if (work.Built != null) return i;
                if (work.River && riverDue) continue;
                float away = _player != null ? HorizontalDistanceToChunk(work.Chunk.ChunkCoord) : 0f;
                if (away >= nearest) continue;
                nearest = away;
                next = i;
            }
            return next;
        }

        // True while a river near the rider still lacks what there is to ride on (TerrainGenerator.IceRiver brings it, a step a frame)
        private bool CourseRiverDue()
        {
            if (_sectionIceRiverFailed) return false;

            float near = LightTreeLine ? RiverLightNear : RiverNear;
            for (int i = 0; i < _riverWork.Count; i++)
            {
                RiverWork work = _riverWork[i];
                if (work.Chunk == null || work.Step > RiverLastSolid) continue;
                if (_player == null || HorizontalDistanceToChunk(work.Chunk.ChunkCoord) <= near) return true;
            }
            return false;
        }

        // The chunk's trees drawn (the canopy casts shadows except on Low; trunks and snow never
        // do) and the object its trunk capsules will go on, tagged Rock on the Obstacles layer
        private void CourseDrawTrees(CourseTreeWork work)
        {
            TreeLineArt.ChunkTrees built = work.Built;
            work.Built = null;

            bool low = CourseLowQuality();
            float show = work.River ? (low ? RiverWoodLightShow : RiverWoodShow) : low ? TreeLineArt.LowShowDistance : TreeLineArt.ShowDistance;
            string trunks = "TreeLineTrunks";
            if (work.River)
            {
                built.Canopy.Name = "RiverWoodCanopy";
                built.Understorey.Name = "RiverWoodUnderstorey";
                trunks = "RiverWoodTrunks";
            }
            int layer = work.Chunk.gameObject.layer;
            GameObject canopy = null, understorey = null, holder = null;
            try
            {
                canopy = CourseDetail(built.Canopy, layer, show, !low);
                understorey = CourseDetail(built.Understorey, layer, show, false);
                if (built.Trunks.Count > 0)
                {
                    holder = new GameObject(trunks);
                    int obstacles = LayerMask.NameToLayer("Obstacles");
                    if (obstacles >= 0) holder.layer = obstacles;
                    holder.tag = "Rock";
                }

                work.Chunk.AdoptObject(canopy, Vector3.zero, Quaternion.identity);
                work.Chunk.AdoptObject(understorey, Vector3.zero, Quaternion.identity);
                work.Chunk.AdoptObject(holder, Vector3.zero, Quaternion.identity);
            }
            catch
            {
                // Nothing half built stays behind
                if (canopy != null) Destroy(canopy);
                if (understorey != null) Destroy(understorey);
                if (holder != null) Destroy(holder);
                throw;
            }

            if (holder == null) return;
            work.Trunks = built.Trunks;
            work.Holder = holder;
            work.Next = 0;
            _courseTrunkWork.Add(work);
        }

        // One of the sections' merged objects, named after its model; null when it is empty. The model's borrowed lists go back
        private GameObject CourseDetail(ArtModel model, int layer, float showDistance, bool castShadows)
        {
            GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, layer, showDistance, castShadows);
            model.Release();
            if (detail == null) return null;

            detail.gameObject.name = model.Name;
            return detail.gameObject;
        }

        // Up to budget trunk capsules (upright), first come first served
        private void CourseAddTrunks(int budget)
        {
            while (budget > 0 && _courseTrunkWork.Count > 0)
            {
                CourseTreeWork work = _courseTrunkWork[0];
                if (work.Holder == null || work.Next >= work.Trunks.Count)
                {
                    _courseTrunkWork.RemoveAt(0);
                    continue;
                }

                ForestArt.Trunk trunk = work.Trunks[work.Next++];
                CapsuleCollider capsule = work.Holder.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.center = new Vector3(trunk.X, trunk.Y, trunk.Z);
                capsule.radius = trunk.Radius;
                capsule.height = trunk.Height;
                budget--;

                if (work.Next >= work.Trunks.Count) _courseTrunkWork.RemoveAt(0);
            }
        }

        #endregion
    }
}
