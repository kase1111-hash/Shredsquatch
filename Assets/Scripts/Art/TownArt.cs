using System;
using System.Collections.Generic;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A town chunk's look (TownLayout's items) as two merged models in chunk space: "TownSolids"
    /// (the shops, terraces, parked cars, lamps, arches, boards, the traffic signals' posts, the plaza's tree and bandstand and most of
    /// what stands in the back alleys, which cast shadows) and "TownFlat" (the street's ruts and snowbanks, the painted crossings, the snow ramps up to the roofs, the car drifts with their lip
    /// stripes and lime takeoff bands, the benches, the garden sets, the string lights and the
    /// snowmen, the alleys' kickers, planks and flames, which do not). One renderer per part, so a chunk
    /// costs about two dozen draws. Items
    /// are drawn in priority tiers while the triangles stay under the budget: tier 0 always (the
    /// street and everything solid or ridden), then tier 1 in order (string lights and their
    /// garlands, the trim of the shop fronts, the shops' backs, the alleys' lights and lamps, garden sets, snowmen, shop signs) until the budget is spent. The Light look
    /// (Low quality and phones, which draw no shadows) is lighter shapes on a smaller budget with
    /// fewer colours, all in "TownSolids" ("TownFlat" is empty), about 15 draws a chunk. Every
    /// colour is the town's own, so the glow parts' shared materials can be dimmed by day
    /// (GlowAt) without touching any other art. No engine.
    /// </summary>
    public static partial class TownArt
    {
        /// <summary>
        /// The most triangles a chunk's extras (tier 1) may take it to, and in the Light look. A chunk at the
        /// town's end holds up to 83 shops and is at 27500 (17200) with what is always drawn alone, so this leaves
        /// room there for every shop's string lights and most of the trim. The town pays for it by being built
        /// only near the rider (TerrainGenerator.TownNear), and by adding no draw.
        /// </summary>
        public const int MaxTriangles = 40000;
        public const int LightMaxTriangles = 23000;
        public const float ShowDistance = 288f;
        /// <summary>
        /// The Light look's draw distance (m): no more than six chunks' art can be within it at once
        /// (a chunk's diagonal neighbours are 181 m off from its centre), about 90 draws, so the
        /// town with its traffic stays under 150 draws on Low.
        /// </summary>
        public const float LightShowDistance = 176f;

        public const string SolidsName = "TownSolids";
        /// <summary>The lime takeoff band's part, sprayed on (SprayPaint).</summary>
        public const string BandPart = "Band";

        /// <summary>The terrain's chunk size the drape is cut to unless BuildChunk is told otherwise (m).</summary>
        public const double DefaultChunkSize = 256;
        public const string FlatName = "TownFlat";

        /// <summary>How far the street's ruts and snowbanks sit over the ground (m).</summary>
        public const float DrapeLift = 0.08f;
        /// <summary>The street's drape is sampled this often along z (m).</summary>
        public const float DrapeStep = 8f;
        /// <summary>A parked car's drift lip stands this far over its roof (m): the takeoff clears the car.</summary>
        public const float DriftOverRoof = 0.07f;
        /// <summary>The drift's sides flare out this far at the foot of the lip (m).</summary>
        public const float DriftFlare = 0.6f;

        /// <summary>A shop's eaves over its floor (m): two storeys of 3.1 m on a 0.3 m plinth.</summary>
        public const float ShopEaves = 0.3f + 2f * ShopStorey;
        public const float ShopStorey = 3.1f;
        /// <summary>
        /// How far a shop's windows stand off its wall (m). The first town is 9 km from the origin,
        /// where the depth of two flat triangles is only good to about 0.1 m.
        /// </summary>
        public const float WindowGap = 0.18f;
        /// <summary>A roof ramp's lip stands this far over the shop's eaves (m).</summary>
        public const float RampOverEave = 0.05f;
        /// <summary>The arch's striped posts' height over the higher post's snow (m), under its beam.</summary>
        public const float ArchPostHeight = 6.0f;
        /// <summary>The welcome board's top over its snow (m).</summary>
        public const float BoardTop = 2.2f;
        /// <summary>The plaza tree's height to its star (m), and the width of the solid that stands for its trunk and low boughs.</summary>
        public const float TreeHeight = 13.7f, TreeSolidWidth = 4.0f;

        /// <summary>The generic words over the shop doors (PropArt's block font).</summary>
        public static readonly string[] ShopWords = { "COCOA", "SKIS", "BAKERY", "TOYS", "BOOTS", "CAFE", "GIFTS", "INN" };

        /// <summary>The words on the arch over each street and on the boards beside it.</summary>
        public const string ArchWord = "HOLLYPINE";
        public const string WelcomeWords = "WELCOME TO HOLLYPINE";

        // ---- The palette (every colour the town's own) ------------------------------------------
        public static readonly ArtColor[] Facades =
        {
            new ArtColor(0.62f, 0.12f, 0.14f),   // cranberry
            new ArtColor(0.10f, 0.36f, 0.22f),   // pine
            new ArtColor(0.86f, 0.66f, 0.18f),   // mustard
            new ArtColor(0.36f, 0.58f, 0.80f),   // sky
            new ArtColor(0.42f, 0.20f, 0.46f),   // plum
            new ArtColor(0.93f, 0.88f, 0.76f)    // cream
        };
        public static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1f);
        public static readonly ArtColor Trim = new ArtColor(0.975f, 0.955f, 0.905f);
        public static readonly ArtColor Timber = new ArtColor(0.435f, 0.275f, 0.165f);
        public static readonly ArtColor Stone = new ArtColor(0.555f, 0.535f, 0.515f);
        public static readonly ArtColor Window = new ArtColor(1f, 0.80f, 0.46f);
        public static readonly ArtColor WindowGlow = new ArtColor(1f, 0.64f, 0.28f);
        public static readonly ArtColor Accent = new ArtColor(0.805f, 0.095f, 0.115f);
        public static readonly ArtColor Evergreen = new ArtColor(0.085f, 0.305f, 0.165f);
        public static readonly ArtColor Ruts = new ArtColor(0.805f, 0.835f, 0.885f);
        public static readonly ArtColor Stripe = new ArtColor(1f, 0.355f, 0.055f);
        public static readonly ArtColor BulbRed = new ArtColor(1f, 0.15f, 0.12f);
        public static readonly ArtColor BulbGreen = new ArtColor(0.2f, 1f, 0.35f);
        public static readonly ArtColor BulbGold = new ArtColor(1f, 0.82f, 0.3f);
        public static readonly ArtColor Wood = new ArtColor(0.585f, 0.385f, 0.225f);
        /// <summary>The flames in the alleys' barrels (the Light look: the windows' own glow).</summary>
        public static readonly ArtColor Fire = new ArtColor(1f, 0.44f, 0.09f);
        public static readonly ArtColor FireGlow = new ArtColor(1f, 0.33f, 0.045f);

        /// <summary>The parts each model may have (GroundScatter.SnowPart is the terrain's own snow material).</summary>
        public static readonly string[] SolidParts =
        {
            "Paint0", "Paint1", "Paint2", "Paint3", "Paint4", "Paint5", "Trim", "Timber", "Stone",
            GroundScatter.SnowPart, "Windows", "Accent", "Glass", "Metal", "Evergreen"
        };
        public static readonly string[] FlatParts =
        {
            GroundScatter.SnowPart, "Ruts", "Stripe", "Band", "BulbRed", "BulbGreen", "BulbGold", "Wood", "Accent", "Fire"
        };

        /// <summary>What one chunk's build came to.</summary>
        public struct Stats
        {
            /// <summary>Both models' triangles.</summary>
            public int Triangles;
            /// <summary>The triangles of tier 0 alone.</summary>
            public int Tier0Triangles;
            /// <summary>Tier 1 items left out for the budget.</summary>
            public int LeftOut;
            /// <summary>Shops whose fronts got their trim.</summary>
            public int Trimmed;
        }

        /// <summary>
        /// One of the chunk's two models: shadows true gives "TownSolids", false "TownFlat". ground
        /// gives the snow's height (chunk-local m) at a world x and z, extrapolated past the
        /// chunk's edge; originX and originZ are the chunk's centre (world m). Both models are
        /// planned together so the tiers agree; BuildChunk returns the pair at once.
        /// </summary>
        public static ArtModel Build(int seed, IReadOnlyList<TownItem> items, double originX, double originZ,
            Func<double, double, float> ground, bool light, bool shadows, out Stats stats)
        {
            BuildChunk(seed, items, originX, originZ, ground, light, out ArtModel solids, out ArtModel flat, out stats);
            return shadows ? solids : flat;
        }

        /// <summary>
        /// Both of a chunk's models in one pass (see Build), with the street drape of every street
        /// whose centre line is in the chunk (chunkSize m square, centred on originX, originZ).
        /// </summary>
        public static void BuildChunk(int seed, IReadOnlyList<TownItem> items, double originX, double originZ,
            Func<double, double, float> ground, bool light, out ArtModel solids, out ArtModel flat, out Stats stats,
            double chunkSize = DefaultChunkSize)
        {
            var build = new ChunkBuild(seed, items, originX, originZ, ground, light, chunkSize);
            while (!build.Done) build.Step();
            solids = build.Solids;
            flat = build.Flat;
            stats = build.Stats;
        }

        /// <summary>Tier-0 items drawn in one step of a ChunkBuild.</summary>
        public const int ItemsPerStep = 40;

        /// <summary>Tier-1 pieces (string lights, garden sets, signs and the rest) drawn in one step of a ChunkBuild.</summary>
        public const int Tier1PerStep = 16;

        /// <summary>
        /// BuildChunk spread over several calls of Step, so a chunk's art never takes one frame:
        /// the street drape and the first ItemsPerStep items, the rest of tier 0 ItemsPerStep at a
        /// time, then tier 1 Tier1PerStep pieces at a time, the last step making the two models.
        /// The items must not change until it is Done.
        /// </summary>
        public sealed class ChunkBuild
        {
            private readonly int _seed;
            private readonly IReadOnlyList<TownItem> _items;
            private readonly int _budget;
            private readonly bool _light;
            private readonly Job _job;
            private int _next;
            private bool _draped, _tier0Done;
            private int _pass, _tier1Next;

            /// <summary>True once Solids, Flat and Stats are ready.</summary>
            public bool Done { get; private set; }
            /// <summary>The chunk's "TownSolids" and "TownFlat" models (null until Done).</summary>
            public ArtModel Solids { get; private set; }
            public ArtModel Flat { get; private set; }
            public Stats Stats;

            public ChunkBuild(int seed, IReadOnlyList<TownItem> items, double originX, double originZ,
                Func<double, double, float> ground, bool light, double chunkSize = DefaultChunkSize)
            {
                _seed = seed;
                _items = items;
                _light = light;
                _budget = light ? LightMaxTriangles : MaxTriangles;
                _job = new Job(items, originX, originZ, chunkSize * 0.5, ground, light);
            }

            /// <summary>Does the next piece of the build; nothing once Done.</summary>
            public void Step()
            {
                if (Done) return;
                if (!_draped)
                {
                    _job.Drape(_seed);
                    _draped = true;
                }

                // Tier 0: the streets and everything solid or ridden
                if (_next < _items.Count)
                {
                    int end = Math.Min(_items.Count, _next + ItemsPerStep);
                    for (; _next < end; _next++) _job.Tier0(_items[_next]);
                    return;
                }
                if (!_tier0Done)
                {
                    _tier0Done = true;
                    Stats.Tier0Triangles = _job.Triangles;
                }

                // Tier 1, kind by kind, while the budget lasts
                int drawn = 0;
                while (_pass < Tier1Order.Length)
                {
                    if (_tier1Next >= _items.Count)
                    {
                        _pass++;
                        _tier1Next = 0;
                        continue;
                    }
                    if (drawn >= Tier1PerStep) return;

                    TownItem item = _items[_tier1Next++];
                    if (!_job.WantsTier1(item, Tier1Order[_pass])) continue;
                    if (_job.Triangles >= _budget)
                    {
                        Stats.LeftOut++;
                        continue;
                    }
                    _job.Mark();
                    _job.Tier1(item, Tier1Order[_pass]);
                    drawn++;
                    if (_job.Triangles > _budget)
                    {
                        _job.Rollback();
                        Stats.LeftOut++;
                    }
                    else if (Tier1Order[_pass] == ShopTrim) Stats.Trimmed++;
                }

                Stats.Triangles = _job.Triangles;
                Solids = _job.Solids.Build();
                Flat = _light ? new ArtModel { Name = FlatName } : _job.Flat.Build();
                Done = true;
            }
        }

        // The tier-1 kinds in the order they are drawn; a shop has its string lights, its front's trim (TownArt.Trim), its back (what the alley sees of it) and its sign word
        private const int StringLights = 100, ShopSign = 101, ShopBack = 102, ShopTrim = 103;
        private static readonly int[] Tier1Order =
        {
            StringLights, ShopTrim, ShopBack, (int)TownItemKind.AlleyLights, (int)TownItemKind.BackLamp,
            (int)TownItemKind.GardenSet, (int)TownItemKind.Snowman, ShopSign
        };

        /// <summary>
        /// How brightly the town's windows, bulbs and lamps glow at a distance down the mountain
        /// (km): 0.25 by day, rising through the dusk into the night (1).
        /// </summary>
        public static float GlowAt(float km)
        {
            float night = SkyModel.Evaluate(km, true).Night;
            float dusk = (float)TerrainFeatures.Smooth(8.6, 9.8, DayCycle.DayKmAt(km));
            float glow = 0.25f + 0.75f * Math.Max(night, dusk);
            return Math.Max(0.25f, Math.Min(1f, glow));
        }

        /// <summary>
        /// Selects paint (0-5) on b; the Light look folds the six facades into three. The cranberry one is
        /// of brick, the others of painted boards.
        /// </summary>
        public static void PaintOf(ModelBuilder b, int paint, bool light)
        {
            paint = Math.Max(0, Math.Min(Facades.Length - 1, paint));
            if (light) paint = paint / 2 * 2;
            b.Paint("Paint" + paint, Facades[paint], 0.15f).Texture(paint == 0 ? ArtTexture.Brick : ArtTexture.Wood);
        }

        /// <summary>A parked car's drift (a kicker up to the roof, chunk-local): the deck's entry and lip corners and the lip's height.</summary>
        public struct DriftShape
        {
            public Vec3 EntryLeft, EntryRight, LipLeft, LipRight;
            /// <summary>The snow at the lip's foot (chunk-local height).</summary>
            public float LipFoot;
            /// <summary>The deck's slope length (m) and its rise angle (degrees).</summary>
            public float DeckLength, DeckAngle;
        }

        /// <summary>The drift behind a ramp car (TownItem.Ramp): DriftLength up to DriftOverRoof over its roof at its rear bumper.</summary>
        public static DriftShape Drift(in TownItem car, double originX, double originZ, Func<double, double, float> ground)
        {
            int shape = ParkedShape(car);
            double rear = car.Z - car.Length * 0.5;
            double entry = rear - TownLayout.DriftLength;
            float lx = (float)(car.X - originX);
            float half = (float)(TownLayout.DriftWidth * 0.5);
            float yEntry = ground(car.X, entry) + 0.02f;
            float foot = ground(car.X, rear);
            float yLip = foot + CarArt.Roof[shape] + DriftOverRoof;
            float zEntry = (float)(entry - originZ), zLip = (float)(rear - 0.02 - originZ);
            float rise = yLip - yEntry, run = zLip - zEntry;
            return new DriftShape
            {
                EntryLeft = new Vec3(lx - half, yEntry, zEntry),
                EntryRight = new Vec3(lx + half, yEntry, zEntry),
                LipLeft = new Vec3(lx - half, yLip, zLip),
                LipRight = new Vec3(lx + half, yLip, zLip),
                LipFoot = foot,
                DeckLength = (float)Math.Sqrt(rise * rise + run * run),
                DeckAngle = (float)(Math.Atan2(rise, run) * 180.0 / Math.PI)
            };
        }

        /// <summary>A parked car's body (CarArt's shapes): a van is shape 2, a car a hatch or a saloon by its paint.</summary>
        public static int ParkedShape(in TownItem car)
        {
            return car.Kind == TownItemKind.ParkedVan ? 2 : car.Variant % 2;
        }

        /// <summary>The lime band's length along a deck of this slope length (D's rule: a share, clamped).</summary>
        public static float BandLength(float deckLength)
        {
            return Math.Max(TakeoffRules.BandMin, Math.Min(TakeoffRules.BandMax, TakeoffRules.BandShare * deckLength));
        }

        /// <summary>The height (chunk-local) a shop's floor stands at: the highest snow under its footprint.</summary>
        public static float ShopFloor(in TownItem shop, Func<double, double, float> ground, out float lowest)
        {
            float highest = float.MinValue;
            lowest = float.MaxValue;
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    float h = ground(shop.X + ix * shop.Width * 0.5, shop.Z + iz * shop.Length * 0.5);
                    if (h > highest) highest = h;
                    if (h < lowest) lowest = h;
                }
            }
            return highest;
        }

        /// <summary>A shop's roof over its floor, along and across the street from its centre (m): the eaves, the ridge across the street, and how far each reaches.</summary>
        public struct RoofShape
        {
            public float Eave, Ridge, HalfAlong, HalfAcross;
        }

        /// <summary>The gable roof a shop is drawn with, which is the one that is ridden.</summary>
        public static RoofShape ShopRoof(in TownItem shop)
        {
            float len = (float)shop.Length;
            return new RoofShape
            {
                Eave = ShopEaves,
                Ridge = ShopEaves + Math.Min(4.5f, len * 0.3f),
                HalfAlong = len * 0.5f + (float)TownLayout.ShopEave,
                HalfAcross = (float)shop.Width * 0.5f + 0.4f
            };
        }

        /// <summary>The snow ramp up to a shop's eaves (chunk-local), as a car's drift: its entry flush with the snow, its lip RampOverEave over the roof's edge.</summary>
        public static DriftShape RoofRamp(in TownItem ramp, double originX, double originZ, Func<double, double, float> ground)
        {
            double lip = ramp.Z + ramp.Length * 0.5, entry = ramp.Z - ramp.Length * 0.5;
            var shop = new TownItem { X = ramp.X, Z = lip + TownLayout.ShopEave + ramp.ShopLength * 0.5, Length = ramp.ShopLength, Width = TownLayout.ShopOuter - TownLayout.TerraceOuter };
            float lx = (float)(ramp.X - originX), half = (float)(ramp.Width * 0.5);
            float yLip = ShopFloor(shop, ground, out _) + ShopEaves + RampOverEave;
            float foot = Math.Min(ground(ramp.X - half - TownLayout.RoofRampFlare, lip), ground(ramp.X + half + TownLayout.RoofRampFlare, lip));
            float zEntry = (float)(entry - originZ), zLip = (float)(lip - originZ);
            float yLeft = ground(ramp.X - half, entry) + 0.02f, yRight = ground(ramp.X + half, entry) + 0.02f;
            float rise = yLip - (yLeft + yRight) * 0.5f, run = zLip - zEntry;
            return new DriftShape
            {
                EntryLeft = new Vec3(lx - half, yLeft, zEntry),
                EntryRight = new Vec3(lx + half, yRight, zEntry),
                LipLeft = new Vec3(lx - half, yLip, zLip),
                LipRight = new Vec3(lx + half, yLip, zLip),
                LipFoot = foot,
                DeckLength = (float)Math.Sqrt(rise * rise + run * run),
                DeckAngle = (float)(Math.Atan2(rise, run) * 180.0 / Math.PI)
            };
        }

        /// <summary>The bandstand: its deck's and its roof's outlines (octagons), heights over the snow at its middle, and the deck's fall downhill (degrees), so that a board never comes to rest on it.</summary>
        public const float StandRadius = 4.3f, StandDeck = 0.8f, StandEaves = 3.8f, StandRidge = 5.6f, StandRoofRadius = 4.8f, StandTopRadius = 0.2f;
        public const float DeckFall = 3f;
        /// <summary>How far the bandstand's base reaches down from its deck (m): past the snow at its downhill side.</summary>
        public const float StandDepth = 2.2f;

        /// <summary>The terrace's deck top at its uphill and downhill ends (chunk-local), pitched with the street at its centre line.</summary>
        public static void TerraceTop(in TownItem terrace, Func<double, double, float> ground, out float top0, out float top1)
        {
            double z0 = terrace.Z - terrace.Length * 0.5, z1 = terrace.Z + terrace.Length * 0.5;
            double streetX = terrace.X - terrace.Side * (TownLayout.WallOuter + TownLayout.TerraceOuter) * 0.5;
            top0 = ground(streetX + terrace.Side * TownLayout.SidewalkOuter, z0) + (float)TownLayout.TerraceHeight;
            top1 = ground(streetX + terrace.Side * TownLayout.SidewalkOuter, z1) + (float)TownLayout.TerraceHeight;
        }

        /// <summary>A long item's end heights over the snow along its own line (benches, ledges).</summary>
        public static void LineEnds(in TownItem item, Func<double, double, float> ground, double over, out float y0, out float y1)
        {
            y0 = ground(item.X, item.Z - item.Length * 0.5) + (float)over;
            y1 = ground(item.X, item.Z + item.Length * 0.5) + (float)over;
        }

        #region The build

        // One chunk's two builders, its ground, and the marks for rolling back a tier-1 item
        private sealed partial class Job
        {
            public readonly ModelBuilder Solids = new ModelBuilder(SolidsName);
            /// <summary>The flat things' builder; the Light look draws them with the solids (nothing casts a shadow there).</summary>
            public readonly ModelBuilder Flat;
            private readonly ArtModel _solids, _flat;
            private readonly IReadOnlyList<TownItem> _items;
            private readonly double _ox, _oz, _half;
            private readonly Func<double, double, float> _ground;
            private readonly bool _light;
            private readonly List<int> _markSolids = new List<int>();
            private readonly List<int> _markFlat = new List<int>();

            public Job(IReadOnlyList<TownItem> items, double ox, double oz, double half, Func<double, double, float> ground, bool light)
            {
                _items = items;
                _ox = ox;
                _oz = oz;
                _half = half;
                _ground = ground;
                _light = light;
                Flat = light ? Solids : new ModelBuilder(FlatName);
                _solids = Solids.Build();
                _flat = light ? null : Flat.Build();
            }

            public int Triangles => _solids.TriangleCount + (_flat != null ? _flat.TriangleCount : 0);

            public void Mark()
            {
                Snapshot(_solids, _markSolids);
                if (_flat != null) Snapshot(_flat, _markFlat);
            }

            public void Rollback()
            {
                Restore(_solids, _markSolids);
                if (_flat != null) Restore(_flat, _markFlat);
            }

            private static void Snapshot(ArtModel model, List<int> mark)
            {
                mark.Clear();
                for (int i = 0; i < model.Parts.Count; i++) mark.Add(model.Parts[i].Vertices.Count);
            }

            private static void Restore(ArtModel model, List<int> mark)
            {
                for (int i = 0; i < model.Parts.Count; i++)
                {
                    ArtPart part = model.Parts[i];
                    int keep = i < mark.Count ? mark[i] : 0;
                    if (part.Vertices.Count > keep)
                    {
                        part.Vertices.RemoveRange(keep, part.Vertices.Count - keep);
                        part.Normals.RemoveRange(keep, part.Normals.Count - keep);
                        if (part.Uvs.Count > keep) part.Uvs.RemoveRange(keep, part.Uvs.Count - keep);
                    }
                }
            }

            private float H(double wx, double wz) => _ground(wx, wz);
            private float LX(double wx) => (float)(wx - _ox);
            private float LZ(double wz) => (float)(wz - _oz);

            #region Paints

            private void P(ModelBuilder b, string name)
            {
                switch (name)
                {
                    case "Trim": b.Paint(name, Trim, 0.2f); break;
                    case "Timber": b.Paint(name, Timber, 0.1f).Texture(ArtTexture.Wood); break;
                    case "Stone": b.Paint(name, Stone, 0.1f).Texture(ArtTexture.Brick); break;
                    case "Windows": b.Paint(name, Window, WindowGlow, 0.3f); break;
                    case "Accent": b.Paint(name, Accent, 0.25f); break;
                    case "Glass":
                        if (_light) b.Paint("Windows", Window, WindowGlow, 0.3f);
                        else b.Paint(name, CarArt.Glass, 0.8f);
                        break;
                    case "Metal": b.Paint(name, CarArt.Metal, 0.3f); break;
                    case "Evergreen": b.Paint(name, Evergreen, 0.05f); break;
                    case "Ruts": b.Paint(name, Ruts, 0.25f).Texture(ArtTexture.Asphalt); break;
                    case "Stripe": b.Paint(name, Stripe, 0.2f); break;
                    case "Band": SprayPaint.Paint(b, name); break;
                    case "Wood":
                        if (_light) b.Paint("Timber", Timber, 0.1f).Texture(ArtTexture.Wood);
                        else b.Paint(name, Wood, 0.1f).Texture(ArtTexture.Wood);
                        break;
                    case "Fire":
                        if (_light) b.Paint("Windows", Window, WindowGlow, 0.3f);
                        else b.Paint(name, Fire, FireGlow, 0.1f);
                        break;
                    case "Snow": b.Paint(GroundScatter.SnowPart, Snow); break;
                    default: throw new ArgumentException("No town part " + name);
                }
            }

            // A bulb colour by its index along a string (the Light look: gold only)
            private void Bulb(ModelBuilder b, int i)
            {
                int c = _light ? 2 : i % 3;
                if (c == 0) b.Paint("BulbRed", BulbRed, BulbRed, 0.5f);
                else if (c == 1) b.Paint("BulbGreen", BulbGreen, BulbGreen, 0.5f);
                else b.Paint("BulbGold", BulbGold, BulbGold, 0.5f);
            }

            #endregion

            #region Shapes

            // A box from x0 to x1 and z0 to z1 whose bottom and top run straight from (b0, t0) at z0 to (b1, t1) at z1
            private static void Slab(ModelBuilder b, float x0, float x1, float z0, float z1, float b0, float t0, float b1, float t1)
            {
                var p000 = new Vec3(x0, b0, z0); var p100 = new Vec3(x1, b0, z0);
                var p010 = new Vec3(x0, t0, z0); var p110 = new Vec3(x1, t0, z0);
                var p001 = new Vec3(x0, b1, z1); var p101 = new Vec3(x1, b1, z1);
                var p011 = new Vec3(x0, t1, z1); var p111 = new Vec3(x1, t1, z1);
                Quad(b, p000, p010, p110, p100, new Vec3(0f, 0f, -1f));
                Quad(b, p001, p101, p111, p011, new Vec3(0f, 0f, 1f));
                Quad(b, p000, p001, p011, p010, new Vec3(-1f, 0f, 0f));
                Quad(b, p100, p110, p111, p101, new Vec3(1f, 0f, 0f));
                Quad(b, p010, p011, p111, p110, new Vec3(0f, 1f, 0f));
            }

            private static void Quad(ModelBuilder b, Vec3 a, Vec3 c1, Vec3 c2, Vec3 d, Vec3 outward)
            {
                b.Triangle(a, c1, c2, outward);
                b.Triangle(a, c2, d, outward);
            }

            // A flat quad lying on the snow from x0 to x1 along z0..z1, its corners on their own ground plus lift
            private void Lay(ModelBuilder b, double wx0, double wx1, double wz0, double wz1, float lift)
            {
                var a = new Vec3(LX(wx0), H(wx0, wz0) + lift, LZ(wz0));
                var c = new Vec3(LX(wx1), H(wx1, wz0) + lift, LZ(wz0));
                var d = new Vec3(LX(wx1), H(wx1, wz1) + lift, LZ(wz1));
                var e = new Vec3(LX(wx0), H(wx0, wz1) + lift, LZ(wz1));
                Quad(b, a, c, d, e, Vec3.Up);
            }

            #endregion

            #region Tier 0

            /// <summary>
            /// Every street's ruts in its lanes and the snowbanks along its kerbs, and at the crossings the ruts of the
            /// road across and what is painted there, cut at the chunk's edges and the town's.
            /// </summary>
            public void Drape(int seed)
            {
                double half = _half;
                double minZ = _oz - half, maxZ = _oz + half;
                double minX = _ox - half, maxX = _ox + half;
                if (maxZ <= CourseMap.HighCountryZ) return;
                int c0 = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)));
                int c1 = CourseMap.CycleOf(maxZ);

                for (int c = c0; c <= c1; c++)
                {
                    double start = TownLayout.TownStart(c);
                    double z0 = Math.Max(minZ, start), z1 = Math.Min(maxZ, start + TownLayout.RoadEnd);
                    if (z1 <= z0) continue;
                    for (int i = 0; i < TownLayout.Crossings; i++) RoadAcross(start + TownLayout.CrossingV(i), minX, maxX, z0, z1);

                    int k0 = TownLayout.NearestStreet(seed, c, minX), k1 = TownLayout.NearestStreet(seed, c, maxX);
                    for (int k = k0; k <= k1; k++)
                    {
                        double cx = TownLayout.StreetCentreX(seed, c, k);
                        if (cx < minX || cx >= maxX) continue;     // the chunk holding a street's centre line draws it

                        // Ruts: two wheel tracks a lane
                        P(Flat, "Ruts");
                        for (int r = 0; r < 4; r++)
                        {
                            double d = r < 2 ? (r == 0 ? -2.6 : -0.9) : (r == 2 ? 0.9 : 2.6);
                            Along(z0, z1, (a, e) => Lay(Flat, cx + d - 0.22, cx + d + 0.22, a, e, DrapeLift));
                        }

                        for (int i = 0; i < TownLayout.Crossings; i++) Paint(cx, start + TownLayout.CrossingV(i), z0, z1);

                        // Snowbanks along the kerbs, in the blocks only (the cross streets are open)
                        P(Flat, "Snow");
                        for (int b = 0; b <= TownLayout.FullBlocks; b++)
                        {
                            double b0 = start + TownLayout.FirstBlock + b * TownLayout.BlockPitch;
                            double b1 = b < TownLayout.FullBlocks ? b0 + TownLayout.BlockLength : start + TownLayout.LastBlockEnd;
                            double s0 = Math.Max(z0, b0), s1 = Math.Min(z1, b1);
                            if (s1 <= s0) continue;
                            for (int side = -1; side <= 1; side += 2)
                            {
                                double inner = cx + side * 6.95, outer = cx + side * 7.45, ridge = cx + side * 7.2;
                                Along(s0, s1, (a, e) => Bank(inner, ridge, outer, a, e));
                            }
                        }
                    }
                }
            }

            // The road across from a crossing's top on: two wheel tracks a lane (the Light look: one wide one), as far as the chunk goes
            private void RoadAcross(double top, double minX, double maxX, double z0, double z1)
            {
                P(Flat, "Ruts");
                int tracks = _light ? 1 : 2;
                double half = _light ? 0.5 : 0.22;
                for (int r = 0; r < 2 * tracks; r++)
                {
                    double lane = r < tracks ? TownLayout.CrossLanePlusX : TownLayout.CrossLaneMinusX;
                    double z = top + lane + (tracks == 1 ? 0 : (r % 2 == 0 ? -0.85 : 0.85));
                    if (z < z0 || z >= z1) continue;
                    Along(minX, maxX, (a, e) => Lay(Flat, a, e, z - half, z + half, DrapeLift));
                }
            }

            // The middles and half widths of what is painted beside a street's ruts, not over them: the lines and the bars of the walk
            private static readonly double[] LineX = { 0.4, 1.75, 3.2 }, LineHalf = { 0.2, 0.52, 0.28 };
            private static readonly double[] BarX = { 0, 1.75, 3.35, 4.75, 6.15 };

            // A crossing's lines where the hill street's cars wait, and the red bars of the walk over it
            private void Paint(double cx, double top, double z0, double z1)
            {
                P(Flat, "Stripe");
                for (int side = -1; side <= 1; side += 2)
                {
                    double line = top + (side > 0 ? TownLayout.StopDown + 0.2 : TownLayout.StopUp - 0.2);
                    if (line < z0 || line >= z1) continue;
                    for (int i = 0; i < LineX.Length; i++)
                    {
                        double x = cx + side * LineX[i];
                        Lay(Flat, x - LineHalf[i], x + LineHalf[i], line - 0.2, line + 0.2, DrapeLift);
                    }
                }

                double walk = top + (TownLayout.CrosswalkFrom + TownLayout.CrosswalkTo) * 0.5;
                if (walk < z0 || walk >= z1) return;
                P(Flat, "Accent");
                for (int i = 0; i < BarX.Length; i++)
                {
                    for (int side = i == 0 ? 1 : -1; side <= 1; side += 2)
                    {
                        double x = cx + side * BarX[i];
                        Lay(Flat, x - 0.42, x + 0.42, top + TownLayout.CrosswalkFrom, top + TownLayout.CrosswalkTo, DrapeLift);
                    }
                }
            }

            // Calls draw for each DrapeStep piece of [z0, z1)
            private static void Along(double z0, double z1, Action<double, double> draw)
            {
                for (double a = z0; a < z1 - 1e-6; a += DrapeStep) draw(a, Math.Min(z1, a + DrapeStep));
            }

            // A low snowbank ridge from inner to outer with its crest at ridge
            private void Bank(double inner, double ridge, double outer, double z0, double z1)
            {
                var i0 = new Vec3(LX(inner), H(inner, z0) + DrapeLift, LZ(z0));
                var i1 = new Vec3(LX(inner), H(inner, z1) + DrapeLift, LZ(z1));
                var r0 = new Vec3(LX(ridge), H(ridge, z0) + DrapeLift + 0.35f, LZ(z0));
                var r1 = new Vec3(LX(ridge), H(ridge, z1) + DrapeLift + 0.35f, LZ(z1));
                var o0 = new Vec3(LX(outer), H(outer, z0) + DrapeLift, LZ(z0));
                var o1 = new Vec3(LX(outer), H(outer, z1) + DrapeLift, LZ(z1));
                Quad(Flat, i0, r0, r1, i1, new Vec3(inner < ridge ? -1f : 1f, 1f, 0f));
                Quad(Flat, r0, o0, o1, r1, new Vec3(inner < ridge ? 1f : -1f, 1f, 0f));
            }

            public void Tier0(in TownItem item)
            {
                switch (item.Kind)
                {
                    case TownItemKind.Shop: Shop(item); break;
                    case TownItemKind.Terrace: Terrace(item); break;
                    case TownItemKind.Ledge: Ledge(item); break;
                    case TownItemKind.ParkedCar:
                    case TownItemKind.ParkedVan: ParkedCar(item); break;
                    case TownItemKind.BenchRow: BenchRow(item); break;
                    case TownItemKind.Lamp: Lamp(Solids, item); break;
                    case TownItemKind.Arch: Arch(item); break;
                    case TownItemKind.WelcomeBoard: WelcomeBoard(item); break;
                    case TownItemKind.PlazaTree: PlazaTree(item); break;
                    case TownItemKind.Bandstand: Bandstand(item); break;
                    case TownItemKind.RoofRamp: RoofRamp(item); break;
                    case TownItemKind.Signal: Signal(item); break;
                    default: Alley(item); break;
                }
            }

            // Turn b to face a shop's street: local +Z toward the street, local +X along it
            private void FaceStreet(ModelBuilder b, in TownItem item, float y)
            {
                b.Push().Translate(LX(item.X), y, LZ(item.Z)).RotateY(item.Side > 0 ? -90f : 90f);
            }

            private void Shop(in TownItem shop)
            {
                float floor = ShopFloor(shop, _ground, out float lowest);
                float len = (float)shop.Length, depth = (float)shop.Width;
                int paint = shop.Variant % Facades.Length;
                const float Storey = ShopStorey;
                float wall = Storey * 2f;
                float front = depth * 0.5f;

                FaceStreet(Solids, shop, floor);
                ModelBuilder b = Solids;

                // The stone plinth down past the lowest snow, the walls and the floor band between the storeys
                P(b, "Stone");
                float plinth = floor - lowest + 0.3f;
                b.Push().Translate(0f, -plinth * 0.5f + 0.15f, 0f).Sleeve(len, plinth + 0.3f, depth).Pop();
                PaintOf(b, paint, _light);
                b.Push().Translate(0f, 0.3f + wall * 0.5f, 0f).Sleeve(len - 0.1f, wall, depth - 0.1f).Pop();
                P(b, "Trim");
                b.Push().Translate(0f, 0.3f + Storey, front).Box(len, 0.22f, 0.12f).Pop();

                // The gable faces the street; the roof slopes down to both side walls, snow on top, timber under
                RoofShape roof = ShopRoof(shop);
                float eave = roof.Eave, ridgeY = roof.Ridge, rise = ridgeY - eave, hx = roof.HalfAlong, hz = roof.HalfAcross;
                var l0 = new Vec3(-hx, eave, -hz); var l1 = new Vec3(-hx, eave, hz);
                var r0 = new Vec3(hx, eave, -hz); var r1 = new Vec3(hx, eave, hz);
                var t0 = new Vec3(0f, ridgeY, -hz); var t1 = new Vec3(0f, ridgeY, hz);
                P(b, "Snow");
                Quad(b, l0, l1, t1, t0, new Vec3(-rise, hx, 0f));
                Quad(b, r0, t0, t1, r1, new Vec3(rise, hx, 0f));
                P(b, "Timber");
                Quad(b, l0, t0, t1, l1, new Vec3(rise, -hx, 0f));
                Quad(b, r0, r1, t1, t0, new Vec3(-rise, -hx, 0f));
                PaintOf(b, paint, _light);
                float gx = len * 0.5f - 0.05f;
                b.Triangle(new Vec3(-gx, eave, front - 0.05f), new Vec3(gx, eave, front - 0.05f), new Vec3(0f, ridgeY - 0.1f, front - 0.05f), new Vec3(0f, 0f, 1f));
                b.Triangle(new Vec3(-gx, eave, -front + 0.05f), new Vec3(gx, eave, -front + 0.05f), new Vec3(0f, ridgeY - 0.1f, -front + 0.05f), new Vec3(0f, 0f, -1f));

                // Windows: the shop window and door below, a row above (the Light look: one band a storey)
                P(b, "Windows");
                float face = front - 0.05f + WindowGap;
                if (_light)
                {
                    WindowQuad(b, -len * 0.5f + 1f, len * 0.5f - 1f, 1.0f, 2.4f, face);
                    WindowQuad(b, -len * 0.5f + 1f, len * 0.5f - 1f, 0.3f + Storey + 0.9f, 0.3f + Storey + 2.2f, face);
                }
                else
                {
                    WindowQuad(b, -len * 0.5f + 1f, -0.9f, 0.9f, 2.6f, face);
                    WindowQuad(b, 1.6f, len * 0.5f - 1f, 0.9f, 2.6f, face);
                    int n = Math.Max(2, (int)(len / 3.2f));
                    float pitch = (len - 2f) / n;
                    for (int i = 0; i < n; i++)
                    {
                        float x = -len * 0.5f + 1f + pitch * (i + 0.5f);
                        WindowQuad(b, x - 0.55f, x + 0.55f, 0.3f + Storey + 0.8f, 0.3f + Storey + 2.2f, face);
                    }
                    WindowQuad(b, -0.45f, 0.45f, ridgeY - 2.4f, ridgeY - 1.4f, face);
                    P(b, "Timber");
                    WindowQuad(b, -0.7f, 1.3f, 0.3f, 2.6f, face);

                    // The awning over the shop window, a wreath by the door and the chimney
                    P(b, "Accent");
                    b.Push().Translate(-len * 0.25f, 2.95f, front + 0.6f).RotateX(-20f).Box(len * 0.45f, 0.08f, 1.3f).Pop();
                    P(b, "Evergreen");
                    b.Push().Translate(0.3f, 2.95f, face + 0.05f).Box(0.7f, 0.7f, 0.1f).Pop();
                    P(b, "Stone");
                    b.Push().Translate(len * 0.2f, eave + rise * 0.6f + 0.8f, -front * 0.4f).Box(0.8f, 2.0f, 0.8f).Pop();
                }
                b.Pop();
            }

            private static void WindowQuad(ModelBuilder b, float x0, float x1, float y0, float y1, float z)
            {
                Quad(b, new Vec3(x0, y0, z), new Vec3(x1, y0, z), new Vec3(x1, y1, z), new Vec3(x0, y1, z), new Vec3(0f, 0f, 1f));
            }

            private void Terrace(in TownItem t)
            {
                TerraceTop(t, _ground, out float top0, out float top1);
                double z0 = t.Z - t.Length * 0.5, z1 = t.Z + t.Length * 0.5;
                double streetX = t.X - t.Side * (TownLayout.WallOuter + TownLayout.TerraceOuter) * 0.5;
                float lz0 = LZ(z0), lz1 = LZ(z1);

                // The retaining wall up to the coping's foot, and the deck behind it
                double wa = streetX + t.Side * TownLayout.SidewalkOuter, wb = streetX + t.Side * TownLayout.WallOuter;
                double da = wb, db = streetX + t.Side * TownLayout.TerraceOuter;
                float ledgeOver = (float)(TownLayout.LedgeHeight - TownLayout.TerraceHeight);
                float foot0 = Math.Min(H(wa, z0), H(wb, z0)) - 0.3f, foot1 = Math.Min(H(wa, z1), H(wb, z1)) - 0.3f;
                P(Solids, "Stone");
                Slab(Solids, LX(Math.Min(wa, wb)), LX(Math.Max(wa, wb)), lz0, lz1, foot0, top0 + ledgeOver - 0.1f, foot1, top1 + ledgeOver - 0.1f);
                P(Solids, "Timber");
                Slab(Solids, LX(Math.Min(da, db)), LX(Math.Max(da, db)), lz0, lz1, top0 - 0.25f, top0, top1 - 0.25f, top1);
            }

            private void Ledge(in TownItem item)
            {
                TownItem ledge = TownLayout.Coping(item);
                double z0 = ledge.Z - ledge.Length * 0.5, z1 = ledge.Z + ledge.Length * 0.5;
                LedgeTop(ledge, _ground, out float y0, out float y1);
                P(Solids, "Trim");
                float x = LX(ledge.X), half = (float)(ledge.Width * 0.5) + 0.05f;
                Slab(Solids, x - half, x + half, LZ(z0), LZ(z1), y0 - 0.12f, y0, y1 - 0.12f, y1);
            }

            private void ParkedCar(in TownItem car)
            {
                int shape = ParkedShape(car);
                float length = CarArt.Length[shape];
                double front = car.Z + car.Length * 0.5, rear = car.Z - car.Length * 0.5;
                float hf = H(car.X, front), hr = H(car.X, rear);
                float pitch = (float)(Math.Atan2(hr - hf, car.Length) * 180.0 / Math.PI);

                Solids.Push().Translate(LX(car.X), (hf + hr) * 0.5f, LZ(car.Z)).RotateX(pitch);
                CarArt.Add(Solids, shape, car.Variant, _light, false, true);
                Solids.Pop();

                if (!car.Ramp) return;

                // The drift up to the roof
                DriftShape s = Drift(car, _ox, _oz, _ground);
                Kicker(s, DriftFlare, "Snow");
            }

            // A kicker's deck, sides and end in a part, with its lip stripe and the lime band below it
            private void Kicker(in DriftShape s, float flare, string deck)
            {
                P(Flat, deck);
                Quad(Flat, s.EntryLeft, s.LipLeft, s.LipRight, s.EntryRight, Vec3.Up);
                var footL = new Vec3(s.LipLeft.X - flare, s.LipFoot, s.LipLeft.Z);
                var footR = new Vec3(s.LipRight.X + flare, s.LipFoot, s.LipRight.Z);
                Flat.Triangle(s.EntryLeft, footL, s.LipLeft, new Vec3(-1f, 0.5f, 0f));
                Flat.Triangle(s.EntryRight, s.LipRight, footR, new Vec3(1f, 0.5f, 0f));
                Quad(Flat, footL, footR, s.LipRight, s.LipLeft, new Vec3(0f, 0f, 1f));

                float stripe = TakeoffRules.LipStripe / Math.Max(0.5f, s.DeckLength);
                float band = BandLength(s.DeckLength) / Math.Max(0.5f, s.DeckLength);
                P(Flat, "Stripe");
                DeckQuad(s, 1f - stripe, 1f);
                P(Flat, "Band");
                float back = Math.Min(1f + SprayPaint.Over, (1f - stripe) / band);
                DeckCorners(s, 1f - stripe - band * back, 1f - stripe, out Vec3 la, out Vec3 ra, out Vec3 lb, out Vec3 rb);
                SprayBoards.Face(Flat, la, lb, rb, ra, Vec3.Up, SprayPaint.At(0f, back), SprayPaint.At(0f, 0f), SprayPaint.At(1f, 0f), SprayPaint.At(1f, back));
            }

            // A quad on the drift's deck from share a to share b of the way up, lifted off it
            private void DeckQuad(in DriftShape s, float a, float b)
            {
                DeckCorners(s, a, b, out Vec3 la, out Vec3 ra, out Vec3 lb, out Vec3 rb);
                Quad(Flat, la, lb, rb, ra, Vec3.Up);
            }

            private static void DeckCorners(in DriftShape s, float a, float b, out Vec3 la, out Vec3 ra, out Vec3 lb, out Vec3 rb)
            {
                Vec3 lift = new Vec3(0f, 0.025f, 0f);
                la = Vec3.Lerp(s.EntryLeft, s.LipLeft, a) + lift;
                ra = Vec3.Lerp(s.EntryRight, s.LipRight, a) + lift;
                lb = Vec3.Lerp(s.EntryLeft, s.LipLeft, b) + lift;
                rb = Vec3.Lerp(s.EntryRight, s.LipRight, b) + lift;
            }

            private void BenchRow(in TownItem row)
            {
                LineEnds(row, _ground, TownLayout.BenchHeight, out float y0, out float y1);
                double z0 = row.Z - row.Length * 0.5;
                float x = LX(row.X);
                float back = row.Side != 0 ? row.Side * 0.22f : 0.22f;
                for (int i = 0; i < TownLayout.BenchesPerRow; i++)
                {
                    double a = z0 + i * (TownLayout.BenchLength + TownLayout.BenchGap);
                    double e = a + TownLayout.BenchLength;
                    float ya = y0 + (y1 - y0) * (float)((a - z0) / row.Length);
                    float ye = y0 + (y1 - y0) * (float)((e - z0) / row.Length);
                    P(Flat, "Wood");
                    Flat.Grain(0f, 0f, 1f);
                    Slab(Flat, x - 0.25f, x + 0.25f, LZ(a), LZ(e), ya - 0.07f, ya, ye - 0.07f, ye);
                    if (!_light) Slab(Flat, x + back - 0.03f, x + back + 0.03f, LZ(a), LZ(e), ya + 0.05f, ya + 0.45f, ye + 0.05f, ye + 0.45f);
                    Flat.GrainAsDrawn();
                    P(Flat, "Accent");
                    double m = (a + e) * 0.5;
                    float ym = (ya + ye) * 0.5f;
                    Slab(Flat, x - 0.2f, x + 0.2f, LZ(m - 0.15), LZ(m + 0.15), H(row.X, m) - 0.1f, ym - 0.07f, H(row.X, m) - 0.1f, ym - 0.07f);
                }
            }

            private void Lamp(ModelBuilder b, in TownItem lamp)
            {
                float y = H(lamp.X, lamp.Z);
                b.Push().Translate(LX(lamp.X), y, LZ(lamp.Z));
                P(b, "Metal");
                b.Push().Translate(0f, 2.1f, 0f).Sleeve(0.14f, 4.2f, 0.14f).Pop();
                P(b, "Windows");
                b.Push().Translate(0f, 4.4f, 0f).Box(0.36f, 0.45f, 0.36f).Pop();
                if (!_light)
                {
                    P(b, "Accent");
                    b.Push().Translate(0f, 3.4f, 0f).Box(0.7f, 0.5f, 0.04f).Pop();
                }
                b.Pop();
            }

            private void Signal(in TownItem post)
            {
                Solids.Push().Translate(LX(post.X), H(post.X, post.Z), LZ(post.Z));
                StreetSignalArt.Add(Solids, post.Variant, _light, P);
                Solids.Pop();
            }

            private void Arch(in TownItem arch)
            {
                float half = (float)(arch.Width * 0.5);
                float y = Math.Max(H(arch.X - half, arch.Z), H(arch.X + half, arch.Z));
                ModelBuilder b = Solids;
                b.Push().Translate(LX(arch.X), y, LZ(arch.Z));
                for (int s = -1; s <= 1; s += 2)
                {
                    // Candy-striped posts down to their own snow
                    float foot = H(arch.X + s * half, arch.Z) - y - 0.3f;
                    for (int i = 0; i < 5; i++)
                    {
                        P(b, i % 2 == 0 ? "Accent" : "Trim");
                        float y0 = i == 0 ? foot : i * 1.2f, y1 = (i + 1) * 1.2f;
                        b.Push().Translate(s * half, (y0 + y1) * 0.5f, 0f).Box(0.4f, y1 - y0, 0.4f).Pop();
                    }
                }
                P(b, "Timber");
                b.Push().Translate(0f, 6.4f, 0f).Box(half * 2f + 0.8f, 1.6f, 0.3f).Pop();
                P(b, "Windows");
                b.Push().Translate(0f, 6.4f, 0f);
                PropArt.BlockText(b, ArchWord, 0.24f, -0.17f);
                b.Pop();
                P(b, "Evergreen");
                b.Push().Translate(0f, 7.35f, 0f).Box(half * 2f + 0.8f, 0.3f, 0.45f).Pop();
                b.Pop();
            }

            private void WelcomeBoard(in TownItem board)
            {
                float y = H(board.X, board.Z);
                float half = (float)(board.Width * 0.5);
                ModelBuilder b = Solids;
                b.Push().Translate(LX(board.X), y, LZ(board.Z));
                P(b, "Timber");
                for (int s = -1; s <= 1; s += 2) b.Push().Translate(s * (half - 0.2f), 1.0f, 0f).Box(0.16f, 2.4f, 0.16f).Pop();
                PaintOf(b, 0, _light);
                b.Plain(true).Push().Translate(0f, 1.75f, 0f).Box(half * 2f, 0.9f, 0.12f).Pop().Plain(false);
                P(b, "Trim");
                b.Push().Translate(0f, 1.75f, 0f);
                // (clear of the posts, which come through the board and are under the outer letters)
                PropArt.BlockText(b, WelcomeWords, (half * 2f - 0.4f) / (WelcomeWords.Length * 4f - 1f), -0.08f - PropArt.DecalLift);
                b.Pop();
                b.Pop();
            }

            private void PlazaTree(in TownItem tree)
            {
                float y = H(tree.X, tree.Z);
                ModelBuilder b = Solids;
                b.Push().Translate(LX(tree.X), y, LZ(tree.Z));
                P(b, "Timber");
                b.Cone(0.55f, 0.4f, 2.2f, 6, false, false);
                P(b, "Evergreen");
                for (int t = 0; t < 4; t++)
                {
                    b.Push().Translate(0f, 1.8f + t * 2.6f, 0f).Cone(3.6f - t * 0.8f, 0.3f, 3.6f, _light ? 7 : 9, true, false).Pop();
                }
                b.Pop();

                // The star and the bulbs wound round it (no shadow)
                Flat.Push().Translate(LX(tree.X), y, LZ(tree.Z));
                Flat.Paint("BulbGold", BulbGold, BulbGold, 0.5f);
                Flat.Push().Translate(0f, 13.1f, 0f).Ball(0.6f, 0).Pop();
                int bulbs = _light ? 16 : 36;
                for (int i = 0; i < bulbs; i++)
                {
                    float h = 2.2f + i * (9.5f / bulbs);
                    float r = 3.5f - (h - 1.8f) * 0.29f + 0.08f;
                    double a = i * 2.4;
                    Bulb(Flat, i);
                    Flat.Push().Translate((float)Math.Cos(a) * r, h, (float)Math.Sin(a) * r).Box(0.2f, 0.2f, 0.2f).Pop();
                }
                Flat.Pop();
            }

            // The deck near level across the slope, its base down past the snow; the roof on eight posts
            private void Bandstand(in TownItem stand)
            {
                float y = H(stand.X, stand.Z);
                ModelBuilder b = Solids;
                b.Push().Translate(LX(stand.X), y, LZ(stand.Z));
                P(b, "Timber");
                b.Push().Translate(0f, StandDeck, 0f).RotateX(DeckFall).Translate(0f, -StandDepth, 0f).Cone(StandRadius, StandRadius, StandDepth, 8, false).Pop();
                P(b, "Trim");
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    b.Push().Translate((float)Math.Cos(a) * 3.9f, 2.3f, (float)Math.Sin(a) * 3.9f).Box(0.18f, 3.0f, 0.18f).Pop();
                }
                P(b, "Accent");
                b.Push().Translate(0f, StandEaves, 0f).Cone(StandRoofRadius, StandTopRadius, StandRidge - StandEaves, 8).Pop();
                b.Pop();
            }

            // The snow ramp up to a shop's roof: its deck, its sides and the end under the eaves, and a red edge
            // down each side of the deck to show the way up
            private void RoofRamp(in TownItem ramp)
            {
                DriftShape s = TownArt.RoofRamp(ramp, _ox, _oz, _ground);
                P(Flat, "Snow");
                Quad(Flat, s.EntryLeft, s.LipLeft, s.LipRight, s.EntryRight, Vec3.Up);
                float flare = (float)TownLayout.RoofRampFlare;
                var footL = new Vec3(s.LipLeft.X - flare, s.LipFoot, s.LipLeft.Z);
                var footR = new Vec3(s.LipRight.X + flare, s.LipFoot, s.LipRight.Z);
                Flat.Triangle(s.EntryLeft, footL, s.LipLeft, new Vec3(-1f, 0.5f, 0f));
                Flat.Triangle(s.EntryRight, s.LipRight, footR, new Vec3(1f, 0.5f, 0f));
                Quad(Flat, footL, footR, s.LipRight, s.LipLeft, new Vec3(0f, 0f, 1f));

                P(Flat, "Accent");
                var lift = new Vec3(0f, DrapeLift, 0f);
                var wide = new Vec3(0.35f, 0f, 0f);
                Quad(Flat, s.EntryLeft + lift, s.LipLeft + lift, s.LipLeft + wide + lift, s.EntryLeft + wide + lift, Vec3.Up);
                Quad(Flat, s.EntryRight - wide + lift, s.LipRight - wide + lift, s.LipRight + lift, s.EntryRight + lift, Vec3.Up);
            }

            #endregion

            #region Tier 1

            public bool WantsTier1(in TownItem item, int pass)
            {
                if (pass == StringLights || pass == ShopTrim || pass == ShopSign || pass == ShopBack)
                {
                    if (item.Kind != TownItemKind.Shop) return false;
                    if (pass == ShopSign) return !_light && item.Variant % 3 == 0;
                    return true;
                }
                return (int)item.Kind == pass;
            }

            public void Tier1(in TownItem item, int pass)
            {
                if (pass == StringLights) StringLightsOn(item);
                else if (pass == ShopTrim) Trimmed(item);
                else if (pass == ShopSign) Sign(item);
                else if (pass == ShopBack) BackOf(item);
                else if (item.Kind == TownItemKind.AlleyLights) AlleyLights(item);
                else if (item.Kind == TownItemKind.GardenSet) Garden(item);
                else if (item.Kind == TownItemKind.Snowman) Snowman(item);
                else if (item.Kind == TownItemKind.BackLamp) Lamp(Solids, item);
            }

            // Bulbs along the shop's eaves on the street side, hung from an evergreen garland in the same
            // swags. Every shop wears them, so they are light shapes: a bulb is a three-sided point (3
            // triangles) and the garland an open three-sided tube, a piece to every two bulbs (6)
            private void StringLightsOn(in TownItem shop)
            {
                float floor = ShopFloor(shop, _ground, out _);
                float len = (float)shop.Length, front = (float)shop.Width * 0.5f + 0.45f;
                int n = (int)(len / (_light ? 1.4f : 0.8f));

                FaceStreet(Flat, shop, floor);
                for (int i = 0; i < n; i++)
                {
                    Vec3 top = Eaves(i, n, len, front);
                    Bulb(Flat, i);
                    Flat.Tube(top, top - new Vec3(0f, 0.34f, 0f), 0.13f, 0f, 3, false, false);
                }
                Flat.Pop();

                FaceStreet(Solids, shop, floor);
                P(Solids, "Evergreen");
                for (int i = 0; i + 1 < n; i += 2)
                {
                    Solids.Tube(Eaves(i, n, len, front), Eaves(Math.Min(i + 2, n - 1), n, len, front), 0.13f, 0.13f, 3, false, false);
                }
                Solids.Pop();
            }

            // Where bulb i of n hangs along the eaves, in swags of six
            private static Vec3 Eaves(int i, int n, float len, float front)
            {
                float sag = 0.25f * (float)Math.Sin(Math.PI * ((i % 6) + 0.5) / 6.0);
                return new Vec3(-len * 0.5f + (i + 0.5f) * len / n, 6.4f - sag, front);
            }

            private void Sign(in TownItem shop)
            {
                float floor = ShopFloor(shop, _ground, out _);
                string word = ShopWords[(shop.Variant / 3) % ShopWords.Length];
                FaceStreet(Solids, shop, floor);
                float front = (float)shop.Width * 0.5f;
                P(Solids, "Timber");
                Solids.Push().Translate(-Frontage(shop) * 0.25f, 3.55f, front + 0.08f).Box(PropArt.TextWidth(word, 0.12f) + 0.5f, 0.9f, 0.1f).Pop();
                P(Solids, "Trim");
                // The block font faces -Z: turn it to face the street
                Solids.Push().Translate(-Frontage(shop) * 0.25f, 3.55f, front + 0.15f).RotateY(180f);
                PropArt.BlockText(Solids, word, 0.12f, 0f);
                Solids.Pop();
                Solids.Pop();
            }

            private static float Frontage(in TownItem item) => (float)item.Length;

            private void Garden(in TownItem garden)
            {
                TownItem terrace = garden;
                terrace.Length = garden.Length + 3;
                TerraceTop(terrace, _ground, out float top0, out float top1);
                int tables = Math.Max(1, (int)(garden.Length / 5.0));
                double z0 = garden.Z - garden.Length * 0.5;
                for (int i = 0; i < tables; i++)
                {
                    double z = z0 + (i + 0.5) * garden.Length / tables;
                    float share = (float)((z - (terrace.Z - terrace.Length * 0.5)) / terrace.Length);
                    float y = top0 + (top1 - top0) * share;
                    Flat.Push().Translate(LX(garden.X), y, LZ(z));
                    P(Flat, "Wood");
                    Flat.Push().Translate(0f, 0.72f, 0f).Box(0.9f, 0.06f, 0.9f).Pop();
                    Flat.Push().Translate(0f, 0.35f, 0f).Box(0.1f, 0.7f, 0.1f).Pop();
                    if (!_light)
                    {
                        Flat.Push().Translate(0.85f, 0.23f, 0f).Box(0.4f, 0.46f, 0.4f).Pop();
                        Flat.Push().Translate(-0.85f, 0.23f, 0f).Box(0.4f, 0.46f, 0.4f).Pop();
                    }
                    P(Flat, "Accent");
                    Flat.Push().Translate(0f, 2.0f, 0f).Cone(1.3f, 0.05f, 0.55f, 6, true, false).Pop();
                    Flat.Pop();
                }
            }

            private void Snowman(in TownItem man)
            {
                float y = H(man.X, man.Z);
                Flat.Push().Translate(LX(man.X), y, LZ(man.Z)).RotateY(man.Variant * 70f);
                P(Flat, "Snow");
                Flat.Push().Translate(0f, 0.7f, 0f).Ball(0.75f, 0).Pop();
                Flat.Push().Translate(0f, 1.75f, 0f).Ball(0.52f, 0).Pop();
                Flat.Push().Translate(0f, 2.5f, 0f).Ball(0.36f, 0).Pop();
                P(Flat, "Accent");
                Flat.Push().Translate(0f, 2.15f, 0f).Box(0.75f, 0.14f, 0.75f).Pop();
                Flat.Push().Translate(0f, 2.78f, 0f).Cone(0.3f, 0.05f, 0.45f, 5, true, false).Pop();
                Flat.Pop();
            }

            #endregion
        }

        /// <summary>A ledge item's coping top at its two ends (chunk-local): the wall's top, LedgeHeight over the street at the wall.</summary>
        public static void LedgeTop(in TownItem ledge, Func<double, double, float> ground, out float y0, out float y1)
        {
            double z0 = ledge.Z - ledge.Length * 0.5, z1 = ledge.Z + ledge.Length * 0.5;
            double wallX = ledge.X - ledge.Side * (TownLayout.LedgeD - TownLayout.SidewalkOuter);
            y0 = ground(wallX, z0) + (float)TownLayout.LedgeHeight;
            y1 = ground(wallX, z1) + (float)TownLayout.LedgeHeight;
        }

        #endregion
    }
}
