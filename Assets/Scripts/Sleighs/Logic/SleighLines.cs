using Shredsquatch.Npc;

namespace Shredsquatch.Sleighs
{
    /// <summary>Who in a sleigh is speaking.</summary>
    public enum SleighCast
    {
        /// <summary>Santa and his elf have their own words at the light show already (PersonLines).</summary>
        Santa,
        Elf,
        Driver,
        Guest,
        /// <summary>On the runners of a dogsled.</summary>
        Musher
    }

    /// <summary>
    /// The words of the people in a sleigh, by what has just happened: the rider comes by (Hello), jumps over them or
    /// lands a trick near them (Cheer), runs into them (Aside), or throws at them (Snowball). Short, and nobody is ever cross.
    /// </summary>
    public static class SleighLines
    {
        private static readonly string[][] DriverTable =
        {
            new[]
            {
                "Evening! Mind the antlers!", "Next ride's in twenty minutes!", "They know the way. I just wave.", "Two reindeer power, this one!",
                "Room for one more! Next time!", "Sleigh coming through! Slowly!", "No brakes? No problem! Whoa!"
            },
            new[] { "Even the reindeer looked up!", "Do that again! They missed it!", "Bravo from the driver's bench!", "Now THAT'S on the tour!" },
            new[] { "Whoa! Easy, team!", "Ha! Wrong side of the road!", "Steady! Everybody still in?", "That's what the bells are for!" },
            new string[0],
            new[] { "Ho! Snow's coming in sideways!", "Straight in the scarf! Ha!", "The reindeer want a turn!", "I'll put that on your ticket!" }
        };

        private static readonly string[][] GuestTable =
        {
            new[]
            {
                "Jingle all the way! Hi!", "Best seat on the mountain!", "We've got a blanket! And cocoa!", "Hello from the slow lane!", "Race you! We're losing!",
                "Left one's called Biscuit!", "Look! A snowboarder! WAVE!", "Are we there yet? I hope not!"
            },
            new[] { "WOW! Right over us!", "Did you SEE that?!", "Ten out of ten! From all of us!", "I spilled my cocoa! Worth it!", "Again! Again!" },
            new[] { "Eep! Hold the blanket!", "Bumper sleighs! Again!", "Was that part of the tour?", "Whee! That was us!" },
            new string[0],
            new[] { "Hee! Snow in my cocoa!", "Got my hat! Good arm!", "No fair, we can't dodge!", "Snowball! In MY sleigh! Ha!" }
        };

        private static readonly string[][] MusherTable =
        {
            new[]
            {
                "On by! Good dogs!", "Morning! All paws, no petrol!", "They pull. I just hold on!", "Hike! Hike! Oh, hello there!",
                "Follow the flags! We do!", "Mind the tails! They wag!", "Best office in the world!", "The front one knows the way. I don't!"
            },
            new[] { "Whoa! The dogs want to try that!", "Every tail up for that one!", "Now that's how you jump a team!", "Good human! Have a biscuit!", "Woohoo! Did you see that, pups?" },
            new[] { "Whoa, team! Easy!", "Steady! Nobody lost a boot?", "On by! That means you too!", "Haw! No, the other haw!" },
            new string[0],
            new[] { "Ha! Now they want to play fetch!", "Don't throw it, they'll bring it back!", "Snow in the snow hat! Good arm!", "Careful, I've got soup up here!" }
        };

        public static int Count(SleighCast cast, PersonMoment moment)
        {
            switch (cast)
            {
                case SleighCast.Santa: return PersonLines.Count(PersonLines.Santa, moment);
                case SleighCast.Elf: return PersonLines.Count(PersonLines.Elves, moment);
                default: return Table(cast)[(int)moment].Length;
            }
        }

        public static string Get(SleighCast cast, PersonMoment moment, int index)
        {
            switch (cast)
            {
                case SleighCast.Santa: return PersonLines.Get(PersonLines.Santa, moment, index);
                case SleighCast.Elf: return PersonLines.Get(PersonLines.Elves, moment, index);
                default: return Table(cast)[(int)moment][index];
            }
        }

        private static string[][] Table(SleighCast cast) => cast == SleighCast.Driver ? DriverTable : cast == SleighCast.Musher ? MusherTable : GuestTable;
    }

    /// <summary>What the HUD says about sleighs.</summary>
    public static class SleighText
    {
        public static string Passed(SleighKind kind) => kind == SleighKind.Santa ? "OUTRAN SANTA!" : kind == SleighKind.Dogs ? "DOGSLED PASSED!" : "SLEIGH PASSED!";

        public static string Over(SleighKind kind) => kind == SleighKind.Santa ? "OVER SANTA'S SLEIGH!" : kind == SleighKind.Dogs ? "OVER THE DOGSLED!" : "OVER THE SLEIGH!";

        public static string Bumped(SleighKind kind) => kind == SleighKind.Dogs ? "MIND THE DOGSLED!" : "MIND THE SLEIGH!";
    }
}
