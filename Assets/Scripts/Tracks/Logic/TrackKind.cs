namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The kinds of mark left in the snow. Each has its own look (depth, edges, how pale or dark)
    /// in the track palette. Not saved: new kinds may be added anywhere, but keep the names the
    /// animals use (Print, Slide).
    /// </summary>
    public enum TrackKind
    {
        Groove,     // a board or ski edge cut into the snow
        Skid,       // a wide, shallow scrape (braking, sliding sideways)
        Scratch,    // a thin, faint line on ice
        Print,      // one foot's print (the Sasquatch, the animals)
        Slide,      // a body-wide smear: a fall, a fox's bed, a bear on its belly
        Carve,      // a board on its edge: a narrower, deeper cut with the snow thrown up on the outside of the turn
        Skis,       // two parallel ski lines
        Snowmobile, // the patrol's snowmobile: the flat belt of its track with a deeper edge each side, a ski's line outside each
        Runners,    // a sled's or a sleigh's two runners, as far apart as the look is wide: two grooves of their own, untouched snow between
        GiantPrint  // a foot of the Sasquatch's as a sign of it (FirstSigns): deep and in shadow, to be read at full speed
    }
}
