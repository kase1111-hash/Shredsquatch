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
            // Ski-school kid
            new[]
            {
                new[] { "Pizza! French fries! PIZZA!", "My class went THAT way!", "I'm faster than my teacher!" },
                new[] { "Again! Again! Do it AGAIN!", "Whoa! Are you a superhero?", "I'm telling my whole class!" },
                new[] { "No fair! I wasn't ready!", "Teacher! TEACHER!", "Hey! That went down my neck!" },
                new[] { "It's fuzzier than my grandpa!", "I want hot cocoa! NOW!", "Is it snack time? For IT?!" }
            },
            // Wobbly beginner
            new[]
            {
                new[] { "Which one's the brake?", "Day one! I'm basically a pro!", "How do you turn these things?" },
                new[] { "You can do that ON PURPOSE?!", "Teach me! Slowly, please!", "My duck is very impressed!" },
                new[] { "I was almost balanced!", "Hey! Mind the duck!", "That's not helping my wobble!" },
                new[] { "Is THAT the ski instructor?!", "Paddle, ducky! PADDLE!", "I'd like to go back to bed!" }
            },
            // Retro racer
            new[]
            {
                new[] { "On your left! Always on your left!", "New record! Probably!", "Aerodynamic since breakfast!" },
                new[] { "Gold medal form, champ!", "Slow-motion replay, please!", "The judges all say WOW!" },
                new[] { "You cost me half a second!", "Snow on my speed suit? Drag!", "I demand a second run!" },
                new[] { "Now THAT is a fast starter!", "Personal best, coming up!", "It's gaining! Tuck! TUCK!" }
            },
            // Dinosaur
            new[]
            {
                new[] { "My arms are too short for poles!", "Rawr! That means good morning!", "Extinct? Me? Not on this hill!" },
                new[] { "Two tiny thumbs up!", "Dino-mite! Simply dino-mite!", "That one shook my tail!" },
                new[] { "Not the good spikes!", "Careful! It's a rental!", "Mind the tail, mammal!" },
                new[] { "Is that YOUR costume?!", "I only eat salad! SALAD!", "Mammals are scary! RUN!" }
            },
            // Sled kid
            new[]
            {
                new[] { "Is it lunch? One more run!", "Captain Whoosh is my sled!", "Mum says ten more minutes!" },
                new[] { "Whoa! Do my sled next!", "I'm drawing that at school!", "That was higher than our house!" },
                new[] { "You got my good mitten!", "Oi! Sleds go first!", "I'm telling Captain Whoosh!" },
                new[] { "Faster, Captain! FASTER!", "Is it a big dog? NOT A DOG!", "I'm dragging my feet for nobody!" }
            },
            // Tube twirler
            new[]
            {
                new[] { "Which way is down? All of them!", "Hello! Goodbye! Hello again!", "I steer with my feelings!" },
                new[] { "I saw that! Twice! Going round!", "Dizzy AND impressed!", "Spin to win, friend!" },
                new[] { "Hey! I can't even dodge!", "Who threw that? I'll be back round!", "If this springs a leak, I'll sulk!" },
                new[] { "Fuzzy! Tree! Fuzzy! Tree! FUZZY!", "It keeps coming round again!", "Somebody spin me the other way!" }
            },
            // Toboggan team
            new[]
            {
                new[] { "Lean left! Your OTHER left!", "Hands up for the fast bit!", "We brought sandwiches!" },
                new[] { "Did you see that, sprout? WOW!", "The front seat gives you a ten!", "We'd wave, but who'd steer?" },
                new[] { "Hey! There's a kid up front!", "Right in the sandwiches!", "Two against one! Fair warning!" },
                new[] { "Don't look back, sprout! LEAN!", "It smelled the sandwiches!", "Paddle with your mittens!" }
            },
            // Business mogul
            new[]
            {
                new[] { "Synergy!", "Let's circle back!", "Do you know what these skis cost?" },
                new[] { "Now that's a growth curve!", "Bullish! Very bullish!", "Promote that kid!" },
                new[] { "This suit is tailored!", "I'm billing you for that!", "See you in court, kid!" },
                new[] { "Sell! SELL! SELL!", "That yeti is not on the agenda!", "Somebody call my broker!" }
            },
            // Ski patrol, on skis
            new[]
            {
                new[] { "Slow zone ahead, friends!", "Helmets on, smiles on!", "Follow the signs, not the goats!" },
                new[] { "Patrol-approved landing!", "Writing that up as: AWESOME!", "Safe AND stylish! Love it!" },
                new[] { "Snowballs? In MY slow zone?", "That's a warning, buckaroo!", "Easy there! I packed cocoa!" },
                new[] { "Big fuzzy hazard! Stay clear!", "All units! It's the fuzzy one!", "This slope is CLOSED! Go go go!" }
            },
            // Ski patrol, on the snowmobile
            new[]
            {
                new[] { "Beep beep! Patrol coming through!", "Need a hand? Give us a wave!", "Ease up at the slow signs, folks!" },
                new[] { "Great run! Ten-four on that!", "That deserves a siren! Woo-woo!", "Base, we've got style out here!" },
                new[] { "I just waxed this machine!", "Hey! No free sled washes!", "Snow on the windshield? Really?" },
                new[] { "Full throttle! FULL THROTTLE!", "Base! Send marshmallows! Now!", "That thing has no lift pass!" }
            }
        };

        // What a patroller calls out to turn the Sasquatch's head, once a chase: said at once, past the
        // line gate. Constant data, never changed at run time.
        private static readonly string[] DistractLines =
        {
            "Hey, fuzzball! Over here!", "Yoo-hoo! Big feet! Look at me!", "Time out, big fuzzy! TIME OUT!",
            "Lift pass, please! LIFT PASS!"
        };

        // What the patroller posted at the top of a section warns of: PatrolRules.PostSections' order
        private static readonly string[][] PostLines =
        {
            new[] { "Slow zone! Mind the ice gaps!", "Glacier ahead! Watch your step!" },
            new[] { "Steep and narrow! Take it easy!", "Slow zone ahead! Mind the walls!" },
            new[] { "Big drops ahead! Pick your line!", "Slow zone! Cliffs coming up!" }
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
            return Wrapped(MuggedLines, index);
        }

        /// <summary>How many lines a patroller has for turning the Sasquatch's head.</summary>
        public static int DistractCount => DistractLines.Length;

        /// <summary>The distracting line at index (wrapped).</summary>
        public static string GetDistract(int index)
        {
            return Wrapped(DistractLines, index);
        }

        /// <summary>How many sections have a patroller posted at their top (PatrolRules.PostSections).</summary>
        public static int PostCount => PostLines.Length;

        /// <summary>How many warnings each of them has.</summary>
        public static int PostLineCount => PostLines[0].Length;

        /// <summary>The warning at index (wrapped) of the patroller posted above section number post.</summary>
        public static string GetPost(int post, int index)
        {
            return post < 0 || post >= PostLines.Length ? string.Empty : Wrapped(PostLines[post], index);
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
            return Wrapped(lines, index);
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

        private static string Wrapped(string[] lines, int index)
        {
            index %= lines.Length;
            if (index < 0) index += lines.Length;
            return lines[index];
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
