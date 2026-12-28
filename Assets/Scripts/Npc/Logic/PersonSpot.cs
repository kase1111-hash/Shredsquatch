namespace Shredsquatch.Npc
{
    /// <summary>What somebody does at their spot.</summary>
    public enum PersonActivity
    {
        /// <summary>Stands and looks about.</summary>
        Stand,
        /// <summary>Strolls to WalkTo and back, with a rest at either end.</summary>
        Walk,
        /// <summary>Crosses the street to WalkTo and back, when no car is near.</summary>
        Cross,
        /// <summary>Sits on a bench.</summary>
        Sit,
        /// <summary>Warms their hands at a fire.</summary>
        Fire,
        /// <summary>Talks with whoever they face.</summary>
        Chat,
        /// <summary>Stands in a queue.</summary>
        Queue,
        /// <summary>Minds a shop's door or a desk, and waves whoever comes by in.</summary>
        Keeper,
        /// <summary>Sits up to the chest in a hot tub or a hot spring: nothing knocks them over; whoever comes too near rides over them, for they duck under.</summary>
        Soak
    }

    /// <summary>
    /// Somebody's place in the town or the lodge, in course metres (doubles). The same place always comes
    /// back with the same Key and the same Look.
    /// </summary>
    public struct PersonSpot
    {
        public double X, Z;

        /// <summary>The way they face, radians about +Y from +Z (down the hill) toward +X.</summary>
        public float Yaw;

        public PersonActivity Activity;

        /// <summary>The other end of a stroll or a crossing.</summary>
        public double WalkToX, WalkToZ;

        /// <summary>Their clothes, size and voice (PersonLooks).</summary>
        public int Look;

        /// <summary>Whose words they have; a look's own cast, but for a guest who minds something.</summary>
        public PersonCast Cast;

        /// <summary>They sit at a hole in the frozen lake: whoever they are, they have a fisher's words (PersonLines.Fishers).</summary>
        public bool Fishing;

        /// <summary>It is the hiker who stands here (HikerLayout): his words, and finding him counts (HikerEvents).</summary>
        public bool Hiker;

        /// <summary>They are in the mountain resort: a guest there has a guest's words, and one in a hot spring a bather's (PersonLines.SpeakerOf).</summary>
        public bool Resort;

        /// <summary>They are at the light show, to look or to work: whoever they are, they have words about that (PersonLines.ShowGuests, Elves and Santa).</summary>
        public bool Show;

        /// <summary>They stand at a ski jump to watch: their words are about that (PersonLines.JumpGuests).</summary>
        public bool SkiJump;

        /// <summary>They are at the busy top of the mountain (SummitPeopleLayout): they wave, and leave the talking to those with advice.</summary>
        public bool Summit;

        /// <summary>1, 2 or 3: whose turn it is to have something to tell a rider who sets off (AdviceClock), and in whose words. 0: nothing.</summary>
        public byte Advice;
        public AdviceVoice Voice;

        /// <summary>It is Chris in the lodge, who has something on his mind (DogStory).</summary>
        public bool Story;

        public int Key;

        /// <summary>Clear ground beside them, toward -x and toward +x (m): how far they may hop out of the way.</summary>
        public float RoomLeft, RoomRight;

        /// <summary>They stand on a terrace built over the snow, not on the snow itself.</summary>
        public bool Raised;

        /// <summary>Their floor is this far over the ground there (m), and the seat this far over their floor.</summary>
        public float Lift, SeatHeight;
    }
}
