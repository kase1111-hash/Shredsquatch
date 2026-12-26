namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Which kinds of animal the rider has seen: how near is near enough to count, what the save
    /// calls them, and the line the HUD shows for a new one. An animal counts when it is in view,
    /// near enough for its size, with nothing in the way, for HoldSeconds; or when the rider had to
    /// do with it directly. Engine-free.
    /// </summary>
    public static class SpottingRules
    {
        /// <summary>How many kinds there are (AnimalKind).</summary>
        public const int KindCount = 8;

        /// <summary>The bits of all of them.</summary>
        public const int All = (1 << KindCount) - 1;

        /// <summary>In sight this long at a stretch: a glimpse between two trees is not enough.</summary>
        public const float HoldSeconds = 0.4f;

        /// <summary>How often the rider's eyes are asked.</summary>
        public const float LookInterval = 0.2f;

        /// <summary>From one new kind's line to the next, when two come at once.</summary>
        public const float LineSeconds = 2.6f;

        /// <summary>Of the screen, from its middle: what is at the very edge has not been looked at.</summary>
        public const float ScreenShare = 0.9f;

        /// <summary>Further into the fog than this share of the way to where it hides everything, nothing is made out.</summary>
        public const float FogShare = 0.7f;

        /// <summary>A sight line stops this far short of the animal: an owl's own bough is not in the way of it.</summary>
        public const float StopShort = 0.9f;

        /// <summary>A fox this much blended into the snow is not seen, only found.</summary>
        public const float HiddenFrom = 0.5f;

        /// <summary>An animal of this kind counts from no further than this, metres.</summary>
        public static float RangeOf(AnimalKind kind)
        {
            switch (kind)
            {
                case AnimalKind.Rabbit: return 38f;
                case AnimalKind.Bird:
                case AnimalKind.BrownOwl:
                case AnimalKind.SnowOwl: return 48f;
                case AnimalKind.Fox: return 55f;
                default: return 110f;   // elk, bear, moose
            }
        }

        /// <summary>The PlayerPrefs key, and the account's word (SaveFile.Hints), that remembers a kind as seen.</summary>
        public static string KeyOf(AnimalKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < KindCount ? Keys[index] : null;
        }

        /// <summary>The eight keys, in AnimalKind order. They are in people's saves: never change one.</summary>
        public static readonly string[] Keys =
        {
            "SeenBird", "SeenElk", "SeenFox", "SeenBear", "SeenRabbit", "SeenMoose", "SeenBrownOwl", "SeenSnowOwl"
        };

        /// <summary>A kind's name in the line, in capitals.</summary>
        public static string NameOf(AnimalKind kind)
        {
            switch (kind)
            {
                case AnimalKind.Bird: return "BIRDS";
                case AnimalKind.Elk: return "ELK";
                case AnimalKind.Fox: return "SNOW FOX";
                case AnimalKind.Bear: return "BEAR";
                case AnimalKind.Rabbit: return "RABBIT";
                case AnimalKind.Moose: return "MOOSE";
                case AnimalKind.BrownOwl: return "BROWN OWL";
                case AnimalKind.SnowOwl: return "SNOW OWL";
                default: return "";
            }
        }

        /// <summary>The HUD's line for a new kind, the count-th: "SNOW OWL SPOTTED  5 OF 8".</summary>
        public static string Line(AnimalKind kind, int count)
        {
            return NameOf(kind) + " SPOTTED  " + count + " OF " + KindCount;
        }

        /// <summary>How many kinds the bits hold.</summary>
        public static int Count(int seen)
        {
            int count = 0;
            for (int i = 0; i < KindCount; i++)
            {
                if ((seen & (1 << i)) != 0) count++;
            }
            return count;
        }

        /// <summary>
        /// The kind a piece of news means the rider has met: tagged, tripped, found curled in the
        /// snow, warned or charged by. False for news of something they need not have seen (a
        /// herd's heads coming up behind a rise).
        /// </summary>
        public static bool Met(WildlifeMoment moment, bool wasHidden, out AnimalKind kind)
        {
            kind = AnimalKind.Bird;
            switch (moment)
            {
                case WildlifeMoment.BearStumbled:
                case WildlifeMoment.BearTagged:
                    kind = AnimalKind.Bear;
                    return true;
                case WildlifeMoment.FoxBolted:
                    kind = AnimalKind.Fox;
                    return wasHidden;
                case WildlifeMoment.MooseWarned:
                case WildlifeMoment.MooseCharged:
                case WildlifeMoment.MooseHit:
                    kind = AnimalKind.Moose;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The kind a piece of news puts right by the rider if it happened within MetRange of them: a
        /// flock out of the tree they brush past, an owl off its bough. Further off it has to be seen like anything else.
        /// </summary>
        public static bool MetClose(WildlifeMoment moment, AnimalKind owl, float distance, out AnimalKind kind)
        {
            kind = AnimalKind.Bird;
            if (!(distance <= MetRange)) return false;
            switch (moment)
            {
                case WildlifeMoment.FlockFlushed:
                    return true;
                case WildlifeMoment.HerdScattered:
                    kind = AnimalKind.Elk;
                    return true;
                case WildlifeMoment.OwlFlew:
                    kind = owl;
                    return owl == AnimalKind.BrownOwl || owl == AnimalKind.SnowOwl;
                default:
                    return false;
            }
        }

        /// <summary>An animal that starts up this close to the rider was met, seen for long or not.</summary>
        public const float MetRange = 22f;
    }
}
