using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The town's solids and ridden surfaces for one chunk (TownLayout's items), and the glow of
    /// its lit windows, bulbs and headlights. BuildChunkSolids makes the chunk's holders and
    /// plans the rest; AddPending then adds it a few colliders at a time, on frames that built no
    /// chunk:
    /// - "TownRock" (tagged Rock, Obstacles layer, level): a box a shop from below its plinth to just
    ///   under its eaves, the arch posts, the welcome boards and the plaza tree. Riding into one
    ///   crashes; coming down on top of one does not (RidableTop).
    /// - "TownGround" (untagged, Ground layer, level): one mesh collider for every shop's gable roof as
    ///   it is drawn, the snow ramps up to them, the bandstand and every ramp car's drift, and in the
    ///   alleys the kickers, the ramps of planks and the tops of crates, pallets and bins, all of it ridden as
    ///   snow (RoofDeck, no bounce).
    /// - "TownCars", under it: one mesh collider for what is ridden over every parked car (CarDeck: the
    ///   boot, the roof and the bonnet) and the plow, and the dumpsters' lids, tyres, sofas and barrels, which
    ///   bounces a rider who lands on it (RoofDeck, Bounce 1).
    /// - "TownAlley" (tagged Rock, Obstacles layer, level; only where there is an alley): an "AlleyThing"
    ///   body for each solid thing in it, pitched as it is drawn, up to just under what is ridden over it.
    ///   LodgeWall: riding along one or touching it slowly stops a rider, only a real hit into it crashes.
    /// - A pitched "ParkedCar" body per car (Rock, Obstacles), from the snow to just under its bonnet.
    /// - A pitched "Terrace" box per terrace (Ground), its wall and its deck.
    /// - A grind line per bench row and per ledge (GrindLineBuilder: Bench, Ledge). The ledges of a
    ///   block's long ledge share a line group, so a ride along them is one grind of a long line.
    /// - A "CarZone" per ramp car and per kicker or ramp in an alley, on its lip, with the car drift's
    ///   takeoff zone (the lip stripe and the lime band are drawn in the town's own art).
    /// Lamps, benches' legs, garden sets, snowmen, bulbs, chimneys, cardboard boxes and the bandstand's posts have no collider.
    /// Nothing is ever tagged Tree. Every position is chunk-local.
    /// </summary>
    public static class TownBuilder
    {
        public const string RockName = "TownRock";
        public const string GroundName = "TownGround";
        public const string CarsName = "TownCars";
        public const string AlleyName = "TownAlley";
        public const string CarName = "ParkedCar";
        public const string AlleyThingName = "AlleyThing";
        public const string TerraceName = "Terrace";
        public const string ZoneName = "CarZone";
        public const string BenchName = "TownBench";
        public const string LedgeName = "TownLedge";

        /// <summary>A bench row's and a ledge's grind deck half width (m) and their points caps.</summary>
        public const float BenchHalfWidth = 0.45f, LedgeHalfWidth = 0.25f;
        public const int BenchCap = 1000, LedgeCap = 1500;

        /// <summary>A shop's solid walls stop this far under its eaves (m): a board on the roof never meets them.</summary>
        public const float ShopUnderEaves = 0.2f;
        /// <summary>A thing's solid body in an alley stops this far under its ridden top (m), whose sides reach down to it.</summary>
        public const float AlleyUnder = 0.2f;
        /// <summary>How far a box reaches down under the snow it stands on (m).</summary>
        public const float Footing = 0.3f;

        /// <summary>One chunk's solids on their way: the holders, the drift mesh, and what is still to add.</summary>
        public sealed class TownSolids
        {
            public GameObject Rock;
            public GameObject Ground;
            /// <summary>Holds the alley's solid things; null when the chunk has none.</summary>
            public GameObject Alley;
            /// <summary>The roofs', ramps' and drifts' collider mesh and that of the cars and all else that springs (null when the chunk has none); the caller destroys both with the chunk.</summary>
            public Mesh GroundMesh, CarMesh;
            internal Transform Parent;
            internal IReadOnlyList<TownItem> Items;
            internal Func<double, double, float> GroundAt;
            internal double OriginX, OriginZ;
            internal ParkMaterials Materials;
            internal readonly List<int> Work = new List<int>();
            internal int Next;

            /// <summary>True once every collider has been added.</summary>
            public bool Done => Next >= Work.Count;

            /// <summary>Colliders still to add.</summary>
            public int Remaining => Work.Count - Next;
        }

        /// <summary>
        /// The chunk's holders under parent (a TerrainChunk adopts them), the roofs' and the cars' meshes,
        /// and the list of the rest for AddPending. items are the chunk's own
        /// (TownLayout.ItemsInRect) and must not change until it is Done; ground gives the snow's
        /// height (chunk-local) at a world x and z, as TownArt's. originX and originZ are the
        /// chunk's centre (world m).
        /// </summary>
        public static TownSolids BuildChunkSolids(Transform parent, IReadOnlyList<TownItem> items, double originX, double originZ,
            Func<double, double, float> ground, ParkMaterials materials)
        {
            var solids = new TownSolids
            {
                Parent = parent,
                Items = items,
                GroundAt = ground,
                OriginX = originX,
                OriginZ = originZ,
                Materials = materials
            };

            try
            {
                solids.Rock = new GameObject(RockName);
                solids.Rock.layer = StructureBuilder.ObstaclesLayer;
                solids.Rock.tag = "Rock";
                solids.Rock.AddComponent<RidableTop>();
                Adopt(parent, solids.Rock);

                solids.Ground = new GameObject(GroundName);
                solids.Ground.layer = ParkFeatureBuilder.GroundLayer;
                Adopt(parent, solids.Ground);

                if (HasAlley(items))
                {
                    solids.Alley = new GameObject(AlleyName);
                    solids.Alley.layer = StructureBuilder.ObstaclesLayer;
                    solids.Alley.tag = "Rock";
                    solids.Alley.AddComponent<RidableTop>();
                    solids.Alley.AddComponent<LodgeWall>();
                    Adopt(parent, solids.Alley);
                }

                solids.GroundMesh = BuildGroundMesh(items, originX, originZ, ground);
                if (solids.GroundMesh != null)
                {
                    solids.Ground.AddComponent<MeshCollider>().sharedMesh = solids.GroundMesh;
                    RoofDeck.Mark(solids.Ground, 0f);
                }

                solids.CarMesh = BuildCarMesh(items, originX, originZ, ground);
                if (solids.CarMesh != null)
                {
                    var cars = new GameObject(CarsName);
                    cars.layer = ParkFeatureBuilder.GroundLayer;
                    cars.transform.SetParent(solids.Ground.transform, false);
                    cars.AddComponent<MeshCollider>().sharedMesh = solids.CarMesh;
                    RoofDeck.Mark(cars, 1f);
                }

                for (int i = 0; i < items.Count; i++)
                {
                    int count = CollidersOf(items[i]);
                    for (int c = 0; c < count; c++) solids.Work.Add(i);
                }
            }
            catch
            {
                if (solids.GroundMesh != null) UnityEngine.Object.Destroy(solids.GroundMesh);
                if (solids.CarMesh != null) UnityEngine.Object.Destroy(solids.CarMesh);
                if (solids.Rock != null) UnityEngine.Object.Destroy(solids.Rock);
                if (solids.Ground != null) UnityEngine.Object.Destroy(solids.Ground);
                if (solids.Alley != null) UnityEngine.Object.Destroy(solids.Alley);
                throw;
            }

            return solids;
        }

        /// <summary>
        /// Adds up to budget of the chunk's pieces (a box, a pitched body or terrace, a grind line,
        /// a takeoff zone); returns how many it added. Nothing once Done or when the holders are gone.
        /// </summary>
        public static int AddPending(TownSolids solids, int budget)
        {
            if (solids == null || solids.Rock == null || solids.Ground == null) return 0;

            int added = 0;
            while (added < budget && solids.Next < solids.Work.Count)
            {
                int index = solids.Work[solids.Next];

                // An item with more than one piece lists itself once a piece, in a row
                int piece = 0;
                for (int back = solids.Next - 1; back >= 0 && solids.Work[back] == index; back--) piece++;

                solids.Next++;
                AddPiece(solids, solids.Items[index], piece);
                added++;
            }
            return added;
        }

        /// <summary>How many pieces AddPending adds for an item (colliders, grind lines and zones alike).</summary>
        public static int CollidersOf(in TownItem item)
        {
            switch (item.Kind)
            {
                case TownItemKind.Shop:
                case TownItemKind.Terrace:
                case TownItemKind.Ledge:
                case TownItemKind.BenchRow:
                case TownItemKind.WelcomeBoard:
                case TownItemKind.PlazaTree:
                    return 1;
                case TownItemKind.ParkedCar:
                case TownItemKind.ParkedVan:
                    return item.Ramp ? 2 : 1;
                case TownItemKind.Arch:
                    return 2;
                default:
                    return (TownArt.AlleyParts(item) > 0 ? 1 : 0) + (TownAlley.IsAlley(item.Kind) && item.Ramp ? 1 : 0);
            }
        }

        private static bool HasAlley(IReadOnlyList<TownItem> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (TownArt.AlleyParts(items[i]) > 0) return true;
            }
            return false;
        }

        private static void Adopt(Transform parent, GameObject go)
        {
            if (parent == null) return;
            TerrainChunk chunk = parent.GetComponent<TerrainChunk>();
            if (chunk != null) chunk.AdoptObject(go, Vector3.zero, Quaternion.identity);
            else go.transform.SetParent(parent, false);
        }

        private static void AddPiece(TownSolids s, in TownItem item, int piece)
        {
            float lx = (float)(item.X - s.OriginX), lz = (float)(item.Z - s.OriginZ);
            Func<double, double, float> h = s.GroundAt;

            switch (item.Kind)
            {
                case TownItemKind.Shop:
                {
                    // From below the plinth's lowest snow to under the eaves (the roof is TownGround's)
                    float floor = TownArt.ShopFloor(item, h, out float lowest);
                    float bottom = lowest - Footing, top = floor + TownArt.ShopEaves - ShopUnderEaves;
                    AddBox(s.Rock, new Vector3(lx, (bottom + top) * 0.5f, lz), new Vector3((float)item.Width, top - bottom, (float)item.Length));
                    break;
                }

                case TownItemKind.Arch:
                {
                    float half = (float)(item.Width * 0.5);
                    float side = piece == 0 ? -1f : 1f;
                    float foot = h(item.X + side * half, item.Z) - Footing;
                    float top = Math.Max(h(item.X - half, item.Z), h(item.X + half, item.Z)) + TownArt.ArchPostHeight;
                    AddBox(s.Rock, new Vector3(lx + side * half, (foot + top) * 0.5f, lz), new Vector3(0.4f, top - foot, 0.4f));
                    break;
                }

                case TownItemKind.WelcomeBoard:
                {
                    float y = h(item.X, item.Z);
                    AddBox(s.Rock, new Vector3(lx, y + (TownArt.BoardTop - Footing) * 0.5f, lz),
                        new Vector3((float)item.Width, TownArt.BoardTop + Footing, 0.3f));
                    break;
                }

                case TownItemKind.PlazaTree:
                {
                    float y = h(item.X, item.Z);
                    AddBox(s.Rock, new Vector3(lx, y + (TownArt.TreeHeight - Footing) * 0.5f, lz),
                        new Vector3(TownArt.TreeSolidWidth, TownArt.TreeHeight + Footing, TownArt.TreeSolidWidth));
                    break;
                }

                case TownItemKind.ParkedCar:
                case TownItemKind.ParkedVan:
                    if (piece == 0) AddCarBody(s, item, lx, lz);
                    else AddCarZone(s, TownArt.Drift(item, s.OriginX, s.OriginZ, s.GroundAt), (float)TownLayout.DriftWidth);
                    break;

                case TownItemKind.Terrace:
                    AddTerrace(s, item, lz);
                    break;

                case TownItemKind.BenchRow:
                {
                    TownArt.LineEnds(item, h, TownLayout.BenchHeight, out float y0, out float y1);
                    AddLine(s, item, RailType.Bench, y0, y1, BenchHalfWidth, BenchCap, BenchName);
                    break;
                }

                case TownItemKind.Ledge:
                {
                    TownItem coping = TownLayout.Coping(item);
                    TownArt.LedgeTop(coping, h, out float y0, out float y1);
                    AddLine(s, coping, RailType.Ledge, y0, y1, LedgeHalfWidth, item.RailGroup != 0 ? RailLineLooks.Cap : LedgeCap, LedgeName);
                    break;
                }

                default:
                    if (piece == 0 && TownArt.AlleyParts(item) > 0) AddAlleyThing(s, item, lx, lz);
                    else if (item.Ramp) AddCarZone(s, TownArt.AlleyKicker(item, s.OriginX, s.OriginZ, h), KickerDeckWidth(item));
                    break;
            }
        }

        private static void AddBox(GameObject holder, Vector3 centre, Vector3 size)
        {
            BoxCollider box = holder.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        // The car's pitch: its front and rear wheels on the snow (degrees, positive nose down)
        private static void CarSeat(in TownItem car, Func<double, double, float> h, out float hf, out float hr, out float pitch)
        {
            hf = h(car.X, car.Z + car.Length * 0.5);
            hr = h(car.X, car.Z - car.Length * 0.5);
            pitch = Mathf.Atan2(hr - hf, (float)car.Length) * Mathf.Rad2Deg;
        }

        // A body box, pitched as the car is drawn: all of its outline, up to just under what is ridden over it
        private static void AddCarBody(TownSolids s, in TownItem car, float lx, float lz)
        {
            CarSeat(car, s.GroundAt, out float hf, out float hr, out float pitch);
            int shape = TownArt.ParkedShape(car);
            var body = new GameObject(CarName);
            body.layer = StructureBuilder.ObstaclesLayer;
            body.tag = "Rock";
            body.transform.SetParent(s.Rock.transform, false);
            body.transform.localPosition = new Vector3(lx, (hf + hr) * 0.5f, lz);
            body.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            float bottom = -Footing, top = CarDeck.BodyTop(shape);
            AddBox(body, new Vector3(0f, (bottom + top) * 0.5f, 0f),
                new Vector3(CarArt.Width[shape], top - bottom, CarArt.Length[shape]));
        }

        // One solid thing in an alley, seated as it is drawn: a box a part, up to just under its deck
        private static void AddAlleyThing(TownSolids s, in TownItem item, float lx, float lz)
        {
            TownArt.AlleySeat(item, s.GroundAt, out float y, out float pitch);
            var body = new GameObject(AlleyThingName);
            body.layer = StructureBuilder.ObstaclesLayer;
            body.tag = "Rock";
            body.transform.SetParent(s.Alley.transform, false);
            body.transform.localPosition = new Vector3(lx, y, lz);
            body.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            int parts = TownArt.AlleyParts(item);
            for (int i = 0; i < parts; i++)
            {
                TownArt.AlleyPart p = TownArt.AlleyPartOf(item, i);
                float bottom = -Footing, top = AlleyBodyTop(p);
                AddBox(body, new Vector3((p.X0 + p.X1) * 0.5f, (bottom + top) * 0.5f, (p.Z0 + p.Z1) * 0.5f),
                    new Vector3(p.X1 - p.X0, top - bottom, p.Z1 - p.Z0));
            }
        }

        private static float AlleyBodyTop(in TownArt.AlleyPart part)
        {
            float low = Math.Min(part.Rear, part.Front);
            return part.Ridden ? low - AlleyUnder : low;
        }

        private static float KickerDeckWidth(in TownItem item)
        {
            return (float)(item.Kind == TownItemKind.PlankRamp ? item.Width : TownAlley.KickerWidth);
        }

        // A takeoff zone on a kicker's lip (a ramp car's drift, or one in an alley), facing downhill
        private static void AddCarZone(TownSolids s, in TownArt.DriftShape d, float width)
        {
            Vector3 lip = (V(d.LipLeft) + V(d.LipRight)) * 0.5f;

            var zone = new GameObject(ZoneName);
            zone.transform.SetParent(s.Ground.transform, false);
            zone.transform.localPosition = lip;
            zone.transform.localRotation = Quaternion.identity;

            var spec = new TakeoffSpec
            {
                Ramp = JumpController.RampType.CarDrift,
                Lip = Vector3.zero,
                Yaw = 0f,
                DeckAngle = d.DeckAngle,
                DeckLength = d.DeckLength,
                Width = width,
                BandLength = TownArt.BandLength(d.DeckLength),
                NoStripe = true,
                NoBand = true
            };
            ParkFeatureBuilder.AddTakeoffZone(zone.transform, spec, s.Materials);
        }

        // The terrace's wall and deck as one box on the Ground layer, pitched with the street
        private static void AddTerrace(TownSolids s, in TownItem t, float lz)
        {
            TownArt.TerraceTop(t, s.GroundAt, out float top0, out float top1);
            double streetX = t.X - t.Side * (TownLayout.WallOuter + TownLayout.TerraceOuter) * 0.5;
            double inner = streetX + t.Side * TownLayout.SidewalkOuter, outer = streetX + t.Side * TownLayout.TerraceOuter;
            float centreX = (float)((inner + outer) * 0.5 - s.OriginX);
            float width = (float)Math.Abs(outer - inner);
            float length = (float)t.Length;
            float pitch = Mathf.Atan2(top0 - top1, length) * Mathf.Rad2Deg;
            float depth = (float)TownLayout.TerraceHeight + 2f * Footing;

            var terrace = new GameObject(TerraceName);
            terrace.layer = ParkFeatureBuilder.GroundLayer;
            terrace.transform.SetParent(s.Ground.transform, false);
            terrace.transform.localPosition = new Vector3(centreX, (top0 + top1) * 0.5f, lz);
            terrace.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            AddBox(terrace, new Vector3(0f, -depth * 0.5f, 0f), new Vector3(width, depth, length / Mathf.Cos(pitch * Mathf.Deg2Rad)));
        }

        // A bench row or a ledge as a grind line, downhill from its uphill end
        private static void AddLine(TownSolids s, in TownItem item, RailType kind, float y0, float y1, float halfWidth, int cap, string name)
        {
            float lx = (float)(item.X - s.OriginX);
            float z0 = (float)(item.Z - item.Length * 0.5 - s.OriginZ), z1 = (float)(item.Z + item.Length * 0.5 - s.OriginZ);
            var spec = new GrindLineSpec
            {
                Kind = kind,
                Points = new[] { new Vector3(lx, y0, z0), new Vector3(lx, y1, z1) },
                HalfWidth = halfWidth,
                High = false,
                PointsCap = cap,
                Name = name,
                LineGroup = item.RailGroup,
                GroupLength = (float)item.RailLength,
                DisplayName = item.RailGroup != 0 ? "Long Ledge" : null
            };
            GrindLineBuilder.Build(s.Ground.transform, spec);
        }

        private static Vector3 V(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        #region The roofs, the ramps, the cars and the drifts

        /// <summary>
        /// Every shop's gable roof, every snow ramp up to one, the bandstand's deck and roof, every ramp
        /// car's drift and every kicker in an alley (its deck, flared sides and lip face), and the tops of
        /// what stands there and does not spring, as TownArt draws them, as one mesh in chunk space. Null when the chunk has none of them.
        /// </summary>
        public static Mesh BuildGroundMesh(IReadOnlyList<TownItem> items, double originX, double originZ, Func<double, double, float> ground)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < items.Count; i++)
            {
                TownItem item = items[i];
                switch (item.Kind)
                {
                    case TownItemKind.Shop:
                        AddShopRoof(item, originX, originZ, ground, vertices, triangles);
                        break;
                    case TownItemKind.RoofRamp:
                        AddDrift(TownArt.RoofRamp(item, originX, originZ, ground), (float)TownLayout.RoofRampFlare, vertices, triangles);
                        break;
                    case TownItemKind.Bandstand:
                        AddBandstand(item, originX, originZ, ground, vertices, triangles);
                        break;
                    case TownItemKind.ParkedCar:
                    case TownItemKind.ParkedVan:
                        if (item.Ramp) AddDrift(TownArt.Drift(item, originX, originZ, ground), TownArt.DriftFlare, vertices, triangles);
                        break;
                    default:
                        if (!TownAlley.IsAlley(item.Kind)) break;
                        if (item.Ramp) AddDrift(TownArt.AlleyKicker(item, originX, originZ, ground), TownArt.AlleyFlare(item), vertices, triangles);
                        AddAlleyDecks(item, false, originX, originZ, ground, vertices, triangles);
                        break;
                }
            }
            return MeshOf("TownGround", vertices, triangles);
        }

        /// <summary>What is ridden over every parked car and the plow (CarDeck, pitched as they are drawn), and the tops of all that springs in an alley, as one mesh in chunk space. Null when the chunk has none.</summary>
        public static Mesh BuildCarMesh(IReadOnlyList<TownItem> items, double originX, double originZ, Func<double, double, float> ground)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < items.Count; i++)
            {
                TownItem car = items[i];
                if (TownAlley.IsAlley(car.Kind))
                {
                    AddAlleyDecks(car, true, originX, originZ, ground, vertices, triangles);
                    continue;
                }
                if (car.Kind != TownItemKind.ParkedCar && car.Kind != TownItemKind.ParkedVan) continue;

                CarSeat(car, ground, out float hf, out float hr, out float pitch);
                var seat = Matrix4x4.TRS(new Vector3((float)(car.X - originX), (hf + hr) * 0.5f, (float)(car.Z - originZ)),
                    Quaternion.Euler(pitch, 0f, 0f), Vector3.one);
                AddCarDeck(TownArt.ParkedShape(car), car.Ramp, seat, vertices, triangles);
            }
            return MeshOf(CarsName, vertices, triangles);
        }

        /// <summary>
        /// What is ridden over one vehicle (a CarDeck shape), its origin at the vehicle's: the moving ones'
        /// colliders (TownTraffic). The caller owns the mesh.
        /// </summary>
        public static Mesh BuildVehicleDeck(int shape)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            AddCarDeck(shape, false, Matrix4x4.identity, vertices, triangles);
            return MeshOf("VehicleDeck", vertices, triangles);
        }

        private static Mesh MeshOf(string name, List<Vector3> vertices, List<int> triangles)
        {
            if (triangles.Count == 0) return null;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // The outline from the side carried across the vehicle, its two sides and its two ends down to the body
        private static void AddCarDeck(int shape, bool drift, Matrix4x4 seat, List<Vector3> vertices, List<int> triangles)
        {
            s_z.Clear();
            s_y.Clear();
            CarDeck.Outline(shape, drift, s_z, s_y);
            float half = CarDeck.HalfWidth(shape), foot = CarDeck.BodyTop(shape);
            int b = vertices.Count, corners = s_z.Count;

            // Four a corner: the deck's left and right, their feet below
            for (int i = 0; i < corners; i++)
            {
                vertices.Add(seat.MultiplyPoint3x4(new Vector3(-half, s_y[i], s_z[i])));
                vertices.Add(seat.MultiplyPoint3x4(new Vector3(half, s_y[i], s_z[i])));
                vertices.Add(seat.MultiplyPoint3x4(new Vector3(-half, foot, s_z[i])));
                vertices.Add(seat.MultiplyPoint3x4(new Vector3(half, foot, s_z[i])));
            }

            for (int i = 0; i + 1 < corners; i++) AddDeckLength(triangles, b + 4 * i);
            AddDeckEnds(triangles, b, b + 4 * (corners - 1));
        }

        // The ridden tops of a thing in an alley, those that spring or those that do not, each with its
        // sides down to the solid body under it and a little inside it
        private static void AddAlleyDecks(in TownItem item, bool springy, double originX, double originZ, Func<double, double, float> ground,
            List<Vector3> vertices, List<int> triangles)
        {
            int parts = TownArt.AlleyParts(item);
            if (parts == 0) return;

            TownArt.AlleySeat(item, ground, out float y, out float pitch);
            var seat = Matrix4x4.TRS(new Vector3((float)(item.X - originX), y, (float)(item.Z - originZ)), Quaternion.Euler(pitch, 0f, 0f), Vector3.one);
            if (item.Kind == TownItemKind.ParkedPlow)
            {
                if (springy) AddCarDeck(CarDeck.Plow, false, seat * Matrix4x4.Translate(new Vector3(0f, 0f, -(float)TownAlley.PlowBack)), vertices, triangles);
                return;
            }

            for (int i = 0; i < parts; i++)
            {
                TownArt.AlleyPart p = TownArt.AlleyPartOf(item, i);
                if (!p.Ridden || p.Springy != springy) continue;

                float foot = AlleyBodyTop(p), x0 = p.X0 + CarDeck.Inset, x1 = p.X1 - CarDeck.Inset;
                float z0 = p.Z0 + CarDeck.Inset, z1 = p.Z1 - CarDeck.Inset;
                int b = vertices.Count;
                for (int end = 0; end < 2; end++)
                {
                    float z = end == 0 ? z0 : z1, top = end == 0 ? p.Rear : p.Front;
                    vertices.Add(seat.MultiplyPoint3x4(new Vector3(x0, top, z)));
                    vertices.Add(seat.MultiplyPoint3x4(new Vector3(x1, top, z)));
                    vertices.Add(seat.MultiplyPoint3x4(new Vector3(x0, foot, z)));
                    vertices.Add(seat.MultiplyPoint3x4(new Vector3(x1, foot, z)));
                }
                AddDeckLength(triangles, b);
                AddDeckEnds(triangles, b, b + 4);
            }
        }

        // One length of a deck from the four corners at a (its left, its right, their feet) to the next four:
        // its top and its two sides, clockwise seen from outside (Unity's front faces)
        private static void AddDeckLength(List<int> triangles, int a)
        {
            int c = a + 4;
            Quad(triangles, a, c, c + 1, a + 1);            // up
            Quad(triangles, c + 2, c, a, a + 2);            // -x
            Quad(triangles, a + 3, a + 1, c + 1, c + 3);    // +x
        }

        private static void AddDeckEnds(List<int> triangles, int b, int e)
        {
            Quad(triangles, b + 2, b, b + 1, b + 3);            // uphill (-z)
            Quad(triangles, e + 3, e + 1, e, e + 2);            // downhill (+z)
        }

        private static readonly List<float> s_z = new List<float>(), s_y = new List<float>();

        // The two slopes, their ridge across the street, and the gable ends
        private static void AddShopRoof(in TownItem shop, double originX, double originZ, Func<double, double, float> ground,
            List<Vector3> vertices, List<int> triangles)
        {
            TownArt.RoofShape roof = TownArt.ShopRoof(shop);
            float floor = TownArt.ShopFloor(shop, ground, out _);
            float x = (float)(shop.X - originX), z = (float)(shop.Z - originZ);
            float hx = roof.HalfAcross, hz = roof.HalfAlong, eave = floor + roof.Eave, ridge = floor + roof.Ridge;

            int b = vertices.Count;
            vertices.Add(new Vector3(x - hx, eave, z - hz));     // 0, 1: the uphill eaves
            vertices.Add(new Vector3(x + hx, eave, z - hz));
            vertices.Add(new Vector3(x - hx, ridge, z));         // 2, 3: the ridge
            vertices.Add(new Vector3(x + hx, ridge, z));
            vertices.Add(new Vector3(x - hx, eave, z + hz));     // 4, 5: the downhill eaves
            vertices.Add(new Vector3(x + hx, eave, z + hz));
            Quad(triangles, b + 0, b + 2, b + 3, b + 1);
            Quad(triangles, b + 2, b + 4, b + 5, b + 3);
            triangles.Add(b + 4); triangles.Add(b + 2); triangles.Add(b + 0);    // -x
            triangles.Add(b + 1); triangles.Add(b + 3); triangles.Add(b + 5);    // +x
        }

        // The deck and its side, and the roof with its underside (a head meets it, rather than the inside)
        private static void AddBandstand(in TownItem stand, double originX, double originZ, Func<double, double, float> ground,
            List<Vector3> vertices, List<int> triangles)
        {
            var foot = new Vector3((float)(stand.X - originX), ground(stand.X, stand.Z), (float)(stand.Z - originZ));
            Vector3 deck = foot + Vector3.up * TownArt.StandDeck, eaves = foot + Vector3.up * TownArt.StandEaves;
            Quaternion fall = Quaternion.Euler(TownArt.DeckFall, 0f, 0f);
            AddOctagon(deck, deck + fall * Vector3.down * TownArt.StandDepth, fall, TownArt.StandRadius, TownArt.StandRadius, true, false, vertices, triangles);
            AddOctagon(foot + Vector3.up * TownArt.StandRidge, eaves, Quaternion.identity, TownArt.StandTopRadius, TownArt.StandRoofRadius, true, true, vertices, triangles);
        }

        // An eight-sided drum or cone from a top ring to a bottom ring, with the caps asked for
        private static void AddOctagon(Vector3 top, Vector3 bottom, Quaternion turn, float topRadius, float bottomRadius, bool capTop, bool capBottom,
            List<Vector3> vertices, List<int> triangles)
        {
            const int Sides = 8;
            int b = vertices.Count;
            for (int i = 0; i < Sides; i++)
            {
                float a = i * Mathf.PI * 2f / Sides;
                Vector3 way = turn * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(top + way * topRadius);
                vertices.Add(bottom + way * bottomRadius);
            }
            for (int i = 0; i < Sides; i++)
            {
                int j = (i + 1) % Sides;
                Quad(triangles, b + 2 * i, b + 2 * j, b + 2 * j + 1, b + 2 * i + 1);
                if (i < 1 || i + 1 >= Sides) continue;
                if (capTop) { triangles.Add(b); triangles.Add(b + 2 * j); triangles.Add(b + 2 * i); }
                if (capBottom) { triangles.Add(b + 1); triangles.Add(b + 2 * i + 1); triangles.Add(b + 2 * j + 1); }
            }
        }

        private static void AddDrift(in TownArt.DriftShape d, float flare, List<Vector3> vertices, List<int> triangles)
        {
            int b = vertices.Count;
            vertices.Add(V(d.EntryLeft));                                                       // 0
            vertices.Add(V(d.EntryRight));                                                      // 1
            vertices.Add(V(d.LipRight));                                                        // 2
            vertices.Add(V(d.LipLeft));                                                         // 3
            vertices.Add(new Vector3(d.LipLeft.X - flare, d.LipFoot, d.LipLeft.Z));    // 4: the left foot
            vertices.Add(new Vector3(d.LipRight.X + flare, d.LipFoot, d.LipRight.Z));  // 5: the right foot

            Quad(triangles, b + 0, b + 3, b + 2, b + 1);    // the deck, up
            triangles.Add(b + 0); triangles.Add(b + 4); triangles.Add(b + 3);    // the left side
            triangles.Add(b + 1); triangles.Add(b + 2); triangles.Add(b + 5);    // the right side
            Quad(triangles, b + 4, b + 5, b + 2, b + 3);    // the lip face, toward the car
        }

        private static void Quad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
        }

        #endregion

        #region Glow

        // Each glowing town material and the emission it was made with
        private static readonly Dictionary<Material, Color> _glow = new Dictionary<Material, Color>();
        private static readonly List<Material> _glowGone = new List<Material>();
        private static float _glowLevel = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _glow.Clear();
            _glowGone.Clear();
            _glowLevel = 1f;
        }

        /// <summary>The level SetGlow was last given.</summary>
        public static float GlowLevel => _glowLevel;

        /// <summary>
        /// Makes every glowing part of model (the town's windows and bulbs, a car's lights, a plow's
        /// beacons) dim with SetGlow: their shared materials (ArtMeshFactory.GetMaterial with this
        /// template), which only the town's art uses, go on the list at their own emission.
        /// </summary>
        public static void RegisterGlow(ArtModel model, Material template)
        {
            if (model == null) return;
            for (int i = 0; i < model.Parts.Count; i++)
            {
                ArtPart part = model.Parts[i];
                // (the takeoffs' lime is the whole mountain's, and glows as much by day)
                if (part.Emission.IsBlack || part.Spray != SprayKind.None || part.Vertices.Count == 0 || part.Name == GroundScatter.SnowPart) continue;

                Material material = ArtMeshFactory.GetMaterial(part, template);
                if (material == null || _glow.ContainsKey(material)) continue;

                var base_ = new Color(part.Emission.R, part.Emission.G, part.Emission.B);
                _glow[material] = base_;
                ProceduralRig.SetEmission(material, base_ * _glowLevel);
            }
        }

        /// <summary>The same for a material of its own, whose emission is this at full glow.</summary>
        public static void RegisterGlow(Material material, Color emission)
        {
            if (material == null) return;
            _glow[material] = emission;
            ProceduralRig.SetEmission(material, emission * _glowLevel);
        }

        /// <summary>Sets the town's glow (0.25 by day to 1 at night, TownArt.GlowAt): each registered material at its own emission times glow.</summary>
        public static void SetGlow(float glow)
        {
            glow = Mathf.Clamp(glow, 0f, 1f);
            if (Mathf.Approximately(glow, _glowLevel)) return;
            _glowLevel = glow;

            foreach (KeyValuePair<Material, Color> entry in _glow)
            {
                if (entry.Key == null)
                {
                    _glowGone.Add(entry.Key);
                    continue;
                }
                ProceduralRig.SetEmission(entry.Key, entry.Value * glow);
            }

            for (int i = 0; i < _glowGone.Count; i++) _glow.Remove(_glowGone[i]);
            _glowGone.Clear();
        }

        #endregion
    }
}
