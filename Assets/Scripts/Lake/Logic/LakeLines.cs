namespace Shredsquatch.Lake
{
    /// <summary>What somebody on the ice has just been given to talk about.</summary>
    public enum LakeMoment
    {
        /// <summary>Skating about as the rider comes by.</summary>
        Hello,
        /// <summary>A trick landed near them.</summary>
        Cheer,
        /// <summary>The rider is coming at them.</summary>
        HeadsUp,
        /// <summary>A snowball (or a pellet) found them.</summary>
        Snowball,
        /// <summary>Bumped: spun round on their skates.</summary>
        Bumped,
        /// <summary>A goal.</summary>
        Goal,
        /// <summary>Up again after they went down.</summary>
        Up
    }

    /// <summary>Whose words they have.</summary>
    public enum LakeCast
    {
        GrownUp,
        Teacher,
        Child,
        Player,
        Goalie
    }

    /// <summary>
    /// The words of everybody on skates: short (NpcLines.MaxLength at most), kind and a little silly, whatever
    /// has just happened to them. Nobody on the ice is ever cross.
    /// </summary>
    public static class LakeLines
    {
        public const int CastCount = 5, MomentCount = 7;

        // [cast][moment][line], in the order of LakeCast and LakeMoment
        private static readonly string[][][] Table =
        {
            // Grown-ups out for the day
            new[]
            {
                new[] { "Lovely ice today!", "Hold my hand! No, both!", "Left, right, left, whoops!", "Round and round we go!", "Smoothest lake for miles!" },
                new[] { "Ooh! Did you see THAT?", "Beautiful! Do it backwards!", "Ten out of ten from the ice!" },
                new[] { "Board coming! Glide aside!", "Heads up, everybody!", "Here comes a fast one!" },
                new[] { "Ha! Snow on the ice! Cheeky!", "Good throw! Mind my hat!", "Brrr! You got me!" },
                new[] { "Whoa! I can spin after all!", "Wheee! Thank you!", "Oops! Pardon my skates!" },
                new[] { "What a goal!", "Hooray for everybody!", "Was that the puck?" },
                new[] { "I'm fine! Are YOU all right?", "Ice is harder than snow! Ha!", "Nothing bruised but my cocoa!", "Up we get! Off we go!" }
            },
            // The teacher
            new[]
            {
                new[] { "Penguins, follow me!", "Bend your knees, everybody!", "Small steps! Big smiles!", "Eyes up, arms out, lovely!" },
                new[] { "THAT is lesson twelve, kids!", "Watch and learn, penguins!", "Don't try that yet, please!" },
                new[] { "Penguins, stay together!", "Rider! Hold hands, penguins!", "Keep in line! Board coming!" },
                new[] { "Lesson three: ducking!", "Class, who threw that? Ha!", "Snowballs AFTER class!" },
                new[] { "And that, class, is a spin!", "Steady! Teacher's all right!", "See? Arms out! It works!" },
                new[] { "Goal! Everybody clap!", "Hands up for the goal!" },
                new[] { "Lesson one: how to get up!", "See, penguins? Everyone falls!", "Bottoms up! And skate on!", "All good! Are you all right?" }
            },
            // The children
            new[]
            {
                new[] { "Look! No hands!", "I'm a penguin!", "My skates are the fast kind!", "I did a whole lap!", "Hi! I'm skating! Hi!" },
                new[] { "WHOA! Again! Again!", "I want a board too!", "That was SO high!" },
                new[] { "Eek! A snowboard!", "Beep beep! Penguins here!", "Go round! Go round!" },
                new[] { "Hee hee! Do it again!", "Snowball fight? Yes!", "It went down my neck! Hee!" },
                new[] { "I'm spinning! Wheee!", "Whoa-oa-oa! Still up!", "Again! Spin me again!" },
                new[] { "GOAL! GOAL! GOAL!", "Yay! Who won?" },
                new[] { "I'm okay! That was fun!", "Oof! The ice is slippery!", "Did you see me slide?", "Got up all by myself!" }
            },
            // Hockey players
            new[]
            {
                new[] { "Pass it here! I'm open!", "Best game of the winter!", "We play till cocoa time!", "Loser buys the cocoa!", "Stay a while! Grab a stick!" },
                new[] { "Sign that rider up!", "Nice moves! Need a team?", "Sticks up for that one!" },
                new[] { "HEADS UP! Rider on the ice!", "Rider coming through!", "Make a lane, everybody!", "Car! No, wait. Snowboard!" },
                new[] { "Hey! Wrong kind of puck! Ha!", "Snowball! That's a penalty! Ha!", "Off the helmet! Good arm!" },
                new[] { "Oof! Fair check!", "Whoa! Watch the paint!", "Spin move! Meant that!" },
                new[] { "GOOOAL!", "Top shelf! What a shot!", "Did you see that one?" },
                new[] { "Ha! Good check! You all right?", "Two minutes for snowboarding!", "I'm up! Where's the puck?", "Clean hit! Everybody okay?" }
            },
            // The goalies
            new[]
            {
                new[] { "Nothing gets past me! Mostly.", "Quiet back here. Lovely view.", "These pads are so warm!" },
                new[] { "Even I would let that in!", "Save THAT? No chance!" },
                new[] { "Not the net! Not the net!", "Heads up! Big puck coming!", "I am NOT stopping that one!" },
                new[] { "Saved it! With my face!", "Glove! Oh. Helmet. Ha!", "Not the puck, but I'll take it!" },
                new[] { "Pads! Good old pads!", "Boing! Didn't feel a thing!", "Hello! Mind the crease!" },
                new[] { "Good shot! I blinked!", "It went THAT way!" },
                new[] { "Ha! Still in one piece!", "I stopped YOU, didn't I?", "Pads up! I mean, I'm up!" }
            }
        };

        public static int Count(LakeCast cast, LakeMoment moment) => Table[(int)cast][(int)moment].Length;

        public static string Line(LakeCast cast, LakeMoment moment, int index) => Table[(int)cast][(int)moment][index];

        /// <summary>Whose words somebody of a group has.</summary>
        public static LakeCast CastOf(SkaterRole role)
        {
            switch (role)
            {
                case SkaterRole.Teacher: return LakeCast.Teacher;
                case SkaterRole.Pupil:
                case SkaterRole.Child:
                case SkaterRole.Learner: return LakeCast.Child;
                default: return LakeCast.GrownUp;
            }
        }
    }

    /// <summary>The callouts of the lake's skaters and players: capitals, short, once a lake each.</summary>
    public static class LakeLifeText
    {
        public const string SkatersAhead = "SKATERS AHEAD", HockeyAhead = "HOCKEY GAME AHEAD";

        /// <summary>What lies ahead, and on which side: -1 left, 0 the rider is on the way to it, +1 right.</summary>
        public static string Ahead(bool hockey, int side)
        {
            if (side == 0) return hockey ? HockeyAhead : SkatersAhead;
            return (hockey ? "HOCKEY" : "SKATERS") + (side < 0 ? " ON THE LEFT" : " ON THE RIGHT");
        }

        public const string Through = "THROUGH THE GAME!", Goal = "GOAL!", Bumped = "EXCUSE ME!";
    }
}
