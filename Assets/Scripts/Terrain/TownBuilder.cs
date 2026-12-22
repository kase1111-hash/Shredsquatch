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
    /// its lit windows, bulbs and headlights. BuildChunkSolids makes the chunk's two holders and
    /// plans the rest; AddPending then adds it a few colliders at a time, on frames that built no
    /// chunk:
    /// - "TownRock" (tagged Rock, Obstacles layer, level): a box a shop from below its plinth to its
    ///   eaves, the arch posts, the welcome boards and the plaza tree. Riding into one crashes.
    /// - "TownGround" (untagged, Ground layer, level): one mesh collider for every parked car's
    ///   roof slab and every ramp car's drift, so a landing on a car or a ride up its drift is snow.
    /// - A pitched "ParkedCar" body per car (Rock, Obstacles), 0.05 m inside its roof slab and under it.
    /// - A pitched "Terrace" box per terrace (Ground), its wall and its deck.
    /// - A grind line per bench row and per ledge (GrindLineBuilder: Bench, Ledge). The ledges of a
    ///   block's long ledge share a line group, so a ride along them is one grind of a long line.
    /// - A "CarZone" per ramp car, on its lip, with the car drift's takeoff zone (the lip stripe
    ///   and the lime band are drawn in the town's own art).
    /// Lamps, benches' legs, garden sets, snowmen, bulbs and the bandstand have no collider.
    /// Nothing is ever tagged Tree. Every position is chunk-local.
    /// </summary>
    public static class TownBuilder
    {
        public const string RockName = "TownRock";
        public const string GroundName = "TownGround";
        public const string CarName = "ParkedCar";
        public const string TerraceName = "Terrace";
        public const string ZoneName = "CarZone";
        public const string BenchName = "TownBench";
        public const string LedgeName = "TownLedge";

        /// <summary>A bench row's and a ledge's grind deck half width (m) and their points caps.</summary>
        public const float BenchHalfWidth = 0.45f, LedgeHalfWidth = 0.25f;
        public const int BenchCap = 1000, LedgeCap = 1500;

        /// <summary>A car body's box stays this far inside its roof slab's outline and under it (m).</summary>
        public const float BodyInset = 0.05f;
        /// <summary>The roof slab's top over the car's roof (its snow cap, m) and its thickness.</summary>
        public const float RoofSnow = 0.08f, RoofThickness = 0.2f;
        /// <summary>How far a box reaches down under the snow it stands on (m).</summary>
        public const float Footing = 0.3f;

        /// <summary>One chunk's solids on their way: the holders, the drift mesh, and what is still to add.</summary>
        public sealed class TownSolids
        {
            public GameObject Rock;
            public GameObject Ground;
            /// <summary>The roof slabs' and drifts' collider mesh (null when the chunk has no car); the caller destroys it with the chunk.</summary>
            public Mesh GroundMesh;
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
        /// The chunk's holders under parent (a TerrainChunk adopts them), the roof and drift mesh on
        /// TownGround, and the list of the rest for AddPending. items are the chunk's own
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
                Adopt(parent, solids.Rock);

                solids.Ground = new GameObject(GroundName);
                solids.Ground.layer = ParkFeatureBuilder.GroundLayer;
                Adopt(parent, solids.Ground);

                solids.GroundMesh = BuildGroundMesh(items, originX, originZ, ground);
                if (solids.GroundMesh != null) solids.Ground.AddComponent<MeshCollider>().sharedMesh = solids.GroundMesh;

                for (int i = 0; i < items.Count; i++)
                {
                    int count = CollidersOf(items[i]);
                    for (int c = 0; c < count; c++) solids.Work.Add(i);
                }
            }
            catch
            {
                if (solids.GroundMesh != null) UnityEngine.Object.Destroy(solids.GroundMesh);
                if (solids.Rock != null) UnityEngine.Object.Destroy(solids.Rock);
                if (solids.Ground != null) UnityEngine.Object.Destroy(solids.Ground);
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
                    return 0;
            }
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
                    // From below the plinth's lowest snow to the eaves (the gable is left to the art)
                    float floor = TownArt.ShopFloor(item, h, out float lowest);
                    float bottom = lowest - Footing, top = floor + TownArt.ShopEaves;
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
                    else AddCarZone(s, item);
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

        // A body box, pitched as the car is drawn, inside its roof slab and under it
        private static void AddCarBody(TownSolids s, in TownItem car, float lx, float lz)
        {
            CarSeat(car, s.GroundAt, out float hf, out float hr, out float pitch);
            int shape = TownArt.ParkedShape(car);
            float roof = CarArt.Roof[shape];

            var body = new GameObject(CarName);
            body.layer = StructureBuilder.ObstaclesLayer;
            body.tag = "Rock";
            body.transform.SetParent(s.Rock.transform, false);
            body.transform.localPosition = new Vector3(lx, (hf + hr) * 0.5f, lz);
            body.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            float bottom = -Footing, top = roof - BodyInset;
            AddBox(body, new Vector3(0f, (bottom + top) * 0.5f, 0f),
                new Vector3(CarArt.Width[shape] - 2f * BodyInset, top - bottom, CarArt.Length[shape] - 2f * BodyInset));
        }

        // A ramp car's takeoff zone on its drift's lip, facing downhill
        private static void AddCarZone(TownSolids s, in TownItem car)
        {
            TownArt.DriftShape d = TownArt.Drift(car, s.OriginX, s.OriginZ, s.GroundAt);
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
                Width = (float)TownLayout.DriftWidth,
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

        #region The roof slabs and the drifts

        /// <summary>
        /// Every car's roof slab (its outline at its snow cap, pitched as it is drawn) and every ramp
        /// car's drift (its deck, flared sides and lip face, as TownArt draws it) as one mesh in
        /// chunk space. Null when the chunk has no car.
        /// </summary>
        public static Mesh BuildGroundMesh(IReadOnlyList<TownItem> items, double originX, double originZ, Func<double, double, float> ground)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < items.Count; i++)
            {
                TownItem car = items[i];
                if (car.Kind != TownItemKind.ParkedCar && car.Kind != TownItemKind.ParkedVan) continue;

                AddRoofSlab(car, originX, originZ, ground, vertices, triangles);
                if (car.Ramp) AddDrift(TownArt.Drift(car, originX, originZ, ground), vertices, triangles);
            }

            if (triangles.Count == 0) return null;
            var mesh = new Mesh { name = "TownGround" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddRoofSlab(in TownItem car, double originX, double originZ, Func<double, double, float> ground,
            List<Vector3> vertices, List<int> triangles)
        {
            CarSeat(car, ground, out float hf, out float hr, out float pitch);
            int shape = TownArt.ParkedShape(car);
            Quaternion turn = Quaternion.Euler(pitch, 0f, 0f);
            var centre = new Vector3((float)(car.X - originX), (hf + hr) * 0.5f, (float)(car.Z - originZ));
            float hx = CarArt.Width[shape] * 0.5f, hz = CarArt.Length[shape] * 0.5f;
            float top = CarArt.Roof[shape] + RoofSnow, bottom = top - RoofThickness;

            // Eight corners: bottom then top, (-x,-z), (+x,-z), (+x,+z), (-x,+z)
            int b = vertices.Count;
            for (int layer = 0; layer < 2; layer++)
            {
                float y = layer == 0 ? bottom : top;
                vertices.Add(centre + turn * new Vector3(-hx, y, -hz));
                vertices.Add(centre + turn * new Vector3(hx, y, -hz));
                vertices.Add(centre + turn * new Vector3(hx, y, hz));
                vertices.Add(centre + turn * new Vector3(-hx, y, hz));
            }

            // Clockwise seen from outside (Unity's front faces)
            Quad(triangles, b + 4, b + 7, b + 6, b + 5);    // top
            Quad(triangles, b + 0, b + 1, b + 2, b + 3);    // bottom
            Quad(triangles, b + 0, b + 4, b + 5, b + 1);    // rear (-z)
            Quad(triangles, b + 2, b + 6, b + 7, b + 3);    // front (+z)
            Quad(triangles, b + 1, b + 5, b + 6, b + 2);    // +x
            Quad(triangles, b + 3, b + 7, b + 4, b + 0);    // -x
        }

        private static void AddDrift(in TownArt.DriftShape d, List<Vector3> vertices, List<int> triangles)
        {
            int b = vertices.Count;
            vertices.Add(V(d.EntryLeft));                                                       // 0
            vertices.Add(V(d.EntryRight));                                                      // 1
            vertices.Add(V(d.LipRight));                                                        // 2
            vertices.Add(V(d.LipLeft));                                                         // 3
            vertices.Add(new Vector3(d.LipLeft.X - TownArt.DriftFlare, d.LipFoot, d.LipLeft.Z));    // 4: the left foot
            vertices.Add(new Vector3(d.LipRight.X + TownArt.DriftFlare, d.LipFoot, d.LipRight.Z));  // 5: the right foot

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
                if (part.Emission.IsBlack || part.Vertices.Count == 0 || part.Name == GroundScatter.SnowPart) continue;

                Material material = ArtMeshFactory.GetMaterial(part, template);
                if (material == null || _glow.ContainsKey(material)) continue;

                var base_ = new Color(part.Emission.R, part.Emission.G, part.Emission.B);
                _glow[material] = base_;
                ProceduralRig.SetEmission(material, base_ * _glowLevel);
            }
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
