using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A chunk's share of the Alpine Lodge's solids and ridden surfaces (LodgePlan, LodgeBoxes), added a few at a
    /// time on frames that built no chunk:
    /// - "LodgeWalls" (tag Rock, Obstacles layer, LodgeWall): the walls, rooms, ledges, planters, posts, fences
    ///   and canopies. The square ones share the holder; each pitched or turned one is a child.
    /// - "LodgeDecks" (Ground layer, SignedDeck; LodgeWall for their sides): roofs, ramps, pads and kickers.
    /// - "LodgeZones": the IndoorZones under the roofs and the open air over the whole of the chunk's share.
    /// - "CoffeeMat": the box over the mat that sells the coffee.
    /// - "BikeMat": the box over the mat before the snow bike shop.
    /// - "CrestTrunks" (tag Rock, Obstacles): the trunks a rider can reach in the band of trees between two lodges.
    /// - A grind line per handrail, ledge, bench and roof ridge, and a takeoff zone on each kicker's lip.
    /// Whatever is cut in lengths belongs to the chunk its middle stands on. The long hall handrail is a rail line
    /// (LodgeLayout.RailLines). Every position is chunk-local.
    /// </summary>
    public static class LodgeBuilder
    {
        public const string WallsName = "LodgeWalls";
        public const string DecksName = "LodgeDecks";
        public const string ZonesName = "LodgeZones";
        public const string MatName = "CoffeeMat";
        public const string BikeMatName = "BikeMat";
        public const string TrunksName = "CrestTrunks";

        /// <summary>A crest trunk's width and height (m), and how far it stands in the snow.</summary>
        private const float TrunkWidth = 0.7f, TrunkHeight = 4f, TrunkFoot = 0.5f;

        /// <summary>One chunk's solids on their way: Add until Done.</summary>
        public sealed class LodgeSolids
        {
            private readonly TerrainChunk _chunk;
            private readonly LodgePlan _plan;
            private readonly List<LodgeLayout.CrestTree> _crest;
            private readonly double _originX, _originZ, _baseY;
            private readonly double _v0, _v1;
            private readonly Func<double, double, float> _ground;
            private readonly ParkMaterials _materials;

            private readonly List<LodgeBox> _boxes = new List<LodgeBox>();
            private readonly List<LodgeLine> _lines = new List<LodgeLine>();
            private readonly List<LodgeZone> _zones = new List<LodgeZone>();
            private readonly List<LodgeSolid> _kickers = new List<LodgeSolid>();
            private readonly List<LodgeLayout.CrestTree> _trunks = new List<LodgeLayout.CrestTree>();
            private readonly bool _mat, _bikeMat;

            private readonly GameObject _walls, _decks, _zoneHolder, _trunkHolder;
            private int _next;

            public int Count => _boxes.Count + _lines.Count + _zones.Count + _kickers.Count + _trunks.Count + (_mat ? 1 : 0) + (_bikeMat ? 1 : 0);
            public bool Done => _next >= Count;

            /// <summary>
            /// plan may be null (a chunk with only the crest's trees). originX and originZ are the chunk's centre
            /// (course m), baseY the chunk-local height of the lodge's own zero; ground gives the snow's height
            /// (chunk-local) at a course x and z.
            /// </summary>
            public LodgeSolids(TerrainChunk chunk, LodgePlan plan, List<LodgeLayout.CrestTree> crest, double originX, double originZ,
                double baseY, Func<double, double, float> ground, ParkMaterials materials, double chunkSize)
            {
                _chunk = chunk;
                _plan = plan;
                _crest = crest;
                _originX = originX;
                _originZ = originZ;
                _baseY = baseY;
                _ground = ground;
                _materials = materials;

                if (plan != null)
                {
                    _v0 = originZ - chunkSize * 0.5 - plan.StartZ;
                    _v1 = _v0 + chunkSize;
                    LodgeBoxes.InRange(plan, _v0, _v1, _boxes);
                    foreach (LodgeLine line in plan.Lines) if (Mine(line.V0, line.V1)) _lines.Add(line);
                    foreach (LodgeZone zone in plan.Zones) if (Mine(zone.V0, zone.V1)) _zones.Add(zone);
                    if (LodgePlan.OpenAir(_v0, _v1, out LodgeZone open)) _zones.Add(open);
                    foreach (LodgeSolid s in plan.Solids) if (s.Kind == LodgeSolidKind.Kicker && Mine(s.V0, s.V1)) _kickers.Add(s);
                    _mat = Mine(LodgePlan.MatV0, LodgePlan.MatV1);
                    _bikeMat = Mine(LodgePlan.BikeMatV0, LodgePlan.BikeMatV1);
                }
                if (crest != null)
                {
                    foreach (LodgeLayout.CrestTree tree in crest) if (tree.Solid) _trunks.Add(tree);
                }

                if (_boxes.Count > 0)
                {
                    _walls = Holder(WallsName, StructureBuilder.ObstaclesLayer, "Rock");
                    _walls.AddComponent<LodgeWall>();
                    _decks = Holder(DecksName, ParkFeatureBuilder.GroundLayer, null);
                    _decks.AddComponent<SignedDeck>();
                    _decks.AddComponent<LodgeWall>();
                }
                if (_zones.Count > 0) _zoneHolder = Holder(ZonesName, 0, null);
                if (_trunks.Count > 0) _trunkHolder = Holder(TrunksName, StructureBuilder.ObstaclesLayer, "Rock");
            }

            private bool Mine(double v0, double v1)
            {
                double v = (v0 + v1) * 0.5;
                return v >= _v0 && v < _v1;
            }

            private GameObject Holder(string name, int layer, string tag)
            {
                var go = new GameObject(name) { layer = layer };
                if (tag != null) go.tag = tag;
                _chunk.AdoptObject(go, Vector3.zero, Quaternion.identity);
                return go;
            }

            /// <summary>Adds up to budget pieces.</summary>
            public void Add(int budget)
            {
                for (int i = 0; i < budget && !Done; i++) Piece(_next++);
            }

            private void Piece(int i)
            {
                // The zones first: they are few, and a rider must never be under a roof without one
                if (i < _zones.Count) { AddZone(_zones[i]); return; }
                i -= _zones.Count;
                if (i < _boxes.Count) { AddBox(_boxes[i]); return; }
                i -= _boxes.Count;
                if (i < _lines.Count) { AddLine(_lines[i]); return; }
                i -= _lines.Count;
                if (i < _kickers.Count) { AddTakeoff(_kickers[i]); return; }
                i -= _kickers.Count;
                if (i < _trunks.Count) { AddTrunk(_trunks[i]); return; }
                i -= _trunks.Count;
                if (_mat && i == 0)
                {
                    _plan.Mat(out double x0, out double x1);
                    AddMat(MatName, x0, x1, LodgePlan.MatV0, LodgePlan.MatV1).AddComponent<CoffeeMat>();
                }
                else
                {
                    _plan.BikeMat(out double x0, out double x1);
                    AddMat(BikeMatName, x0, x1, LodgePlan.BikeMatV0, LodgePlan.BikeMatV1).AddComponent<BikeMat>();
                }
            }

            private Vector3 Local(double x, double y, double v)
            {
                return new Vector3((float)(_plan.CentreX + x - _originX), (float)(_baseY + y), (float)(_plan.StartZ + v - _originZ));
            }

            private void AddBox(in LodgeBox b)
            {
                GameObject holder = b.Role == LodgeBoxRole.Deck ? _decks : _walls;
                Vector3 centre = Local(b.X, b.Y, b.V);
                var size = new Vector3((float)b.Width, (float)b.Height, (float)b.Length);
                if (b.Square)
                {
                    BoxCollider square = holder.AddComponent<BoxCollider>();
                    square.center = centre;
                    square.size = size;
                    return;
                }

                var go = new GameObject(b.Fence ? "Fence" : b.Kind.ToString()) { layer = holder.layer };
                if (b.Role == LodgeBoxRole.Wall) go.tag = "Rock";
                go.transform.SetParent(holder.transform, false);
                go.transform.localPosition = centre;
                go.transform.localRotation = Quaternion.Euler((float)b.Pitch, (float)b.Yaw, 0f);
                go.AddComponent<BoxCollider>().size = size;
            }

            private void AddZone(in LodgeZone z)
            {
                IndoorZone zone = _zoneHolder.AddComponent<IndoorZone>();
                zone.Kind = z.Kind;
                zone.Center = Local((z.X0 + z.X1) * 0.5, (z.Y0 + z.Y1) * 0.5, (z.V0 + z.V1) * 0.5);
                zone.Size = new Vector3((float)(z.X1 - z.X0), (float)(z.Y1 - z.Y0), (float)(z.V1 - z.V0));
                zone.CeilingY = (float)(_baseY + z.Ceiling);
            }

            private void AddLine(in LodgeLine line)
            {
                var points = new Vector3[line.V.Length];
                for (int i = 0; i < points.Length; i++)
                {
                    double t = (line.V[i] - line.V0) / (line.V1 - line.V0);
                    points[i] = Local(line.X0 + (line.X1 - line.X0) * t, line.Y[i], line.V[i]);
                }

                GrindLineBuilder.Build(_chunk.transform, new GrindLineSpec
                {
                    Kind = line.Kind,
                    Points = points,
                    HalfWidth = (float)line.HalfWidth,
                    High = line.High,
                    Name = line.Name,
                    // The pieces of one line share x; the group's own number keeps two lines of one lodge apart
                    LineGroup = line.Group != 0 ? RailLineLooks.GroupOf(_plan.CentreX + line.X0, _plan.StartZ + line.Group) : 0,
                    GroupLength = (float)line.GroupLength,
                    DisplayName = line.Name
                });
            }

            // The board pops off a kicker's lip when jump is pressed on its deck
            private void AddTakeoff(in LodgeSolid kicker)
            {
                double run = kicker.V1 - kicker.V0, rise = kicker.Top1 - kicker.Top0;
                var root = new GameObject("KickerZone") { layer = ParkFeatureBuilder.GroundLayer };
                root.transform.SetParent(_decks.transform, false);
                root.transform.localPosition = Local(kicker.MidX, kicker.Top1, kicker.V1);
                ParkFeatureBuilder.AddTakeoffZone(root.transform, new TakeoffSpec
                {
                    Ramp = JumpController.RampType.MediumRamp,
                    Lip = Vector3.zero,
                    Yaw = 0f,
                    DeckAngle = (float)(Math.Atan2(rise, run) * 180.0 / Math.PI),
                    DeckLength = (float)Math.Sqrt(run * run + rise * rise),
                    Width = (float)(kicker.X1 - kicker.X0),
                    NoStripe = true
                }, _materials);
            }

            private void AddTrunk(in LodgeLayout.CrestTree tree)
            {
                BoxCollider box = _trunkHolder.AddComponent<BoxCollider>();
                box.center = new Vector3((float)(tree.X - _originX), _ground(tree.X, tree.Z) + (TrunkHeight - TrunkFoot) * 0.5f, (float)(tree.Z - _originZ));
                box.size = new Vector3(TrunkWidth, TrunkHeight + TrunkFoot, TrunkWidth);
            }

            // The trigger over a mat: a box lying along the floor
            private GameObject AddMat(string name, double x0, double x1, double v0, double v1)
            {
                double floor = LodgeFloor.Height(v0) - LodgeFloor.Height(v1);
                var go = new GameObject(name) { layer = ParkFeatureBuilder.TriggerLayer };
                _chunk.AdoptObject(go, Local((x0 + x1) * 0.5, LodgePlan.F((v0 + v1) * 0.5), (v0 + v1) * 0.5),
                    Quaternion.Euler(Mathf.Atan2((float)floor, (float)(v1 - v0)) * Mathf.Rad2Deg, 0f, 0f));
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3((float)(x1 - x0), (float)LodgePlan.MatHeight, (float)(v1 - v0));
                box.center = new Vector3(0f, (float)LodgePlan.MatHeight * 0.5f, 0f);
                return go;
            }
        }
    }
}
