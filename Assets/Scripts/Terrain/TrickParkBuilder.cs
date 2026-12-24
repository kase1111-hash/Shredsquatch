using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Props;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The trick park's solids and ridden surfaces for one chunk (TrickParkLayout's items), in the
    /// shapes its art has (TrickParkShapes). BuildChunkSolids makes the chunk's holders and their
    /// meshes; AddPending then adds the rest a few pieces at a time, on frames that built no chunk:
    /// - "ParkKickers" (untagged, Ground layer): one mesh collider for every kicker.
    /// - "ParkBanks" (untagged, Ground layer, SignedDeck: up them costs speed and down them pays it):
    ///   one mesh collider for the faces of every wallride and spine.
    /// - "ParkBankBacks" (Rock, Obstacles layer, LodgeWall): the wallrides' upright backs.
    /// - "ParkFenceLeft" and "ParkFenceRight" (Rock, Obstacles, LodgeWall), each turned as its fence
    ///   runs: a box a panel, in one line, higher than a rider can hop.
    /// - a convex "ParkPad" (Rock, Obstacles, LodgeWall) before every post in a rider's way.
    /// - a takeoff zone to each kicker, along the top of each bank and along the half pipe's lips.
    /// - a GrindSurface with its slabs to each box, a grind line to each rail (GrindLineBuilder).
    /// - the snow cat: a box's deck and ramps with a Rock "ParkCatSide" down each side of it.
    /// - "ParkStumps" (Rock, Obstacles layer, no LodgeWall: riding into a stump is riding into a tree's
    ///   foot): a box to each stump and snag behind the fences.
    /// - a "ParkBonk" to each padded barrel (BonkBarrel): a trigger, solid for nobody.
    /// Lamps, flags and signs overhead have no collider: the lamps stand behind the fences. Nothing is
    /// ever tagged Tree or Rail. Every position is chunk-local.
    /// </summary>
    public static class TrickParkBuilder
    {
        public const string KickersName = "ParkKickers";
        public const string BanksName = "ParkBanks";
        public const string BacksName = "ParkBankBacks";
        public const string FenceLeftName = "ParkFenceLeft";
        public const string FenceRightName = "ParkFenceRight";
        public const string PadName = "ParkPad";
        public const string ZoneName = "ParkTakeoff";
        public const string PipeZoneName = "ParkPipeZone";
        public const string BoxName = "ParkSlideBox";
        public const string RailName = "ParkSlideRail";
        public const string CatName = "ParkSnowCat";
        public const string CatSideName = "ParkCatSide";
        public const string StumpsName = "ParkStumps";
        public const string BonkName = "ParkBonk";

        /// <summary>A fence's solid reaches this high over its snow (a full jump off the snow rises 3 m) and is this thick (m).</summary>
        public const float FenceHeight = 4.6f, FenceThickness = (float)TrickParkLayout.FenceThickness;
        /// <summary>How far a solid reaches down under the snow (m).</summary>
        public const float Footing = 1f;
        /// <summary>Riders come at a bank's top along it as much as across it: the most a board may point away from it (degrees).</summary>
        public const float BankEntryAngle = 85f;
        /// <summary>Most points one slide of a park rail pays before multipliers.</summary>
        public const int RailCap = 1500;

        private static Mesh _padMesh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _padMesh = null;
        }

        /// <summary>One chunk's solids on their way: the holders, their meshes, and what is still to add.</summary>
        public sealed class ParkSolids
        {
            /// <summary>The collider meshes made for this chunk alone; the caller destroys them with it.</summary>
            public readonly List<Mesh> Meshes = new List<Mesh>();
            internal Transform Parent;
            internal IReadOnlyList<TrickParkItem> Items;
            internal Func<double, double, float> Ground;
            internal double OriginX, OriginZ;
            internal ParkMaterials Materials;
            internal Material Plain;
            internal GameObject FenceLeft, FenceRight, Stumps;
            internal readonly List<Piece> Work = new List<Piece>();
            internal int Next;

            /// <summary>True once every piece has been added.</summary>
            public bool Done => Next >= Work.Count;

            /// <summary>Pieces still to add.</summary>
            public int Remaining => Work.Count - Next;
        }

        /// <summary>One piece of AddPending's work: an item, and which part of it.</summary>
        internal struct Piece
        {
            public int Item;
            public int Part;
        }

        /// <summary>
        /// The chunk's holders under parent (a TerrainChunk adopts them) with their mesh colliders, and
        /// the list of the rest for AddPending. items are the chunk's own (TrickParkLayout.ItemsInRect)
        /// and must not change until it is Done; ground gives the snow's height (chunk-local) at a course x
        /// and z. originX and originZ are the chunk's centre (course m); plain is a lit material the barrels'
        /// own are made from.
        /// </summary>
        public static ParkSolids BuildChunkSolids(Transform parent, IReadOnlyList<TrickParkItem> items, double originX, double originZ,
            Func<double, double, float> ground, ParkMaterials materials, Material plain = null)
        {
            var solids = new ParkSolids
            {
                Parent = parent,
                Items = items,
                Ground = ground,
                OriginX = originX,
                OriginZ = originZ,
                Materials = materials,
                Plain = plain
            };

            try
            {
                var kickers = new List<Vec3>();
                var banks = new List<Vec3>();
                var backs = new List<Vec3>();
                for (int i = 0; i < items.Count; i++)
                {
                    TrickParkItem item = items[i];
                    if (item.Kind == TrickParkItemKind.Kicker)
                    {
                        TrickParkShapes.KickerSolid(TrickParkShapes.Kicker(item, originX, originZ, ground), kickers);
                    }
                    else if (item.Kind == TrickParkItemKind.Wallride)
                    {
                        Vec3[][] bank = TrickParkShapes.Bank(item, item.Side, originX, originZ, ground);
                        TrickParkShapes.BankDeck(bank, item.Side, banks);
                        TrickParkShapes.BankBack(item, bank, originX, originZ, ground, backs);
                    }
                    else if (item.Kind == TrickParkItemKind.Spine)
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            TrickParkShapes.BankDeck(TrickParkShapes.Bank(item, side, originX, originZ, ground), side, banks);
                        }
                    }

                    int parts = TrickParkShapes.Parts(item);
                    for (int p = 0; p < parts; p++) solids.Work.Add(new Piece { Item = i, Part = p });
                }

                AddMesh(solids, KickersName, kickers, false);
                GameObject deck = AddMesh(solids, BanksName, banks, false);
                if (deck != null) deck.AddComponent<SignedDeck>();
                AddMesh(solids, BacksName, backs, true);
            }
            catch
            {
                for (int i = 0; i < solids.Meshes.Count; i++)
                {
                    if (solids.Meshes[i] != null) UnityEngine.Object.Destroy(solids.Meshes[i]);
                }
                throw;
            }
            return solids;
        }

        /// <summary>
        /// Adds up to budget of the chunk's pieces (a fence panel's box, a pad, a takeoff zone, a box, a
        /// rail, a stump or a barrel); returns how many it added. Nothing once Done or when the chunk is gone.
        /// </summary>
        public static int AddPending(ParkSolids solids, int budget)
        {
            if (solids == null || solids.Parent == null) return 0;

            int added = 0;
            while (added < budget && solids.Next < solids.Work.Count)
            {
                Piece piece = solids.Work[solids.Next++];
                AddPiece(solids, solids.Items[piece.Item], piece.Part);
                added++;
            }
            return added;
        }

        private static void Adopt(Transform parent, GameObject go, Vector3 at, Quaternion turn)
        {
            TerrainChunk chunk = parent != null ? parent.GetComponent<TerrainChunk>() : null;
            if (chunk != null)
            {
                chunk.AdoptObject(go, at, turn);
                return;
            }
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
        }

        // A holder with one mesh collider, solid to crash into or snow to ride; null when there is nothing to hold
        private static GameObject AddMesh(ParkSolids s, string name, List<Vec3> triangles, bool wall)
        {
            if (triangles.Count == 0) return null;

            Mesh mesh = ColliderMesh(name, triangles);
            s.Meshes.Add(mesh);

            var go = new GameObject(name);
            Adopt(s.Parent, go, Vector3.zero, Quaternion.identity);
            if (wall) MakeWall(go);
            else go.layer = ParkFeatureBuilder.GroundLayer;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static void MakeWall(GameObject go)
        {
            go.layer = StructureBuilder.ObstaclesLayer;
            go.tag = "Rock";
            go.AddComponent<LodgeWall>();
        }

        // Corners that meet are one vertex: a rider crossing a seam between two faces must not feel it
        private static Mesh ColliderMesh(string name, List<Vec3> triangles)
        {
            var index = new Dictionary<Vector3, int>(triangles.Count);
            var vertices = new List<Vector3>();
            var order = new List<int>(triangles.Count);
            for (int i = 0; i < triangles.Count; i++)
            {
                var v = new Vector3(triangles[i].X, triangles[i].Y, triangles[i].Z);
                if (!index.TryGetValue(v, out int at))
                {
                    at = vertices.Count;
                    index[v] = at;
                    vertices.Add(v);
                }
                order.Add(at);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(order, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddPiece(ParkSolids s, in TrickParkItem item, int part)
        {
            switch (item.Kind)
            {
                case TrickParkItemKind.Fence: AddFence(s, item); break;
                case TrickParkItemKind.Arch:
                case TrickParkItemKind.Gate:
                case TrickParkItemKind.Arrows: AddPad(s, item, part); break;
                case TrickParkItemKind.Kicker: AddKickerZone(s, item); break;
                case TrickParkItemKind.Box:
                case TrickParkItemKind.SnowCat: AddBox(s, item); break;
                case TrickParkItemKind.Stump: AddStump(s, item); break;
                case TrickParkItemKind.Bonk: AddBonk(s, item); break;
                case TrickParkItemKind.Rail: AddRail(s, item); break;
                case TrickParkItemKind.PipeLip: AddPipeZone(s, item); break;
                case TrickParkItemKind.Wallride: AddBankZone(s, item, item.Side, part); break;
                case TrickParkItemKind.Spine:
                    int zones = TrickParkShapes.BankZones(item);
                    AddBankZone(s, item, part < zones ? -1 : 1, part % zones);
                    break;
            }
        }

        // One panel's box on its fence's holder: the holder is turned as the fence runs, so every box of
        // it lies along the holder's own z with its face in one plane
        private static void AddFence(ParkSolids s, in TrickParkItem item)
        {
            GameObject holder = item.Side < 0 ? s.FenceLeft : s.FenceRight;
            if (holder == null)
            {
                holder = new GameObject(item.Side < 0 ? FenceLeftName : FenceRightName);
                Adopt(s.Parent, holder, Vector3.zero, Quaternion.Euler(0f, (float)item.Yaw, 0f));
                MakeWall(holder);
                if (item.Side < 0) s.FenceLeft = holder;
                else s.FenceRight = holder;
            }

            double half = item.Length * 0.5, lean = item.Side * TrickParkLayout.FenceSlope * half;
            float above = s.Ground(item.X + lean, item.Z - half), below = s.Ground(item.X - lean, item.Z + half);
            float top = Mathf.Max(above, below) + FenceHeight, bottom = Mathf.Min(above, below) - Footing;
            var middle = new Vector3((float)(item.X - s.OriginX), (top + bottom) * 0.5f, (float)(item.Z - s.OriginZ));

            float run = (float)(item.Length * Math.Sqrt(1 + TrickParkLayout.FenceSlope * TrickParkLayout.FenceSlope));
            BoxCollider box = holder.AddComponent<BoxCollider>();
            box.center = Quaternion.Inverse(holder.transform.localRotation) * middle + new Vector3(item.Side * FenceThickness * 0.5f, 0f, 0f);
            box.size = new Vector3(FenceThickness, top - bottom, run + 0.05f);
        }

        private static void AddPad(ParkSolids s, in TrickParkItem item, int part)
        {
            var x = new double[2];
            var z = new double[2];
            if (part >= TrickParkShapes.Pads(item, x, z)) return;

            var pad = new GameObject(PadName);
            Adopt(s.Parent, pad, new Vector3((float)(x[part] - s.OriginX), s.Ground(x[part], z[part]), (float)(z[part] - s.OriginZ)), Quaternion.identity);
            MakeWall(pad);
            MeshCollider wedge = pad.AddComponent<MeshCollider>();
            wedge.convex = true;
            wedge.sharedMesh = PadMesh();
        }

        // The pad's solid, one for every post: a wedge with its point uphill and a square tail, its foot on the post's snow
        private static Mesh PadMesh()
        {
            if (_padMesh != null) return _padMesh;

            float half = (float)TrickParkShapes.PadHalf, reach = (float)TrickParkShapes.PadReach, back = (float)TrickParkShapes.PadBack;
            float low = -Footing, high = (float)TrickParkShapes.PadSolidHeight;
            var vertices = new Vector3[10];
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? low : high;
                vertices[5 * i] = new Vector3(0f, y, -reach);
                vertices[5 * i + 1] = new Vector3(half, y, 0f);
                vertices[5 * i + 2] = new Vector3(half, y, back);
                vertices[5 * i + 3] = new Vector3(-half, y, back);
                vertices[5 * i + 4] = new Vector3(-half, y, 0f);
            }
            var triangles = new List<int>();
            for (int i = 0; i < 5; i++)
            {
                int j = (i + 1) % 5;
                triangles.Add(i); triangles.Add(i + 5); triangles.Add(j + 5);
                triangles.Add(i); triangles.Add(j + 5); triangles.Add(j);
            }
            for (int i = 1; i + 1 < 5; i++)
            {
                triangles.Add(5); triangles.Add(5 + i + 1); triangles.Add(5 + i);
                triangles.Add(0); triangles.Add(i); triangles.Add(i + 1);
            }

            _padMesh = new Mesh { name = "ParkPad", vertices = vertices };
            _padMesh.SetTriangles(triangles, 0);
            _padMesh.RecalculateBounds();
            return _padMesh;
        }

        /// <summary>The jump a kicker of a size gives (its height and speed come with the ramp's type).</summary>
        public static JumpController.RampType RampOf(int size)
        {
            return size == 0 ? JumpController.RampType.SmallBump
                : size == 1 ? JumpController.RampType.MediumRamp
                : JumpController.RampType.LargeKicker;
        }

        private static void AddKickerZone(ParkSolids s, in TrickParkItem item)
        {
            TrickParkShapes.Cut[] cuts = TrickParkShapes.Kicker(item, s.OriginX, s.OriginZ, s.Ground);
            TrickParkShapes.Cut lip = cuts[cuts.Length - 1];
            var zone = new GameObject(ZoneName);
            Adopt(s.Parent, zone, (V(lip.Left) + V(lip.Right)) * 0.5f, Quaternion.identity);

            ParkFeatureBuilder.AddTakeoffZone(zone.transform, new TakeoffSpec
            {
                Ramp = RampOf(item.Size),
                Lip = Vector3.zero,
                Yaw = (float)item.Yaw,
                DeckAngle = (float)TrickParkShapes.LipAngle(item.Size),
                DeckLength = (float)TrickParkShapes.DeckLength(item.Size),
                Width = (float)TrickParkShapes.KickerWidth(item.Size),
                BandLength = TrickParkArt.BandLength(item.Size),
                NoStripe = true,
                NoBand = true
            }, s.Materials);
        }

        // One length of the takeoff along a bank's top edge, facing over it: side is the way the bank rises
        private static void AddBankZone(ParkSolids s, in TrickParkItem item, int side, int part)
        {
            int zones = TrickParkShapes.BankZones(item);
            double from = TrickParkShapes.BankFrom, length = (TrickParkShapes.BankTo(item) - from) / zones;
            double z = item.Z + from + (part + 0.5) * length;
            double foot = item.Kind == TrickParkItemKind.Spine ? item.X - side * TrickParkLayout.BankWidth : item.X;
            double x = foot + side * TrickParkLayout.BankWidth;
            float height = (float)(TrickParkLayout.BankHeight * TrickParkShapes.BankShare(item, z - item.Z));

            var zone = new GameObject(ZoneName);
            Adopt(s.Parent, zone, new Vector3((float)(x - s.OriginX), s.Ground(x, z) + height, (float)(z - s.OriginZ)), Quaternion.identity);
            ParkFeatureBuilder.AddTakeoffZone(zone.transform, new TakeoffSpec
            {
                Ramp = JumpController.RampType.HalfpipeLip,
                Lip = Vector3.zero,
                Yaw = side * 90f,
                DeckAngle = (float)TrickParkShapes.BankAngle,
                DeckLength = (float)(TrickParkLayout.BankHeight / Math.Sin(TrickParkShapes.BankAngle * Math.PI / 180)),
                Width = (float)length,
                MaxEntryAngle = BankEntryAngle,
                RunUp = 1.5f,
                NoStripe = true,
                NoBand = true
            }, s.Materials);
        }

        // One length of a lip of the half pipe, as ParkFeatureBuilder gives the mountain's chutes
        private static void AddPipeZone(ParkSolids s, in TrickParkItem item)
        {
            var zone = new GameObject(PipeZoneName);
            Adopt(s.Parent, zone, new Vector3((float)(item.X - s.OriginX), s.Ground(item.X, item.Z), (float)(item.Z - s.OriginZ)),
                Quaternion.Euler((float)(Math.Atan(CourseMap.TrickParkGrade) * 180 / Math.PI), 0f, 0f));
            ParkFeatureBuilder.ConfigureZone(zone, JumpController.RampType.HalfpipeLip, false, 90f,
                new Vector3(0f, 0.5f, 0f), new Vector3(12f, 7f, (float)item.Length));
        }

        // By TrickParkShapes' box shapes: what each grinds as, and what the HUD calls it (null: the type's own name)
        private static readonly RailType[] BoxTypes =
        {
            RailType.FunBox, RailType.FlatBox, RailType.DownBox, RailType.FunBox, RailType.FlatBox, RailType.FlatBox
        };
        private static readonly string[] BoxNames = { null, null, null, "Wedding Cake", "Long Box", "Snow Cat" };

        // A slide box: its surface on the root, a deck and two wings to each piece of its profile. The snow cat is one
        // with its own upright sides where it stands between its ramps
        private static void AddBox(ParkSolids s, in TrickParkItem item)
        {
            TrickParkShapes.BoxSeat(item, s.OriginX, s.OriginZ, s.Ground, out Vec3 at, out float pitch);
            bool cat = item.Kind == TrickParkItemKind.SnowCat;
            var root = new GameObject(cat ? CatName : BoxName);
            root.layer = ParkFeatureBuilder.GroundLayer;
            Adopt(s.Parent, root, V(at), Quaternion.Euler(pitch, 0f, 0f));

            float half = (float)TrickParkShapes.BoxHalf(item.Size);
            GrindSurface surface = root.AddComponent<GrindSurface>();
            surface.Type = BoxTypes[item.Size];
            surface.DisplayName = BoxNames[item.Size];
            TrickParkShapes.BoxDeck(item.Size, out surface.DeckStartZ, out surface.DeckEndZ);
            surface.DeckHalfWidth = half;

            float wing = (float)TrickParkShapes.BoxWingAngle * Mathf.Deg2Rad;
            for (int i = 0; i < TrickParkShapes.BoxPieces(item.Size); i++)
            {
                TrickParkShapes.BoxPiece(item.Size, i, out float z0, out float y0, out float z1, out float y1);
                var start = new Vector3(0f, y0, z0);
                Vector3 along = new Vector3(0f, y1, z1) - start;
                float length = along.magnitude, top = Mathf.Max(y0, y1);

                AddSlab(root.transform, "Deck" + i, start + Vector3.left * half, along / length, length, Vector3.right, 2f * half, top + 0.5f);
                if (cat && i == TrickParkShapes.CatBody)
                {
                    for (int side = -1; side <= 1; side += 2) AddCatSide(root.transform, side * half, z0, z1, top);
                    continue;
                }
                for (int side = 1; side >= -1; side -= 2)
                {
                    // Sized so that its outer edge ends under the snow
                    var down = new Vector3(side * Mathf.Cos(wing), -Mathf.Sin(wing), 0f);
                    Vector3 across = (down - Vector3.Dot(down, along / length) * (along / length)).normalized;
                    AddSlab(root.transform, (side > 0 ? "WingR" : "WingL") + i, start + Vector3.right * (side * half), along / length, length,
                        across, (top + 0.35f) / Mathf.Abs(across.y) + 0.1f, 0.3f);
                }
            }
        }

        // One side of the snow cat, a hair outside its deck's own edge and a hand under its top: nobody rides on it
        private static void AddCatSide(Transform root, float x, float z0, float z1, float top)
        {
            var go = new GameObject(CatSideName);
            go.transform.SetParent(root, false);
            MakeWall(go);
            const float thick = 0.4f, proud = 0.04f, below = 0.12f;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(thick, top - below + Footing, z1 - z0);
            box.center = new Vector3(x + Mathf.Sign(x) * (proud - thick * 0.5f), (top - below - Footing) * 0.5f, (z0 + z1) * 0.5f);
        }

        // A box inside the trunk's own round, on one holder a chunk: Rock without a LodgeWall, for a stump does not
        // lead a rider along it as a fence does
        private static void AddStump(ParkSolids s, in TrickParkItem item)
        {
            if (s.Stumps == null)
            {
                s.Stumps = new GameObject(StumpsName) { layer = StructureBuilder.ObstaclesLayer, tag = "Rock" };
                Adopt(s.Parent, s.Stumps, Vector3.zero, Quaternion.identity);
            }
            float width = (float)item.Half * 1.8f, tall = (float)item.Height;
            BoxCollider box = s.Stumps.AddComponent<BoxCollider>();
            box.size = new Vector3(width, tall + Footing, width);
            box.center = new Vector3((float)(item.X - s.OriginX), s.Ground(item.X, item.Z) + (tall - Footing) * 0.5f, (float)(item.Z - s.OriginZ));
        }

        private static void AddBonk(ParkSolids s, in TrickParkItem item)
        {
            GameObject bonk = BonkBarrel.Build(BonkName, s.Plain);
            Adopt(s.Parent, bonk, new Vector3((float)(item.X - s.OriginX), s.Ground(item.X, item.Z), (float)(item.Z - s.OriginZ)), Quaternion.identity);
        }

        // A box collider whose top face starts at corner and runs along one way and across the other (unit, square to each other)
        private static void AddSlab(Transform parent, string name, Vector3 corner, Vector3 along, float alongLength, Vector3 across, float acrossLength, float thickness)
        {
            Vector3 normal = Vector3.Cross(along, across);
            if (normal.y < 0f) normal = -normal;

            var go = new GameObject(name);
            go.layer = ParkFeatureBuilder.GroundLayer;
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.LookRotation(along, normal);
            go.transform.localPosition = corner + along * (alongLength * 0.5f) + across * (acrossLength * 0.5f) - normal * (thickness * 0.5f);
            go.AddComponent<BoxCollider>().size = new Vector3(acrossLength, thickness, alongLength);
        }

        private static void AddRail(ParkSolids s, in TrickParkItem item)
        {
            Vec3[] line = TrickParkShapes.Rail(item, s.OriginX, s.OriginZ, s.Ground);
            var points = new Vector3[line.Length];
            for (int i = 0; i < points.Length; i++) points[i] = V(line[i]);

            // Solid from the side where it stands on its legs, by the snow every two metres or so
            var sides = new List<Vector3>();
            var snow = new List<float>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                int steps = Mathf.Max(1, Mathf.RoundToInt((points[i + 1].z - points[i].z) / (float)TrickParkShapes.SideStep));
                for (int k = i == 0 ? 0 : 1; k <= steps; k++)
                {
                    Vector3 p = Vector3.Lerp(points[i], points[i + 1], (float)k / steps);
                    sides.Add(p);
                    snow.Add(s.Ground(item.X, p.z + s.OriginZ));
                }
            }
            GrindLineBuilder.Build(s.Parent, new GrindLineSpec
            {
                Kind = RailType.PipeRail,
                Points = points,
                SidePoints = sides.ToArray(),
                Snow = snow.ToArray(),
                SideMaterial = FenceMaterial.Metal,
                PointsCap = RailCap,
                Name = RailName,
                DisplayName = "Park Rail"
            });
        }

        private static Vector3 V(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
