using System;
using Shredsquatch.Npc;

namespace Shredsquatch.UI
{
    /// <summary>Somebody from the slope on the credits: who they are, what they say, what became of them and how they pose.</summary>
    public sealed class CastMember
    {
        /// <summary>The Sasquatch, who is no NpcArchetype: Kind means nothing then.</summary>
        public readonly bool IsSasquatch;
        public readonly NpcArchetype Kind;
        public readonly string Name;

        /// <summary>One of the lines they shout on the slope (NpcLines), and the mood they say it in.</summary>
        public readonly string Caption;
        public readonly NpcMood Mood;

        /// <summary>What they did afterwards.</summary>
        public readonly string Epilogue;

        /// <summary>Their colour, their speech bubble's on the slope (the Sasquatch, who has none, stands out from its own fur), 0-1 RGB.</summary>
        public readonly float R, G, B;

        /// <summary>The pose they freeze in.</summary>
        public NpcGesture Gesture;
        public float Lean;
        public float Tuck;

        /// <summary>How much of the world their picture is high, metres.</summary>
        public float View = 2.4f;

        /// <summary>How far they are turned from straight at the camera, degrees, to the side they ride to.</summary>
        public float Turn = 52f;

        internal CastMember(NpcArchetype kind, NpcMood mood, int line, string epilogue)
        {
            NpcArchetypeInfo info = NpcArchetypes.Get(kind);
            Kind = kind;
            Name = info.Title.ToUpperInvariant();
            Caption = NpcLines.Get(kind, mood, line);
            Mood = mood;
            Epilogue = epilogue;
            R = info.R;
            G = info.G;
            B = info.B;
        }

        internal CastMember(string name, string caption, string epilogue, float r, float g, float b)
        {
            IsSasquatch = true;
            Name = name;
            Caption = caption;
            Mood = NpcMood.Angry;
            Epilogue = epilogue;
            R = r;
            G = g;
            B = b;
        }
    }

    /// <summary>
    /// Where are they now: everybody on the slope, in the order of NpcArchetype, the Sasquatch last.
    /// Each has a card on the roll. They ride into it as it comes up the screen, the picture freezes,
    /// they say one of their lines and the card tells what became of them. When that happens is worked
    /// out from where the roll is, so it is the same at any frame rate and however fast the roll goes.
    /// Engine-free.
    /// </summary>
    public static class CreditsCast
    {
        public const string Heading = "WHERE ARE THEY NOW?";

        /// <summary>Lines of the roll a card is high, and lines from one card to the next.</summary>
        public const int CardLines = 9;
        public const int BlockLines = 10;

        /// <summary>A picture freezes when the middle of its card is this many lines under the middle of the screen: all of it is in sight then.</summary>
        public const float FreezeBelow = 4f;

        /// <summary>They ride in for this long before.</summary>
        public const float EnterSeconds = 1.6f;

        /// <summary>After the freeze: the flash is gone, the bubble is up, the epilogue has come in.</summary>
        public const float FlashSeconds = 0.35f;
        public const float BubbleFrom = 0.15f;
        public const float BubbleSeconds = 0.25f;
        public const float EpilogueFrom = 0.5f;
        public const float EpilogueSeconds = 0.5f;

        // Constant data, never changed at run time
        private static readonly CastMember[] Table =
        {
            new CastMember(NpcArchetype.HotDogger, NpcMood.Chatter, 2,
                "Opened a museum of headbands. It glows in the dark, so it never has to close.")
                { Gesture = NpcGesture.Cheer, Lean = 0.12f, View = 2.7f },
            new CastMember(NpcArchetype.PowderBro, NpcMood.Angry, 0,
                "Became a TV weather reporter. Every forecast is the same: pow day.")
                { Gesture = NpcGesture.FistShake, Lean = 0.1f },
            new CastMember(NpcArchetype.Instructor, NpcMood.Chatter, 1,
                "Never did get around to lesson one. The mullet now has its own fan club.")
                { Gesture = NpcGesture.Talk, View = 2.5f },
            new CastMember(NpcArchetype.LodgeSnob, NpcMood.Chatter, 1,
                "Sold the mountain, bought a hot dog cart, and has never been happier.")
                { Gesture = NpcGesture.Wave, View = 2.6f },
            new CastMember(NpcArchetype.Rival, NpcMood.Angry, 2,
                "Got the rematch. Lost by one mitten. Rematch number 412 is on Saturday.")
                { Gesture = NpcGesture.FistShake, Lean = 0.12f },
            new CastMember(NpcArchetype.OldTimer, NpcMood.Angry, 2,
                "Knitted a whole chairlift. It passed inspection and is lovely and warm.")
                { Gesture = NpcGesture.Talk, View = 2.5f },
            new CastMember(NpcArchetype.SkiBunny, NpcMood.Chatter, 2,
                "Holds the world speed record for pastel. Nobody else has entered yet.")
                { Gesture = NpcGesture.Cheer, Lean = 0.1f, View = 2.5f },
            new CastMember(NpcArchetype.SchoolKid, NpcMood.Chatter, 2,
                "Runs the ski school now. Every lesson ends in pizza or french fries.")
                { Gesture = NpcGesture.Cheer, View = 2.05f },
            new CastMember(NpcArchetype.Beginner, NpcMood.Chatter, 0,
                "Found the brake the following spring. Now teaches swimming, with the duck.")
                { Gesture = NpcGesture.Flail, View = 2.6f },
            new CastMember(NpcArchetype.RetroRacer, NpcMood.Chatter, 2,
                "Set the world record for saying there was a record. It still stands. Probably.")
                { Tuck = 1f, View = 2.3f },
            new CastMember(NpcArchetype.Dinosaur, NpcMood.Angry, 1,
                "Never took the costume back. The late fee is up to 65 million dollars.")
                { Gesture = NpcGesture.Flinch, View = 2.5f },
            new CastMember(NpcArchetype.SledKid, NpcMood.Chatter, 1,
                "Promoted the sled to Admiral. It has its own parking space now, and a hat.")
                { Gesture = NpcGesture.Cheer, Lean = 0.1f, View = 1.75f },
            new CastMember(NpcArchetype.TubeRider, NpcMood.Chatter, 1,
                "Stopped spinning last Tuesday. Still says hello to everybody twice.")
                { Gesture = NpcGesture.Wave, View = 2.1f },
            new CastMember(NpcArchetype.TobogganPair, NpcMood.Chatter, 0,
                "Still arguing about which left. Both of them were right.")
                { Gesture = NpcGesture.Wave, Lean = 0.1f, View = 2.3f, Turn = 58f },
            new CastMember(NpcArchetype.BusinessMogul, NpcMood.Chatter, 1,
                "Circled back. Then circled back again. Now owns Hollypine's only roundabout.")
                { Gesture = NpcGesture.Talk, View = 2.5f },
            new CastMember(NpcArchetype.PatrolSkier, NpcMood.Angry, 2,
                "Rescued 212 skiers, 40 mittens and one very embarrassed goat.")
                { Gesture = NpcGesture.Wave, View = 2.6f },
            new CastMember(NpcArchetype.PatrolSled, NpcMood.Scared, 1,
                "Got the marshmallows. The snowmobile runs on hot cocoa these days.")
                { Gesture = NpcGesture.Flail, View = 3.1f },
            new CastMember("SASQUATCH", "RAAAWWWRRR!",
                "Only ever wanted a riding buddy. Took up snowboarding. Falls over a lot.",
                0.20f, 0.78f, 0.85f)
                { View = 4.25f, Turn = 34f }
        };

        public static int Count => Table.Length;

        public static CastMember Get(int index) => Table[index];

        /// <summary>Every other card has its picture at the right.</summary>
        public static bool IsMirrored(int index) => (index & 1) == 1;

        /// <summary>A channel of the sky behind them from their own colour's: deeper and stronger, so a gold jacket still shows on it.</summary>
        public static float Sky(float channel) => 0.8f * (float)Math.Pow(channel, 1.6);

        /// <summary>
        /// Seconds since a card's picture froze, as the roll goes when nobody hurries it: below zero they
        /// are still riding in. firstLine is the line of the roll the card begins at.
        /// </summary>
        public static float SecondsSinceFreeze(double rollLine, int firstLine)
        {
            return (float)((rollLine - (firstLine + CardLines * 0.5 - FreezeBelow)) / CreditRoll.LinesPerSecond);
        }

        /// <summary>0..1 how far something that begins at from and takes this long has got.</summary>
        public static float Share(float seconds, float from, float length)
        {
            float t = (seconds - from) / length;
            return t <= 0f ? 0f : t >= 1f ? 1f : t;
        }

        /// <summary>The white flash as the picture is taken: full at the freeze, then gone.</summary>
        public static float Flash(float seconds)
        {
            return seconds < 0f ? 0f : 1f - Share(seconds, 0f, FlashSeconds);
        }

        /// <summary>The pose of a rider this long before (below zero) or after the freeze, where it stays as it was.</summary>
        public static NpcPoseInput PoseAt(CastMember member, float seconds, bool mirrored)
        {
            NpcArchetypeInfo info = NpcArchetypes.Get(member.Kind);
            float t = Math.Min(0f, seconds);
            float arrived = Share(t, -0.7f, 0.6f);
            float side = mirrored ? -1f : 1f;
            return new NpcPoseInput
            {
                Style = info.Style,
                Goofy = mirrored,       // the chest to the camera, whichever way they ride
                Lean = side * (member.Lean + 0.3f * (1f - arrived) * (float)Math.Sin(t * 4f)),
                Crouch = Math.Min(1f, info.Crouch + 0.2f * (1f - arrived)),
                Tuck = member.Tuck,
                Time = t + 0.35f,
                Gesture = member.Gesture,
                GestureWeight = member.Gesture == NpcGesture.None ? 0f : arrived,
                GestureSide = side,
                PolesHang = member.Gesture == NpcGesture.Cheer || member.Gesture == NpcGesture.Wave || member.Gesture == NpcGesture.Flail,
                LookYaw = side * 0.7f * arrived,
                Wobble = info.Wobble
            };
        }
    }
}
