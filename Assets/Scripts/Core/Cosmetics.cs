namespace Shredsquatch.Core
{
    /// <summary>The Sasquatch's looks. The choice is saved by number: add new ones at the end.</summary>
    public enum SasquatchSkinType
    {
        Default,        // the brown one, always available
        ClassicYeti,    // 5 km: white fur
        Abominable,     // 5 km: blue-grey
        Golden          // 30 km
    }

    /// <summary>What the board leaves on the snow. Saved by number: add new ones at the end.</summary>
    public enum BoardTrailType
    {
        None,
        Fire,           // 15 km
        Rainbow,        // 20 km
        Lightning       // 25 km
    }

    /// <summary>
    /// The rider's outfit. Saved by number: add new ones at the end. Names in the game are
    /// original: the homages are in the look, never in the words.
    /// </summary>
    public enum RiderSkinType
    {
        Classic,        // the orange jacket the rider has always worn
        ToySoldier,     // a green (or tan, or blue...) plastic soldier; the board is the base it stands on
        SpikyMerc,      // spiky blond hair, a sleeveless dark top and a blade far too big for it
        SnowBunny,      // a pink bunny suit with long ears
        LostHiker,      // red and white stripes, a bobble hat and round glasses
        NeonRad,        // a one-piece neon suit from the golden age of snowboard games
        YuleGrump,      // a mossy, shaggy grouch in a red coat that was never his
        Scrooge         // a top hat, which he has to hold on to, a cape and a cane
    }

    /// <summary>The toy soldier's plastic. Saved by number: add new ones at the end.</summary>
    public enum ToyColor
    {
        Green,
        Tan,
        Blue,
        Grey,
        Red,
        Black
    }

    /// <summary>A colour as plain numbers, so the cosmetics can be defined without the engine.</summary>
    public readonly struct CosmeticColor
    {
        public readonly float R;
        public readonly float G;
        public readonly float B;

        public CosmeticColor(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        /// <summary>From 0xRRGGBB.</summary>
        public static CosmeticColor FromHex(uint rgb)
        {
            return new CosmeticColor(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
        }
    }

    /// <summary>Something the player can pick once a personal-best distance has unlocked it.</summary>
    public abstract class CosmeticDefinition
    {
        public readonly string Name;

        /// <summary>The personal-best distance that unlocks it, in km; 0 is available from the start.</summary>
        public readonly float UnlockKm;

        protected CosmeticDefinition(string name, float unlockKm)
        {
            Name = name;
            UnlockKm = unlockKm;
        }
    }

    /// <summary>
    /// A Sasquatch skin as a set of colours: the project has no skin assets, so a skin is the
    /// same body with its fur and eyes recoloured.
    /// </summary>
    public sealed class SkinDefinition : CosmeticDefinition
    {
        public readonly SasquatchSkinType Type;
        public readonly CosmeticColor Fur;
        public readonly float FurGlow;      // how strongly the fur itself glows (0 = not at all)
        public readonly CosmeticColor Eyes; // saturated, so the glow below keeps its hue when it clips
        public readonly float EyeGlow;

        public SkinDefinition(SasquatchSkinType type, string name, float unlockKm,
            uint fur, float furGlow, uint eyes, float eyeGlow) : base(name, unlockKm)
        {
            Type = type;
            Fur = CosmeticColor.FromHex(fur);
            FurGlow = furGlow;
            Eyes = CosmeticColor.FromHex(eyes);
            EyeGlow = eyeGlow;
        }
    }

    /// <summary>
    /// A board trail, laid behind the board while it is on the snow. What unlocks it and its main
    /// numbers; the layers it is drawn with and all they do are TrailLooks and TrailPainter.
    /// </summary>
    public sealed class TrailDefinition : CosmeticDefinition
    {
        public readonly BoardTrailType Type;
        public readonly CosmeticColor Color;
        public readonly float Glow;         // how brightly it shines beside the others: 1 is the colour itself
        public readonly float Width;        // metres across its main part: the fire's glow, the rainbow's ribbon, one bolt
        public readonly float Seconds;      // how long each stretch of it stays on the snow
        public readonly bool CyclesHue;     // its colours drift through the hues instead of staying put

        public TrailDefinition(BoardTrailType type, string name, float unlockKm,
            uint color, float glow, float width, float seconds, bool cyclesHue = false) : base(name, unlockKm)
        {
            Type = type;
            Color = CosmeticColor.FromHex(color);
            Glow = glow;
            Width = width;
            Seconds = seconds;
            CyclesHue = cyclesHue;
        }
    }

    /// <summary>
    /// A rider outfit: what the settings call it and how it plays. Its look (colours, parts) is
    /// built by the rider's art; this is only what the rest of the game needs to know.
    /// </summary>
    public sealed class RiderSkinDefinition : CosmeticDefinition
    {
        public readonly RiderSkinType Type;

        /// <summary>One short line for the settings hint.</summary>
        public readonly string Blurb;

        /// <summary>Fires plastic pellets in its toy colour instead of throwing snowballs.</summary>
        public readonly bool ShootsPellets;

        /// <summary>The colour setting changes this outfit.</summary>
        public readonly bool UsesToyColor;

        public RiderSkinDefinition(RiderSkinType type, string name, float unlockKm, string blurb,
            bool shootsPellets = false, bool usesToyColor = false) : base(name, unlockKm)
        {
            Type = type;
            Blurb = blurb;
            ShootsPellets = shootsPellets;
            UsesToyColor = usesToyColor;
        }
    }

    /// <summary>One of the toy soldier's plastics, and the pellets it fires.</summary>
    public sealed class ToyColorDefinition : CosmeticDefinition
    {
        public readonly ToyColor Type;

        /// <summary>The plastic itself, as it looks in daylight.</summary>
        public readonly CosmeticColor Plastic;

        /// <summary>A darker shade of it, for seams, straps and the edge of the base.</summary>
        public readonly CosmeticColor Shade;

        public ToyColorDefinition(ToyColor type, string name, uint plastic, uint shade) : base(name, 0f)
        {
            Type = type;
            Plastic = CosmeticColor.FromHex(plastic);
            Shade = CosmeticColor.FromHex(shade);
        }
    }

    /// <summary>
    /// The Sasquatch skins and board trails: which exist, what unlocks them, and how the player
    /// steps through the ones they have. Unlocks follow the best distance alone (the same
    /// distances as PlayerProgress.Unlocks), so an old save needs nothing migrated.
    /// The rider's outfits and the toy colours are all free from the start.
    /// </summary>
    public static class Cosmetics
    {
        /// <summary>Every rider outfit, in enum order (RiderSkins[(int)type] is that type).</summary>
        public static readonly RiderSkinDefinition[] RiderSkins =
        {
            new RiderSkinDefinition(RiderSkinType.Classic, "Classic", 0f, "The jacket and pants you pick. Throws snowballs."),
            new RiderSkinDefinition(RiderSkinType.ToySoldier, "Toy Soldier", 0f,
                "Plastic from helmet to base. Fires pellets in its colour.", shootsPellets: true, usesToyColor: true),
            new RiderSkinDefinition(RiderSkinType.SpikyMerc, "Spiky Merc", 0f, "Big hair, bigger blade. Throws snowballs."),
            new RiderSkinDefinition(RiderSkinType.SnowBunny, "Snow Bunny", 0f, "Pink, fluffy and fast. Throws snowballs."),
            new RiderSkinDefinition(RiderSkinType.LostHiker, "Lost Hiker", 0f, "Stripes, bobble hat, glasses. Hard to miss."),
            new RiderSkinDefinition(RiderSkinType.NeonRad, "Neon Rad", 0f, "A one-piece straight out of 1989."),
            new RiderSkinDefinition(RiderSkinType.YuleGrump, "Yule Grump", 0f, "Hates the holidays. Took the coat anyway."),
            new RiderSkinDefinition(RiderSkinType.Scrooge, "Scrooge", 0f, "Cape, cane and a top hat to hold on to.")
        };

        /// <summary>Every toy colour, in enum order. All are free.</summary>
        public static readonly ToyColorDefinition[] ToyColors =
        {
            // The classic toy-soldier plastics, a touch saturated so they read through fog
            new ToyColorDefinition(ToyColor.Green, "Green", 0x4F7D2E, 0x355620),
            new ToyColorDefinition(ToyColor.Tan, "Tan", 0xC8A56A, 0x8F7447),
            new ToyColorDefinition(ToyColor.Blue, "Blue", 0x3D63B8, 0x283F78),
            new ToyColorDefinition(ToyColor.Grey, "Grey", 0x8A9097, 0x5C6167),
            new ToyColorDefinition(ToyColor.Red, "Red", 0xB8392E, 0x7A251E),
            new ToyColorDefinition(ToyColor.Black, "Black", 0x2A2C30, 0x16171A)
        };

        /// <summary>The definition of an outfit; a value that is not an outfit gives the classic one.</summary>
        public static RiderSkinDefinition RiderSkin(RiderSkinType type)
        {
            return RiderSkins[Index(RiderSkins, (int)type)];
        }

        /// <summary>The definition of a toy colour; a value that is not one gives green.</summary>
        public static ToyColorDefinition Toy(ToyColor type)
        {
            return ToyColors[Index(ToyColors, (int)type)];
        }

        /// <summary>The outfit to wear for a saved choice: the choice while it is one, otherwise the classic one.</summary>
        public static RiderSkinType Resolve(RiderSkinType chosen, float bestDistanceKm)
        {
            return IsValid(RiderSkins, (int)chosen) && IsUnlocked(RiderSkins[(int)chosen], bestDistanceKm)
                ? chosen
                : RiderSkinType.Classic;
        }

        /// <summary>The toy colour for a saved choice: the choice while it is one, otherwise green.</summary>
        public static ToyColor Resolve(ToyColor chosen)
        {
            return IsValid(ToyColors, (int)chosen) ? chosen : ToyColor.Green;
        }

        /// <summary>The outfit after (+1) or before (-1) the current one, wrapping round.</summary>
        public static RiderSkinType Next(RiderSkinType current, int direction, float bestDistanceKm)
        {
            return (RiderSkinType)Step(RiderSkins, (int)Resolve(current, bestDistanceKm), direction, bestDistanceKm);
        }

        /// <summary>The toy colour after (+1) or before (-1) the current one, wrapping round.</summary>
        public static ToyColor Next(ToyColor current, int direction)
        {
            return (ToyColor)Step(ToyColors, (int)Resolve(current), direction, 0f);
        }

        /// <summary>Every skin, in enum order (Skins[(int)type] is that type).</summary>
        public static readonly SkinDefinition[] Skins =
        {
            // The first one is the body as it is built; its colours are the prefab's own
            new SkinDefinition(SasquatchSkinType.Default, "Original", 0f, 0x4D331A, 0f, 0xFF260D, 3f),
            new SkinDefinition(SasquatchSkinType.ClassicYeti, "Classic Yeti", 5f, 0xECEFF4, 0f, 0xFF260D, 3.5f),
            new SkinDefinition(SasquatchSkinType.Abominable, "Abominable", 5f, 0x7F9BB5, 0f, 0x1ABFFF, 3.5f),
            new SkinDefinition(SasquatchSkinType.Golden, "Golden", 30f, 0xE0A82E, 0.25f, 0xFFC21A, 4f)
        };

        /// <summary>Every trail, in enum order. The first is "no trail".</summary>
        public static readonly TrailDefinition[] Trails =
        {
            new TrailDefinition(BoardTrailType.None, "None", 0f, 0x000000, 0f, 0f, 0f),
            new TrailDefinition(BoardTrailType.Fire, "Fire", 15f, 0xFF6A14, 1f, 0.95f, 0.9f),
            new TrailDefinition(BoardTrailType.Rainbow, "Rainbow", 20f, 0xFF4040, 1f, 0.62f, 1.4f, true),
            new TrailDefinition(BoardTrailType.Lightning, "Lightning", 25f, 0xCFEAFF, 1.3f, 0.16f, 0.5f)
        };

        /// <summary>The definition of a skin; a value that is not a skin gives the default one.</summary>
        public static SkinDefinition Skin(SasquatchSkinType type)
        {
            return Skins[Index(Skins, (int)type)];
        }

        /// <summary>The definition of a trail; a value that is not a trail gives "None".</summary>
        public static TrailDefinition Trail(BoardTrailType type)
        {
            return Trails[Index(Trails, (int)type)];
        }

        public static bool IsUnlocked(SasquatchSkinType type, float bestDistanceKm)
        {
            return IsValid(Skins, (int)type) && IsUnlocked(Skins[(int)type], bestDistanceKm);
        }

        public static bool IsUnlocked(BoardTrailType type, float bestDistanceKm)
        {
            return IsValid(Trails, (int)type) && IsUnlocked(Trails[(int)type], bestDistanceKm);
        }

        /// <summary>
        /// The skin to actually wear for a saved choice: the choice itself while it is unlocked,
        /// otherwise the default (a save that was reset, or a number that is no skin).
        /// </summary>
        public static SasquatchSkinType Resolve(SasquatchSkinType chosen, float bestDistanceKm)
        {
            return IsUnlocked(chosen, bestDistanceKm) ? chosen : SasquatchSkinType.Default;
        }

        /// <summary>The trail to actually show for a saved choice (see the skin overload).</summary>
        public static BoardTrailType Resolve(BoardTrailType chosen, float bestDistanceKm)
        {
            return IsUnlocked(chosen, bestDistanceKm) ? chosen : BoardTrailType.None;
        }

        /// <summary>
        /// The unlocked skin after the current one (direction +1) or before it (-1), wrapping
        /// round and skipping the locked ones. With nothing else unlocked it is the current one.
        /// </summary>
        public static SasquatchSkinType Next(SasquatchSkinType current, int direction, float bestDistanceKm)
        {
            return (SasquatchSkinType)Step(Skins, (int)Resolve(current, bestDistanceKm), direction, bestDistanceKm);
        }

        /// <summary>The unlocked trail after or before the current one (see the skin overload).</summary>
        public static BoardTrailType Next(BoardTrailType current, int direction, float bestDistanceKm)
        {
            return (BoardTrailType)Step(Trails, (int)Resolve(current, bestDistanceKm), direction, bestDistanceKm);
        }

        /// <summary>How many of a table's entries the best distance has unlocked (the free first one included).</summary>
        public static int UnlockedCount(CosmeticDefinition[] items, float bestDistanceKm)
        {
            int count = 0;
            for (int i = 0; i < items.Length; i++)
            {
                if (IsUnlocked(items[i], bestDistanceKm)) count++;
            }
            return count;
        }

        /// <summary>The distance of the nearest entry still locked, or 0 when the whole table is unlocked.</summary>
        public static float NextUnlockKm(CosmeticDefinition[] items, float bestDistanceKm)
        {
            float nearest = 0f;
            for (int i = 0; i < items.Length; i++)
            {
                if (IsUnlocked(items[i], bestDistanceKm)) continue;
                if (nearest <= 0f || items[i].UnlockKm < nearest) nearest = items[i].UnlockKm;
            }
            return nearest;
        }

        private static bool IsUnlocked(CosmeticDefinition item, float bestDistanceKm)
        {
            // The same comparison PlayerProgress.RecordRun announces unlocks with. A distance that
            // is not a number unlocks only what is free
            return item.UnlockKm <= 0f || bestDistanceKm >= item.UnlockKm;
        }

        private static bool IsValid(CosmeticDefinition[] items, int index)
        {
            return index >= 0 && index < items.Length;
        }

        private static int Index(CosmeticDefinition[] items, int index)
        {
            return IsValid(items, index) ? index : 0;
        }

        private static int Step(CosmeticDefinition[] items, int current, int direction, float bestDistanceKm)
        {
            if (direction == 0) return current;

            int step = direction > 0 ? 1 : -1;
            int count = items.Length;
            for (int i = 1; i < count; i++)
            {
                int candidate = ((current + step * i) % count + count) % count;
                if (IsUnlocked(items[candidate], bestDistanceKm)) return candidate;
            }

            return current;
        }
    }
}
