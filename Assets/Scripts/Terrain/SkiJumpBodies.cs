using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What is ridden and what is solid of the ski jumps on one chunk, and the meshes that go with it: the table (a deck that pulls like snow,
    /// with a take-off zone that ends on its edge) and one soft wall of all pads, rails and towers.
    /// </summary>
    public sealed class SkiJumpBodies : MonoBehaviour
    {
        public const string DeckName = "SkiJumpTable", WallsName = "SkiJumpWalls", ZoneName = "SkiJumpTakeoff";

        // The take-off zone starts this far above the table (m), and reaches this high over the snow there
        private const float RunUp = 8f, ZoneOver = 2.6f;

        private readonly List<Mesh> _meshes = new List<Mesh>();

        /// <summary>Builds what is solid of these items and gives it to the chunk.</summary>
        public static void Build(TerrainChunk chunk, List<SkiJumpItem> items, double originX, double originZ, Func<double, double, float> ground, ParkMaterials materials)
        {
            var root = new GameObject("SkiJump");
            var bodies = root.AddComponent<SkiJumpBodies>();
            chunk.AdoptObject(root, Vector3.zero, Quaternion.identity);

            var walls = new List<Vec3>();
            for (int i = 0; i < items.Count; i++)
            {
                SkiJumpItem item = items[i];
                SkiJumpSite.Solid(in item, originX, originZ, ground, walls);
                if (item.Kind == SkiJumpItemKind.Table) bodies.AddTable(in item, originX, originZ, ground, materials);
            }
            if (walls.Count > 0) bodies.Stand(WallsName, walls).AddComponent<SoftWall>();
        }

        private void AddTable(in SkiJumpItem item, double originX, double originZ, Func<double, double, float> ground, ParkMaterials materials)
        {
            SkiJumpPlace place = item.Place;
            Vec3[][] deck = SkiJumpSite.Deck(in place, originX, originZ, ground);
            var triangles = new List<Vec3>();
            SkiJumpSite.DeckSolid(deck, triangles);
            GameObject table = Stand(DeckName, triangles);
            RoofDeck.Mark(table, 0f);
            table.AddComponent<SignedDeck>();

            Vec3 edge = deck[deck.Length - 1][SkiJumpSite.DeckAcross / 2];
            var root = new GameObject(ZoneName);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(edge.X, edge.Y, edge.Z);
            const float Length = (float)SkiJumpLayout.TableLength;
            RampZone zone = ParkFeatureBuilder.AddTakeoffZone(root.transform, new TakeoffSpec
            {
                Ramp = JumpController.RampType.LargeKicker, Lip = Vector3.zero, DeckAngle = -SkiJumpSite.DeckAngle, DeckLength = Length,
                Width = (float)SkiJumpLayout.TableHalf * 2f, BandLength = (float)SkiJumpLayout.TableStraight - TakeoffRules.LipStripe - 0.1f, RunUp = RunUp
            }, materials);

            // The builder's box is for a deck that rises to its lip. This one falls to it from the hill behind
            if (zone != null && zone.TryGetComponent(out BoxCollider box))
            {
                float top = ground(place.X, place.TableZ - RunUp) - edge.Y + ZoneOver, back = Length + RunUp;
                const float Low = -0.6f;
                box.center = new Vector3(0f, 0.5f * (top + Low), 0.5f * (TakeoffRules.PastLip - back));
                box.size = new Vector3((float)SkiJumpLayout.TableHalf * 2f + 1f, top - Low, TakeoffRules.PastLip + back);
            }
        }

        // An object on the ground's layer, untagged, with a solid of these triangles
        private GameObject Stand(string name, List<Vec3> triangles)
        {
            var points = new List<Vector3>();
            var known = new Dictionary<Vector3, int>();
            var indexes = new int[triangles.Count];
            for (int i = 0; i < indexes.Length; i++)
            {
                var at = new Vector3(triangles[i].X, triangles[i].Y, triangles[i].Z);
                if (!known.TryGetValue(at, out int index))
                {
                    known.Add(at, index = points.Count);
                    points.Add(at);
                }
                indexes[i] = index;
            }
            // Kept readable: a player cannot make a collider of a mesh that is not
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.triangles = indexes;
            mesh.RecalculateBounds();
            _meshes.Add(mesh);

            var obj = new GameObject(name) { layer = ParkFeatureBuilder.GroundLayer };
            obj.transform.SetParent(transform, false);
            obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            return obj;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _meshes.Count; i++) if (_meshes[i] != null) Destroy(_meshes[i]);
        }
    }
}
