using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The letters of the ski jump's board, seven dots high and up to five wide: capitals, figures and what a trick's name and a
    /// cheer need. Small letters are written as capitals; what the font does not know stays empty. No engine.
    /// </summary>
    public static class SkiJumpFont
    {
        public const int Height = 7;

        /// <summary>Dots between two letters.</summary>
        public const int Gap = 1;

        // Rows from the top, a '/' between them; every letter as wide as its rows. 'x' is lit.
        private static readonly Dictionary<char, string[]> Letters = Cut(new Dictionary<char, string>
        {
            [' '] = "   /   /   /   /   /   /   ",
            ['A'] = " xxx /x   x/x   x/xxxxx/x   x/x   x/x   x", ['B'] = "xxxx /x   x/x   x/xxxx /x   x/x   x/xxxx ",
            ['C'] = " xxx /x   x/x    /x    /x    /x   x/ xxx ", ['D'] = "xxxx /x   x/x   x/x   x/x   x/x   x/xxxx ",
            ['E'] = "xxxxx/x    /x    /xxxx /x    /x    /xxxxx", ['F'] = "xxxxx/x    /x    /xxxx /x    /x    /x    ",
            ['G'] = " xxx /x   x/x    /x xxx/x   x/x   x/ xxx ", ['H'] = "x   x/x   x/x   x/xxxxx/x   x/x   x/x   x",
            ['I'] = "xxx/ x / x / x / x / x /xxx", ['J'] = "  xxx/   x /   x /   x /   x /x  x / xx  ",
            ['K'] = "x   x/x  x /x x  /xx   /x x  /x  x /x   x", ['L'] = "x    /x    /x    /x    /x    /x    /xxxxx",
            ['M'] = "x   x/xx xx/x x x/x x x/x   x/x   x/x   x", ['N'] = "x   x/xx  x/xx  x/x x x/x  xx/x  xx/x   x",
            ['O'] = " xxx /x   x/x   x/x   x/x   x/x   x/ xxx ", ['P'] = "xxxx /x   x/x   x/xxxx /x    /x    /x    ",
            ['Q'] = " xxx /x   x/x   x/x   x/x x x/x  x / xx x", ['R'] = "xxxx /x   x/x   x/xxxx /x x  /x  x /x   x",
            ['S'] = " xxxx/x    /x    / xxx /    x/    x/xxxx ", ['T'] = "xxxxx/  x  /  x  /  x  /  x  /  x  /  x  ",
            ['U'] = "x   x/x   x/x   x/x   x/x   x/x   x/ xxx ", ['V'] = "x   x/x   x/x   x/x   x/x   x/ x x /  x  ",
            ['W'] = "x   x/x   x/x   x/x x x/x x x/xx xx/x   x", ['X'] = "x   x/x   x/ x x /  x  / x x /x   x/x   x",
            ['Y'] = "x   x/x   x/ x x /  x  /  x  /  x  /  x  ", ['Z'] = "xxxxx/    x/   x /  x  / x   /x    /xxxxx",
            ['0'] = " xxx /x   x/x  xx/x x x/xx  x/x   x/ xxx ", ['1'] = "  x  / xx  /  x  /  x  /  x  /  x  / xxx ",
            ['2'] = " xxx /x   x/    x/   x /  x  / x   /xxxxx", ['3'] = "xxxxx/   x /  x  /   x /    x/x   x/ xxx ",
            ['4'] = "   x /  xx / x x /x  x /xxxxx/   x /   x ", ['5'] = "xxxxx/x    /xxxx /    x/    x/x   x/ xxx ",
            ['6'] = "  xx / x   /x    /xxxx /x   x/x   x/ xxx ", ['7'] = "xxxxx/    x/   x /  x  / x   / x   / x   ",
            ['8'] = " xxx /x   x/x   x/ xxx /x   x/x   x/ xxx ", ['9'] = " xxx /x   x/x   x/ xxxx/    x/   x / xx  ",
            ['!'] = "x/x/x/x/x/ /x", ['?'] = " xxx /x   x/    x/   x /  x  /     /  x  ",
            ['.'] = " / / / / / /x", [','] = "  /  /  /  /  / x/x ", ['\''] = "x/x/ / / / / ", [':'] = " / /x/ / /x/ ",
            ['-'] = "    /    /    /xxxx/    /    /    ", ['+'] = "     /  x  /  x  /xxxxx/  x  /  x  /     ",
            ['/'] = "    x/    x/   x /  x  / x   /x    /x    ", ['&'] = " xx  /x  x /x x  / x   /x x x/x  x / xx x",
            ['*'] = "     /  x  / xxx /xxxxx/ xxx /  x  /     "
        });

        private static Dictionary<char, string[]> Cut(Dictionary<char, string> drawn)
        {
            var cut = new Dictionary<char, string[]>(drawn.Count);
            foreach (KeyValuePair<char, string> letter in drawn) cut.Add(letter.Key, letter.Value.Split('/'));
            return cut;
        }

        private static string[] Of(char c)
        {
            return Letters.TryGetValue(char.ToUpperInvariant(c), out string[] rows) ? rows : Letters[' '];
        }

        public static bool Knows(char c) => Letters.ContainsKey(char.ToUpperInvariant(c));

        /// <summary>True when every letter of a text can be written.</summary>
        public static bool CanWrite(string text)
        {
            if (text == null) return false;
            for (int i = 0; i < text.Length; i++) if (!Knows(text[i])) return false;
            return true;
        }

        /// <summary>How many dots a letter is wide.</summary>
        public static int Width(char c) => Of(c)[0].Length;

        /// <summary>How many dots a text is wide.</summary>
        public static int Width(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int width = -Gap;
            for (int i = 0; i < text.Length; i++) width += Width(text[i]) + Gap;
            return width;
        }

        /// <summary>Is a letter's dot lit? Columns from the left, rows from the top.</summary>
        public static bool IsLit(char c, int column, int row) => Of(c)[row][column] == 'x';
    }
}
