using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Builds the cabins and ski lodges that StructureLayout places, in the chunk that owns each.
    /// A cabin is ridden as a ramp: a snow drift up its buried uphill roof to a lip on the ridge,
    /// with a kicker's takeoff zone there (the lime band: jump in it to pop; it never launches on
    /// its own), a roof the rider slides off if they ride over without jumping, and
    /// walls and a plinth that are solid only where the drift, the roof and the landing leave
    /// room. A lodge is a landmark and a solid. Rideable parts go on the Ground layer untagged;
    /// crash solids are boxes tagged Rock on the Obstacles layer. The layout has already kept the
    /// ground for every site, so a site is never refused here: the drift's deep bottom and a
    /// plinth scaled down to the snow fit each building to the ground it stands on.
    /// </summary>
    public static class StructureBuilder
    {
        private const string CabinPlinthKey = "Cabin/Plinth";
        private const string LodgePlinthKey = "Lodge/Plinth";

        // Set by the first failure: the structures stay off from then on, and that is logged once
        private static bool _failed;

        private static Mesh _cabinDriftMesh;
        private static readonly List<Structure> _structures = new List<Structure>();
        private static readonly List<CliffArt.RockCollider> _solids = new List<CliffArt.RockCollider>();

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _failed = false;
            _cabinDriftMesh = null;
            _structures.Clear();
            _solids.Clear();
        }

        public static int ObstaclesLayer
        {
            get
            {
                int layer = LayerMask.NameToLayer("Obstacles");
                return layer >= 0 ? layer : 10;
            }
        }

        /// <summary>The cabin drift's mesh, generated once and shared by every cabin.</summary>
        public static Mesh CabinDriftMesh
        {
            get
            {
                if (_cabinDriftMesh == null)
                {
                    _cabinDriftMesh = ProceduralMeshGenerator.GenerateKicker(
                        (float)StructureLayout.CabinWidth, (float)StructureLayout.CabinZLip, (float)StructureLayout.CabinEntryY,
                        (float)StructureLayout.CabinYLip, (float)StructureLayout.CabinYBottom, (float)StructureLayout.CabinSideSlope);
                    _cabinDriftMesh.name = "CabinDrift";
                }
                return _cabinDriftMesh;
            }
        }

        /// <summary>
        /// Build the cabins and lodges this chunk owns (StructureLayout.StructuresInRect over the
        /// chunk, half-open, cabins by their entry). Call after the chunk mesh exists. Never
        /// throws: the first failure logs one warning and switches the structures off, so the
        /// chunk's halfpipes and park lines are still built.
        /// </summary>
        public static void SpawnChunkStructures(TerrainChunk chunk, int seed, TerrainFeatureSettings s, ParkMaterials mats)
        {
            if (_failed || chunk == null || !StructureLayout.Enabled(s)) return;

            try
            {
                double size = chunk.Size;
                double centreX = chunk.ChunkCoord.x * size;
                double centreZ = chunk.ChunkCoord.y * size;
                _structures.Clear();
                StructureLayout.StructuresInRect(seed, s, centreX - size * 0.5, centreZ - size * 0.5,
                    centreX + size * 0.5, centreZ + size * 0.5, _structures);

                for (int i = 0; i < _structures.Count; i++)
                {
                    Structure structure = _structures[i];
                    if (structure.Kind == StructureKind.Cabin) PlaceCabin(chunk, seed, s, in structure, mats);
                    else if (structure.Kind == StructureKind.Lodge) PlaceLodge(chunk, seed, s, in structure, mats);
                }
            }
            catch (Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[StructureBuilder] Cabins and lodges switched off: " + ex.Message);
            }
            finally
            {
                _structures.Clear();
            }
        }

        #region Cabin

        /// <summary>
        /// Seat a cabin in the chunk that owns its entry and build it there. The entry edge sits
        /// just under the lowest snow across the deck, as a kicker's; the plinth reaches below the
        /// lowest snow along the downhill eave, which may lie in the next chunk.
        /// </summary>
        public static GameObject PlaceCabin(TerrainChunk chunk, int seed, TerrainFeatureSettings s, in Structure cabin, ParkMaterials mats)
        {
            StructureLayout.CabinEntry(in cabin, out double entryX, out double entryZ);
            var entry = new Vector2((float)(entryX - chunk.ChunkCoord.x * (double)chunk.Size),
                (float)(entryZ - chunk.ChunkCoord.y * (double)chunk.Size));

            // The root's +Z and +X on the snow (Euler(0, Yaw, 0) turns +Z toward +X)
            float yaw = cabin.Yaw * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            var right = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));

            float h0 = Mathf.Min(Height(chunk, seed, s, entry),
                Mathf.Min(Height(chunk, seed, s, entry + right * CabinArt.GableX), Height(chunk, seed, s, entry - right * CabinArt.GableX))) - 0.02f;

            float lowest = float.MaxValue;
            for (int k = 0; k < CabinArt.EaveSampleX.Length; k++)
            {
                lowest = Mathf.Min(lowest, Height(chunk, seed, s, entry + dir * CabinArt.EaveZ + right * CabinArt.EaveSampleX[k]));
            }

            GameObject root = BuildCabin(in cabin, CabinArt.PlinthDepth(lowest - h0), mats);
            chunk.AdoptObject(root, new Vector3(entry.x, h0, entry.y), Quaternion.Euler(0f, cabin.Yaw, 0f));
            return root;
        }

        /// <summary>
        /// A cabin root at the origin, level and unscaled, its origin on the drift's entry edge:
        /// the drift (the ridden body), the roof slab, the walls, the plinth reaching plinthDepth
        /// below the floor, the lip stripe and takeoff band, the takeoff zone over the run-up and
        /// drift, and the model.
        /// </summary>
        public static GameObject BuildCabin(in Structure cabin, float plinthDepth, ParkMaterials mats)
        {
            var root = new GameObject("CabinRamp_" + cabin.CellA + "_" + cabin.CellB);
            root.layer = ParkFeatureBuilder.GroundLayer;

            try
            {
                Transform t = root.transform;
                Material kicker = mats != null ? mats.Kicker : null;
                Material marker = mats != null ? mats.Marker : null;
                Material template = kicker != null ? kicker : marker;

                // The drift: ridden like a kicker's body. Its back face hides inside the A-frame.
                Mesh mesh = CabinDriftMesh;
                var drift = new GameObject("CabinDrift");
                drift.layer = ParkFeatureBuilder.GroundLayer;
                drift.transform.SetParent(t, false);
                drift.AddComponent<MeshFilter>().sharedMesh = mesh;
                var driftRenderer = drift.AddComponent<MeshRenderer>();
                if (kicker != null) driftRenderer.sharedMaterial = kicker;
                var driftCollider = drift.AddComponent<MeshCollider>();
                driftCollider.convex = true;
                driftCollider.sharedMesh = mesh;

                // The downhill roof, slid on (Ground, untagged); the walls and plinth crash (Rock)
                AddBox(t, "CabinRoof", CabinArt.RoofSlab(), ParkFeatureBuilder.GroundLayer, false);
                _solids.Clear();
                CabinArt.Walls(_solids);
                for (int i = 0; i < _solids.Count; i++)
                {
                    AddBox(t, "CabinWall", _solids[i], ObstaclesLayer, true);
                }
                _solids.Clear();

                Transform plinth = AddPlinth(t, "CabinPlinth", new Vector3(0f, CabinArt.FloorY, CabinArt.PlinthCentreZ),
                    new Vector3(CabinArt.RoofHalfWidth * 2f, 1f, CabinArt.PlinthLength), plinthDepth);
                ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel(CabinPlinthKey, CabinArt.BuildPlinth, plinth, template), true);

                // The lip as every kicker marks it (an orange stripe on the last 0.3 m of the drift),
                // the lime band before it and the takeoff zone over the run-up and drift
                ParkFeatureBuilder.AddTakeoffZone(t, new TakeoffSpec
                {
                    Ramp = JumpController.RampType.CabinAFrame,
                    Lip = new Vector3(0f, CabinArt.YLip, CabinArt.ZLip),
                    Yaw = 0f,
                    DeckAngle = CabinArt.DeckAngle,
                    DeckLength = CabinArt.ZLip / Mathf.Cos(CabinArt.DeckAngle * Mathf.Deg2Rad),
                    Width = CabinArt.GableX * 2f
                }, mats);

                // The cabin itself: drawn only, its windows casting no shadow
                int variant = Variant(cabin.Variant, CabinArt.Variants);
                Transform art = ArtMeshFactory.AttachModel("Cabin/" + variant, () => CabinArt.Build(variant), t, template);
                ParkFeatureBuilder.DrawAsProp(art, true);
                NoShadow(art, CabinArt.WindowPart);
            }
            catch
            {
                DestroyObject(root);
                throw;
            }

            return root;
        }

        #endregion

        #region Lodge

        /// <summary>
        /// Seat a lodge in the chunk that owns its centre and build it there: the floor on the
        /// highest of nine snow samples over the footprint (plus FloorLift), the plinth down past
        /// the lowest. Its corners may lie in the next chunk.
        /// </summary>
        public static GameObject PlaceLodge(TerrainChunk chunk, int seed, TerrainFeatureSettings s, in Structure lodge, ParkMaterials mats)
        {
            var centre = new Vector2((float)(lodge.X - chunk.ChunkCoord.x * (double)chunk.Size),
                (float)(lodge.Z - chunk.ChunkCoord.y * (double)chunk.Size));
            float yaw = lodge.Yaw * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));        // the model's +Z on the snow
            var right = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));     // its +X

            float highest = float.MinValue;
            float lowest = float.MaxValue;
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    float h = Height(chunk, seed, s, centre + right * (ix * LodgeArt.SampleHalfX) + dir * (iz * LodgeArt.SampleHalfZ));
                    highest = Mathf.Max(highest, h);
                    lowest = Mathf.Min(lowest, h);
                }
            }

            float floor = highest + LodgeArt.FloorLift;
            GameObject root = BuildLodge(in lodge, LodgeArt.PlinthDepth(floor, lowest), mats);
            chunk.AdoptObject(root, new Vector3(centre.x, floor, centre.y), Quaternion.Euler(0f, lodge.Yaw, 0f));
            return root;
        }

        /// <summary>
        /// A lodge root at the origin, level and unscaled, its origin at the centre of the
        /// footprint on the floor: box solids (Rock on Obstacles), the roof to ride (Ground), the
        /// plinth reaching plinthDepth below the floor, and the model.
        /// </summary>
        public static GameObject BuildLodge(in Structure lodge, float plinthDepth, ParkMaterials mats)
        {
            var root = new GameObject("Lodge_" + lodge.CellA + "_" + lodge.CellB);

            try
            {
                Transform t = root.transform;
                Material template = mats != null ? (mats.Kicker != null ? mats.Kicker : mats.Marker) : null;

                _solids.Clear();
                LodgeArt.Solids(_solids);
                for (int i = 0; i < _solids.Count; i++)
                {
                    GameObject solid = AddBox(t, "LodgeSolid", _solids[i], ObstaclesLayer, true);

                    // The chimney comes first, and nobody rides that; a roof lies over all the others
                    if (i > 0) solid.AddComponent<RidableTop>();
                }

                _solids.Clear();
                LodgeArt.Roofs(_solids);
                for (int i = 0; i < _solids.Count; i++)
                {
                    RoofDeck.Mark(AddBox(t, "LodgeRoof", _solids[i], ParkFeatureBuilder.GroundLayer, false), 0f);
                }
                _solids.Clear();

                Transform plinth = AddPlinth(t, "LodgePlinth", Vector3.zero,
                    new Vector3(LodgeArt.PlinthHalfX * 2f, 1f, LodgeArt.PlinthHalfZ * 2f), plinthDepth);
                ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel(LodgePlinthKey, LodgeArt.BuildPlinth, plinth, template), true);

                int variant = Variant(lodge.Variant, LodgeArt.Variants);
                Transform art = ArtMeshFactory.AttachModel("Lodge/" + variant, () => LodgeArt.Build(variant), t, template);
                ParkFeatureBuilder.DrawAsProp(art, true);
                NoShadow(art, LodgeArt.WindowPart);
            }
            catch
            {
                DestroyObject(root);
                throw;
            }

            return root;
        }

        #endregion

        #region Parts

        private static float Height(TerrainChunk chunk, int seed, TerrainFeatureSettings s, Vector2 local)
        {
            return ParkFeatureBuilder.StructureGroundHeight(chunk, seed, s, local.x, local.y);
        }

        private static int Variant(int variant, int count)
        {
            return ((variant % count) + count) % count;
        }

        // One collider box, in the root's space: a crash solid (Rock) or a rideable one (untagged)
        private static GameObject AddBox(Transform parent, string name, CliffArt.RockCollider box, int layer, bool rock)
        {
            var go = new GameObject(name);
            go.layer = layer;
            if (rock) go.tag = "Rock";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(box.Centre.X, box.Centre.Y, box.Centre.Z);
            go.transform.localRotation = Quaternion.LookRotation(
                new Vector3(box.Forward.X, box.Forward.Y, box.Forward.Z),
                new Vector3(box.Up.X, box.Up.Y, box.Up.Z));

            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.size = new Vector3(box.HalfSize.X * 2f, box.HalfSize.Y * 2f, box.HalfSize.Z * 2f);
            return go;
        }

        // The plinth: a crash solid whose top is at top, one unit deep before it is scaled in Y to
        // depth, so its model (one unit deep, y from -1 to 0) and its box are shared and stretched
        private static Transform AddPlinth(Transform parent, string name, Vector3 top, Vector3 unitSize, float depth)
        {
            var go = new GameObject(name);
            go.layer = ObstaclesLayer;
            go.tag = "Rock";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = top;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(1f, Mathf.Max(depth, 0.01f), 1f);

            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, -0.5f, 0f);
            collider.size = unitSize;
            return go.transform;
        }

        private static void NoShadow(Transform art, string partName)
        {
            if (art == null) return;
            Transform part = art.Find(partName);
            MeshRenderer renderer = part != null ? part.GetComponent<MeshRenderer>() : null;
            if (renderer != null) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void DestroyObject(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
        }

        #endregion
    }
}
