namespace Shredsquatch.Art
{
    /// <summary>
    /// What is written up in the mountain resort: over the shops, over the breezeways and on the folding signs out
    /// on the pavements. All of it in PropArt's block letters (PropArt.CanWrite), short enough for its board
    /// (ResortSheet draws them), invented, and silly. No engine.
    /// </summary>
    public static class ResortWords
    {
        /// <summary>The most letters in a shop's name, and in a line on a folding sign.</summary>
        public const int NameLetters = 15, SignLetters = 9, SignLines = 3;

        /// <summary>The shops, in the order they come down a boulevard: more than it has.</summary>
        public static readonly string[] Shops =
        {
            "SOCK EXCHANGE", "THE WARM BUN", "MITTEN KITTEN", "WAX AND RELAX", "BOARD STIFF", "THE BIG CHEESE", "KNIT WIT", "FONDUE AND YOU",
            "TOAST OFFICE", "HAT TRICKS", "PIE IN THE SKI", "ICE TO MEET U", "DUCK DEPOT", "ODD SKI SHOP", "EVEN ODDER SKI", "SLOPE SOAP",
            "SCONE AGE", "PLANKS A LOT", "COCOA GO GO", "FLEECE POLICE", "THE LOST SOCK", "MOOSE MOUSSE", "ANTLER MANAGER", "SPOON AND FOG",
            "SNORE STORE", "THE STEAM TEAM", "TOE ZONE", "BRRRGERS", "GRANNY GEAR", "GOGGLE EYES", "SPICE ON ICE", "ANOTHER CAFE",
            "YET ANOTHER ONE", "CRUMBS!", "YAK SHACK", "SLIPPER SLOPE", "PANCAKE FLAT", "TREE HUGGERS", "CUCKOO CLOCKS", "PINE AND DINE",
            "BEARLY OPEN", "NAPS TO GO", "BOOT SCOOT", "SLED BEDS"
        };

        /// <summary>The apartment houses, one for each look, over the way through.</summary>
        public static readonly string[] Houses = { "TALL TIMBERS", "THE GRAND NAP", "GLASS HALF FULL", "GINGERBED LODGE" };

        /// <summary>Over the street where the resort begins.</summary>
        public static readonly string[] Gate = { "WARM WATER", "COLD NOSES" };

        /// <summary>The folding signs, three lines each (a line may be empty).</summary>
        public static readonly string[][] Signs =
        {
            new[] { "SOUP OF", "THE DAY", "SNOW" }, new[] { "DO NOT", "READ THIS", "SIGN" }, new[] { "BUY A HAT", "GET A", "HEAD FREE" },
            new[] { "YES WE", "ARE OPEN", "ISH" }, new[] { "SLOW", "DOWN FOR", "CAKE" }, new[] { "LOST", "ONE LEFT", "MITTEN" },
            new[] { "FOUND", "ONE LEFT", "MITTEN" }, new[] { "OUT FOR", "LUNCH", "SINCE MAY" }, new[] { "MIND", "THE", "SIGN" },
            new[] { "SALE!", "ICE CUBES", "SLIP OFF" }, new[] { "DUCK", "RENTAL", "HOURLY" }, new[] { "BEST SIGN", "ON THE", "STREET" },
            new[] { "SECOND", "BEST SIGN", "SORRY" }, new[] { "BOARDS", "WAXED", "EARS TOO" }, new[] { "HOT COCOA", "NEARLY", "HOT" },
            new[] { "NO SKIING", "INDOORS", "AGAIN" }, new[] { "BIG SALE", "TINY", "PRICES" }, new[] { "OUCH!", "SAID THE", "SIGN" },
            new[] { "SNOW", "ONE SCOOP", "OR TWO" }, new[] { "I FOLD", "UNDER", "PRESSURE" }, new[] { "SOCKS", "FOR YOUR", "TREES" },
            new[] { "BUNS WARM", "HANDS", "COLD" }, new[] { "SPA DAY", "BRING A", "DUCK" }, new[] { "BEWARE", "OF THE", "DISCOUNT" },
            new[] { "WE SELL", "SIGNS", "LIKE THIS" }, new[] { "YOU ARE", "HERE", "NOT THERE" }, new[] { "SNOWMEN", "WELCOME", "NO DRIPS" },
            new[] { "CHEESE", "MORE HOLE", "FOR LESS" }, new[] { "NAP ROOM", "SHHH", "" }, new[] { "TOES", "TOASTED", "HERE" },
            new[] { "NEW SIGN", "PLEASE BE", "NICE" }, new[] { "FREE AIR", "INSIDE", "" }, new[] { "DOG ON", "HOLIDAY", "WOOF" },
            new[] { "MOOSE", "PARKING", "ONLY" }, new[] { "WET FLOOR", "IT IS", "SNOW" }, new[] { "THIS WAY", "THAT WAY", "ANY WAY" }
        };

        /// <summary>The sign for any message number, round and round the list.</summary>
        public static int SignOf(int message) => Wrap(message, Signs.Length);

        /// <summary>The shop for any number (ResortLayout.ShopOf), round and round the list.</summary>
        public static int ShopOf(int number) => Wrap(number, Shops.Length);

        private static int Wrap(int i, int count) => (i % count + count) % count;
    }
}
