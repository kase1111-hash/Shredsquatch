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

    /// <summary>A board trail: a glowing ribbon laid behind the board while it is on the snow.</summary>
    public sealed class TrailDefinition : CosmeticDefinition
    {
        public readonly BoardTrailType Type;
        public readonly CosmeticColor Color;
        public readonly float Glow;         // emission strength: 1 is the colour itself at full brightness
        public readonly float Width;        // metres at the board; it tapers to nothing
        public readonly float Seconds;      // how long each stretch of it stays on the snow
        public readonly bool CyclesHue;     // the colour runs round the hue wheel instead of staying put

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
    /// The Sasquatch skins and board trails: which exist, what unlocks them, and how the player
    /// steps through the ones they have. Unlocks follow the best distance alone (the same
    /// distances as PlayerProgress.Unlocks), so an old save needs nothing migrated.
    /// </summary>
    public static class Cosmetics
    {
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
            // Glow stays near 1: brighter than that only shows with HDR, and without it a
            // saturated colour pushed past 1 clips toward yellow or white
            new TrailDefinition(BoardTrailType.Fire, "Fire", 15f, 0xFF6A14, 1f, 0.45f, 0.9f),
            new TrailDefinition(BoardTrailType.Rainbow, "Rainbow", 20f, 0xFF4040, 1f, 0.4f, 1.4f, true),
            new TrailDefinition(BoardTrailType.Lightning, "Lightning", 25f, 0xCFEAFF, 1.3f, 0.14f, 0.5f)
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
