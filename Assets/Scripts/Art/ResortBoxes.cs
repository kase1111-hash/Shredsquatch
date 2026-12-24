using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>An upright box of something of the resort, in metres from the snow in the thing's middle (+Z down the hill).</summary>
    public readonly struct ResortBox
    {
        public readonly float X0, X1, Y0, Y1, Z0, Z1;

        public ResortBox(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            X0 = x0;
            X1 = x1;
            Y0 = y0;
            Y1 = y1;
            Z0 = z0;
            Z1 = z1;
        }
    }

    /// <summary>
    /// What there is to run into in the resort, as boxes that fit what ResortArt draws; in plan they are
    /// ResortLayout.SolidsInRect's, but for the bar over a breezeway, which is only in the way of somebody up there.
    /// Engine-free.
    /// </summary>
    public static class ResortBoxes
    {
        // How far a box goes into the snow
        private const float Foot = 1f;

        private const float Pass = (float)ResortLayout.PassHalf, BarHalf = (float)ResortLayout.BarLength * 0.5f;

        /// <summary>The boxes of an item, added to output; none for what nobody can run into.</summary>
        public static void Of(in ResortItem o, List<ResortBox> output)
        {
            float half = (float)o.Width * 0.5f, end = (float)o.Length * 0.5f, slope = ResortArt.Slope;
            switch (o.Kind)
            {
                case ResortItemKind.Apartments:
                    float walls = ResortArt.EavesOf(o.Look), low = -slope * end - Foot, top = slope * end + walls;
                    output.Add(new ResortBox(-half, -Pass, low, top, -end, end));
                    output.Add(new ResortBox(Pass, half, low, top, -end, end));
                    output.Add(new ResortBox(-Pass, Pass, ResortArt.PassCeiling, walls + 5f, -BarHalf, BarHalf));
                    break;
                case ResortItemKind.Chalet:
                    output.Add(new ResortBox(-half, half, -slope * end - Foot, slope * end + 7f, -end, end));
                    break;
                case ResortItemKind.BathHouse:
                    // Under the roof only: the bank before it is snow, and the roof is ridden
                    float lip = -end + (float)ResortLayout.BathRamp, eaves = -slope * lip + (float)ResortLayout.BathLow;
                    output.Add(new ResortBox(-half + 0.3f, half - 0.3f, -slope * end - Foot, eaves - 0.35f, lip, end - 0.3f));
                    break;
                case ResortItemKind.FirePit:
                    output.Add(new ResortBox(-half, half, -Foot, 0.6f, -end, end));
                    break;
                case ResortItemKind.Tree:
                    Post(output, 0f, (float)ResortLayout.PoleHalf, 5f);
                    break;
                case ResortItemKind.Signal:
                    Post(output, 0f, (float)ResortLayout.PoleHalf, 5f);
                    break;
                case ResortItemKind.Flags:
                    for (int p = 0; p < ResortLayout.FlagPoles; p++)
                    {
                        Post(output, (float)((p - (ResortLayout.FlagPoles - 1) * 0.5) * o.Width / (ResortLayout.FlagPoles - 1)), (float)ResortLayout.PoleHalf, 8f);
                    }
                    break;
                case ResortItemKind.Gate:
                    for (int side = -1; side <= 1; side += 2) Post(output, side * (float)ResortLayout.GateD, 0.5f, 8.5f);
                    break;
            }
        }

        /// <summary>The way through under an apartment house's bar: the air in it, Y1 its ceiling.</summary>
        public static ResortBox Passage() => new ResortBox(-Pass, Pass, -ResortArt.Slope * BarHalf - Foot, ResortArt.PassCeiling, -BarHalf, BarHalf);

        private static void Post(List<ResortBox> output, float x, float half, float tall) => output.Add(new ResortBox(x - half, x + half, -Foot, tall, -half, half));
    }
}
