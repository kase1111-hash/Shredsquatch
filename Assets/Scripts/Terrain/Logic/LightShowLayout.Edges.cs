using System;
using Shredsquatch.Npc;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The light show's sides. The drive has its hedges and its North Pole (LightShowLayout.Plan.cs); here everything round them is filled:
    /// the attractions of which a lane has one or two, each in the first free place of its stretch, and then rows of smaller things
    /// from the drive's bulbs out to where the next lane's begin. Low things stand close to the drive and high ones further off, so that nothing hides
    /// the hedges. All of it keeps clear of what was there first.
    /// </summary>
    public static partial class LightShowLayout
    {
        /// <summary>No filler reaches nearer to the drive's middle than this (m): the drive's bulbs stand free.</summary>
        public const double EdgeClear = 9;

        /// <summary>Nothing in the show reaches further from its middle than this (m).</summary>
        public const double MostReach = 26;

        // The trunk of a tree that is wrapped in light, and the big wheel's stand (m)
        private const float GlowTrunk = 0.3f, WheelStandWide = 5.2f, WheelStandLong = 1.7f, WheelStandHigh = 2.4f;

        private sealed partial class Plan
        {
            #region Finding room

            // Puts it there if there is room for it: nothing in its way, nobody, not the drive, not the next lane
            private bool TryPut(LightShowKind kind, double v, double off, double turned, float size, int variant, int turn, bool extra, double room = 0.5)
            {
                At(v, off, out double x, out double z, out double yaw);
                var item = new LightShowItem { Kind = kind, X = x, Z = z, Yaw = yaw + turned, Size = size, Variant = variant, Turn = turn & 7, Extra = extra };
                double reach = item.Reach;
                if (z - _top - reach < 2 || z - _top + reach > LastV - 2 || Math.Abs(x - _middle) + reach > LanePitch / 2 - 1) return false;

                LightShowItem.Footprint(kind, out float wide, out float deep, out _);
                var ground = new LightShowSolid { X = x, Z = z, Yaw = item.Yaw, HalfWide = wide * size, HalfLong = deep * size };
                if (Math.Abs(off) - reach < EdgeClear)
                {
                    for (double dv = -Math.Ceiling(reach) - 6; dv <= reach + 6; dv += 1.5)
                    {
                        if (ground.Distance(_middle + DriveU(Seed, Cycle, Lane, v + dv), _top + v + dv) < EdgeClear) return false;
                    }
                }
                foreach (PersonSpot p in People) if (Math.Abs(p.Z - z) < reach + 2 && ground.Distance(p.X, p.Z) < 1.2) return false;
                foreach (LightShowItem o in Items)
                {
                    if (o.Kind == LightShowKind.EdgeBulb || Math.Abs(o.Z - z) > MostReach + reach + room) continue;
                    double far = reach + o.Reach + room;
                    if (Math.Abs(o.Z - z) > far || Math.Abs(o.X - x) > far) continue;
                    if (Meet(item, o, room)) return false;
                }
                Items.Add(item);
                return true;
            }

            // Two rectangles on the ground, by the axes of both: do they come within room of each other?
            private static bool Meet(in LightShowItem a, in LightShowItem b, double room)
            {
                LightShowItem.Footprint(a.Kind, out float aw, out float ad, out _);
                LightShowItem.Footprint(b.Kind, out float bw, out float bd, out _);
                double dx = a.X - b.X, dz = a.Z - b.Z;
                for (int i = 0; i < 4; i++)
                {
                    double yaw = (i < 2 ? a.Yaw : b.Yaw) + (i & 1) * Math.PI / 2, nx = Math.Cos(yaw), nz = -Math.Sin(yaw);
                    double most = Along(a.Yaw, aw * a.Size, ad * a.Size, nx, nz) + Along(b.Yaw, bw * b.Size, bd * b.Size, nx, nz) + room;
                    if (Math.Abs(dx * nx + dz * nz) >= most) return false;
                }
                return true;
            }

            private static double Along(double yaw, double wide, double deep, double nx, double nz)
            {
                double sin = Math.Sin(yaw), cos = Math.Cos(yaw);
                return wide * Math.Abs(cos * nx - sin * nz) + deep * Math.Abs(sin * nx + cos * nz);
            }

            // The first free place from v on, a few metres further down and out at a time. The search is long enough that every lane finds one (LightShowLayoutTests)
            private bool Attraction(LightShowKind kind, double v, double side, double off, double turned, float size = 1f, int variant = 0, int turn = 0, bool extra = false)
            {
                for (int step = 0; step < 60; step++)
                {
                    if (TryPut(kind, v + 5 * (step / 4), side * (off + 4 * (step & 3)), turned, size, variant, turn, extra, 1)) return true;
                }
                return false;
            }

            #endregion

            #region The attractions

            private void Attractions()
            {
                // The big wheel over the avenue of canes, across from where somebody jumps
                double s = Roll(0, SaltAttraction) < 0.5 ? 1 : -1;
                int look = (int)(Roll(1, SaltAttraction) * 60);
                if (Attraction(LightShowKind.BigWheel, 296, s, 34, Math.PI + s * 0.45)) Solid(Items[Items.Count - 1], 0, 0, WheelStandWide, WheelStandLong, WheelStandHigh);
                Attraction(LightShowKind.LitLeap, 278, -s, 23, Math.PI - s * 0.25, 1f, look);
                Attraction(LightShowKind.LitLeap, 690, -s, 27, Math.PI - s * 0.25, 1f, look + 1, extra: true);
                Attraction(LightShowKind.LitLeap, 536, s, 30, Math.PI + s * 0.25, 1f, look + 2, extra: true);

                // The front half is full of hedges, which are much to draw: on a phone it goes without the second of most things.
                // Trains cross where there is a wide view
                Attraction(LightShowKind.LitTrain, 196, -s, 27, Math.PI - s * 0.2, extra: true);
                Attraction(LightShowKind.LitTrain, 768, s, 24, Math.PI + s * 0.2);

                // Little tunnels that lead off from the drive
                int n = 0;
                foreach (double v in new[] { 98.0, 256, 330, 520, 850, 964 })
                {
                    double side = (n & 1) == 0 ? s : -s;
                    Attraction(LightShowKind.SideArch, v, side, 15.5, side * 0.95, 1f, look + n, n * 2, (n & 1) == 1);
                    n++;
                }

                // Soft things, which burst: a hamlet of gingerbread at the North Pole's gate and one at its far end, snow people, a globe, baubles
                Attraction(LightShowKind.GingerHouse, 100, -s, 21, Math.PI - s * 0.5, 1f, look, extra: true);
                Attraction(LightShowKind.GingerHouse, 556, s, 21, Math.PI + s * 0.45, 1.1f, look + 1);
                Attraction(LightShowKind.GingerHouse, 618, -Shop, 24, Math.PI - Shop * 0.55, 0.95f, look + 2, extra: true);
                Attraction(LightShowKind.GingerHouse, 868, s, 22, Math.PI + s * 0.5, 1.05f, look + 2);
                Attraction(LightShowKind.SnowGlobe, 350, s, 21, Math.PI);
                Attraction(LightShowKind.SnowFamily, 252, -s, 13.6, Math.PI - s * 0.55, 1f, look, extra: true);
                Attraction(LightShowKind.SnowFamily, 676, s, 14.2, Math.PI + s * 0.55, 1f, look + 1);
                Attraction(LightShowKind.Baubles, 60, s, 12.6, Math.PI + s * 0.5, 1f, look, extra: true);
                Attraction(LightShowKind.Baubles, 486, -s, 12.8, Math.PI - s * 0.5, 1f, look + 1);
                Attraction(LightShowKind.Baubles, 796, -s, 12.6, Math.PI - s * 0.5, 1f, look + 2, extra: true);
            }

            #endregion

            #region The rows

            // Which side Santa's workshop is on: the giant tree with it, the stable and the sleigh across
            private int Shop => Roll(1, SaltSide) < 0.5 ? 1 : -1;

            // Nothing high may stand between whoever comes down the drive and the workshop's front, or the sleigh
            private bool HidesThePole(double v, double side)
            {
                return side == Shop ? v > WorkshopV - 78 && v < WorkshopV + 6 : v > SleighV - 32 && v < SleighV + 4;
            }

            // The hedges fill their stretch halfway themselves
            private static bool AmongHedges(double v) => v > HedgeAt[0] - 20 && v < HedgeAt[8] + 10;

            // What stands close to the drive, and what stands behind it, in turn
            private static readonly LightShowKind[] Low = { LightShowKind.NetBushes, LightShowKind.CandyPatch, LightShowKind.NetBushes };
            private static readonly LightShowKind[] Behind =
            {
                LightShowKind.LitFigure, LightShowKind.GlowTree, LightShowKind.LightTree, LightShowKind.LitFigure, LightShowKind.StarPoles, LightShowKind.GlowTree
            };

            private double RollFiller(int index, int salt) => TerrainFeatures.U01(Seed, Lane * 512 + index, Cycle, salt);

            private void Fillers()
            {
                int key = 0;
                for (int s = -1; s <= 1; s += 2)
                {
                    int looks = (int)(RollFiller(480 + s, SaltFillerLook) * 60), deal = (int)(RollFiller(484 + s, SaltFillerLook) * 60);

                    // Strings of globes from pole to pole, three lengths and then a gap, behind the hedges: one rides down between them
                    int length = 0;
                    for (double v = 66 + (s > 0 ? 24 : 0); v < LastV - 10; v += 12.7, length++)
                    {
                        if (length % 6 < 3 && !HidesThePole(v, s)) TryPut(LightShowKind.LightString, v, s * 20.5, 0, 1f, length / 6, length * 3, (length / 6 & 1) == 1, 0.05);
                    }

                    // High things behind the hedges, facing whoever comes
                    int n = 0;
                    for (double v = 58 + (s > 0 ? 7 : 0); v < LastV - 6; v += AmongHedges(v) ? 32 : 24, n++, key++)
                    {
                        if (HidesThePole(v, s)) continue;
                        LightShowKind kind = Behind[(n + deal) % Behind.Length];
                        double r = RollFiller(key, SaltFiller);
                        float size = (float)(0.95 + 0.3 * RollFiller(key, SaltFillerLook));
                        for (int step = 0; step < 6; step++)
                        {
                            // Close behind the drive's bulbs where that is free, else further and further out
                            double off = 14 + 3.5 * r + 5 * step;
                            if (!TryPut(kind, v + 4 * r, s * off, Math.PI + s * (0.2 + 0.25 * r), size, looks + n, n * 3, (n + n / 6) % 3 != 0, 0.8)) continue;
                            if (kind == LightShowKind.GlowTree) Trunk();
                            break;
                        }
                    }

                    // Low things along the bulbs, closer together where nothing high may stand behind them
                    n = 0;
                    for (double v = 54 + (s > 0 ? 6 : 0); v < LastV - 4; v += HidesThePole(v, s) ? 17 : AmongHedges(v) ? 40 : 34, n++)
                    {
                        LightShowKind kind = Low[(n + deal) % Low.Length];
                        for (int step = 0; step < 5; step++)
                        {
                            // Sweets no higher than that hide no figure behind them
                            float size = kind == LightShowKind.CandyPatch ? 0.8f : 1f;
                            if (TryPut(kind, v + step * 4, s * (11.8 + 0.4 * step), Math.PI + s * 0.3, size, looks + n, n * 5, (n & 1) == 1 && !AmongHedges(v), 0.4)) break;
                        }
                    }

                    // And far out, where it would be dark
                    n = 0;
                    for (double v = 40 + (s > 0 ? 17 : 0); v < LastV - 8; v += 66, n++)
                    {
                        double r = RollFiller(n * 2 + (s > 0 ? 1 : 0), SaltFar);
                        if (HidesThePole(v, s) && r < 0.6) continue;
                        LightShowKind kind = (n + deal) % 3 == 0 ? LightShowKind.GlowTree : LightShowKind.LightTree;
                        if (TryPut(kind, v, s * (42 + 50 * r), Math.PI, 1.3f + 0.4f * (float)(1 - r), looks + n, n * 3, n % 3 != 0, 1) && kind == LightShowKind.GlowTree) Trunk();
                    }
                }
            }

            // The trunk of the tree put last, left out with it on a phone
            private void Trunk()
            {
                LightShowItem tree = Items[Items.Count - 1];
                Solid(tree, 0, 0, GlowTrunk, GlowTrunk, 2.6f, true);
                TreeSolids[Solids.Count - 1] = tree.Extra;
            }

            #endregion
        }
    }
}
