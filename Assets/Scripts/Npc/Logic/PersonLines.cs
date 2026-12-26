namespace Shredsquatch.Npc
{
    /// <summary>What somebody in the town or the lodge has just been given to talk about.</summary>
    public enum PersonMoment
    {
        /// <summary>The rider is coming by.</summary>
        Hello,
        /// <summary>A trick landed near them.</summary>
        Cheer,
        /// <summary>They hopped out of the way.</summary>
        Aside,
        /// <summary>They are on their feet again after a somersault in the snow.</summary>
        Up,
        /// <summary>A snowball (or a pellet) found them.</summary>
        Snowball
    }

    /// <summary>
    /// The words of the people in the town, the lodge, the resort, by their holes in the lake, at the light show and at the ski jumps: short (NpcLines.MaxLength at most), kind and a
    /// little silly, never cross, whatever has just happened to them. Every cast has its own.
    /// </summary>
    public static class PersonLines
    {
        public const int CastCount = 4;
        public const int MomentCount = 5;

        /// <summary>
        /// Everybody whose words are their own: the casts, by their number, then the lake's fishers, the hiker, the resort's guests and those in its
        /// hot springs, at the light show who came to look, the elves and Santa, and who watches a ski jump, whatever cast they are of.
        /// </summary>
        public const int Fishers = CastCount, Hiker = CastCount + 1, ResortGuests = CastCount + 2, Bathers = CastCount + 3,
            ShowGuests = CastCount + 4, Elves = CastCount + 5, Santa = CastCount + 6, JumpGuests = CastCount + 7, SpeakerCount = CastCount + 8;

        // [cast][moment][line], in the order of PersonCast and PersonMoment. Constant data, never changed at run time.
        private static readonly string[][][] Table =
        {
            // The town
            new[]
            {
                new[]
                {
                    "Morning! Mind the snow, it's snowy!", "Welcome to Hollypine! Wipe your board!", "I only came out for bread.",
                    "Nice day! Bit white, though.", "My snowman won second prize!", "Lovely mittens! Are those new?",
                    "The bench is warm. I warmed it.", "I've lost a glove. It's also white.", "Pie at mine later! Bring a fork!",
                    "Downhill? Me too, but slowly.", "That's my car. The snowy one."
                },
                new[]
                {
                    "Bravo! Do that past my window!", "The whole street saw that!", "I dropped my shopping! Worth it!",
                    "Ten points! I'm not a judge!", "My cat would be so impressed!"
                },
                new[]
                {
                    "Ooh! After you!", "Whee! I still have it!", "Hop! And that's my exercise!", "Plenty of street for everyone!", "Right of way: you!"
                },
                new[]
                {
                    "I'm fine! The snow caught me!", "Again! No, wait. Not again.", "Ha! Best tumble all week!", "Snow in both boots. Lovely!", "No harm done! Nice hat hair!"
                },
                new[]
                {
                    "Ha! Good arm!", "Snow delivery! For me?", "Right in the scarf! Bullseye!", "Oh, it is ON! After lunch.", "Brr! Refreshing!"
                }
            },
            // The lodge's guests
            new[]
            {
                new[]
                {
                    "I'm on holiday from my holiday.", "My room has a view of a tree!", "I skied once. Today. Briefly.",
                    "Is this the way to the way out?", "The pillows here are SO square.", "I came for one night. In March.",
                    "Slippers in the snow. Big mistake.", "Ask me about my knitting!", "We're the slow lane! Hello!",
                    "I can feel my toes! Both of them!"
                },
                new[]
                {
                    "Oh, WELL done! Dinner and a show!", "I'm writing home about that!", "Did you all SEE that?", "Put it on the postcard!", "Encore! From the top!"
                },
                new[]
                {
                    "Coming through? Come through!", "Eep! What service!", "I leapt! Did you see me leap?", "Room for one more! Just about!", "Don't mind the slippers!"
                },
                new[]
                {
                    "Five stars! Would tumble again!", "That's my back cracked. Thank you!", "So THAT'S what snow tastes like.", "I meant to do that!", "Still got my balance! Somewhere!"
                },
                new[]
                {
                    "Room service sent a snowball?", "Oh! Cold! Ha! Cold!", "Is this in the brochure?", "You've a lovely throw, dear!", "Now I'm properly on holiday!"
                }
            },
            // Shopkeepers and the front desk
            new[]
            {
                new[]
                {
                    "Socks! Half price if you hop!", "Come in! Leave the snow outside!", "Mittens! Sold in twos, mostly!",
                    "Buy one sled, carry one sled!", "Fresh fudge! Well, fudge!", "We sell maps! They're all white!",
                    "Open all day! I live upstairs!", "Scarves so long you'll need help!", "Wax for your board! Not a snack!",
                    "No queue! Please, make a queue!"
                },
                new[]
                {
                    "THAT'S going in the window!", "Free applause with every jump!", "Sold! I'll take two of those!", "My best customer! Probably!", "Ring the bell! Did you SEE that?"
                },
                new[]
                {
                    "Express lane! Mind the door!", "Mind the display! And me!", "Our door is always open! Phew!", "Whoops! Fast shopper!", "Special offer: I move!"
                },
                new[]
                {
                    "You break it... no, I'm fine!", "Sale! Everything's on the floor!", "Clean-up at the front! It's me!", "All in stock! Nothing broken!", "That's one way to say hello!"
                },
                new[]
                {
                    "We don't take returns! Ha!", "I'll put it on the shelf!", "Snow? I have plenty, thanks!", "Is that a coupon?", "Lovely! Gift-wrapped, too!"
                }
            },
            // Children
            new[]
            {
                new[]
                {
                    "Hi! Hi! HI! I said hi!", "I made that snowman! His name's Bob!", "I'm five and three quarters!",
                    "My tooth is wobbly! Look!", "Can you do a flip? I can. Nearly.", "I have a sled AND a sandwich!",
                    "Are you a real snowboarder?", "I'm not cold! My nose is!", "Race you! Ready, steady, wait!",
                    "My sled can go BACKWARDS!"
                },
                new[]
                {
                    "WOW! Do it again! Do it AGAIN!", "That was the best one EVER!", "I'm doing that when I'm six!", "You went UPSIDE... whoa!", "Everybody look! LOOK!"
                },
                new[]
                {
                    "Boing! I'm a frog!", "Can't catch me!", "Whoosh! You were so close!", "My turn to jump!", "Eeee! Go go go!"
                },
                new[]
                {
                    "AGAIN! Do me again!", "I did a somersault! A real one!", "That was better than school!", "I'm a snowball now!", "Ta-da!"
                },
                new[]
                {
                    "Snowball fight! You're on MY team!", "I'm telling! That was AWESOME!", "It went in my hood! Hee hee!", "Missed me! No, you didn't!", "I'm making a BIGGER one!"
                }
            }
        };

        // By their holes in the frozen lake: [moment][line]. Now and then a good word about the ice
        private static readonly string[][] FisherTable =
        {
            new[]
            {
                "Shhh! The fish!", "I caught one THIS big!", "Thick ice here. Not THERE!", "Orange flags? Go FAST!",
                "Blue flags: that's the way through!", "Nothing yet! Lovely, isn't it?", "I named the worm Gerald.",
                "Slow down? Not on THIN ice!", "It's warmer in the shack. A bit.", "The fish and I are friends now."
            },
            new[]
            {
                "You'll wake the fish! Again!", "Now THAT'S a catch!", "I think a fish just clapped!", "I nearly dropped my sandwich!", "Reel that one in!"
            },
            new[]
            {
                "Mind the hole! And me!", "Hup! Up with the rod!", "Whoa! Not a fish!", "I moved! The fish didn't!", "Plenty of lake! Plenty!"
            },
            new[]
            {
                "Still dry! Nearly!", "The ice held! Good ice!", "Ha! Somebody caught ME!", "That woke me up nicely!", "Did you see a sandwich go by?"
            },
            new[]
            {
                "A bite! Oh. A snowball.", "That's not bait! Ha!", "Straight in the soup!", "The fish will hear about this!", "Cold hands, good throw!"
            }
        };

        // The hiker, who thinks nobody can see him: [moment][line]
        private static readonly string[][] HikerTable =
        {
            new[]
            {
                "Nobody here! Just a candy cane.", "Shh! I'm being a lamppost.", "Keep moving. Nothing stripy here.",
                "You looked right at me. Twice!", "I blend in. It's a gift.", "Lovely crowd! Easy to stand in.",
                "Pretend I'm a signpost.", "If anyone asks, I'm a barber pole.", "I have not moved since breakfast."
            },
            new[]
            {
                "I'd clap, but I'm hiding!", "Quietly: hooray!", "Good! Now they'll all look at YOU!", "My stripes stood on end!", "Ooh! I nearly waved!"
            },
            new[]
            {
                "Careful! Hiker standing still!", "Eek! I'm not even here!", "Wrong way! There's no me here!", "Nope! Just scenery!", "Go round! Go round the pole!"
            },
            new[]
            {
                "You found me with your board!", "Glasses? Still on. Phew!", "My bobble! It's fine. All fine.", "Best hiding place ever. Was.", "Stripes all straight? Good."
            },
            new[]
            {
                "Okay, okay! You spotted me!", "Wrong name, right stripes!", "How? I was SO still!", "Fine. Your turn to hide!", "Found! It took you long enough!"
            }
        };

        // In the mountain resort, out on the pavements: [moment][line]
        private static readonly string[][] ResortTable =
        {
            new[]
            {
                "Mind the signs! They fold!", "My balcony faces my other balcony!", "We're on floor nine. Hello, floor one!", "Ride right through! It's an H!",
                "I booked a pool view. It's steamy!", "The green light's for you! Go, go!", "Nine floors and I forgot my hat.", "That sign winked at me. I think.",
                "I came to relax. FASTER!", "Which way to the warm water?"
            },
            new[]
            {
                "Front desk! Did you see THAT?", "The whole ninth floor is waving!", "Worth every step of the stairs!", "Send that one up to my room!", "I spilled my cocoa! Bravo!"
            },
            new[]
            {
                "Wide pavement! Phew!", "Wheee! Valet parking!", "I dodged! So did my hat!", "Priority boarding! Get it? Board!", "I'll use the other three metres!"
            },
            new[]
            {
                "Now I really need that warm bath!", "Late check-out! From my boots!", "Ha! The sign warned me. I read it!", "Spin class! Finally went to one!", "Housekeeping! Snow on aisle me!"
            },
            new[]
            {
                "Hit the SIGNS, silly! Ha!", "Complimentary snow! How lovely!", "Ooh! Turn-down service!", "I'll have that one framed!", "Bit to the left! That's my sign!"
            }
        };

        // Up to the shoulders in a hot spring: [moment][line]
        private static readonly string[][] BatherTable =
        {
            new[]
            {
                "Boots off! Oh. Too late.", "Room for one more! And a board!", "I've been in here since Tuesday.", "My toes are raisins! Happy raisins!",
                "Is that your duck? It's a good duck.", "Don't tell them we close at nine!", "The hat? Keeps my ideas warm.", "No running! Riding's fine, I suppose."
            },
            new[]
            {
                "Splash marks: ten out of ten!", "I'd stand up and clap. No!", "The duck saw everything!", "Again! We need a new wave!", "I felt that one in the bubbles!"
            },
            new[]
            {
                "Blub!", "Man the duck!", "Cannonball! Oh, it's you!", "Going under! Bye!", "Watch the hat!"
            },
            new[]
            {
                "Lost my towel. Found a sock!", "And now I'm wide awake!", "The water's half snow now!", "That was a wave! We have waves!", "Still warm! Still here!"
            },
            new[]
            {
                "Ice for the water! How thoughtful!", "It melted! Try again!", "Ooh! Hot AND cold!", "Right on the hat! It's felt!", "Fssss! Hear that? Lovely!"
            }
        };

        // Families who came to look at the lights, big and small: [moment][line]
        private static readonly string[][] ShowTable =
        {
            new[]
            {
                "Ooooh! Aaaah! Ooooh again!", "I counted 4,012 bulbs. So far.", "That hedge winked at me!", "Which one's your favorite? ALL?",
                "Follow the lights! That way!", "Wave at Santa! He waves back!", "We only came for five minutes!", "I want one for our front yard!",
                "Who plugs all this in?", "Go through the tunnel! GO!"
            },
            new[]
            {
                "Best light in the show: YOU!", "Even the snowman clapped!", "Ooooh! Do they do that hourly?", "The star on top is jealous!", "Put a bulb on that one!"
            },
            new[]
            {
                "Drive's all yours! Sparkle on!", "Eep! I was looking up!", "Hop! Like a reindeer!", "Mind my tickets! And my toes!", "Whee! Lights AND a breeze!"
            },
            new[]
            {
                "I saw even MORE lights!", "Do I still sparkle? I sparkle!", "All good! I landed on a mitten!", "Is my nose red? It feels red!", "Snow angel! Meant that!"
            },
            new[]
            {
                "It's snowing sideways! Ha!", "Hee! Straight down the collar!", "A present? For ME?", "Snowballs AND lights! Perfect!", "Bullseye! You win a wave!"
            }
        };

        // The elves, who have a great deal to do: [moment][line]
        private static readonly string[][] ElfTable =
        {
            new[]
            {
                "Tickets! They're free! Tickets!", "Three gifts behind. THREE!", "This bow? Took me a week.", "Who shook the train? It whistled!",
                "Test rider? Test THIS sled!", "Break's in March. Can't wait!", "I'm tall for an elf. Ask anyone.", "One bulb goes out: my whole day.",
                "The boss likes cookies. Just saying.", "Squeaky toys: squeaked. All 900."
            },
            new[]
            {
                "That goes STRAIGHT on the nice list!", "Jingle! I mean: bravo!", "The reindeer want a go at that!", "Ding ding ding! Elf approved!", "Can we wrap that? Wrap that!"
            },
            new[]
            {
                "Boing! Bell shoes!", "Beep beep! Elf in reverse!", "Mind the gifts! Mind the elf!", "Hup! We train for this!", "Jingle jingle jump!"
            },
            new[]
            {
                "My bell still rings! Listen!", "One elf, slightly rolled!", "I've been gift-wrapped worse!", "Hat? On. Ears? Two. All good!", "Do I get a bow for that?"
            },
            new[]
            {
                "Return to sender! Ha!", "That one's not on the list!", "Ooh, handmade!", "I'll file that under 'fun'!", "Snowball inspected. Passed!"
            }
        };

        // Santa, driving his sleigh: [moment][line]
        private static readonly string[][] SantaTable =
        {
            new[]
            {
                "Ho ho ho! Lovely night for it!", "Ho ho hello down there!", "You're on the list! The good one!", "Got your letter! Nice spelling!",
                "The reindeer say hi. Loudly.", "Cookies first. Then the rooftops!", "Keep right for the big tree!", "New sleigh! Same old suit!",
                "Need a lift? One night a year!"
            },
            new[]
            {
                "Ho ho WHOA!", "I felt that in my boots! Ho ho!", "Now that's how you use a roof!", "Double gifts for that one!", "Even my beard stood up!"
            },
            new[]
            {
                "Ho! Steady, team!", "Room for all! Ho ho!", "Whoa there, little one!", "I'm quick for my size!", "Ho ho hop!"
            },
            new[]
            {
                "The belly bounces! Ho ho!", "That's what the padding's for!", "Hat first! Then boots. Good!", "I've had rougher chimneys!", "Up we get! Ho!"
            },
            new[]
            {
                "Ho ho! Right in the beard!", "That one's still on the nice list!", "A white one! How did you know?", "The team saw that! Ho ho!", "Good arm! Come and help!"
            }
        };

        // Who watches a ski jump: [moment][line]
        private static readonly string[][] JumpTable =
        {
            new[]
            {
                "Tuck in! Go on! TUCK!", "Is that the red line? Fly past it!", "We've been here since breakfast!", "The big board never lies!",
                "I'd do it, but I just ate.", "Left ski! Oh. No skis. Go, board!", "Wait for the edge, then JUMP!", "My flask is empty. My heart's full!",
                "I came for the soup. I stayed for this!", "Look up! Somebody's always up there!"
            },
            new[]
            {
                "That's going on the big board!", "Did you see that?! I saw that!", "Twenty! Twenty! Twenty!", "I'd have given it a twenty-one!", "Fly like that again! AGAIN!"
            },
            new[]
            {
                "Whoa! Front row seats!", "Coming through! That's you!", "Hop! See? I can jump as well!", "The landing's THAT way!", "Eep! Mind the flask!"
            },
            new[]
            {
                "I give myself a nine!", "Short jump. Lovely landing!", "Telemark! Nearly!", "Did the board show that?", "Ha! No points for that one!"
            },
            new[]
            {
                "Good distance on that!", "Right on the K-point!", "Judges! Did you see that?", "Style: twenty! Aim: twenty!", "Ha! That was no headwind!"
            }
        };

        /// <summary>
        /// Whose words somebody at this spot has: their cast's number, or one of the speakers' after them. In the resort
        /// the shopkeepers and the children keep to their own cast's.
        /// </summary>
        public static int SpeakerOf(in PersonSpot spot)
        {
            if (spot.Hiker) return Hiker;
            if (spot.Fishing) return Fishers;
            if (spot.Show)
            {
                PersonShape shape = PersonLooks.Get(spot.Look).Shape;
                return shape == PersonShape.Santa ? Santa : shape == PersonShape.Elf ? Elves : ShowGuests;
            }
            if (spot.SkiJump) return JumpGuests;
            if (!spot.Resort) return (int)spot.Cast;
            if (spot.Activity == PersonActivity.Soak) return Bathers;
            return spot.Cast == PersonCast.Town || spot.Cast == PersonCast.Lodge ? ResortGuests : (int)spot.Cast;
        }

        private static string[] Lines(int speaker, PersonMoment moment)
        {
            switch (speaker)
            {
                case Fishers: return FisherTable[(int)moment];
                case Hiker: return HikerTable[(int)moment];
                case ResortGuests: return ResortTable[(int)moment];
                case Bathers: return BatherTable[(int)moment];
                case ShowGuests: return ShowTable[(int)moment];
                case Elves: return ElfTable[(int)moment];
                case Santa: return SantaTable[(int)moment];
                case JumpGuests: return JumpTable[(int)moment];
                default: return Table[speaker][(int)moment];
            }
        }

        /// <summary>How many lines a cast has for a moment.</summary>
        public static int Count(PersonCast cast, PersonMoment moment) => Count((int)cast, moment);

        /// <summary>How many lines a speaker (SpeakerOf) has for a moment.</summary>
        public static int Count(int speaker, PersonMoment moment) => Lines(speaker, moment).Length;

        /// <summary>The line at index (wrapped).</summary>
        public static string Get(PersonCast cast, PersonMoment moment, int index) => Get((int)cast, moment, index);

        /// <summary>The line at index (wrapped) of a speaker (SpeakerOf).</summary>
        public static string Get(int speaker, PersonMoment moment, int index)
        {
            string[] lines = Lines(speaker, moment);
            index %= lines.Length;
            return lines[index < 0 ? index + lines.Length : index];
        }

        /// <summary>How they say it: small talk, a cheer, or a squeak of surprise. Nobody here is ever cross.</summary>
        public static NpcMood Mood(PersonMoment moment)
        {
            switch (moment)
            {
                case PersonMoment.Cheer:
                case PersonMoment.Up:
                case PersonMoment.Snowball: return NpcMood.Cheer;
                case PersonMoment.Aside: return NpcMood.Scared;
                default: return NpcMood.Chatter;
            }
        }
    }
}
