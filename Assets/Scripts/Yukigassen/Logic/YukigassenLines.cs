namespace Shredsquatch.Yukigassen
{
    /// <summary>What one of the throwers has just been given to talk about.</summary>
    public enum YukigassenTopic
    {
        /// <summary>The rider comes into range.</summary>
        Here,
        /// <summary>Their snowball found the rider.</summary>
        GotYou,
        /// <summary>The rider's snowball found them.</summary>
        Hit,
        /// <summary>The rider rode their wall down.</summary>
        Wall,
        /// <summary>No game: somebody hurt is coming by, or the rider is not playing.</summary>
        Truce,
        /// <summary>The rider got away from theirs.</summary>
        Missed
    }

    /// <summary>The words of everybody in a snow gauntlet: short (NpcLines.MaxLength at most), and having the time of their lives, hit or not.</summary>
    public static class YukigassenLines
    {
        public const int TopicCount = 6;

        // By the order of YukigassenTopic
        private static readonly string[][] Table =
        {
            new[] { "Here they come! Ready, aim!", "Snowboarder! Load up!", "Hold it... hold it... NOW!", "For the fort!", "I made this one just for you!" },
            new[] { "BULLSEYE!", "Ha! Right in the goggles!", "Did you SEE that throw?", "One for the snow team!", "Delivery! Sign here!" },
            new[] { "Argh! They got me!", "Oof! Good arm!", "Right in the hat! Ha!", "Tell my snowman... I love him!", "I'm hit! It's freezing!" },
            new[] { "My FORT! I built that!", "Hey! That took all morning!", "Doors! We should build doors!", "Walls don't work! Noted!" },
            new[] { "Hold your fire! Let them by!", "No snowballs! Go, go, go!", "Hi there! Nice day for it!", "Truce! Wave, everybody!" },
            new[] { "Hold still, will you!", "Aw! So close!", "Slippery one, that!", "The wind took it! The wind!" }
        };

        public static int Count(YukigassenTopic topic) => Table[(int)topic].Length;

        public static string Line(YukigassenTopic topic, int index) => Table[(int)topic][index];
    }
}
