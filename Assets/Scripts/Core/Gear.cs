namespace Shredsquatch.Core
{
    /// <summary>What the rider goes down the mountain on. Saved by number: add new ones at the end.</summary>
    public enum RideKind
    {
        Snowboard = 0,
        SnowBike = 1,   // from the shop at the Alpine Lodge
        DogSled = 2     // only in a dogsled race (RideSwitcher.Force): never picked, never saved
    }

    /// <summary>The picture on the top of the board. Saved by number: add new ones after the last design, below Picture.</summary>
    public enum BoardTop
    {
        Alibi,          // black and white scrawl, a lime eye and a blue splash
        Sunrise,
        Pines,
        Bigfoot,
        Topo,
        Retro,
        Splatter,
        Aurora,
        Woodgrain,
        Hearts,
        Koi,
        Dragon,
        Tropic,
        Yeti,
        Stained,        // a church window
        Comet,
        Picture = 100   // the player's own
    }

    /// <summary>The picture on the underside. Saved by number: add new ones after the last design, below Picture.</summary>
    public enum BoardBase
    {
        Alibi,          // mint to lime, the name down the length of it
        Racing,
        Flames,
        Dots,
        Waves,
        Paws,
        Plaid,
        Night,
        Melt,
        Bolt,
        Swirl,
        Sunburst,
        Scales,
        Tiger,
        Shark,
        Donuts,
        Picture = 100   // the player's own
    }

    /// <summary>What the rider has on his head. Saved by number: add new ones at the end.</summary>
    public enum HatStyle
    {
        OutfitsOwn,     // whatever the outfit comes with
        Bobble,         // a knit hat with a pom-pom
        EarFlap,        // knit, with flaps and two braids
        CuffBeanie,
        Slouch,
        Striped,
        Trapper,        // fur, its flaps tied up
        Helmet
    }

    /// <summary>What the rider has over his eyes. Saved by number: add new ones at the end.</summary>
    public enum GoggleStyle
    {
        OutfitsOwn,
        None,           // his own two eyes
        Classic,        // a framed pair with one wide lens
        Wide,           // a big frameless lens from cheek to cheek
        Retro,          // two round lenses in one thick frame
        Visor,          // a slim, straight one that wraps round
        Shades          // sunglasses, with arms and no strap
    }

    /// <summary>What the rider has on his hands. Saved by number: add new ones at the end.</summary>
    public enum GloveStyle
    {
        OutfitsOwn,
        Mittens,        // thumb and paddle, a ribbed wrist
        Gloves,         // four fingers and a thumb, a strap at the wrist
        Gauntlets,      // gloves with a long flared cuff over the sleeve
        Fingerless,     // knit, bare fingertips
        PipeMitts       // slim, flat trigger mitts: a finger of its own beside the thumb
    }

    /// <summary>The rider's hair. Saved by number: add new ones at the end.</summary>
    public enum HairStyle
    {
        OutfitsOwn,
        Ponytail,       // out from under the back of the hat
        Pigtails,       // one out to each side
        Long            // loose, down over the shoulders
    }

    /// <summary>The jacket the Classic outfit wears. Saved by number: add new ones at the end.</summary>
    public enum JacketStyle
    {
        Classic,        // the chunky knit one with ribbed ends and a zip
        Puffer,         // quilted in rolls
        Anorak,         // long, pulled over the head, a big pocket in front
        ColorBlock,     // shoulders and arms in the other colour, cut on a slant
        Flannel,        // checked, with a shirt's collar and pockets
        Hooded,         // the hood down, a pocket for both hands
        Varsity,        // sleeves in the other colour, striped ribbing
        Zigzag          // a jagged band round the chest and the arms
    }

    /// <summary>The snow pants the Classic outfit wears. Saved by number: add new ones at the end.</summary>
    public enum PantsStyle
    {
        Classic,        // plain and slim, in the boots
        Baggy,          // wide, over the boots
        Cargo,          // pockets on the thighs, bloused over the boots
        Bibs,           // up to the chest, with straps over the jacket
        Stripe,         // stripes down the sides
        Knees,          // knees and seat in the other colour
        Camo,           // blobs
        Plaid
    }

    /// <summary>The pieces the player picks a colour for.</summary>
    public enum GearSlot
    {
        Boots,
        Bindings,
        Straps,
        Hat,
        HatTrim,
        Jacket,
        JacketTrim,
        Pants,
        PantsTrim,
        BikeFrame,
        BikeSkis,
        BikeSeat,
        GoggleFrame,
        GoggleLens,
        Glove,
        GloveTrim,
        Hair,
        Skin            // the rider's own, one of Gear.SkinTones
    }

    /// <summary>The surfaces of the rider's gear that change with the player's choices: one material each.</summary>
    public enum GearSurface
    {
        BoardTop,
        BoardBase,
        BoardEdge,
        Boots,
        BootTrim,
        Bindings,
        Straps,
        Metal,
        Hat,
        HatTrim,
        HatShell,       // the helmet's, in the hat's colour
        HatPom,         // the ball on top, in the trim's colour
        Jacket,
        JacketTrim,     // the Classic jacket's ribbing and zip; the others have both colours on Jacket
        Pants,          // both colours: the Classic pair, of one colour, has no trim
        BikeFrame,
        BikeSkis,       // all four: the frame's two and the ones on the boots
        BikeSeat,       // and the grips
        GoggleFrame,    // and the strap
        GoggleLens,
        Glove,
        GloveTrim,      // the cuff or the strap at the wrist
        Hair,
        Skin,           // face, ears and bare fingertips
        Lips            // a shade of the skin
    }

    /// <summary>A board design: its name (at most ten letters, for the menu's row) and one line about it.</summary>
    public sealed class BoardDesign : CosmeticDefinition
    {
        public readonly string Blurb;

        public BoardDesign(string name, string blurb) : base(name, 0f)
        {
            Blurb = blurb;
        }
    }

    /// <summary>A hat: its name and one line about it.</summary>
    public sealed class HatDefinition : CosmeticDefinition
    {
        public readonly HatStyle Type;
        public readonly string Blurb;

        public HatDefinition(HatStyle type, string name, string blurb) : base(name, 0f)
        {
            Type = type;
            Blurb = blurb;
        }
    }

    /// <summary>A jacket: its name and one line about it.</summary>
    public sealed class JacketDefinition : CosmeticDefinition
    {
        public readonly JacketStyle Type;
        public readonly string Blurb;

        public JacketDefinition(JacketStyle type, string name, string blurb) : base(name, 0f)
        {
            Type = type;
            Blurb = blurb;
        }
    }

    /// <summary>A pair of snow pants: its name and one line about it.</summary>
    public sealed class PantsDefinition : CosmeticDefinition
    {
        public readonly PantsStyle Type;
        public readonly string Blurb;

        public PantsDefinition(PantsStyle type, string name, string blurb) : base(name, 0f)
        {
            Type = type;
            Blurb = blurb;
        }
    }

    /// <summary>A pair of goggles: its name and one line about it.</summary>
    public sealed class GoggleDefinition : CosmeticDefinition
    {
        public readonly GoggleStyle Type;
        public readonly string Blurb;

        public GoggleDefinition(GoggleStyle type, string name, string blurb) : base(name, 0f)
        {
            Type = type;
            Blurb = blurb;
        }
    }

    /// <summary>A pair of gloves: its name and one line about it.</summary>
    public sealed class GloveDefinition : CosmeticDefinition
    {
        public readonly GloveStyle Type;
        public readonly string Blurb;

        public GloveDefinition(GloveStyle type, string name, string blurb) : base(name, 0f)
        {
            Type = type;
            Blurb = blurb;
        }
    }

    /// <summary>A head of hair: its name and one line about it.</summary>
    public sealed class HairDefinition : CosmeticDefinition
    {
        public readonly HairStyle Type;
        public readonly string Blurb;

        public HairDefinition(HairStyle type, string name, string blurb) : base(name, 0f)
        {
            Type = type;
            Blurb = blurb;
        }
    }

    /// <summary>Two colours that go together on a hat, as 0xRRGGBB: the hat and its trim.</summary>
    public sealed class HatColorPair : CosmeticDefinition
    {
        public readonly uint Main;
        public readonly uint Trim;

        public HatColorPair(string name, uint main, uint trim) : base(name, 0f)
        {
            Main = main;
            Trim = trim;
        }
    }

    /// <summary>
    /// The rider's gear: which boards, hats, jackets, pants and colours there are, and how the player steps
    /// through them. All of it is free from the start. What was picked is in GearSettings, how it looks in
    /// GearLook. No UnityEngine.
    /// </summary>
    public static class Gear
    {
        /// <summary>Every design for the top, in enum order (Tops[(int)design] is that design). The picture is not one of them.</summary>
        public static readonly BoardDesign[] Tops =
        {
            new BoardDesign("ALIBI", "Black and white scrawl with one lime eye."),
            new BoardDesign("SUNRISE", "The first light over the ridge."),
            new BoardDesign("PINES", "A forest from nose to tail."),
            new BoardDesign("BIGFOOT", "Something big walked over it."),
            new BoardDesign("TOPO", "The mountain, as a map draws it."),
            new BoardDesign("RETRO", "Fat stripes from the days of long hair."),
            new BoardDesign("SPLATTER", "Paint, thrown."),
            new BoardDesign("AURORA", "Green light on a black sky."),
            new BoardDesign("WOODGRAIN", "Bare wood, as the first boards were."),
            new BoardDesign("HEARTS", "Soft on the outside."),
            new BoardDesign("KOI", "Two old fish in a deep pond."),
            new BoardDesign("DRAGON", "It guards the pearl and the board."),
            new BoardDesign("TROPIC", "A beach day for a cold day."),
            new BoardDesign("YETI", "He only wants a hug."),
            new BoardDesign("STAINED", "Coloured glass. Do land softly."),
            new BoardDesign("COMET", "Seen once in a hundred years.")
        };

        /// <summary>Every design for the base, in enum order. The picture is not one of them.</summary>
        public static readonly BoardDesign[] Bases =
        {
            new BoardDesign("ALIBI", "Mint to lime, the name down the length of it."),
            new BoardDesign("RACING", "Checks and stripes."),
            new BoardDesign("FLAMES", "Hot from the nose back."),
            new BoardDesign("DOTS", "Big ones and small ones."),
            new BoardDesign("WAVES", "Rollers, end to end."),
            new BoardDesign("PAWS", "Tracks somebody left."),
            new BoardDesign("PLAID", "Flannel for the snow."),
            new BoardDesign("NIGHT", "Stars and a moon."),
            new BoardDesign("MELT", "It runs."),
            new BoardDesign("BOLT", "One streak of lightning."),
            new BoardDesign("SWIRL", "Do not look at it for long."),
            new BoardDesign("SUNBURST", "A sun too cool to squint."),
            new BoardDesign("SCALES", "Off a very large fish."),
            new BoardDesign("TIGER", "It is looking at you."),
            new BoardDesign("SHARK", "What the snow sees coming."),
            new BoardDesign("DONUTS", "Glazed, with sprinkles.")
        };

        /// <summary>Every hat, in enum order.</summary>
        public static readonly HatDefinition[] Hats =
        {
            new HatDefinition(HatStyle.OutfitsOwn, "OUTFIT'S OWN", "What the outfit comes with."),
            new HatDefinition(HatStyle.Bobble, "BOBBLE", "Knit, with a pom-pom that has a life of its own."),
            new HatDefinition(HatStyle.EarFlap, "EAR FLAPS", "Knit, with warm ears and two braids."),
            new HatDefinition(HatStyle.CuffBeanie, "BEANIE", "Knit, with a wide cuff."),
            new HatDefinition(HatStyle.Slouch, "SLOUCH", "Knit, and in no hurry."),
            new HatDefinition(HatStyle.Striped, "STRIPED", "Knit, in both colours."),
            new HatDefinition(HatStyle.Trapper, "TRAPPER", "Fur, for the far side of the mountain."),
            new HatDefinition(HatStyle.Helmet, "HELMET", "For those who read the signs.")
        };

        /// <summary>All there is for the eyes, in enum order.</summary>
        public static readonly GoggleDefinition[] Goggles =
        {
            new GoggleDefinition(GoggleStyle.OutfitsOwn, "OUTFIT'S OWN", "What the outfit comes with."),
            new GoggleDefinition(GoggleStyle.None, "NONE", "Two eyes and the wind."),
            new GoggleDefinition(GoggleStyle.Classic, "CLASSIC", "One wide lens in a proper frame."),
            new GoggleDefinition(GoggleStyle.Wide, "WIDE", "Nearly all lens, from cheek to cheek."),
            new GoggleDefinition(GoggleStyle.Retro, "RETRO", "Two round windows, as the first pilots had."),
            new GoggleDefinition(GoggleStyle.Visor, "VISOR", "Slim, straight, and faster standing still."),
            new GoggleDefinition(GoggleStyle.Shades, "SHADES", "For the terrace, and for those who never fall.")
        };

        /// <summary>Every pair of gloves, in enum order.</summary>
        public static readonly GloveDefinition[] Gloves =
        {
            new GloveDefinition(GloveStyle.OutfitsOwn, "OUTFIT'S OWN", "What the outfit comes with."),
            new GloveDefinition(GloveStyle.Mittens, "MITTENS", "A thumb, and the rest keeps company."),
            new GloveDefinition(GloveStyle.Gloves, "GLOVES", "Five fingers and a strap at the wrist."),
            new GloveDefinition(GloveStyle.Gauntlets, "GAUNTLETS", "A long cuff over the sleeve: no snow gets in."),
            new GloveDefinition(GloveStyle.Fingerless, "FINGERLESS", "Knit, for whoever ties his own knots."),
            new GloveDefinition(GloveStyle.PipeMitts, "PIPE MITTS", "Slim, with one finger let out.")
        };

        /// <summary>All the hair there is, in enum order.</summary>
        public static readonly HairDefinition[] Hairs =
        {
            new HairDefinition(HairStyle.OutfitsOwn, "OUTFIT'S OWN", "What the outfit comes with."),
            new HairDefinition(HairStyle.Ponytail, "PONYTAIL", "Out from under the hat, and never still."),
            new HairDefinition(HairStyle.Pigtails, "PIGTAILS", "One to each side, for balance."),
            new HairDefinition(HairStyle.Long, "LONG", "Loose, and all of it in the wind.")
        };

        /// <summary>Colours for a hat, two and two. The first pair is what a hat has until the player picks.</summary>
        public static readonly HatColorPair[] HatColors =
        {
            new HatColorPair("EMBER", 0xD8432E, 0xF4EBDD),
            new HatColorPair("GLACIER", 0x2F6FB3, 0xEAF2F8),
            new HatColorPair("PINE", 0x2F6B4A, 0xE9D8A6),
            new HatColorPair("MUSTARD", 0xDFA32B, 0x4A3B2E),
            new HatColorPair("BERRY", 0xA8386E, 0xF6C9D6),
            new HatColorPair("COAL", 0x33363D, 0x9FD356),
            new HatColorPair("OATMEAL", 0xD9CBB2, 0x8A5A3B),
            new HatColorPair("MINT", 0x5FC4A8, 0x23424A),
            new HatColorPair("GRAPE", 0x5B4A9C, 0xF2B544),
            new HatColorPair("SNOW", 0xEEF1F5, 0xD8432E)
        };

        /// <summary>
        /// The rider's skin tones, from the lightest to the deepest, as 0xRRGGBB. They have numbers and no
        /// names. What is saved is the colour, so one more may go in anywhere.
        /// </summary>
        public static readonly uint[] SkinTones = { 0xFFDCC6, 0xF0BF99, 0xDFA377, 0xC4875A, 0xA66C45, 0x885436, 0x6E432C, 0x573624 };

        /// <summary>The one he has until the player picks: what RiderGearArt has always painted him in.</summary>
        public const int DefaultSkinTone = 1;

        /// <summary>Every jacket, in enum order. The first is what the Classic outfit has always worn.</summary>
        public static readonly JacketDefinition[] Jackets =
        {
            new JacketDefinition(JacketStyle.Classic, "CLASSIC", "Chunky knit with ribbed ends. The one from day one."),
            new JacketDefinition(JacketStyle.Puffer, "PUFFER", "Quilted in fat rolls. Falling is optional."),
            new JacketDefinition(JacketStyle.Anorak, "ANORAK", "Long, over the head, one pocket for everything."),
            new JacketDefinition(JacketStyle.ColorBlock, "BLOCKS", "Two colours, cut on a slant."),
            new JacketDefinition(JacketStyle.Flannel, "FLANNEL", "Checked and lined, for wood and for snow."),
            new JacketDefinition(JacketStyle.Hooded, "HOODIE", "The hood down, both hands warm."),
            new JacketDefinition(JacketStyle.Varsity, "VARSITY", "Sleeves of their own and striped ribbing."),
            new JacketDefinition(JacketStyle.Zigzag, "ZIGZAG", "Straight out of an old ski film.")
        };

        /// <summary>Every pair of pants, in enum order. The first is what the Classic outfit has always worn.</summary>
        public static readonly PantsDefinition[] Pants =
        {
            new PantsDefinition(PantsStyle.Classic, "CLASSIC", "Plain, slim, all one colour."),
            new PantsDefinition(PantsStyle.Baggy, "BAGGY", "Wide, over the boots, in no hurry."),
            new PantsDefinition(PantsStyle.Cargo, "CARGO", "Pockets on both sides, full of snacks."),
            new PantsDefinition(PantsStyle.Bibs, "BIBS", "Up to the chest, straps over the jacket."),
            new PantsDefinition(PantsStyle.Stripe, "STRIPES", "Two down each side. They look fast."),
            new PantsDefinition(PantsStyle.Knees, "PATCHES", "Tough knees and a tough seat."),
            new PantsDefinition(PantsStyle.Camo, "CAMO", "Blobs. Nobody will ever find you."),
            new PantsDefinition(PantsStyle.Plaid, "PLAID", "Loud checks from hip to hem.")
        };

        /// <summary>
        /// The colour of a piece until the player picks one, as 0xRRGGBB. The boots' is only a stand-in:
        /// unpicked, they keep the outfit's own colour.
        /// </summary>
        public static uint DefaultColor(GearSlot slot)
        {
            switch (slot)
            {
                case GearSlot.Boots: return 0x2A2622;
                case GearSlot.Bindings: return 0x23262E;
                case GearSlot.Straps: return 0x3A3F4B;
                case GearSlot.Hat: return HatColors[0].Main;
                case GearSlot.Jacket: return 0xF2661A;
                case GearSlot.JacketTrim: return 0x1F2640;
                case GearSlot.Pants: return 0x1F2640;
                case GearSlot.PantsTrim: return 0xF2A03D;
                case GearSlot.BikeFrame: return 0xE2483D;
                case GearSlot.BikeSkis: return 0xF2C230;
                case GearSlot.BikeSeat: return 0x23262E;
                case GearSlot.GoggleFrame: return 0x20242C;
                case GearSlot.GoggleLens: return 0xFF8A1E;
                case GearSlot.Glove: return 0x20242C;
                case GearSlot.GloveTrim: return 0x5A6170;
                case GearSlot.Hair: return 0x6B4226;
                case GearSlot.Skin: return SkinTones[DefaultSkinTone];
                default: return HatColors[0].Trim;
            }
        }

        /// <summary>What to ride for a saved choice: the board, unless it is the bike and the bike is owned.</summary>
        public static RideKind ResolveRide(RideKind chosen, bool bikeUnlocked)
        {
            return chosen == RideKind.SnowBike && bikeUnlocked ? RideKind.SnowBike : RideKind.Snowboard;
        }

        /// <summary>What a board has on it until the player picks, and in place of what is not there.</summary>
        public const BoardTop DefaultTop = BoardTop.Sunrise;
        public const BoardBase DefaultBase = BoardBase.Racing;

        /// <summary>The top to ride for a saved choice: the choice while it is one, otherwise the default.</summary>
        public static BoardTop Resolve(BoardTop chosen)
        {
            return chosen == BoardTop.Picture || IsIn(Tops, (int)chosen) ? chosen : DefaultTop;
        }

        /// <summary>The base for a saved choice: the choice while it is one, otherwise the default.</summary>
        public static BoardBase Resolve(BoardBase chosen)
        {
            return chosen == BoardBase.Picture || IsIn(Bases, (int)chosen) ? chosen : DefaultBase;
        }

        /// <summary>The hat for a saved choice: the choice while it is one, otherwise the outfit's own.</summary>
        public static HatStyle Resolve(HatStyle chosen)
        {
            return IsIn(Hats, (int)chosen) ? chosen : HatStyle.OutfitsOwn;
        }

        /// <summary>The jacket for a saved choice: the choice while it is one, otherwise the Classic.</summary>
        public static JacketStyle Resolve(JacketStyle chosen)
        {
            return IsIn(Jackets, (int)chosen) ? chosen : JacketStyle.Classic;
        }

        /// <summary>The pants for a saved choice: the choice while it is one, otherwise the Classic.</summary>
        public static PantsStyle Resolve(PantsStyle chosen)
        {
            return IsIn(Pants, (int)chosen) ? chosen : PantsStyle.Classic;
        }

        /// <summary>The goggles for a saved choice: the choice while it is one, otherwise the outfit's own.</summary>
        public static GoggleStyle Resolve(GoggleStyle chosen)
        {
            return IsIn(Goggles, (int)chosen) ? chosen : GoggleStyle.OutfitsOwn;
        }

        /// <summary>The gloves for a saved choice: the choice while it is one, otherwise the outfit's own.</summary>
        public static GloveStyle Resolve(GloveStyle chosen)
        {
            return IsIn(Gloves, (int)chosen) ? chosen : GloveStyle.OutfitsOwn;
        }

        /// <summary>The hair for a saved choice: the choice while it is one, otherwise the outfit's own.</summary>
        public static HairStyle Resolve(HairStyle chosen)
        {
            return IsIn(Hairs, (int)chosen) ? chosen : HairStyle.OutfitsOwn;
        }

        /// <summary>How many steps left in a row, taken at the first design, lead to the one that is not in the list.</summary>
        public const int LeftsToAlibi = 3;

        /// <summary>
        /// The top a step to the right (+1) or to the left (-1) leads to. The list begins after ALIBI and ends
        /// with the player's picture, once there is one; right goes round it. Left stops at its first design,
        /// and the third step left in a row there is ALIBI, which nothing else leads to. lefts is how many
        /// there were: whoever calls keeps it, and sets it to 0 when the player does anything else.
        /// </summary>
        public static BoardTop Step(BoardTop current, int direction, bool hasPicture, ref int lefts)
        {
            return (BoardTop)StepBoard((int)Resolve(current), (int)BoardTop.Picture, Tops.Length, direction, hasPicture, ref lefts);
        }

        /// <summary>The base a step leads to (see the top's overload).</summary>
        public static BoardBase Step(BoardBase current, int direction, bool hasPicture, ref int lefts)
        {
            return (BoardBase)StepBoard((int)Resolve(current), (int)BoardBase.Picture, Bases.Length, direction, hasPicture, ref lefts);
        }

        /// <summary>The hat after (+1) or before (-1) the current one, wrapping round.</summary>
        public static HatStyle Next(HatStyle current, int direction)
        {
            return (HatStyle)Round((int)Resolve(current), Hats.Length, direction);
        }

        /// <summary>The jacket after (+1) or before (-1) the current one, wrapping round.</summary>
        public static JacketStyle Next(JacketStyle current, int direction)
        {
            return (JacketStyle)Round((int)Resolve(current), Jackets.Length, direction);
        }

        /// <summary>The pants after (+1) or before (-1) the current ones, wrapping round.</summary>
        public static PantsStyle Next(PantsStyle current, int direction)
        {
            return (PantsStyle)Round((int)Resolve(current), Pants.Length, direction);
        }

        /// <summary>The goggles after (+1) or before (-1) the current ones, wrapping round.</summary>
        public static GoggleStyle Next(GoggleStyle current, int direction)
        {
            return (GoggleStyle)Round((int)Resolve(current), Goggles.Length, direction);
        }

        /// <summary>The gloves after (+1) or before (-1) the current ones, wrapping round.</summary>
        public static GloveStyle Next(GloveStyle current, int direction)
        {
            return (GloveStyle)Round((int)Resolve(current), Gloves.Length, direction);
        }

        /// <summary>The hair after (+1) or before (-1) the current one, wrapping round.</summary>
        public static HairStyle Next(HairStyle current, int direction)
        {
            return (HairStyle)Round((int)Resolve(current), Hairs.Length, direction);
        }

        /// <summary>
        /// Whether these are in the player's colours. What an outfit comes with has its own, and bare eyes
        /// have none to pick.
        /// </summary>
        public static bool HasColors(GoggleStyle goggles) => Resolve(goggles) > GoggleStyle.None;

        public static bool HasColors(GloveStyle gloves) => Resolve(gloves) != GloveStyle.OutfitsOwn;

        public static bool HasColors(HairStyle hair) => Resolve(hair) != HairStyle.OutfitsOwn;

        /// <summary>Whether these pants have anything in the trim's colour. The Classic ones are all of one.</summary>
        public static bool HasTrim(PantsStyle pants) => Resolve(pants) != PantsStyle.Classic;

        /// <summary>
        /// The colour pair after (+1) or before (-1) the one at index. From colours that are no pair
        /// (HatColorIndex gives -1) forward is the first pair and back is the last.
        /// </summary>
        public static int NextHatColor(int index, int direction)
        {
            if (index < 0 || index >= HatColors.Length) return direction < 0 ? HatColors.Length - 1 : 0;
            return Round(index, HatColors.Length, direction);
        }

        /// <summary>Which pair two colours are, or -1 when the player mixed his own.</summary>
        public static int HatColorIndex(uint main, uint trim)
        {
            for (int i = 0; i < HatColors.Length; i++)
            {
                if (HatColors[i].Main == main && HatColors[i].Trim == trim) return i;
            }
            return -1;
        }

        /// <summary>Which of SkinTones a colour is, or -1 for a colour that is none of them.</summary>
        public static int SkinToneIndex(uint rgb) => System.Array.IndexOf(SkinTones, rgb);

        /// <summary>
        /// The tone after (+1) or before (-1) this colour, wrapping round. From a colour that is none of them
        /// the step starts at the default.
        /// </summary>
        public static uint NextSkinTone(uint current, int direction)
        {
            int at = SkinToneIndex(current);
            return SkinTones[Round(at < 0 ? DefaultSkinTone : at, SkinTones.Length, direction)];
        }

        /// <summary>The colour of the mouth in a face of this colour: the same share darker and redder on every one.</summary>
        public static CosmeticColor LipsOf(CosmeticColor skin)
        {
            return new CosmeticColor(skin.R * 0.532f, skin.G * 0.267f, skin.B * 0.283f);
        }

        /// <summary>
        /// The colour of the boots' tongue and trim: a shade of the boot, darker on light boots and
        /// lighter on dark ones, so that it always shows.
        /// </summary>
        public static CosmeticColor TrimOf(CosmeticColor boot)
        {
            float light = 0.3f * boot.R + 0.59f * boot.G + 0.11f * boot.B;
            if (light > 0.35f) return new CosmeticColor(boot.R * 0.5f, boot.G * 0.5f, boot.B * 0.5f);
            const float Toward = 0.38f;
            return new CosmeticColor(boot.R + (0.85f - boot.R) * Toward, boot.G + (0.85f - boot.G) * Toward, boot.B + (0.85f - boot.B) * Toward);
        }

        private static bool IsIn(CosmeticDefinition[] items, int index)
        {
            return index >= 0 && index < items.Length;
        }

        // One on or one back through count things, round the ends
        private static int Round(int current, int count, int direction)
        {
            int step = direction > 0 ? 1 : direction < 0 ? -1 : 0;
            return (current + step + count) % count;
        }

        // Through the designs from 1 on, with picture (its own number) as one more stop after them; 0 is hidden
        private static int StepBoard(int current, int picture, int count, int direction, bool hasPicture, ref int lefts)
        {
            const int Hidden = 0, First = 1;
            if (direction == 0) return current;

            int last = hasPicture ? picture : count - 1;
            if (direction > 0)
            {
                lefts = 0;
                if (current == last || current == picture) return First;
                return current == count - 1 ? picture : current + 1;
            }

            if (current == First)
            {
                if (++lefts < LeftsToAlibi) return First;
                lefts = 0;
                return Hidden;
            }

            lefts = 0;
            if (current == Hidden) return last;
            return current == picture ? count - 1 : current - 1;
        }
    }
}
