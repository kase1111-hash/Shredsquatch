namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The things the animals do that other systems react to (sounds, the HUD, achievements, the
    /// results). Raised through WildlifeEvents. Add new moments at the end.
    /// </summary>
    public enum WildlifeMoment
    {
        FlockFlushed,   // birds burst out of a tree as the rider (or a throw, or the Sasquatch) came close
        HerdAlerted,    // an elk herd's heads come up: they watch the rider go by
        HerdScattered,  // ... and bolt, every elk its own way
        FoxAlerted,     // a fox has seen the rider
        FoxHidden,      // ... and lies curled in the snow, all but invisible
        FoxBolted,      // a fox breaks cover and runs (from hiding, or before it could hide)
        BearAppeared,   // a bear breaks into a run ahead: the chase is on
        BearStumbled,   // a throw tripped the running bear
        BearTagged,     // the rider caught up and tagged it
        BearGotAway,    // the chase ended without a tag
        RabbitAlerted = 10,     // a rabbit by the rider's line has heard the board: it sits up
        RabbitBolted = 11,      // ... and dashes out in front of the rider (or straight off to the side)
        RabbitVanished = 12,    // ... and is gone, nose first into the snow
        MooseWarned = 13,       // a moose has had enough of the rider: head down, a snort and a stamp
        MooseCharged = 14,      // ... and comes for them
        MooseHit = 15,          // ... and knocked them down
        MooseLeft = 16,         // ... and runs off, whether it hit them or not
        OwlFlew = 17,           // an owl left its place, without a sound of its wings
        OwlHooted = 18,         // a brown owl called from its bough
        DogWoofed = 19          // the dog beside the writing in the snow has seen the rider, says so and trots off
    }
}
