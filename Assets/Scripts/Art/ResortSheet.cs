using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>The plain colours of the resort, a square of ResortSheet each. The ones from Lamp on shine at dusk.</summary>
    public enum ResortInk
    {
        White, Cream, Butter, Peach, Pink, Mint, Teal, Sky, Burgundy, Red, Orange, Yellow, Green, Pine, Brown, DarkBrown,
        Honey, Grey, DarkGrey, Charcoal, Stone, StoneDark, StoneLight, Glass, Gold, Purple, Snow, SnowShade, Asphalt, Line, LineYellow, Deck,
        Lamp, Amber, Water, WaterDeep, Foam, Ember, Flame, BulbRed, BulbGreen, BulbBlue,
        /// <summary>Boards with lamplight on them.</summary>
        LampLit
    }

    /// <summary>The pictures of ResortSheet, all of one size: windows, shop windows and walls.</summary>
    public enum ResortTile
    {
        // Windows, two to a picture
        Dark, Curtains, Lit, LitCurtains, Cat, Waver, Plant, Telly, Fairy, TreeWindow, Party, DuckWindow,
        // The glass house's
        GlassDark, GlassLit, GlassHalf, GlassGuests,
        // Shop windows
        Cakes, Boards, Woollies, Toys, Mugs, Clocks,
        // Walls and floors
        Planks, PlanksHoney, StoneWall, Paving, Bricks, DeckBoards,
        /// <summary>The words on the gate.</summary>
        Banner,
        /// <summary>The fronts of balconies, floor and snow included.</summary>
        BalconyHearts, BalconyBars, BalconyIcing
    }

    /// <summary>
    /// One picture for everything built in the resort (ResortArt): a square for each plain colour, the windows, the
    /// walls, the shops' names and the folding signs' jokes, and beside it what of all that shines at dusk. So a whole
    /// block of houses is one mesh in one draw, and a window costs two triangles, whoever stands in it. No engine:
    /// ResortSheetTexture makes the textures.
    /// </summary>
    public static class ResortSheet
    {
        public const int Width = 256, Height = 512;

        /// <summary>One finish for all of it.</summary>
        public const float Smoothness = 0.16f;

        // From the bottom of the picture: two rows of ink squares, the tiles, the names, the signs
        private const int InkSize = 8, InksAcross = Width / InkSize, TilesFrom = 16;
        public const int TileWidth = 64, TileHeight = 32;
        private const int TilesAcross = Width / TileWidth, NamesFrom = TilesFrom + 8 * TileHeight;
        private const int NameWidth = 64, NameHeight = 8, NamesAcross = Width / NameWidth, SignsFrom = NamesFrom + 12 * NameHeight;
        private const int SignWidth = 40, SignHeight = 24, SignsAcross = Width / SignWidth;

        /// <summary>The names the sheet has: the shops', then the apartment houses'.</summary>
        public static int Names => ResortWords.Shops.Length + ResortWords.Houses.Length;

        #region Where things are

        /// <summary>A piece of the picture: its corners in texture space.</summary>
        public readonly struct Piece
        {
            public readonly float U0, V0, U1, V1;

            public Piece(int x, int y, int width, int height)
            {
                U0 = (float)x / Width;
                V0 = (float)y / Height;
                U1 = (float)(x + width) / Width;
                V1 = (float)(y + height) / Height;
            }
        }

        public static Vec2 Of(ResortInk ink)
        {
            int i = (int)ink;
            return new Vec2((i % InksAcross + 0.5f) * InkSize / Width, (i / InksAcross + 0.5f) * InkSize / Height);
        }

        public static Piece Of(ResortTile tile) => new Piece((int)tile % TilesAcross * TileWidth, TilesFrom + (int)tile / TilesAcross * TileHeight, TileWidth, TileHeight);

        /// <summary>A name: 0 up are the shops (ResortWords.ShopOf), after them the houses by their look.</summary>
        public static Piece OfName(int name) => new Piece(name % NamesAcross * NameWidth, NamesFrom + name / NamesAcross * NameHeight, NameWidth, NameHeight);

        public static int HouseName(int look) => ResortWords.Shops.Length + look;

        /// <summary>A folding sign's face (ResortWords.SignOf).</summary>
        public static Piece OfSign(int sign) => new Piece(sign % SignsAcross * SignWidth, SignsFrom + sign / SignsAcross * SignHeight, SignWidth, SignHeight);

        #endregion

        #region Folding a model on to it

        /// <summary>What ResortArt calls the paint of an ink, and the paint whose triangles have their places in the picture already.</summary>
        public const string InkPrefix = "Ink:", SheetPart = "Sheet";

        private static readonly string[] _inkNames = NameInks();

        private static string[] NameInks()
        {
            string[] names = Enum.GetNames(typeof(ResortInk));
            for (int i = 0; i < names.Length; i++) names[i] = InkPrefix + i;
            return names;
        }

        public static string PaintOf(ResortInk ink) => _inkNames[(int)ink];

        /// <summary>All of a model's inks and pictures as the one part SheetPart; anything else in it is left as it is.</summary>
        public static ArtModel Fold(ArtModel model)
        {
            var folded = new ArtModel { Name = model.Name };
            var sheet = new ArtPart { Name = SheetPart, Color = new ArtColor(1f, 1f, 1f), Smoothness = Smoothness };
            folded.Parts.Add(sheet);
            foreach (ArtPart part in model.Parts)
            {
                if (part.Vertices.Count == 0) continue;
                bool ink = part.Name.StartsWith(InkPrefix, StringComparison.Ordinal);
                if (!ink && part.Name != SheetPart)
                {
                    folded.Parts.Add(part);
                    continue;
                }
                sheet.Vertices.AddRange(part.Vertices);
                sheet.Normals.AddRange(part.Normals);
                if (!ink)
                {
                    sheet.Uvs.AddRange(part.Uvs);
                    continue;
                }
                Vec2 at = Of((ResortInk)int.Parse(part.Name.Substring(InkPrefix.Length)));
                for (int i = 0; i < part.Vertices.Count; i++) sheet.Uvs.Add(at);
            }
            return folded;
        }

        /// <summary>Puts a folded piece behind what is in to already: for a model built a piece at a time.</summary>
        public static void Append(ArtModel to, ArtModel piece)
        {
            ArtPart from = piece.Parts[0];
            if (to.Parts.Count == 0) to.Parts.Add(new ArtPart { Name = SheetPart, Color = from.Color, Smoothness = from.Smoothness });
            ArtPart sheet = to.Parts[0];
            sheet.Vertices.AddRange(from.Vertices);
            sheet.Normals.AddRange(from.Normals);
            sheet.Uvs.AddRange(from.Uvs);
        }

        #endregion

        #region Colours

        private static ArtColor Rgb(int hex) => new ArtColor((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        // In the order of ResortInk
        private static readonly int[] Inks =
        {
            0xFFFFFF, 0xFFF1D6, 0xFFD978, 0xFFB98F, 0xFF8FB4, 0x9FE3C4, 0x2FA7A0, 0x8CC9F2, 0x8E2440, 0xE2433A, 0xFF8A2B, 0xFFD02E, 0x3FAE5A, 0x1F6B4A, 0x8A5633, 0x55341F,
            0xD99A55, 0x9AA3AE, 0x5C6470, 0x2C313B, 0x9C958B, 0x6F6A66, 0xC9C3B8, 0x2A4964, 0xE8B93C, 0x7C54C8, 0xF4F8FF, 0xCFDDF2, 0x4A4E59, 0xF1F1EC, 0xFFC93C, 0xB9763F,
            0xFFE9B0, 0xFFC25A, 0x4FE0DA, 0x1C9FB4, 0xE9FFFC, 0xD9482A, 0xFFB03A, 0xFF5147, 0x54E07A, 0x57A8FF, 0xDDA35E
        };

        /// <summary>An ink's colour.</summary>
        public static ArtColor Color(ResortInk ink) => Rgb(Inks[(int)ink]);

        /// <summary>What an ink gives off at the resort's full glow; black for what does not shine.</summary>
        public static ArtColor Glow(ResortInk ink)
        {
            switch (ink)
            {
                case ResortInk.Lamp: return new ArtColor(1f, 0.82f, 0.5f);
                case ResortInk.Amber: return new ArtColor(1f, 0.6f, 0.2f);
                case ResortInk.Water: return new ArtColor(0.1f, 0.62f, 0.58f);
                case ResortInk.WaterDeep: return new ArtColor(0.03f, 0.36f, 0.42f);
                case ResortInk.Foam: return new ArtColor(0.45f, 0.72f, 0.68f);
                case ResortInk.Ember: return new ArtColor(0.9f, 0.22f, 0.05f);
                case ResortInk.Flame: return new ArtColor(1f, 0.55f, 0.1f);
                case ResortInk.BulbRed: return new ArtColor(1f, 0.16f, 0.12f);
                case ResortInk.BulbGreen: return new ArtColor(0.2f, 0.85f, 0.3f);
                case ResortInk.BulbBlue: return new ArtColor(0.2f, 0.5f, 1f);
                case ResortInk.LampLit: return new ArtColor(0.4f, 0.22f, 0.08f);
                default: return ArtColor.Black;
            }
        }

        #endregion

        #region Painting it

        /// <summary>The colours and the glow, Width x Height each, from the bottom left, row by row.</summary>
        public static void Paint(out ArtColor[] colors, out ArtColor[] glow)
        {
            var brush = new Brush();
            foreach (ResortInk ink in Enum.GetValues(typeof(ResortInk)))
            {
                int i = (int)ink;
                brush.At(i % InksAcross * InkSize, i / InksAcross * InkSize);
                brush.Fill(0, 0, InkSize, InkSize, Color(ink), Glow(ink));
            }
            foreach (ResortTile tile in Enum.GetValues(typeof(ResortTile)))
            {
                int i = (int)tile;
                brush.At(i % TilesAcross * TileWidth, TilesFrom + i / TilesAcross * TileHeight);
                PaintTile(brush, tile);
            }
            for (int i = 0; i < Names; i++)
            {
                brush.At(i % NamesAcross * NameWidth, NamesFrom + i / NamesAcross * NameHeight);
                bool house = i >= ResortWords.Shops.Length;
                (int back, int ink) = house ? (0x3A2030, 0xFFE08A) : NameColours[i % NameColours.Length];
                brush.Fill(0, 0, NameWidth, NameHeight, Rgb(back), Rgb(back).Scaled(0.35f));
                brush.Write(house ? ResortWords.Houses[i - ResortWords.Shops.Length] : ResortWords.Shops[i], NameWidth / 2, 1, Rgb(ink), Rgb(ink).Scaled(0.95f));
            }
            for (int i = 0; i < ResortWords.Signs.Length; i++)
            {
                brush.At(i % SignsAcross * SignWidth, SignsFrom + i / SignsAcross * SignHeight);
                (int back, int ink) = SignColours[i % SignColours.Length];
                brush.Fill(0, 0, SignWidth, SignHeight, Rgb(ink), Rgb(ink).Scaled(0.2f));
                brush.Fill(1, 1, SignWidth - 2, SignHeight - 2, Rgb(back), Rgb(back).Scaled(0.35f));
                string[] lines = ResortWords.Signs[i];
                int written = 0;
                foreach (string line in lines) if (line.Length > 0) written++;
                int y = SignHeight - 8 - (ResortWords.SignLines - written) * 3;
                foreach (string line in lines)
                {
                    if (line.Length == 0) continue;
                    brush.Write(line, SignWidth / 2, y, Rgb(ink), Rgb(ink).Scaled(0.35f));
                    y -= 7;
                }
            }
            colors = brush.Colors;
            glow = brush.Lights;
        }

        private static readonly (int Back, int Ink)[] NameColours =
        {
            (0xC93A46, 0xFFF3D0), (0x1F5F7A, 0xFFE27A), (0xF2B62B, 0x5A2A1C), (0x2F7D55, 0xFFFFFF), (0x6A46B5, 0xFFD9F0), (0xFFF1D6, 0xC93A46), (0xE8743A, 0xFFF8E0)
        };

        private static readonly (int Back, int Ink)[] SignColours =
        {
            (0xFFF6DE, 0xC4303C), (0x23303A, 0xFFE46B), (0xFFD43A, 0x3A2436), (0xD6F5EE, 0x17606B), (0xFF7F6B, 0xFFFBEA)
        };

        private static readonly ArtColor WarmGlow = new ArtColor(0.95f, 0.62f, 0.26f), SoftGlow = new ArtColor(0.62f, 0.36f, 0.14f);

        private static void PaintTile(Brush b, ResortTile tile)
        {
            ArtColor black = ArtColor.Black, white = Rgb(0xFFFFFF), frame = Rgb(0xFFF7E8), night = Rgb(0x2B4A68), sheen = Rgb(0x5D86A8);
            switch (tile)
            {
                case ResortTile.Planks: Boards(b, 0x9A5F36, 0x7E4B2A, 0xA96C40, 4); return;
                case ResortTile.PlanksHoney: Boards(b, 0xD89A58, 0xB97E42, 0xE4AD6E, 4); return;
                case ResortTile.DeckBoards: Boards(b, 0xB9804E, 0x8D5D38, 0xC79061, 4); return;
                case ResortTile.StoneWall: Stones(b, 0x8F8A84, 0x6B6764, 0xAAA49B, 8, 13); return;
                case ResortTile.Paving: Stones(b, 0xC7C5C4, 0xB1B0B2, 0xD4D2CF, 8, 16); return;
                case ResortTile.Banner:
                    b.Fill(0, 0, TileWidth, TileHeight, Rgb(0xFFE08A), SoftGlow);
                    b.Fill(2, 2, TileWidth - 4, TileHeight - 4, Rgb(0xA8293C), Rgb(0xA8293C).Scaled(0.35f));
                    for (int i = 0; i < ResortWords.Gate.Length; i++) b.Write(ResortWords.Gate[i], TileWidth / 2, 18 - i * 11, white, WarmGlow);
                    return;
                case ResortTile.BalconyHearts:
                    Boards(b, 0xD89A58, 0xB97E42, 0xE4AD6E, 7);
                    for (int i = 0; i < 5; i++)
                    {
                        int x = 4 + i * 13;
                        ArtColor hole = Rgb(0x7A3B22);
                        b.Fill(x, 15, 2, 3, hole, black);
                        b.Fill(x + 3, 15, 2, 3, hole, black);
                        b.Fill(x, 13, 5, 3, hole, black);
                        b.Fill(x + 1, 11, 3, 2, hole, black);
                        b.Fill(x + 2, 9, 1, 2, hole, black);
                    }
                    Parapet(b, Rgb(0x4A2C1E));
                    return;
                case ResortTile.BalconyBars:
                    b.Fill(0, 0, TileWidth, TileHeight, Rgb(0x5E1C2C), black);
                    for (int i = 0; i < 11; i++) b.Fill(1 + i * 6, 4, 2, 22, Rgb(0xE9B84A), black);
                    b.Fill(0, 14, TileWidth, 2, Rgb(0xE9B84A), black);
                    Parapet(b, white);
                    return;
                case ResortTile.BalconyIcing:
                    b.Fill(0, 0, TileWidth, TileHeight, Rgb(0xD8323C), black);
                    for (int i = 0; i < 8; i++) b.Fill(i * 8, 4, 4, 22, white, black);
                    Parapet(b, white);
                    for (int i = 0; i < 8; i++) b.Fill(i * 8 + 4, 22 - i % 3 * 3, 3, 10, white, black);
                    return;
                case ResortTile.Bricks: Stones(b, 0xB65B45, 0xD9B79E, 0xC76B52, 4, 8); return;
            }
            if (tile >= ResortTile.GlassDark && tile <= ResortTile.GlassGuests)
            {
                // Floor to ceiling, thin dark bars
                ArtColor bar = Rgb(0x222831);
                b.Fill(0, 0, TileWidth, TileHeight, bar, black);
                for (int i = 0; i < 4; i++)
                {
                    bool lit = tile == ResortTile.GlassLit || tile == ResortTile.GlassGuests || tile == ResortTile.GlassHalf && i >= 2;
                    int x = 1 + i * 16;
                    if (lit)
                    {
                        b.Shade(x, 1, 14, 30, Rgb(0xFFDFA0), Rgb(0xFFB55E), WarmGlow, SoftGlow);
                        b.Fill(x, 1, 14, 3, Rgb(0xA86A3C), SoftGlow.Scaled(0.5f));
                    }
                    else
                    {
                        b.Shade(x, 1, 14, 30, Rgb(0x2E5575), Rgb(0x86B4D4), black, black);
                        for (int s = 0; s < 8; s++) b.Fill(x + 3 + s, 10 + s * 2, 2, 2, Rgb(0xA9CDE4), black);
                    }
                }
                if (tile == ResortTile.GlassGuests)
                {
                    Somebody(b, 8, 4, 0x3A2B4A, true);
                    Somebody(b, 39, 4, 0x5A2430, false);
                    Lamp(b, 55, 4);
                }
                return;
            }
            if (tile >= ResortTile.Cakes && tile <= ResortTile.Clocks)
            {
                ShopWindow(b, tile);
                return;
            }

            // Two windows side by side in a pale frame, four panes each
            bool dark = tile == ResortTile.Dark || tile == ResortTile.Curtains || tile == ResortTile.Fairy || tile == ResortTile.Telly;
            b.Fill(0, 0, TileWidth, TileHeight, frame, black);
            for (int w = 0; w < 2; w++)
            {
                int x = 3 + w * 31;
                bool on = !dark && !(tile == ResortTile.Lit && w == 1);
                if (on) b.Shade(x, 4, 27, 25, Rgb(0xFFE6A6), Rgb(0xFFBE66), WarmGlow, SoftGlow);
                else b.Shade(x, 4, 27, 25, night, sheen, black, black);
                if (tile == ResortTile.Curtains || tile == ResortTile.LitCurtains || tile == ResortTile.Waver && w == 1)
                {
                    int cloth = tile == ResortTile.Curtains ? 0x9C5A66 : 0xE0596A;
                    for (int s = 0; s < 25; s++)
                    {
                        int wide = 3 + Math.Max(0, s - 6) / 4;
                        b.Fill(x, 4 + s, wide, 1, Rgb(cloth), on ? SoftGlow.Scaled(0.5f) : black);
                        b.Fill(x + 27 - wide, 4 + s, wide, 1, Rgb(cloth), on ? SoftGlow.Scaled(0.5f) : black);
                    }
                }
            }
            switch (tile)
            {
                case ResortTile.Cat:
                    // Sat on the sill, tail hanging down
                    ArtColor fur = Rgb(0x2A2130);
                    b.Fill(10, 4, 9, 7, fur, black);
                    b.Disc(15, 13, 4, fur, black);
                    b.Fill(11, 16, 2, 3, fur, black);
                    b.Fill(17, 16, 2, 3, fur, black);
                    b.Fill(13, 13, 1, 1, Rgb(0xFFE24A), WarmGlow);
                    b.Fill(17, 13, 1, 1, Rgb(0xFFE24A), WarmGlow);
                    b.Fill(20, 4, 6, 2, fur, black);
                    b.Fill(25, 5, 2, 6, fur, black);
                    Lamp(b, 48, 4);
                    break;
                case ResortTile.Waver:
                    Somebody(b, 16, 4, 0x4A2C52, true);
                    break;
                case ResortTile.Plant:
                    b.Fill(12, 4, 8, 6, Rgb(0xC65A3A), black);
                    for (int i = 0; i < 5; i++) b.Disc(10 + i * 3, 14 + (i & 1) * 4, 3, Rgb(0x2F7D4F), black);
                    Lamp(b, 47, 4);
                    break;
                case ResortTile.Telly:
                    // Somebody has fallen asleep in front of it
                    b.Shade(34, 4, 27, 25, Rgb(0x3C6FB0), Rgb(0x6FA8E8), new ArtColor(0.1f, 0.26f, 0.6f), new ArtColor(0.16f, 0.4f, 0.8f));
                    b.Fill(39, 6, 15, 10, Rgb(0xDDF0FF), new ArtColor(0.4f, 0.65f, 1f));
                    b.Disc(56, 8, 3, Rgb(0x22283A), black);
                    break;
                case ResortTile.Fairy:
                    ResortInk[] bulbs = { ResortInk.BulbRed, ResortInk.Amber, ResortInk.BulbGreen, ResortInk.BulbBlue };
                    for (int i = 0; i < 16; i++) b.Fill(2 + i * 4, 28 - (i % 8 == 3 || i % 8 == 4 ? 4 : i % 8 == 2 || i % 8 == 5 ? 3 : i % 2), 2, 2, Color(bulbs[i & 3]), Glow(bulbs[i & 3]));
                    break;
                case ResortTile.TreeWindow:
                    for (int i = 0; i < 9; i++) b.Fill(47 - (9 - i), 6 + i * 2, (9 - i) * 2, 2, Rgb(0x2C7A48), black);
                    b.Fill(46, 24, 2, 3, Rgb(0xFFE24A), WarmGlow);
                    for (int i = 0; i < 5; i++) b.Fill(41 + (i * 5 + 2) % 12, 7 + i * 3, 2, 2, Rgb(0xFF5147), new ArtColor(1f, 0.2f, 0.12f));
                    Somebody(b, 14, 4, 0x3C3A5C, false);
                    break;
                case ResortTile.Party:
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 9 + i * 15;
                        Somebody(b, x, 1 + (i & 1) * 3, i % 2 == 0 ? 0x5A2C46 : 0x2C4A5A, (i & 1) == 1);
                        for (int s = 0; s < 4; s++) b.Fill(x - 2 + s / 2, 18 + (i & 1) * 3 + s, 4 - s / 2 * 2, 1, Rgb(i % 2 == 0 ? 0x54E07A : 0xFF5C8D), SoftGlow);
                    }
                    break;
                case ResortTile.DuckWindow:
                    // A bath by the window, foam and a duck
                    b.Fill(4, 4, 25, 8, Rgb(0xF4F8FF), SoftGlow.Scaled(0.4f));
                    for (int i = 0; i < 6; i++) b.Disc(6 + i * 4, 12, 2, Rgb(0xFFFFFF), SoftGlow.Scaled(0.5f));
                    b.Disc(17, 16, 3, Rgb(0xFFD02E), SoftGlow);
                    b.Disc(20, 19, 2, Rgb(0xFFD02E), SoftGlow);
                    b.Fill(22, 18, 2, 1, Rgb(0xFF7A1E), black);
                    Somebody(b, 10, 9, 0x8A5633, false);
                    break;
            }
            // The bars across the panes, over whatever is behind them
            for (int w = 0; w < 2; w++)
            {
                int x = 3 + w * 31;
                b.Fill(x + 13, 4, 1, 25, frame, black);
                b.Fill(x, 18, 27, 1, frame, black);
            }
            b.Fill(0, 0, TileWidth, 3, white, black);
            b.Fill(0, 3, TileWidth, 1, Rgb(0xC9BFAE), black);
        }

        // A balcony's floor at the foot of its front, snow along the top
        private static void Parapet(Brush b, ArtColor floor)
        {
            b.Fill(0, 0, TileWidth, 5, floor, ArtColor.Black);
            b.Fill(0, 26, TileWidth, 2, floor, ArtColor.Black);
            b.Fill(0, 28, TileWidth, 4, Rgb(0xF4FAFF), ArtColor.Black);
        }

        private static void ShopWindow(Brush b, ResortTile tile)
        {
            ArtColor black = ArtColor.Black, frame = Rgb(tile == ResortTile.Boards || tile == ResortTile.Clocks ? 0x4A2C1E : 0xFFF1D6);
            b.Fill(0, 0, TileWidth, TileHeight, frame, black);
            b.Shade(2, 3, 60, 27, Rgb(0xFFEBB4), Rgb(0xFFC873), WarmGlow, WarmGlow.Scaled(0.75f));
            b.Fill(2, 3, 60, 3, Rgb(0x9A5F36), SoftGlow.Scaled(0.5f));
            ArtColor lit = SoftGlow.Scaled(0.7f);
            switch (tile)
            {
                case ResortTile.Cakes:
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 6 + i * 14, tall = 5 + (i * 3) % 5;
                        b.Fill(x, 6, 10, tall, Rgb(new[] { 0xFF8FB4, 0x7A452B, 0xFFF1D6, 0x9FE3C4 }[i]), lit);
                        b.Fill(x, 6 + tall, 10, 2, Rgb(0xFFFFFF), lit);
                        b.Fill(x + 1, 5 + tall, 2, 2, Rgb(0xFFFFFF), lit);
                        b.Fill(x + 6, 5 + tall, 2, 2, Rgb(0xFFFFFF), lit);
                        b.Fill(x + 4, 8 + tall, 2, 2, Rgb(0xE2433A), lit);
                    }
                    break;
                case ResortTile.Boards:
                    for (int i = 0; i < 6; i++)
                    {
                        int x = 6 + i * 9;
                        b.Fill(x, 7, 5, 18, Rgb(new[] { 0xE2433A, 0x2FA7A0, 0xFFD02E, 0x7C54C8, 0xFF8A2B, 0x3E7FD0 }[i]), lit);
                        b.Fill(x + 1, 6, 3, 20, Rgb(new[] { 0xE2433A, 0x2FA7A0, 0xFFD02E, 0x7C54C8, 0xFF8A2B, 0x3E7FD0 }[i]), lit);
                        b.Fill(x, 11 + i % 3 * 4, 5, 2, Rgb(0xFFFFFF), lit);
                    }
                    break;
                case ResortTile.Woollies:
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 11 + i * 14;
                        ArtColor wool = Rgb(new[] { 0xE2433A, 0x3E7FD0, 0x3FAE5A, 0xFF8FB4 }[i]);
                        b.Disc(x, 11, 5, wool, lit);
                        b.Fill(x - 5, 6, 11, 4, Rgb(0xFFFFFF), lit);
                        b.Disc(x, 18, 2, Rgb(0xFFFFFF), lit);
                    }
                    for (int i = 0; i < 30; i++) b.Fill(2 + i * 2, 26 - (i % 10 < 5 ? i % 10 : 10 - i % 10) / 2, 2, 2, Rgb(i / 3 % 2 == 0 ? 0xFFD02E : 0xE2433A), lit);
                    break;
                case ResortTile.Toys:
                    for (int i = 0; i < 3; i++)
                    {
                        // Bears, sat in a row
                        int x = 11 + i * 20;
                        ArtColor bear = Rgb(new[] { 0x8A5633, 0xF4F8FF, 0xD99A55 }[i]);
                        b.Disc(x, 10, 5, bear, lit);
                        b.Disc(x, 17, 4, bear, lit);
                        b.Disc(x - 4, 21, 1, bear, lit);
                        b.Disc(x + 4, 21, 1, bear, lit);
                        b.Fill(x - 2, 18, 1, 1, Rgb(0x1E1814), black);
                        b.Fill(x + 2, 18, 1, 1, Rgb(0x1E1814), black);
                        b.Fill(x - 2, 13, 5, 2, Rgb(0xE2433A), lit);
                    }
                    break;
                case ResortTile.Mugs:
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 7 + i * 14;
                        ArtColor mug = Rgb(new[] { 0xE2433A, 0xFFFFFF, 0x2FA7A0, 0xFFD02E }[i]);
                        b.Fill(x, 6, 7, 8, mug, lit);
                        b.Fill(x + 7, 8, 2, 4, mug, lit);
                        for (int s = 0; s < 8; s++) b.Fill(x + 3 + (s / 2 % 2 == 0 ? 0 : 1), 16 + s, 1, 1, Rgb(0xFFFFFF), WarmGlow);
                    }
                    break;
                default:
                    for (int i = 0; i < 4; i++)
                    {
                        // Clocks, none of which agree
                        int x = 10 + i * 15;
                        b.Disc(x, 16, 6, Rgb(new[] { 0x8A5633, 0x2F7D4F, 0xC93A46, 0x3A4B8A }[i]), lit);
                        b.Disc(x, 16, 4, Rgb(0xFFFFFF), WarmGlow);
                        b.Fill(x, 16, 1, 4, Rgb(0x1E1814), black);
                        b.Fill(i % 2 == 0 ? x : x - 3, 16, 4, 1, Rgb(0x1E1814), black);
                        b.Fill(x - 1, 6, 3, 4, Rgb(0xE8B93C), lit);
                    }
                    break;
            }
            b.Fill(31, 2, 2, 29, frame, black);
        }

        // A dark shape against the light, one hand up or not
        private static void Somebody(Brush b, int x, int y, int hex, bool waves)
        {
            ArtColor dark = Rgb(hex);
            b.Fill(x - 4, y, 9, 9, dark, ArtColor.Black);
            b.Disc(x, y + 12, 3, dark, ArtColor.Black);
            if (waves)
            {
                b.Fill(x + 5, y + 6, 2, 8, dark, ArtColor.Black);
                b.Disc(x + 6, y + 15, 1, dark, ArtColor.Black);
            }
        }

        private static void Lamp(Brush b, int x, int y)
        {
            b.Fill(x, y, 1, 9, Rgb(0x5A3A26), ArtColor.Black);
            for (int s = 0; s < 6; s++) b.Fill(x - 4 + s / 2, y + 9 + s, 9 - s / 2 * 2, 1, Rgb(0xFFF6CE), new ArtColor(1f, 0.85f, 0.5f));
        }

        private static void Boards(Brush b, int board, int gap, int light, int high)
        {
            for (int y = 0; y < TileHeight; y += high)
            {
                b.Fill(0, y, TileWidth, high, Rgb(y / high % 2 == 0 ? board : light), ArtColor.Black);
                b.Fill(0, y, TileWidth, 1, Rgb(gap), ArtColor.Black);
                // A knot or an end here and there
                int x = (y * 7 + 11) % TileWidth;
                b.Fill(x, y + 1, 1, high - 1, Rgb(gap), ArtColor.Black);
            }
        }

        private static void Stones(Brush b, int stone, int joint, int light, int high, int wide)
        {
            b.Fill(0, 0, TileWidth, TileHeight, Rgb(joint), ArtColor.Black);
            var random = new ArtRandom(wide * 31 + high);
            for (int row = 0; row * high < TileHeight; row++)
            {
                for (int x = row % 2 == 0 ? 0 : -wide / 2; x < TileWidth; x += wide)
                {
                    int from = Math.Max(0, x), to = Math.Min(TileWidth, x + wide - 1);
                    if (to > from) b.Fill(from, row * high, to - from, high - 1, ArtColor.Lerp(Rgb(stone), Rgb(light), random.Next()), ArtColor.Black);
                }
            }
        }

        // Fills squares of the picture and of its light, from a corner that At sets
        private sealed class Brush
        {
            public readonly ArtColor[] Colors = new ArtColor[Width * Height], Lights = new ArtColor[Width * Height];
            private int _x, _y;

            public void At(int x, int y)
            {
                _x = x;
                _y = y;
            }

            private void Dot(int x, int y, ArtColor color, ArtColor light)
            {
                x += _x;
                y += _y;
                if (x < 0 || y < 0 || x >= Width || y >= Height) return;
                Colors[y * Width + x] = color;
                Lights[y * Width + x] = light;
            }

            public void Fill(int x, int y, int width, int height, ArtColor color, ArtColor light)
            {
                for (int j = 0; j < height; j++) for (int i = 0; i < width; i++) Dot(x + i, y + j, color, light);
            }

            // From one colour at the bottom to another at the top
            public void Shade(int x, int y, int width, int height, ArtColor low, ArtColor high, ArtColor lightLow, ArtColor lightHigh)
            {
                for (int j = 0; j < height; j++)
                {
                    float t = height > 1 ? (float)j / (height - 1) : 0f;
                    Fill(x, y + j, width, 1, ArtColor.Lerp(low, high, t), ArtColor.Lerp(lightLow, lightHigh, t));
                }
            }

            public void Disc(int x, int y, int radius, ArtColor color, ArtColor light)
            {
                for (int j = -radius; j <= radius; j++)
                {
                    for (int i = -radius; i <= radius; i++)
                    {
                        if (i * i + j * j <= radius * radius + 1) Dot(x + i, y + j, color, light);
                    }
                }
            }

            // Block letters with their middle at x and their feet at y
            public void Write(string text, int x, int y, ArtColor color, ArtColor light)
            {
                int left = x - (text.Length * 4 - 1) / 2;
                for (int i = 0; i < text.Length; i++)
                {
                    for (int row = 0; row < 5; row++)
                    {
                        for (int col = 0; col < 3; col++)
                        {
                            if (PropArt.IsLit(text[i], col, row)) Dot(left + i * 4 + col, y + 4 - row, color, light);
                        }
                    }
                }
            }
        }

        #endregion
    }
}
