namespace Shredsquatch.UI
{
    /// <summary>
    /// The cursor over the guide's words: rows of columns words in reading order, and BACK, item number words,
    /// across the last row. Engine-free.
    /// </summary>
    public static class GlossaryGrid
    {
        /// <summary>Where one step lands: dx to the next or last word whatever row it is in, dy (+1 down) to the row under or over.</summary>
        public static int Step(int at, int columns, int words, int dx, int dy)
        {
            int back = words, lastRow = (words - 1) / columns;
            if (dy == 0) return at == back ? back : (at + dx + words) % words;
            if (at == back) return dy > 0 ? 0 : lastRow * columns;
            if (dy < 0) return at < columns ? back : at - columns;
            if (at / columns == lastRow) return back;
            return at + columns < words ? at + columns : words - 1;     // a last row that is not full
        }

        /// <summary>The word a step (-1 or +1) from this one, round the end.</summary>
        public static int Turn(int word, int step, int words) => (word + step + words) % words;
    }
}
