using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Paints the pictures on the board: sixteen for the top, sixteen for the base. A picture is w x h pixels of
    /// R, G, B, A (255) as the screen shows them, the bottom row first; the nose is at its top (see
    /// BoardArt for how it lies on the board). The same design and size always give the same bytes.
    ///
    /// Every design is drawn by the code in the files beside this one, on a Canvas: none is a photo or a
    /// file. They are laid out for a board that is five times as long as it is wide, with round ends, and
    /// for a rider who stands on it with his feet about a third of the way from either end.
    /// </summary>
    public static partial class BoardGraphics
    {
        /// <summary>The picture of a top. Picture is the player's own and not painted here: it gives SUNRISE.</summary>
        public static byte[] PaintTop(BoardTop design, int w, int h)
        {
            var c = new Canvas(w, h);
            switch (Gear.Resolve(design))
            {
                case BoardTop.Alibi: AlibiTop(c); break;
                case BoardTop.Pines: PinesTop(c); break;
                case BoardTop.Bigfoot: BigfootTop(c); break;
                case BoardTop.Topo: TopoTop(c); break;
                case BoardTop.Retro: RetroTop(c); break;
                case BoardTop.Splatter: SplatterTop(c); break;
                case BoardTop.Aurora: AuroraTop(c); break;
                case BoardTop.Woodgrain: WoodgrainTop(c); break;
                case BoardTop.Hearts: HeartsTop(c); break;
                case BoardTop.Koi: KoiTop(c); break;
                case BoardTop.Dragon: DragonTop(c); break;
                case BoardTop.Tropic: TropicTop(c); break;
                case BoardTop.Yeti: YetiTop(c); break;
                case BoardTop.Stained: StainedTop(c); break;
                case BoardTop.Comet: CometTop(c); break;
                default: SunriseTop(c); break;
            }
            return c.Pixels;
        }

        /// <summary>The picture of a base (see PaintTop). Picture gives RACING.</summary>
        public static byte[] PaintBase(BoardBase design, int w, int h)
        {
            var c = new Canvas(w, h);
            switch (Gear.Resolve(design))
            {
                case BoardBase.Alibi: AlibiBase(c); break;
                case BoardBase.Flames: FlamesBase(c); break;
                case BoardBase.Dots: DotsBase(c); break;
                case BoardBase.Waves: WavesBase(c); break;
                case BoardBase.Paws: PawsBase(c); break;
                case BoardBase.Plaid: PlaidBase(c); break;
                case BoardBase.Night: NightBase(c); break;
                case BoardBase.Melt: MeltBase(c); break;
                case BoardBase.Bolt: BoltBase(c); break;
                case BoardBase.Swirl: SwirlBase(c); break;
                case BoardBase.Sunburst: SunburstBase(c); break;
                case BoardBase.Scales: ScalesBase(c); break;
                case BoardBase.Tiger: TigerBase(c); break;
                case BoardBase.Shark: SharkBase(c); break;
                case BoardBase.Donuts: DonutsBase(c); break;
                default: RacingBase(c); break;
            }
            return c.Pixels;
        }
    }
}
