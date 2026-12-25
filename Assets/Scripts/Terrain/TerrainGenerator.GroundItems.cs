using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using UnityEngine;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        // Set when building the ground items threw: the rest of the session goes without them
        private bool _itemsFailed;

        /// <summary>
        /// Rock outcrops with earth skirts, stumps and logs on the run margins and split-rail
        /// fences along open runs (GroundItemsLayout), as two objects: the outcrops' boulders,
        /// which cast shadows and show from 400 m, and the rest, too low for a shadow that
        /// reads, from 240 m. The boulders, stumps and logs get box colliders tagged Rock on the
        /// Obstacles layer like the mountain's other rocks; the fences are solid while the rider is near
        /// (TerrainGenerator.Fences.cs), the skirts and grass never. The items keep off the chunk's park reservations and park lines, its coins and
        /// the neighbours' props, so this runs while those are in place.
        /// </summary>
        private void AddGroundItems(TerrainChunk chunk, Vector2Int coord)
        {
            if (_itemsFailed || chunk == null || _features == null || !_features.Enabled) return;

            try
            {
                double originX = coord.x * (double)_chunkSize;
                double originZ = coord.y * (double)_chunkSize;

                // The grove cover AddForest plans with, so no outcrop stands in a thicket's cell
                GroundItemsLayout.ChunkModels items = GroundItemsLayout.Build(_seed, _features, coord.x, coord.y, _chunkSize,
                    (x, z) => ItemsSnowHeight(chunk, (float)(x - originX), (float)(z - originZ)),
                    (x, z) => GroveCover((float)x, (float)z),
                    (x, z) => ItemsBlocked(chunk, (float)(x - originX), (float)(z - originZ)));

                int layer = chunk.gameObject.layer;
                GroundDetail rocks = GroundDetail.Build(items.Rocks, SnowMaterial, PlainMaterial, layer, GroundItemsLayout.RockShowDistance);
                if (rocks != null)
                {
                    rocks.gameObject.name = "GroundItemRocks";
                    chunk.AdoptObject(rocks.gameObject, Vector3.zero, Quaternion.identity);
                    ItemsAddSolids(items.RockSolids, rocks.transform);
                }

                GroundDetail ground = GroundDetail.Build(items.Ground, SnowMaterial, PlainMaterial, layer,
                    GroundItemsLayout.GroundShowDistance, false);
                if (ground != null)
                {
                    ground.gameObject.name = "GroundItems";
                    chunk.AdoptObject(ground.gameObject, Vector3.zero, Quaternion.identity);
                    ItemsAddSolids(items.WoodSolids, ground.transform);
                    Fences_Add(chunk, items.FenceSolids, FenceMaterial.Wood);
                }
                items.Rocks.Release();
                items.Ground.Release();
            }
            catch (Exception ex)
            {
                _itemsFailed = true;
                Debug.LogWarning("[TerrainGenerator] Ground items switched off: " + ex.Message);
            }
        }

        /// <summary>
        /// The snow's height at a chunk-local point on the flat triangles the chunk is drawn with
        /// (what lies on the snow, an outcrop's skirt above all, needs it: the bilinear height
        /// cuts through them), carried on past the chunk's edges along the slope at the edge, as
        /// ParkFeatureBuilder.GroundHeight carries the bilinear height, for the wood and the fence
        /// spans that reach over them.
        /// </summary>
        private static float ItemsSnowHeight(TerrainChunk chunk, float localX, float localZ)
        {
            const float Step = 1f;
            float half = chunk.Size * 0.5f;
            float x = Mathf.Clamp(localX, -half, half);
            float z = Mathf.Clamp(localZ, -half, half);
            float edge = chunk.SampleSurfaceHeight(x, z);
            float height = edge;

            if (localX != x)
            {
                float outward = localX > x ? 1f : -1f;
                height += (edge - chunk.SampleSurfaceHeight(x - outward * Step, z)) / Step * Mathf.Abs(localX - x);
            }

            if (localZ != z)
            {
                float outward = localZ > z ? 1f : -1f;
                height += (edge - chunk.SampleSurfaceHeight(x, z - outward * Step)) / Step * Mathf.Abs(localZ - z);
            }

            return height;
        }

        /// <summary>
        /// True where no ground item may stand (chunk-local point): the chunk's park features and
        /// the snow its park lines are ridden along, its props and rails, its coins and the
        /// neighbouring chunks' props. GroundItemsLayout itself keeps off the terrain's reserved
        /// ground, the runs and the ice.
        /// </summary>
        private bool ItemsBlocked(TerrainChunk chunk, float localX, float localZ)
        {
            for (int i = 0; i < _reservations.Count; i++)
            {
                if (_reservations[i].Contains(localX, localZ)) return true;
            }

            return OnParkLine(localX, localZ) || NearCoin(chunk, localX, localZ) || NeighbourPropReserved(chunk, localX, localZ);
        }

        /// <summary>
        /// A box collider for each solid piece, tagged Rock on the Obstacles layer like the
        /// cliff rock (so riding into a stump is riding into rock, and nothing knocks it flying
        /// as it would a tree), under the model's object in the chunk's space. Boxes that turn
        /// the same way share one object: all of a chunk's stumps do, and so do an outcrop's
        /// boulders, so a chunk makes a handful of objects rather than one per box.
        /// </summary>
        private static void ItemsAddSolids(List<CliffArt.RockCollider> solids, Transform parent)
        {
            if (solids == null || solids.Count == 0 || parent == null) return;

            int layer = LayerMask.NameToLayer("Obstacles");
            var holders = new List<Transform>();
            var frames = new List<CliffArt.RockCollider>();
            for (int i = 0; i < solids.Count; i++)
            {
                CliffArt.RockCollider rock = solids[i];

                Transform holder = null;
                for (int k = 0; k < frames.Count; k++)
                {
                    if (ItemsSameFrame(frames[k], rock))
                    {
                        holder = holders[k];
                        break;
                    }
                }

                if (holder == null)
                {
                    // Parented first, so it goes with the chunk whatever happens next
                    var solid = new GameObject("GroundItemSolid");
                    holder = solid.transform;
                    holder.SetParent(parent, false);
                    if (layer >= 0) solid.layer = layer;
                    solid.tag = "Rock";
                    holder.localPosition = new Vector3(rock.Centre.X, rock.Centre.Y, rock.Centre.Z);
                    holder.localRotation = Quaternion.LookRotation(
                        new Vector3(rock.Forward.X, rock.Forward.Y, rock.Forward.Z),
                        new Vector3(rock.Up.X, rock.Up.Y, rock.Up.Z));
                    holders.Add(holder);
                    frames.Add(rock);
                }

                // The box's centre in its holder's own space (the holder stands on its first box)
                Vector3 offset = new Vector3(rock.Centre.X, rock.Centre.Y, rock.Centre.Z) - holder.localPosition;
                BoxCollider box = holder.gameObject.AddComponent<BoxCollider>();
                box.center = Quaternion.Inverse(holder.localRotation) * offset;
                box.size = new Vector3(rock.HalfSize.X * 2f, rock.HalfSize.Y * 2f, rock.HalfSize.Z * 2f);
            }
        }

        // Exactly the same up and forward (the layout hands every stump, and every boulder of one outcrop, the same ones)
        private static bool ItemsSameFrame(CliffArt.RockCollider a, CliffArt.RockCollider b)
        {
            return a.Up.X == b.Up.X && a.Up.Y == b.Up.Y && a.Up.Z == b.Up.Z
                && a.Forward.X == b.Forward.X && a.Forward.Y == b.Forward.Y && a.Forward.Z == b.Forward.Z;
        }
    }
}
