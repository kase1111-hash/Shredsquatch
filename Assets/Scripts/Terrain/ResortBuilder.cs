using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What there is to hit and to ride in a chunk's share of the resort (ResortBoxes, ResortArt's decks), built at once: a few dozen
    /// plain boxes and one small mesh.
    /// - "ResortWalls" (tag Rock, Obstacles layer, LodgeWall): houses, posts, trees, fire pits. A glancing touch slides on, only a
    ///   hard square hit is a wipeout.
    /// - "ResortDecks" (Ground layer, RoofDeck): the changing rooms' snow bank and roof, the planter kickers, each with a takeoff zone.
    /// - "ResortPassages": an IndoorZone (Passage) under every bar, for the camera and the snowfall.
    /// - A grind line on every handrail.
    /// Every position is chunk-local.
    /// </summary>
    public static class ResortBuilder
    {
        public const string WallsName = "ResortWalls";
        public const string DecksName = "ResortDecks";
        public const string PassagesName = "ResortPassages";

        private static readonly List<ResortBox> _boxes = new List<ResortBox>();
        private static readonly List<Vec3> _corners = new List<Vec3>();

        /// <summary>
        /// Builds them on chunk, whose middle is at course (originX, originZ); ground is its snow's height there. Returns the decks' mesh,
        /// which the caller destroys with the chunk; null when nothing of these items is ridden.
        /// </summary>
        public static Mesh BuildSolids(TerrainChunk chunk, List<ResortItem> items, double originX, double originZ, Func<double, double, float> ground, ParkMaterials materials)
        {
            GameObject walls = null, passages = null, decks = null;
            var vertices = new List<Vector3>();
            for (int i = 0; i < items.Count; i++)
            {
                ResortItem item = items[i];
                var at = new Vector3((float)(item.X - originX), ground(item.X, item.Z), (float)(item.Z - originZ));

                _boxes.Clear();
                ResortBoxes.Of(item, _boxes);
                if (_boxes.Count > 0 && walls == null)
                {
                    walls = Holder(chunk, WallsName, StructureBuilder.ObstaclesLayer);
                    walls.tag = "Rock";
                    walls.AddComponent<LodgeWall>();
                }
                for (int b = 0; b < _boxes.Count; b++)
                {
                    BoxCollider box = walls.AddComponent<BoxCollider>();
                    box.center = at + Middle(_boxes[b]);
                    box.size = Size(_boxes[b]);
                }

                switch (item.Kind)
                {
                    case ResortItemKind.Apartments:
                        if (passages == null) passages = Holder(chunk, PassagesName, 0);
                        ResortBox air = ResortBoxes.Passage();
                        IndoorZone zone = passages.AddComponent<IndoorZone>();
                        zone.Kind = IndoorKind.HighRoof;
                        zone.Passage = true;
                        zone.Center = at + Middle(air);
                        zone.Size = Size(air);
                        zone.CeilingY = at.y + air.Y1 - 0.1f;
                        break;
                    case ResortItemKind.BathHouse:
                        if (decks == null) decks = Holder(chunk, DecksName, ParkFeatureBuilder.GroundLayer);
                        _corners.Clear();
                        ResortArt.BathDeck(_corners);
                        Put(vertices, at);
                        Takeoff(decks.transform, at + new Vector3(0f, ResortArt.BathRoofY, (float)item.Length * 0.5f), 0f,
                            (float)ResortLayout.BathBody, (float)item.Width, JumpController.RampType.SmallBump, materials);
                        break;
                    case ResortItemKind.Kicker:
                        if (decks == null) decks = Holder(chunk, DecksName, ParkFeatureBuilder.GroundLayer);
                        _corners.Clear();
                        ResortArt.KickerDeck(_corners);
                        Put(vertices, at);
                        float end = (float)item.Length * 0.5f;
                        Takeoff(decks.transform, at + new Vector3(0f, -ResortArt.Slope * end + (float)ResortLayout.KickerHeight, end), ResortArt.KickerAngle,
                            end, (float)item.Width, JumpController.RampType.MediumRamp, materials);
                        break;
                    case ResortItemKind.HandRail:
                        Rail(chunk, item, originX, originZ, ground);
                        break;
                }
            }

            if (decks == null) return null;
            var mesh = new Mesh { name = DecksName };
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            decks.AddComponent<MeshCollider>().sharedMesh = mesh;
            RoofDeck.Mark(decks, 0f);
            return mesh;
        }

        private static GameObject Holder(TerrainChunk chunk, string name, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            chunk.AdoptObject(go, Vector3.zero, Quaternion.identity);
            return go;
        }

        private static Vector3 Middle(in ResortBox b) => new Vector3((b.X0 + b.X1) * 0.5f, (b.Y0 + b.Y1) * 0.5f, (b.Z0 + b.Z1) * 0.5f);

        private static Vector3 Size(in ResortBox b) => new Vector3(b.X1 - b.X0, b.Y1 - b.Y0, b.Z1 - b.Z0);

        // The corners as triangles that look up, whichever way round they came
        private static void Put(List<Vector3> output, Vector3 at)
        {
            for (int i = 0; i + 2 < _corners.Count; i += 3)
            {
                Vector3 a = V(_corners[i]), b = V(_corners[i + 1]), c = V(_corners[i + 2]);
                bool up = Vector3.Cross(b - a, c - a).y > 0f;
                output.Add(at + a);
                output.Add(at + (up ? b : c));
                output.Add(at + (up ? c : b));
            }
        }

        private static Vector3 V(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        // The board pops off a lip when jump is pressed before it
        private static void Takeoff(Transform decks, Vector3 lip, float angle, float length, float width, JumpController.RampType ramp, ParkMaterials materials)
        {
            var root = new GameObject("ResortLip") { layer = ParkFeatureBuilder.GroundLayer };
            root.transform.SetParent(decks, false);
            root.transform.localPosition = lip;
            ParkFeatureBuilder.AddTakeoffZone(root.transform, new TakeoffSpec
            {
                Ramp = ramp,
                Lip = Vector3.zero,
                Yaw = 0f,
                DeckAngle = angle,
                DeckLength = length,
                Width = width,
                NoStripe = true,
                NoBand = true
            }, materials);
        }

        private static void Rail(TerrainChunk chunk, in ResortItem item, double originX, double originZ, Func<double, double, float> ground)
        {
            const int points = 10;
            float high = (float)RailLineLooks.Height(RailLineLook.Handrail);
            var line = new Vector3[points];
            var snow = new float[points];
            for (int i = 0; i < points; i++)
            {
                double z = item.MinZ + item.Length * i / (points - 1);
                snow[i] = ground(item.X, z);
                line[i] = new Vector3((float)(item.X - originX), snow[i] + high, (float)(z - originZ));
            }
            GrindLineBuilder.Build(chunk.transform, new GrindLineSpec
            {
                Kind = RailLineLooks.Type(RailLineLook.Handrail),
                Points = new[] { line[0], line[points - 1] },
                PointsCap = RailLineLooks.CapFor(item.Length),
                Name = "ResortRail",
                GroupLength = (float)item.Length,
                DisplayName = RailLineLooks.Name(RailLineLook.Handrail),
                SidePoints = line,
                Snow = snow,
                SideHalfWidth = RailLineLooks.BodyHalf(RailLineLook.Handrail),
                SideMaterial = RailLineLooks.Material(RailLineLook.Handrail)
            });
        }
    }
}
