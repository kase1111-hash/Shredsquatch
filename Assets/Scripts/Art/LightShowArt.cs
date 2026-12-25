using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The light show as models (LightShowLayout says what stands where): a kind's model is built once and copied into
    /// every chunk it stands in, so that a chunk is one mesh with one material (LightShowPalette). The
    /// giant tree and the workshop are not copied: every one on the mountain shows the same mesh. No engine.
    /// </summary>
    public static partial class LightShowArt
    {
        /// <summary>The most triangles a chunk is given, its tree and its workshop counted in; and on a phone.</summary>
        public const int MostTriangles = 35000, LightMostTriangles = 19500;

        /// <summary>The name of the one part of a chunk.</summary>
        public const string Part = "LightShow";

        // Kept while there is a light show anywhere near (Forget)
        private static readonly Dictionary<int, LightShowModel> _models = new Dictionary<int, LightShowModel>();

        /// <summary>The number of looks a kind has.</summary>
        public static int Variants(LightShowKind kind)
        {
            switch (kind)
            {
                case LightShowKind.Hoop: return 7;
                case LightShowKind.Gifts: return 5;
                case LightShowKind.Snowflake: return 6;
                case LightShowKind.EdgeBulb: return Many.Length;
                case LightShowKind.CandyCane: return 2;
                case LightShowKind.WoundTree: return 6;
                case LightShowKind.Nutcracker: return 3;
                case LightShowKind.GiftPile: return 4;
                case LightShowKind.LitFigure: return 8;
                case LightShowKind.LitLeap: return 3;
                case LightShowKind.LightTree: return 5;
                case LightShowKind.GlowTree: return 4;
                case LightShowKind.SideArch: return 4;
                case LightShowKind.LightString: return 2;
                case LightShowKind.StarPoles: return 3;
                case LightShowKind.NetBushes: return 4;
                case LightShowKind.CandyPatch: return 3;
                case LightShowKind.GingerHouse: return 3;
                case LightShowKind.SnowFamily: return 4;
                case LightShowKind.Baubles: return 4;
                default: return 1;
            }
        }

        /// <summary>True for the two that every place shows with one shared mesh.</summary>
        public static bool IsShared(LightShowKind kind) => kind == LightShowKind.GiantTree || kind == LightShowKind.Workshop;

        /// <summary>A kind's model at size 1, made on first use.</summary>
        public static LightShowModel Model(LightShowKind kind, int variant, bool light)
        {
            int variants = Variants(kind);
            variant = (variant % variants + variants) % variants;
            int key = ((int)kind * 16 + variant) * 2 + (light ? 1 : 0);
            if (_models.TryGetValue(key, out LightShowModel model)) return model;

            var k = new LightShowKit(kind.ToString(), light);
            Build(k, kind, variant);
            return _models[key] = k.Finish();
        }

        /// <summary>Lets the models go once nobody needs them for a while: they are made again in a few frames.</summary>
        public static void Forget() => _models.Clear();

        /// <summary>How many models are kept (for tests).</summary>
        public static int Kept => _models.Count;

        private static void Build(LightShowKit k, LightShowKind kind, int variant)
        {
            switch (kind)
            {
                case LightShowKind.Gate: DriveGate(k); break;
                case LightShowKind.Hoop: TunnelHoop(k, variant); break;
                case LightShowKind.SnowflakeArch: DriveSnowflakeArch(k); break;
                case LightShowKind.PoleArch: SignArch(k, "NORTH POLE", 0.235f, ShowLight.Ice, Candy); break;
                case LightShowKind.LastArch: SignArch(k, "STAY FROSTY!", 0.19f, ShowLight.Gold, Sea); break;
                case LightShowKind.Reindeer: HedgeReindeer(k); break;
                case LightShowKind.Bear: HedgeBear(k); break;
                case LightShowKind.Snowman: HedgeSnowman(k); break;
                case LightShowKind.Moose: HedgeMoose(k); break;
                case LightShowKind.Train: HedgeTrain(k); break;
                case LightShowKind.Gifts: HedgeGifts(k, variant); break;
                case LightShowKind.Yeti: HedgeYeti(k); break;
                case LightShowKind.Penguins: HedgePenguins(k); break;
                case LightShowKind.Mug: HedgeMug(k); break;
                case LightShowKind.Snowflake: StandingSnowflake(k, variant); break;
                case LightShowKind.EdgeBulb: DriveEdgeBulb(k, variant); break;
                case LightShowKind.CandyCane: DriveCane(k, variant == 0 ? 1 : -1); break;
                case LightShowKind.Icicles: DriveIcicles(k); break;
                case LightShowKind.Arrow: DriveArrow(k); break;
                case LightShowKind.WoundTree: DriveWoundTree(k, variant); break;
                case LightShowKind.Workshop: PoleWorkshop(k); break;
                case LightShowKind.StripedPole: PoleStriped(k); break;
                case LightShowKind.GiantTree: PoleTree(k); break;
                case LightShowKind.Sleigh: PoleSleigh(k); break;
                case LightShowKind.Stable: PoleStable(k); break;
                case LightShowKind.Mailbox: PoleMailbox(k); break;
                case LightShowKind.Nutcracker: PoleSoldier(k, variant); break;
                case LightShowKind.GiftPile: PoleGifts(k, variant); break;
                case LightShowKind.CaneFence: PoleFence(k); break;
                case LightShowKind.LitFigure: EdgeFigure(k, variant); break;
                case LightShowKind.LitLeap: EdgeLeap(k, variant); break;
                case LightShowKind.LitTrain: EdgeTrain(k); break;
                case LightShowKind.BigWheel: EdgeWheel(k); break;
                case LightShowKind.LightTree: EdgeLightTree(k, variant); break;
                case LightShowKind.GlowTree: EdgeGlowTree(k, variant); break;
                case LightShowKind.SideArch: EdgeArcade(k, variant); break;
                case LightShowKind.LightString: EdgeString(k, variant); break;
                case LightShowKind.StarPoles: EdgeStars(k, variant); break;
                case LightShowKind.NetBushes: EdgeBushes(k, variant); break;
                case LightShowKind.CandyPatch: EdgeCandy(k, variant); break;
                case LightShowKind.GingerHouse: EdgeGingerHouse(k, variant); break;
                case LightShowKind.SnowFamily: EdgeSnowFamily(k, variant); break;
                case LightShowKind.SnowGlobe: EdgeSnowGlobe(k); break;
                case LightShowKind.Baubles: EdgeBaubles(k, variant); break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>The workshop's large cog and its small one, and the gifts on its belt: they move, so each is a mesh of its own, the same at every workshop.</summary>
        public static LightShowModel Cog(bool small)
        {
            var k = new LightShowKit("Cog", false);
            if (small) PoleCog(k, SmallCogRadius, SmallCogTeeth, ShowPaint.Brass, ShowLight.Red);
            else PoleCog(k, CogRadius, CogTeeth, ShowPaint.Gold, ShowLight.Green);
            return k.Finish();
        }

        public static LightShowModel BeltGifts()
        {
            var k = new LightShowKit("BeltGifts", false);
            PoleBeltGifts(k);
            return k.Finish();
        }

        /// <summary>A model as a part to make a mesh of.</summary>
        public static ArtModel AsArt(string name, LightShowModel model)
        {
            ArtModel art = NewArt(name);
            Append(art.Parts[0], null, model, new LightShowItem { Size = 1f }, 0, 0, null);
            return art;
        }

        /// <summary>An empty chunk's model.</summary>
        public static ArtModel NewArt(string name)
        {
            var art = new ArtModel { Name = name };
            art.Parts.Add(new ArtPart { Name = Part, Color = new ArtColor(1f, 1f, 1f), Smoothness = LightShowPalette.Smoothness });
            return art;
        }

        /// <summary>
        /// Copies item's model into part and its lamps into lamps (null: none), in the space of the chunk round (originX, originZ).
        /// ground is the snow's height there at a place in that space (null: flat). What stands on the hill is leaned with it, uprights staying
        /// upright, so that a train seven metres long has all its wheels on the snow; the houses stand level.
        /// </summary>
        public static void Append(ArtPart part, List<ShowLamp> lamps, LightShowModel model, in LightShowItem item, double originX, double originZ, Func<float, float, float> ground)
        {
            float cos = MathF.Cos((float)item.Yaw), sin = MathF.Sin((float)item.Yaw), size = item.Size;
            float x = (float)(item.X - originX), z = (float)(item.Z - originZ), y = 0f, slopeX = 0f, slopeZ = 0f, snowX = 0f, snowZ = 0f;
            if (ground != null)
            {
                const float reach = 2f;
                y = ground(x, z);
                snowX = (ground(x + reach, z) - ground(x - reach, z)) / (2f * reach);
                snowZ = (ground(x, z + reach) - ground(x, z - reach)) / (2f * reach);
                if (!StandsLevel(item.Kind))
                {
                    slopeX = snowX;
                    slopeZ = snowZ;
                }
            }

            if (part != null)
            {
                for (int i = 0; i < model.Vertices.Length; i++)
                {
                    Vec3 v = model.Vertices[i], n = model.Normals[i];
                    float dx = size * (cos * v.X + sin * v.Z), dz = size * (cos * v.Z - sin * v.X);
                    part.Vertices.Add(new Vec3(x + dx, y + size * v.Y + slopeX * dx + slopeZ * dz, z + dz));
                    part.Normals.Add(new Vec3(cos * n.X + sin * n.Z, n.Y, cos * n.Z - sin * n.X));
                    part.Uvs.Add(LightShowPalette.Uv(LightShowPalette.Later(model.Cells[i / 3], item.Turn)));
                }
            }

            if (lamps == null) return;
            for (int i = 0; i < model.Lamps.Length; i++)
            {
                ShowLamp lamp = model.Lamps[i];
                float dx = size * (cos * lamp.At.X + sin * lamp.At.Z), dz = size * (cos * lamp.At.Z - sin * lamp.At.X);
                // A pool lies on the snow wherever that is; a lamp goes with what it hangs on
                bool pool = lamp.OnSnow && ground != null;
                lamps.Add(new ShowLamp
                {
                    At = new Vec3(x + dx, pool ? ground(x + dx, z + dz) : y + size * lamp.At.Y + slopeX * dx + slopeZ * dz, z + dz),
                    Size = size * lamp.Size, Cell = (byte)LightShowPalette.Later(lamp.Cell, item.Turn), OnSnow = lamp.OnSnow,
                    SlopeX = pool ? snowX : 0f, SlopeZ = pool ? snowZ : 0f
                });
            }
        }

        /// <summary>True for what has a floor of its own: it is not leaned with the hill.</summary>
        public static bool StandsLevel(LightShowKind kind)
        {
            return kind == LightShowKind.Workshop || kind == LightShowKind.Stable || kind == LightShowKind.GiantTree || kind == LightShowKind.StripedPole;
        }
    }
}
