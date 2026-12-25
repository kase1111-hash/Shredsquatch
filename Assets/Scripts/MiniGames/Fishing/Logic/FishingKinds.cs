using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>What may be on the hook. Append only: the best fish of all is kept by its number (PlayerProgress.BestFishKind).</summary>
    public enum FishingCatch
    {
        None = 0,
        Perch = 1,
        Char = 2,
        Trout = 3,
        Burbot = 4,
        Pike = 5,
        /// <summary>The old one from the bottom of the lake: hardly anybody ever sees it.</summary>
        Sturgeon = 6,
        /// <summary>No fish at all.</summary>
        Boot = 7
    }

    /// <summary>The fish of the lake: how often each bites and how heavy it is. Engine-free.</summary>
    public static class FishingKinds
    {
        public const int Count = (int)FishingCatch.Boot + 1;

        private struct Row
        {
            public float Share;
            public int From, To;
        }

        // Shares of the bites, and the weights in grams. Added up they make 1
        private static readonly Row[] Rows =
        {
            new Row(),
            new Row { Share = 0.25f, From = 150, To = 550 },
            new Row { Share = 0.24f, From = 500, To = 2000 },
            new Row { Share = 0.20f, From = 900, To = 4000 },
            new Row { Share = 0.11f, From = 1000, To = 5000 },
            new Row { Share = 0.12f, From = 2200, To = 9000 },
            new Row { Share = 0.02f, From = 10000, To = 18000 },
            new Row { Share = 0.06f, From = 0, To = 0 }
        };

        public static int Lightest(FishingCatch fish) => Rows[(int)fish].From;
        public static int Heaviest(FishingCatch fish) => Rows[(int)fish].To;
        public static float ShareOf(FishingCatch fish) => Rows[(int)fish].Share;

        /// <summary>
        /// One bite. luck: 0 to 1, how well the bait was moved: it is worth a second look at the lake, never a certain fish.
        /// </summary>
        public static FishingCatch Pick(ref ArtRandom random, float luck, bool mayBeBoot, out int grams)
        {
            FishingCatch best = One(ref random, out grams);
            float again = random.Next();
            FishingCatch other = One(ref random, out int heavier);
            if (again < luck && (heavier > grams || best == FishingCatch.Boot))
            {
                best = other;
                grams = heavier;
            }
            if (best == FishingCatch.Boot && !mayBeBoot)
            {
                best = FishingCatch.Perch;
                grams = 300;
            }
            return best;
        }

        private static FishingCatch One(ref ArtRandom random, out int grams)
        {
            float roll = random.Next(), size = random.Next();
            int fish = 1;
            while (fish < Count - 1 && roll >= Rows[fish].Share) roll -= Rows[fish++].Share;
            // Most of a kind are nearer its lightest than its heaviest
            grams = (int)(Rows[fish].From + (Rows[fish].To - Rows[fish].From) * size * size);
            // To the 10 grams that are shown
            grams -= grams % 10;
            return (FishingCatch)fish;
        }

        /// <summary>How long it is, nose to tail (m): a little longer than life, as fish always are.</summary>
        public static float Length(FishingCatch fish, int grams)
        {
            if (fish == FishingCatch.Boot) return 0.34f;
            return 0.46f * MathF.Pow(Math.Max(100, grams) / 1000f, 1f / 3f);
        }

        /// <summary>How hard it pulls, 0 to 1.</summary>
        public static float Strength(int grams) => MathF.Min(1f, MathF.Pow(Math.Max(0, grams) / 10000f, 0.6f));

        public static string Name(FishingCatch fish)
        {
            switch (fish)
            {
                case FishingCatch.Perch: return "PERCH";
                case FishingCatch.Char: return "CHAR";
                case FishingCatch.Trout: return "TROUT";
                case FishingCatch.Burbot: return "BURBOT";
                case FishingCatch.Pike: return "PIKE";
                case FishingCatch.Sturgeon: return "STURGEON";
                case FishingCatch.Boot: return "OLD BOOT";
                default: return string.Empty;
            }
        }
    }
}
