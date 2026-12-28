using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The busy top of the mountain's share of building a chunk (SummitLayout, SummitArt): all of it lies on the first one, and is there with
    /// it at once, for the title looks at it and does none of the generator's later steps. It goes when that chunk does. A
    /// fault switches it off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>How far off it is drawn (m), and on light settings.</summary>
        private const float SummitShowDistance = 340f, SummitShowDistanceLight = 240f;

        /// <summary>The names of what is drawn, of what is run into, and of the terrace's floor.</summary>
        public const string SummitName = "Summit", SummitBlocksName = "SummitBlocks", SummitDeckName = "SummitDeck";

        private bool _summitFailed;

        partial void Summit_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_summitFailed || chunk == null || coord.x != 0 || coord.y != 0 || !SummitLayout.Enabled(_features)) return;

            try
            {
                bool light = LightTreeLine;
                SummitArt.Built built = SummitArt.Build(0, 0, RockFaces_Snow(chunk), light);
                GroundDetail look;
                try
                {
                    look = GroundDetail.Build(built.Model, SnowMaterial, PlainMaterial, chunk.gameObject.layer, light ? SummitShowDistanceLight : SummitShowDistance, !light);
                }
                finally
                {
                    built.Model.Release();
                }
                if (look != null)
                {
                    look.gameObject.name = SummitName;
                    chunk.AdoptObject(look.gameObject, Vector3.zero, Quaternion.identity);
                }
                Summit_AddSolids(built, chunk);
            }
            catch (Exception ex)
            {
                _summitFailed = true;
                Debug.LogWarning("[TerrainGenerator] The summit's huts switched off: " + ex.Message);
            }
        }

        // The huts and the small things stop whoever rides into them, and only a square hit throws them over (LodgeWall). The terrace is Ground, to stand
        // and ride on; not a RoofDeck, which is looked through from above
        private static void Summit_AddSolids(SummitArt.Built built, TerrainChunk chunk)
        {
            var blocks = new GameObject(SummitBlocksName);
            blocks.AddComponent<LodgeWall>();
            blocks.AddComponent<RidableTop>();
            chunk.AdoptObject(blocks, Vector3.zero, Quaternion.identity);
            foreach (SummitArt.Block block in built.Blocks)
            {
                var at = new Vector3(block.Middle.X, block.Middle.Y, block.Middle.Z);
                var stands = new GameObject(block.Deck ? SummitDeckName : "SummitBlock");
                stands.AddComponent<BoxCollider>().size = new Vector3(block.Size.X, block.Size.Y, block.Size.Z);
                if (block.Deck)
                {
                    stands.layer = Mathf.Max(0, LayerMask.NameToLayer("Ground"));
                    chunk.AdoptObject(stands, at, Quaternion.identity);
                    continue;
                }
                stands.layer = StructureBuilder.ObstaclesLayer;
                stands.tag = "Rock";
                stands.transform.SetParent(blocks.transform, false);
                stands.transform.localPosition = at;
            }
        }
    }
}
