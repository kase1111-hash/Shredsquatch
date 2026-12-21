namespace Shredsquatch.Npc
{
    /// <summary>
    /// What the riders shout: original, corny, family-friendly, one short bubble each (at most
    /// MaxLength characters). Every archetype has lines for every mood.
    /// </summary>
    public static class NpcLines
    {
        public const int MaxLength = 40;
        public const int MoodCount = 4;

        // [archetype][mood][line]; moods in NpcMood order: Chatter, Cheer, Angry, Scared.
        // Constant data, never changed at run time.
        private static readonly string[][][] Table =
        {
            // Neon hot-dogger
            new[]
            {
                new[] { "Hot dog coming through!", "Nice line, rookie!", "Neon never sleeps, baby!" },
                new[] { "Radical air, dude!", "Ten out of ten! Totally!", "Now that's hot-dogging!" },
                new[] { "Hey! Not cool, dude!", "Snow in my headband?! Rude!", "My one-piece! It was fresh!" },
                new[] { "Is that... a yeti?!", "Abort the hot dog! ABORT!", "Big fuzzy guy! Big fuzzy guy!" }
            },
            // Powder bro
            new[]
            {
                new[] { "Pow day, brah!", "Shred the gnar, little dude!", "Flannel power, coming through!" },
                new[] { "Gnarly! You stomped it, brah!", "Whoa! Sick trick, dude!", "So stoked for you, man!" },
                new[] { "Bro! Not the beanie!", "Harsh, brah. Totally harsh.", "Way uncool, little dude!" },
                new[] { "Brah, the yeti is REAL!", "Nope! Nope! Nope! Nope!", "Bail! Bail! Bail!" }
            },
            // Ski instructor
            new[]
            {
                new[] { "Knees bent, eyes downhill!", "Lesson two: style is everything!", "Feel the mountain, people!" },
                new[] { "Textbook! I taught you that!", "A-plus landing, champ!", "That's going in my lesson plan!" },
                new[] { "Hey! Mind the mullet!", "That's ski detention for you!", "Not proper slope manners!" },
                new[] { "Class dismissed! RUN!", "That is NOT in the manual!", "Everybody snowplow! FAST!" }
            },
            // Lodge snob
            new[]
            {
                new[] { "Out of my way, peasant!", "Mummy bought me this mountain.", "My chalet has three hot tubs." },
                new[] { "Hmph. Not bad, commoner.", "Bravo! Simply marvellous!", "Almost as good as me. Almost." },
                new[] { "This jacket is real gold!", "I shall speak to the manager!", "How dare you! Do you know me?" },
                new[] { "Fetch my helicopter! NOW!", "Unhand me, hairy beast!", "Butler! BUTLER!" }
            },
            // Team rival
            new[]
            {
                new[] { "Eat my powder, newbie!", "Try to keep up, slowpoke!", "See you at the bottom!" },
                new[] { "Lucky trick. Pure luck.", "Okay, okay. That was decent.", "Fine. You've got some skills." },
                new[] { "Oh, it is ON now!", "Cheap shot, newbie!", "Rematch! Right now!" },
                new[] { "Truce! TRUCE!", "Every rider for themselves!", "This was not in my contract!" }
            },
            // Old-timer
            new[]
            {
                new[] { "Back in my day, skis were wood!", "Morning, young whippersnapper!", "These hills keep getting steeper!" },
                new[] { "Well, I'll be! Fine jump!", "Ha! That's the spirit, kiddo!", "Reminds me of my glory days!" },
                new[] { "Why, you young rascal!", "Not the good sweater!", "I knitted this myself!" },
                new[] { "Haven't seen one since '58!", "Yeti! Just like the old stories!", "My knees can't outrun that!" }
            },
            // Ski bunny
            new[]
            {
                new[] { "Hi there! Love your style!", "Wheee! Fluffy snow!", "Pastel is a speed, right?" },
                new[] { "Yay! You nailed it!", "Ten sparkles out of ten!", "Ooh, do it again!" },
                new[] { "Hey! I just fluffed my hair!", "Rude! Totally rude!", "Ugh! Snow in my earmuffs!" },
                new[] { "Eek! A giant teddy bear!", "Not cuddly! NOT CUDDLY!", "Somebody hold my board!" }
            },
            // Business mogul
            new[]
            {
                new[] { "Synergy!", "Let's circle back!", "Do you know what these skis cost?" },
                new[] { "Now that's a growth curve!", "Bullish! Very bullish!", "Promote that kid!" },
                new[] { "This suit is tailored!", "I'm billing you for that!", "See you in court, kid!" },
                new[] { "Sell! SELL! SELL!", "That yeti is not on the agenda!", "Somebody call my broker!" }
            }
        };

        // The business mogul's shout as he is mugged for his gold skis: said at once, past the
        // line gate. Constant data, never changed at run time.
        private static readonly string[] MuggedLines =
        {
            "My gold skis! My lawyers!", "Those skis were a tax write-off!", "Hostile takeover! Help!"
        };

        /// <summary>How many lines the business mogul has for being mugged.</summary>
        public static int MuggedCount => MuggedLines.Length;

        /// <summary>The mugged line at index (wrapped).</summary>
        public static string GetMugged(int index)
        {
            int n = MuggedLines.Length;
            index %= n;
            if (index < 0) index += n;
            return MuggedLines[index];
        }

        public static int Count(NpcArchetype archetype, NpcMood mood)
        {
            string[] lines = Lines(archetype, mood);
            return lines != null ? lines.Length : 0;
        }

        /// <summary>The line at index (wrapped), or an empty string when there is none.</summary>
        public static string Get(NpcArchetype archetype, NpcMood mood, int index)
        {
            string[] lines = Lines(archetype, mood);
            if (lines == null || lines.Length == 0) return string.Empty;
            index %= lines.Length;
            if (index < 0) index += lines.Length;
            return lines[index];
        }

        /// <summary>
        /// Which of count lines to say for a roll in [0, 1), never the one said last (avoid)
        /// when there is another to choose.
        /// </summary>
        public static int Pick(int count, double roll, int avoid)
        {
            if (count <= 0) return -1;
            if (count == 1) return 0;
            if (roll < 0) roll = 0;

            bool skip = avoid >= 0 && avoid < count;
            int choices = skip ? count - 1 : count;
            int pick = (int)(roll * choices);
            if (pick >= choices) pick = choices - 1;
            if (skip && pick >= avoid) pick++;
            return pick;
        }

        private static string[] Lines(NpcArchetype archetype, NpcMood mood)
        {
            int a = (int)archetype;
            int m = (int)mood;
            if (a < 0 || a >= Table.Length) return null;
            string[][] moods = Table[a];
            if (m < 0 || m >= moods.Length) return null;
            return moods[m];
        }
    }
}
