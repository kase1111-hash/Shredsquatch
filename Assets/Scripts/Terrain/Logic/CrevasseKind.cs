namespace Shredsquatch.Terrain
{
    /// <summary>What shape a cell of the glacier is torn open in (GlacierLayout.PiecesOf).</summary>
    public enum CrevasseKind : byte
    {
        /// <summary>One long hole down the slope, some with one lip above the other.</summary>
        Slot = 0,

        /// <summary>One long, narrow hole that swings from side to side.</summary>
        Snake = 1,

        /// <summary>A long hole that parts into two, with ice between them that opens down the slope (never up it).</summary>
        Fork = 2,

        /// <summary>Short holes lying across the slope one below the other, by turns to the left and to the right.</summary>
        Ladder = 3,

        /// <summary>One great hole with a bridge of snow over the middle of it, down the slope: a hole on either side of the bridge.</summary>
        Bowl = 4,

        /// <summary>The bergschrund: one long, short-sided hole right across the head of the ice, its upper side the higher one.</summary>
        Schrund = 5
    }
}
