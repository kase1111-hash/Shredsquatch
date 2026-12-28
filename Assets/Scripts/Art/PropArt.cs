using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The toy-box props as engine-free models: snowmen (whole, and the three pieces a hit knocks
    /// them into), trail, warning and info signs lettered in a 3x5 block font, a decorated
    /// Christmas tree and party balloons. Everything stands on y = 0 and faces -Z: uphill, at the
    /// rider coming down. Parts that share a colour share a part, so each prop is a handful of
    /// draw calls.
    /// </summary>
    public static class PropArt
    {
        // Part names the props look up at runtime
        public const string SnowPart = "Snow";
        public const string LatexPart = "Latex";
        /// <summary>For Soft: a ball of even the fewest faces is round, and a box or a six-sided pole keeps its edges.</summary>
        internal const float RoundCrease = 50f;
        public const string LightsRedPart = "LightsRed";
        public const string LightsBluePart = "LightsBlue";
        public const string LightsGoldPart = "LightsGold";
        public const string InkPart = "Ink";
        public const string LettersPart = "Letters";
        public const string SymbolPart = "Symbol";

        public const int SnowmanLooks = 3;
        public const int TrailDifficulties = 4;
        public const int InfoStyles = 7;
        public const int BalloonColourCount = 6;
        public const int BalloonHeights = 3;

        /// <summary>Where a snowman's head sits (its centre) and how tall the whole snowman is.</summary>
        public const float SnowmanHeadY = 1.55f;
        public const float SnowmanHeadRadius = 0.24f;

        /// <summary>The Christmas tree to the tip of its star.</summary>
        public const float TreeHeight = 3.56f;

        // The Christmas tree's colliders, fitted to the model. Shots land on a twelve-sided cone
        // round the branches and bulbs and on a flat box round the star, so a throw beside the
        // narrow top flies on past it; the solid trunk a rider crashes into stays inside the cone
        public const int TreeHullSides = 12;
        public const float TreeHullBaseY = 0.35f;
        public const float TreeHullBaseRadius = 1.3f;       // to the middle of a flat side
        public const float TreeHullTopY = 3.62f;
        public const float TreeStarY = 3.32f;
        public const float TreeStarReach = 0.25f;           // half the star box's width and height
        public const float TreeStarDepth = 0.05f;           // half its depth
        public const float TreeTrunkRadius = 0.4f;
        public const float TreeTrunkHeight = 2.8f;

        /// <summary>Balloon strings meet at the top of the stake, this high above the snow.</summary>
        public const float BalloonTieY = 0.32f;
        public const float BalloonRadius = 0.34f;
        public const float BalloonStretch = 1.18f;

        // Block text: cell sizes (one cell = one fifth of a letter's height)
        public const float TrailCell = 0.055f;
        public const float WarningCell = 0.055f;
        public const float InfoCell = 0.06f, WayCell = 0.1f;

        // Heights of the boards' tops (snow caps included)
        public const float TrailSignTop = 2.0f;
        public const float WarningSignTop = 2.245f;
        public const float InfoSignTop = 1.85f, WaySignTop = 2.35f;

        /// <summary>
        /// How far lettering and symbols stand off the face behind them, at the least. WebGL has no reversed
        /// depth, so with the camera's 0.14 m near plane its 24-bit depth buffer only tells apart
        /// surfaces about distance * distance / 2.35e6 m apart (3 mm at 80 m, 7 mm at 130 m):
        /// anything closer crawls and flickers at riding distance. Kilometres from the world's origin
        /// the rounding of the camera's place adds more.
        /// </summary>
        public const float DecalLift = 0.02f;

        /// <summary>How far a warning sign's yellow face stands in front of its black border.</summary>
        public const float BorderSetBack = 0.03f;

        #region Palette

        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor Pebble = new ArtColor(0.16f, 0.12f, 0.10f);     // coal-dark twigs and pebbles
        private static readonly ArtColor Carrot = new ArtColor(1.00f, 0.50f, 0.10f);
        private static readonly ArtColor Wood = new ArtColor(0.46f, 0.32f, 0.20f);
        private static readonly ArtColor Steel = new ArtColor(0.42f, 0.46f, 0.52f);
        private static readonly ArtColor SignWhite = new ArtColor(0.96f, 0.96f, 0.94f);
        private static readonly ArtColor RunGreen = new ArtColor(0.10f, 0.62f, 0.25f);
        private static readonly ArtColor RunBlue = new ArtColor(0.10f, 0.36f, 0.82f);
        private static readonly ArtColor RunBlack = new ArtColor(0.06f, 0.06f, 0.07f);
        private static readonly ArtColor CautionYellow = new ArtColor(1.00f, 0.80f, 0.10f);
        private static readonly ArtColor DangerRed = new ArtColor(0.85f, 0.10f, 0.10f);
        private static readonly ArtColor HatBlack = new ArtColor(0.09f, 0.09f, 0.11f);
        private static readonly ArtColor Purple = new ArtColor(0.55f, 0.30f, 0.85f);
        private static readonly ArtColor FirGreen = new ArtColor(0.10f, 0.42f, 0.22f);   // more saturated than the forest

        // Scarf and hat per snowman look: red scarf and a top hat, green scarf and a blue bobble
        // hat, a carrot-orange scarf and a purple bobble hat
        private static readonly ArtColor[] ScarfColours = { DangerRed, RunGreen, Carrot };
        private static readonly ArtColor[] HatColours = { HatBlack, RunBlue, Purple };

        private static readonly ArtColor[] BoardColours =
        {
            new ArtColor(0.12f, 0.30f, 0.20f),     // lodge green
            new ArtColor(0.62f, 0.40f, 0.22f),     // timber
            new ArtColor(0.80f, 0.12f, 0.12f),     // patrol red
            new ArtColor(0.12f, 0.36f, 0.78f),     // sky blue
            new ArtColor(1.00f, 0.48f, 0.10f),     // park orange
            new ArtColor(0.66f, 0.22f, 0.12f),     // canyon red
            new ArtColor(0.10f, 0.10f, 0.11f)      // pit black
        };

        private static readonly ArtColor[] LetterColours =
        {
            SignWhite, new ArtColor(0.98f, 0.92f, 0.75f), SignWhite, SignWhite, SignWhite,
            new ArtColor(1.00f, 0.93f, 0.72f), new ArtColor(1.00f, 0.80f, 0.14f)
        };

        /// <summary>Red, yellow, blue, green, pink, purple: one shared material each.</summary>
        private static readonly ArtColor[] BalloonColourTable =
        {
            new ArtColor(0.93f, 0.16f, 0.20f), new ArtColor(1.00f, 0.82f, 0.20f), new ArtColor(0.18f, 0.48f, 0.92f),
            new ArtColor(0.20f, 0.78f, 0.36f), new ArtColor(1.00f, 0.42f, 0.70f), new ArtColor(0.60f, 0.34f, 0.90f)
        };

        // The Christmas lights: red, blue and gold strings (the star is gold too)
        private static readonly ArtColor BulbRed = new ArtColor(1.00f, 0.18f, 0.15f);
        private static readonly ArtColor BulbBlue = new ArtColor(0.25f, 0.55f, 1.00f);
        private static readonly ArtColor BulbGold = new ArtColor(1.00f, 0.80f, 0.25f);

        public static ArtColor BalloonColour(int colour)
        {
            return BalloonColourTable[Wrap(colour, BalloonColourCount)];
        }

        /// <summary>The colour of a string of tree lights (0 red, 1 blue, 2 gold), lit.</summary>
        public static ArtColor TreeLightColour(int light)
        {
            switch (Wrap(light, 3))
            {
                case 0: return BulbRed;
                case 1: return BulbBlue;
                default: return BulbGold;
            }
        }

        public static string TreeLightPart(int light)
        {
            switch (Wrap(light, 3))
            {
                case 0: return LightsRedPart;
                case 1: return LightsBluePart;
                default: return LightsGoldPart;
            }
        }

        #endregion

        #region Block font

        // 3x5 cells per character, the top row first; '1' is lit. A run of lit cells in a row is
        // one quad (two triangles) facing -Z.
        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            ['A'] = "010101111101101", ['B'] = "110101110101110", ['C'] = "011100100100011", ['D'] = "110101101101110",
            ['E'] = "111100110100111", ['F'] = "111100110100100", ['G'] = "011100101101011", ['H'] = "101101111101101",
            ['I'] = "111010010010111", ['J'] = "001001001101010", ['K'] = "101101110101101", ['L'] = "100100100100111",
            ['M'] = "101111111101101", ['N'] = "110101101101101", ['O'] = "010101101101010", ['P'] = "110101110100100",
            ['Q'] = "010101101110011", ['R'] = "110101110101101", ['S'] = "011100010001110", ['T'] = "111010010010010",
            ['U'] = "101101101101111", ['V'] = "101101101101010", ['W'] = "101101111111101", ['X'] = "101101010101101",
            ['Y'] = "101101010010010", ['Z'] = "111001010100111",
            ['0'] = "111101101101111", ['1'] = "010110010010111", ['2'] = "110001010100111", ['3'] = "110001010001110",
            ['4'] = "101101111001001", ['5'] = "111100110001110", ['6'] = "011100111101111", ['7'] = "111001010010010",
            ['8'] = "111101111101111", ['9'] = "111101111001110",
            ['!'] = "010010010000010", ['+'] = "000010111010000", ['-'] = "000000111000000", ['.'] = "000000000000010", [','] = "000000000010100",
            // An arrow to the left or right is a head and a dash, one straight on is a character of its own
            ['<'] = "001010100010001", ['>'] = "100010001010100", ['^'] = "010101000010101"
        };

        /// <summary>Arrows for way-boards, with the gap to the word beside them.</summary>
        public const string ArrowLeft = "<- ", ArrowRight = " ->", ArrowUp = "^";

        /// <summary>A board that points somewhere: lettered larger than the others, for it is read from further off.</summary>
        public static bool IsWayBoard(string text) => text != null && text.IndexOfAny(Heads) >= 0;

        private static readonly char[] Heads = { '<', '>', '^' };

        /// <summary>True when every character of text can be drawn (spaces are gaps).</summary>
        public static bool CanWrite(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = char.ToUpperInvariant(text[i]);
                if (c != ' ' && !Glyphs.ContainsKey(c)) return false;
            }
            return true;
        }

        /// <summary>Is this cell of a character lit? Three columns from the left, five rows from the top: for letters painted into a picture.</summary>
        public static bool IsLit(char c, int column, int row)
        {
            return Glyphs.TryGetValue(char.ToUpperInvariant(c), out string rows) && rows[row * 3 + column] == '1';
        }

        /// <summary>How wide text is in the block font: four cells per character, less the last gap.</summary>
        public static float TextWidth(string text, float cell)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return text.Length * cell * 4f - cell;
        }

        /// <summary>
        /// Lay text on the plane z, centred on x = 0 and y = 0, facing -Z: one quad per run of lit
        /// cells. Characters the font lacks are left as gaps. Returns the width.
        /// </summary>
        public static float BlockText(ModelBuilder b, string text, float cell, float z)
        {
            if (string.IsNullOrEmpty(text)) return 0f;

            float advance = cell * 4f;
            float width = TextWidth(text, cell);
            float x0 = -width * 0.5f;
            var toward = new Vec3(0f, 0f, -1f);

            for (int i = 0; i < text.Length; i++)
            {
                if (!Glyphs.TryGetValue(char.ToUpperInvariant(text[i]), out string rows)) continue;

                for (int row = 0; row < 5; row++)
                {
                    int col = 0;
                    while (col < 3)
                    {
                        if (rows[row * 3 + col] != '1')
                        {
                            col++;
                            continue;
                        }

                        int start = col;
                        while (col < 3 && rows[row * 3 + col] == '1') col++;

                        float left = x0 + i * advance + start * cell;
                        float right = x0 + i * advance + col * cell;
                        float top = (2.5f - row) * cell;
                        float bottom = top - cell;
                        var a = new Vec3(left, bottom, z);
                        var c = new Vec3(right, top, z);
                        b.Triangle(a, new Vec3(right, bottom, z), c, toward);
                        b.Triangle(a, c, new Vec3(left, top, z), toward);
                    }
                }
            }
            return width;
        }

        #endregion

        #region Snowmen

        /// <summary>Where the hat's brim sits: a top hat perches on the crown, a bobble hat pulls down over it.</summary>
        public static float SnowmanHatY(int look)
        {
            return Wrap(look, SnowmanLooks) == 0 ? 1.74f : 1.63f;
        }

        /// <summary>The hat from its brim to its top (a bobble hat to the top of the bobble).</summary>
        public static float SnowmanHatHeight(int look)
        {
            return Wrap(look, SnowmanLooks) == 0 ? 0.27f : 0.315f;
        }

        /// <summary>The top of a standing snowman.</summary>
        public static float SnowmanHeight(int look)
        {
            return SnowmanHatY(look) + SnowmanHatHeight(look);
        }

        /// <summary>
        /// A standing snowman in one model (the way it is drawn until it is hit): two packed
        /// balls, pebble buttons, twig arms, a scarf, a head with a carrot nose and a hat.
        /// </summary>
        public static ArtModel Snowman(int look)
        {
            look = Wrap(look, SnowmanLooks);
            var b = new ModelBuilder("Snowman" + look);

            // Look 2's scarf is carrot orange, so it and the nose are one part
            string scarf = look == 2 ? "Carrot" : "Scarf";
            AddSnowmanBody(b, look, scarf);

            b.Push().Translate(0f, SnowmanHeadY, 0f);
            AddSnowmanHead(b);
            b.Pop();

            // The top hat's red band matches the red scarf; the bobble hats' cuff and bobble are snow white
            b.Push().Translate(0f, SnowmanHatY(look), 0f);
            AddSnowmanHat(b, look, look == 0 ? scarf : SnowPart);
            b.Pop();
            return b.Build();
        }

        /// <summary>The body alone (origin on the snow): what topples when the snowman is hit.</summary>
        public static ArtModel SnowmanBody(int look)
        {
            look = Wrap(look, SnowmanLooks);
            var b = new ModelBuilder("SnowmanBody" + look);
            AddSnowmanBody(b, look, "Scarf");
            return b.Build();
        }

        /// <summary>The head alone, origin at its centre: it flies off and rolls.</summary>
        public static ArtModel SnowmanHead()
        {
            var b = new ModelBuilder("SnowmanHead");
            AddSnowmanHead(b);
            return b.Build();
        }

        /// <summary>The hat alone, origin at the middle of its brim.</summary>
        public static ArtModel SnowmanHat(int look)
        {
            look = Wrap(look, SnowmanLooks);
            var b = new ModelBuilder("SnowmanHat" + look);
            AddSnowmanHat(b, look, look == 0 ? "Band" : SnowPart);
            return b.Build();
        }

        private static void AddSnowmanBody(ModelBuilder b, int look, string scarfPart)
        {
            b.Paint(SnowPart, Snow, 0.3f).Soft(RoundCrease);
            b.Push().Translate(0f, 0.42f, 0f).Scale(1f, 0.9f, 1f).Ball(0.48f, 1, 0.05f, 11 + look).Pop();
            b.Push().Translate(0f, 0.98f, 0f).Ball(0.34f, 1, 0.05f, 12 + look).Pop();

            // Pebble buttons down the front of the middle ball
            b.Paint("Twigs", Pebble, 0.2f);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.85f + i * 0.13f;
                float dy = y - 0.98f;
                float z = -MathF.Sqrt(MathF.Max(0f, 0.34f * 0.34f - dy * dy)) - 0.004f;
                b.Push().Translate(0f, y, z).Ball(0.038f, 0).Pop();
            }

            // Twig arms, each with a forked twig for a hand
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = new Vec3(side * 0.3f, 1.05f, 0f);
                var hand = new Vec3(side * 0.86f, 1.33f, -0.05f);
                b.Tube(shoulder, hand, 0.028f, 0.014f, 4, false, true);
                Vec3 fork = Vec3.Lerp(shoulder, hand, 0.7f);
                b.Tube(fork, fork + new Vec3(side * 0.12f, 0.16f, 0f), 0.014f, 0.007f, 3, false, true);
            }

            // A scarf round the neck and its tail down the front
            b.Paint(scarfPart, ScarfColours[look], 0.12f);
            b.Tube(new Vec3(0f, 1.2f, 0f), new Vec3(0f, 1.32f, 0f), 0.255f, 0.235f, 10, false, false);
            b.Push().Translate(0.1f, 1.09f, -0.315f).RotateX(22f).Box(0.11f, 0.26f, 0.035f).Pop();
        }

        private static void AddSnowmanHead(ModelBuilder b)
        {
            const float r = SnowmanHeadRadius;
            b.Paint(SnowPart, Snow, 0.3f).Soft(RoundCrease).Ball(r, 1, 0.04f, 21);

            // The carrot sticks out of the front
            b.Paint("Carrot", Carrot, 0.3f);
            b.Push().Translate(0f, -0.01f, -0.22f).RotateX(-90f).Cone(0.045f, 0f, 0.24f, 6, true, false).Pop();

            // Pebble eyes and a smile
            b.Paint("Twigs", Pebble, 0.2f);
            b.Push().Translate(-0.08f, 0.07f, -0.205f).Ball(0.032f, 0).Pop();
            b.Push().Translate(0.08f, 0.07f, -0.205f).Ball(0.032f, 0).Pop();
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 0.045f;
                float y = -0.085f + 0.012f * i * i;
                float z = -(MathF.Sqrt(MathF.Max(0f, r * r - x * x - y * y)) - 0.008f);
                b.Push().Translate(x, y, z).Box(0.03f, 0.03f, 0.03f).Pop();
            }
        }

        private static void AddSnowmanHat(ModelBuilder b, int look, string trimPart)
        {
            if (look == 0)
            {
                // A top hat with a red band
                b.Paint("Hat", HatColours[0], 0.35f);
                b.Tube(new Vec3(0f, 0f, 0f), new Vec3(0f, 0.025f, 0f), 0.27f, 0.27f, 12);
                b.Tube(new Vec3(0f, 0.025f, 0f), new Vec3(0f, 0.27f, 0f), 0.16f, 0.175f, 12);
                b.Paint(trimPart, DangerRed, 0.12f);
                b.Tube(new Vec3(0f, 0.03f, 0f), new Vec3(0f, 0.085f, 0f), 0.172f, 0.172f, 12, false, false);
                return;
            }

            // A knitted bobble hat with a white cuff and bobble
            b.Paint("Hat", HatColours[look], 0.12f);
            b.Push().Translate(0f, 0.05f, 0f).Cone(0.235f, 0.1f, 0.16f, 10, false, true).Pop();
            b.Paint(trimPart, Snow, 0.3f);
            b.Tube(new Vec3(0f, -0.01f, 0f), new Vec3(0f, 0.06f, 0f), 0.245f, 0.24f, 10, true, false);
            b.Push().Translate(0f, 0.25f, 0f).Ball(0.065f, 1, 0.15f, 2).Pop();
        }

        #endregion

        #region Signs

        /// <summary>Width of a trail sign's board for its word.</summary>
        public static float TrailSignWidth(string word)
        {
            return MathF.Max(0.86f, TextWidth(word, TrailCell) + 0.32f);
        }

        /// <summary>Width of a warning sign: its word's plank or the diamond, whichever is wider.</summary>
        public static float WarningSignWidth(string word)
        {
            return MathF.Max(0.99f, WarningPlankWidth(word) + 0.06f);
        }

        /// <summary>The cell an info board is lettered in, and how high its top is (m): a way-board's are larger.</summary>
        public static float InfoCellOf(string text) => IsWayBoard(text) ? WayCell : InfoCell;

        public static float InfoTopOf(string text) => IsWayBoard(text) ? WaySignTop : InfoSignTop;

        /// <summary>Width of an info board for its text.</summary>
        public static float InfoSignWidth(string text)
        {
            return MathF.Max(1.0f, TextWidth(text, InfoCellOf(text)) + 0.4f);
        }

        private static float WarningPlankWidth(string word)
        {
            return MathF.Max(0.62f, TextWidth(word, WarningCell) + 0.26f);
        }

        /// <summary>
        /// A trail sign: a white board on two timber posts with the difficulty symbol (0 green
        /// circle, 1 blue square, 2 black diamond, 3 double black diamond) over the run's kind word.
        /// </summary>
        public static ArtModel TrailSign(int difficulty, string word)
        {
            difficulty = Wrap(difficulty, TrailDifficulties);
            var b = new ModelBuilder("TrailSign" + difficulty + "_" + word);
            float width = TrailSignWidth(word);
            const float boardZ = -0.03f;
            const float face = boardZ - 0.025f;
            const float raised = face - DecalLift;      // the front of the symbol and the letters
            const float symbolY = 1.62f;

            b.Paint("Post", Wood, 0.15f).Texture(ArtTexture.Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * (width * 0.5f - 0.12f), 0.875f, 0.045f).Box(0.1f, 2.15f, 0.1f).Pop();
            }

            // The board and the snow lying on it (near enough the same white to share a material)
            b.Paint("Board", SignWhite, 0.3f);
            b.Push().Translate(0f, 1.45f, boardZ).Box(width, 1.0f, 0.05f).Pop();
            b.Push().Translate(0f, 1.975f, boardZ).Box(width + 0.05f, 0.05f, 0.1f).Pop();

            // Black symbols share the letters' ink
            ArtColor ink = RunBlack;
            if (difficulty == 0) b.Paint(SymbolPart, RunGreen, 0.3f);
            else if (difficulty == 1) b.Paint(SymbolPart, RunBlue, 0.3f);
            else b.Paint(InkPart, ink, 0.3f);

            // Raised plates on the board, their fronts clear of it
            const float plate = (face + raised) * 0.5f;
            switch (difficulty)
            {
                case 0:
                    b.Tube(new Vec3(0f, symbolY, raised), new Vec3(0f, symbolY, face), 0.2f, 0.2f, 16, true, false);
                    break;
                case 1:
                    b.Push().Translate(0f, symbolY, plate).Box(0.36f, 0.36f, DecalLift).Pop();
                    break;
                case 2:
                    b.Push().Translate(0f, symbolY, plate).RotateZ(45f).Box(0.3f, 0.3f, DecalLift).Pop();
                    break;
                default:
                    b.Push().Translate(-0.15f, symbolY, plate).RotateZ(45f).Box(0.2f, 0.2f, DecalLift).Pop();
                    b.Push().Translate(0.15f, symbolY, plate).RotateZ(45f).Box(0.2f, 0.2f, DecalLift).Pop();
                    break;
            }

            b.Paint(InkPart, ink, 0.3f);
            b.Push().Translate(0f, 1.2f, 0f);
            BlockText(b, word, TrailCell, raised);
            b.Pop();
            return b.Build();
        }

        /// <summary>
        /// A warning sign: a black-bordered caution-yellow diamond with an exclamation mark on a
        /// steel post, the word on a yellow plank below it. The yellow glows faintly so it reads
        /// in the dusk and on the glacier at night.
        /// </summary>
        public static ArtModel WarningSign(string word)
        {
            var b = new ModelBuilder("WarningSign_" + word);
            float plank = WarningPlankWidth(word);
            const float diamondY = 1.75f;
            const float plankY = 0.98f;

            b.Paint("Post", Steel, 0.5f, 0.4f);
            b.Tube(new Vec3(0f, -0.25f, 0.05f), new Vec3(0f, diamondY, 0.05f), 0.04f, 0.04f, 6, false, true);
            if (plank > 1.15f)
            {
                // A long plank stands on legs of its own
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (plank * 0.5f - 0.1f);
                    b.Tube(new Vec3(x, -0.25f, 0.05f), new Vec3(x, plankY + 0.18f, 0.05f), 0.03f, 0.03f, 6, false, true);
                }
            }

            // Front to back: the black "!" and letters, the yellow face, the black border. The
            // yellow runs back into the border, so no gap shows between them from the side
            const float border = -0.015f;
            const float yellow = border - BorderSetBack;
            const float ink = yellow - DecalLift;
            const float faceBack = -0.01f;

            // The border, the plank's frame, the "!" and the letters are all the same black
            b.Paint(InkPart, RunBlack, 0.3f);
            b.Push().Translate(0f, diamondY, 0f).RotateZ(45f).Box(0.7f, 0.7f, -2f * border).Pop();
            b.Push().Translate(0f, plankY, 0f).Box(plank + 0.06f, 0.42f, -2f * border).Pop();
            b.Push().Translate(0f, diamondY + 0.06f, (ink + yellow) * 0.5f).Box(0.08f, 0.3f, DecalLift).Pop();
            b.Push().Translate(0f, diamondY - 0.19f, (ink + yellow) * 0.5f).Box(0.08f, 0.08f, DecalLift).Pop();
            b.Push().Translate(0f, plankY, 0f);
            BlockText(b, word, WarningCell, ink);
            b.Pop();

            b.Paint("Face", CautionYellow, CautionYellow.Scaled(0.12f), 0.3f);
            b.Push().Translate(0f, diamondY, (yellow + faceBack) * 0.5f).RotateZ(45f).Box(0.62f, 0.62f, faceBack - yellow).Pop();
            b.Push().Translate(0f, plankY, (yellow + faceBack) * 0.5f).Box(plank, 0.36f, faceBack - yellow).Pop();
            return b.Build();
        }

        /// <summary>
        /// An info board on two timber posts with snow along its top: 0 lodge green, 1 timber,
        /// 2 patrol red, 3 sky blue, 4 park orange, lettered in white (cream on timber); 5 canyon red in cream,
        /// 6 pit black in yellow. A way-board (IsWayBoard) is larger and stands higher.
        /// </summary>
        public static ArtModel InfoSign(string text, int style)
        {
            style = Wrap(style, InfoStyles);
            var b = new ModelBuilder("InfoSign" + style + "_" + text);
            float width = InfoSignWidth(text);
            float cell = InfoCellOf(text), tall = cell / InfoCell * 0.5f, top = InfoTopOf(text), boardY = top - 0.05f - tall * 0.5f;
            const float boardZ = -0.03f;

            b.Paint("Post", Wood, 0.15f).Texture(ArtTexture.Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * (width * 0.5f - 0.14f), top * 0.5f - 0.1f, 0.05f).Box(0.11f, top + 0.2f, 0.11f).Pop();
            }

            b.Paint("Board", BoardColours[style], 0.3f).Texture(ArtTexture.Wood);
            b.Push().Translate(0f, boardY, boardZ).Box(width, tall, 0.05f).Pop();

            // The letters and the snow on top are both near white
            b.Paint(LettersPart, LetterColours[style], 0.3f);
            b.Push().Translate(0f, top - 0.025f, boardZ).Box(width + 0.05f, 0.05f, 0.1f).Pop();
            b.Push().Translate(0f, boardY, 0f);
            BlockText(b, text, cell, boardZ - 0.025f - DecalLift);
            b.Pop();
            return b.Build();
        }

        #endregion

        #region Christmas tree and balloons

        /// <summary>
        /// A 3.5 m decorated fir: four tiers of needles, strings of red, blue and gold bulbs (each
        /// colour its own part, so its lights can twinkle and go out), a gold star and two gifts.
        /// </summary>
        public static ArtModel ChristmasTree()
        {
            var b = new ModelBuilder("ChristmasTree");
            float[] radius = { 1.15f, 0.92f, 0.68f, 0.44f };
            float[] baseY = { 0.4f, 1.05f, 1.65f, 2.2f };
            float[] tall = { 1.1f, 1.0f, 0.9f, 1.05f };
            const int tiers = 4;

            b.Paint("Needles", FirGreen, 0.2f);
            b.Tube(Vec3.Zero, new Vec3(0f, 0.5f, 0f), 0.13f, 0.11f, 6, true, false);
            for (int i = 0; i < tiers; i++)
            {
                bool last = i == tiers - 1;
                b.Push().Translate(0f, baseY[i], 0f).RotateY(i * 20f)
                    .Cone(radius[i], last ? 0f : radius[i] * 0.3f, tall[i], 9, true, false).Pop();
            }

            // Bulbs round each tier's hem and halfway up it, the colours in turn
            int bulb = 0;
            for (int i = 0; i < tiers; i++)
            {
                float top = i == tiers - 1 ? 0f : radius[i] * 0.3f;
                for (int ring = 0; ring < 2; ring++)
                {
                    float up = ring == 0 ? 0.08f : tall[i] * 0.45f;
                    float at = radius[i] + (top - radius[i]) * (up / tall[i]);
                    int count = ring == 0 ? 9 - i : 6 - i;
                    for (int k = 0; k < count; k++)
                    {
                        float angle = (k + 0.5f * ring) * 2f * MathF.PI / count + i * 0.45f;
                        float r = at + 0.035f;
                        var position = new Vec3(MathF.Sin(angle) * r, baseY[i] + up, MathF.Cos(angle) * r);
                        int light = bulb++ % 3;
                        ArtColor colour = TreeLightColour(light);
                        b.Paint(TreeLightPart(light), colour, colour, 0.6f);
                        Bulb(b, position, 0.075f);
                    }
                }
            }

            // The star, gold like the gold string
            b.Paint(LightsGoldPart, BulbGold, BulbGold, 0.6f);
            for (int i = 0; i < 5; i++)
            {
                b.Push().Translate(0f, TreeStarY, 0f).RotateZ(i * 72f).Translate(0f, 0.07f, 0f).Scale(1f, 1f, 0.4f)
                    .Cone(0.075f, 0f, 0.17f, 4, false, false).Pop();
            }
            b.Push().Translate(0f, TreeStarY, 0f).Scale(1f, 1f, 0.55f).Ball(0.08f, 0).Pop();

            // Two gifts out in front of the lowest branches
            b.Paint("Gifts", DangerRed, 0.45f);
            b.Push().Translate(0.62f, 0.16f, -1.18f).RotateY(15f).Box(0.32f, 0.32f, 0.32f).Pop();
            b.Push().Translate(-0.75f, 0.12f, -0.98f).RotateY(-22f).Box(0.38f, 0.24f, 0.28f).Pop();
            return b.Build();
        }

        /// <summary>
        /// How far the tree's shot cone reaches from its axis at height y (0 below or above it):
        /// to the middle of a flat side, or with corner to the edge between two sides.
        /// </summary>
        public static float TreeHullRadius(float y, bool corner = false)
        {
            if (y < TreeHullBaseY || y > TreeHullTopY) return 0f;
            float side = TreeHullBaseRadius * (TreeHullTopY - y) / (TreeHullTopY - TreeHullBaseY);
            return corner ? side / MathF.Cos(MathF.PI / TreeHullSides) : side;
        }

        /// <summary>Corner i of the shot cone's base (0 to TreeHullSides - 1); its apex is (0, TreeHullTopY, 0).</summary>
        public static Vec3 TreeHullCorner(int i)
        {
            float angle = Wrap(i, TreeHullSides) * 2f * MathF.PI / TreeHullSides;
            float r = TreeHullRadius(TreeHullBaseY, true);
            return new Vec3(MathF.Sin(angle) * r, TreeHullBaseY, MathF.Cos(angle) * r);
        }

        // An 8-triangle bulb: two four-sided cones base to base
        private static void Bulb(ModelBuilder b, Vec3 at, float radius)
        {
            b.Push().Translate(at.X, at.Y, at.Z);
            b.Cone(radius, 0f, radius * 1.3f, 4, false, false);
            b.Push().RotateX(180f).Cone(radius, 0f, radius * 1.6f, 4, false, false).Pop();
            b.Pop();
        }

        /// <summary>A balloon's centre above the tie point, for height 0 (low) to 2 (high).</summary>
        public static float BalloonCentre(int height)
        {
            return 1.5f + 0.25f * Wrap(height, BalloonHeights);
        }

        /// <summary>
        /// One party balloon, origin at the knot where its ribbon is tied (the top of the stake),
        /// floating straight up. The balloon, its knot and its curly ribbon are one part in the
        /// balloon's colour, so a balloon is one draw call.
        /// </summary>
        public static ArtModel Balloon(int colour, int height)
        {
            colour = Wrap(colour, BalloonColourCount);
            height = Wrap(height, BalloonHeights);
            var b = new ModelBuilder("Balloon" + colour + "_" + height);
            ArtColor c = BalloonColourTable[colour];
            float centre = BalloonCentre(height);
            float bottom = centre - BalloonRadius * BalloonStretch;

            b.Paint(LatexPart, c, c.Scaled(0.12f), 0.7f).Soft(RoundCrease);
            b.Push().Translate(0f, centre, 0f).Scale(1f, BalloonStretch, 1f).Ball(BalloonRadius, 1).Pop();
            b.Push().Translate(0f, bottom - 0.055f, 0f).Cone(0.022f, 0.05f, 0.065f, 5).Pop();

            // A curly ribbon down to the stake
            const int segments = 4;
            float length = bottom - 0.05f;
            for (int k = 0; k < segments; k++)
            {
                b.Tube(RibbonPoint(k, segments, length), RibbonPoint(k + 1, segments, length), 0.012f, 0.012f, 3, false, false);
            }
            return b.Build();
        }

        private static Vec3 RibbonPoint(int k, int segments, float length)
        {
            float wiggle = k == 0 || k == segments ? 0f : 0.035f;
            return new Vec3(wiggle * MathF.Sin(k * 1.9f), length * k / segments, wiggle * MathF.Cos(k * 1.3f));
        }

        /// <summary>The wooden stake a bunch of balloons is tied to, its top at BalloonTieY.</summary>
        public static ArtModel BalloonStake()
        {
            var b = new ModelBuilder("BalloonStake");
            b.Paint("Peg", Wood, 0.2f);
            b.Push().Translate(0f, 0.12f, 0f).Box(0.07f, 0.44f, 0.07f).Pop();
            b.Push().Translate(0f, BalloonTieY, 0f).Ball(0.045f, 0).Pop();
            return b.Build();
        }

        /// <summary>A chip of snow or confetti for the little bursts props make (1 m across: scale it).</summary>
        public static ArtModel Bit()
        {
            return new ModelBuilder("PropBit").Paint("Bit", Snow, 0.3f).Box(1f, 1f, 0.35f).Build();
        }

        #endregion

        private static int Wrap(int value, int count)
        {
            return ((value % count) + count) % count;
        }
    }
}
