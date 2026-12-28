using System;

namespace Shredsquatch.Npc
{
    /// <summary>Who at the top of the mountain has something to tell a rider who sets off.</summary>
    public enum AdviceVoice { Attendant, Teacher, Patrol, Kid, Granny }

    /// <summary>What has to be so for a piece of advice to be true of the run it is given on.</summary>
    [Flags]
    public enum AdviceNeeds
    {
        Always = 0,
        /// <summary>Something big and hairy hunts the rider in this mode (GameModes.HasSasquatch).</summary>
        Chase = 1,
        /// <summary>There are moose in this mode (every one but Avalanche).</summary>
        Moose = 2,
        /// <summary>The rider throws snowballs, not pellets.</summary>
        Snowballs = 4,
        /// <summary>The rider has no snow bike yet.</summary>
        NoBike = 8,
        /// <summary>A fall costs only time: not in a ski rescue.</summary>
        NoSled = 16
    }

    /// <summary>
    /// What the lift attendant and the others at the start call to a rider on the snow belt: one short bubble each
    /// (NpcLines.MaxLength), true of the game, friendly and a little silly. Where the controls differ there is a line
    /// for the keys and the gamepad together, as the game does not tell those two apart, and one for touch. Engine-free.
    /// </summary>
    public static class LiftAdvice
    {
        public readonly struct Line
        {
            public readonly AdviceVoice Voice;
            public readonly AdviceNeeds Needs;
            /// <summary>Touch is null where both say the same.</summary>
            public readonly string Keys, Touch;

            public Line(AdviceVoice voice, AdviceNeeds needs, string keys, string touch = null)
            {
                Voice = voice;
                Needs = needs;
                Keys = keys;
                Touch = touch;
            }

            public string Words(bool touch) => touch && Touch != null ? Touch : Keys;
        }

        public static readonly Line[] Lines =
        {
            new Line(AdviceVoice.Attendant, AdviceNeeds.Always, "The belt's free! It gives you a push!"),
            new Line(AdviceVoice.Attendant, AdviceNeeds.Always, "Let the belt steer. It knows the way!"),
            new Line(AdviceVoice.Attendant, AdviceNeeds.Always, "SPACE or (A): tap to hop, hold to fly!", "JUMP button: tap to hop, hold to fly!"),
            new Line(AdviceVoice.Attendant, AdviceNeeds.Always, "Hold W or (X) to tuck! Snug and speedy!", "Push the stick up to tuck! Zoom!"),
            new Line(AdviceVoice.Attendant, AdviceNeeds.Always, "S or LT brakes. I just use a hedge!", "Stick down brakes. I just use a hedge!"),
            new Line(AdviceVoice.Attendant, AdviceNeeds.NoSled, "Tumbled? You'll be up again in a jiffy!"),
            new Line(AdviceVoice.Attendant, AdviceNeeds.Always, "More belts on the way down. Hop on!"),
            new Line(AdviceVoice.Teacher, AdviceNeeds.Always, "Hold Q/E or LB/RB to carve! Swoosh!", "Hold the stick out wide to carve!"),
            new Line(AdviceVoice.Teacher, AdviceNeeds.Always, "Steer in the air to spin! I get dizzy."),
            new Line(AdviceVoice.Teacher, AdviceNeeds.Always, "W/S or stick up/down in the air: flip!", "Stick up or down in the air: flip!"),
            new Line(AdviceVoice.Teacher, AdviceNeeds.Always, "1-4 or D-pad in the air: grab! Smile!", "Hold GRAB in the air! Now smile!"),
            new Line(AdviceVoice.Teacher, AdviceNeeds.Always, "Come down straight and you'll STOMP it!"),
            new Line(AdviceVoice.Teacher, AdviceNeeds.Always, "On rails, lean a little and lean early!"),
            new Line(AdviceVoice.Patrol, AdviceNeeds.Always, "Green stripe on a ramp? Jump on it!"),
            new Line(AdviceVoice.Patrol, AdviceNeeds.Always, "Green circle: easy. Black diamond: eek!"),
            new Line(AdviceVoice.Patrol, AdviceNeeds.Always, "On ice, turn early. It's slippy stuff!"),
            new Line(AdviceVoice.Patrol, AdviceNeeds.Always, "Arrow on your screen? Go that way!"),
            new Line(AdviceVoice.Patrol, AdviceNeeds.Moose, "Met a moose? Turn away. He likes that."),
            new Line(AdviceVoice.Kid, AdviceNeeds.Snowballs, "F or RT throws! Tap short, hold far!", "THROW: tap for short, hold for far!"),
            new Line(AdviceVoice.Kid, AdviceNeeds.Always, "Snowmen are worth points! Bonk one!"),
            new Line(AdviceVoice.Kid, AdviceNeeds.Always, "Twinkly stars? That's a gap to jump!"),
            new Line(AdviceVoice.Granny, AdviceNeeds.Always, "I check everyone's mittens. Two? Good!"),
            new Line(AdviceVoice.Granny, AdviceNeeds.NoBike, "1,000 coins buys a snow bike! Save up!"),
            new Line(AdviceVoice.Granny, AdviceNeeds.Chase | AdviceNeeds.Snowballs, "Big and hairy behind you? Snowball it!")
        };

        /// <summary>
        /// The turn-th thing this voice has to say on a run where these things are so, in the words of the controls in use;
        /// round again after the last. Null when it has nothing. Nothing is allocated.
        /// </summary>
        public static string Get(AdviceVoice voice, AdviceNeeds met, int turn, bool touch)
        {
            int fits = 0;
            for (int i = 0; i < Lines.Length; i++) if (Fits(in Lines[i], voice, met)) fits++;
            if (fits == 0) return null;

            int left = (turn % fits + fits) % fits;
            for (int i = 0; i < Lines.Length; i++)
            {
                if (Fits(in Lines[i], voice, met) && left-- == 0) return Lines[i].Words(touch);
            }
            return null;
        }

        private static bool Fits(in Line line, AdviceVoice voice, AdviceNeeds met)
        {
            return line.Voice == voice && (line.Needs & ~met) == 0;
        }
    }
}
