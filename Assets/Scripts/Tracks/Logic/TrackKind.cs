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
        Slide       // a body-wide smear: a fall, a fox's bed, a bear on its belly
    }
}
