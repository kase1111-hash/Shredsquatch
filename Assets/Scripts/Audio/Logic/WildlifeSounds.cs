using Shredsquatch.Audio.Synth;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Audio
{
    /// <summary>What one piece of wildlife news sounds like (WildlifeSounds holds one for every moment).</summary>
    public readonly struct AnimalCall
    {
        /// <summary>The call, from where the news happened: its level, pitch spread, how far it carries and how soon it may repeat.</summary>
        public readonly CueSound Sound;

        /// <summary>The call moves with the animal (the news' Source) while it plays: hooves running off, a fox bolting.</summary>
        public readonly bool Follows;

        /// <summary>
        /// Said by the chased bear's own voice, which stays on the bear and never takes a world
        /// voice from the toys. The other calls share the world voices.
        /// </summary>
        public readonly bool OnBear;

        /// <summary>The rider cheers. Only a bear tag does this: nothing else an animal does makes the rider speak.</summary>
        public readonly bool Cheers;

        /// <summary>A second call that sometimes follows the first: the bull's bugle after its herd's snort.</summary>
        public readonly CueSound Extra;

        /// <summary>How often the second call follows, 0..1 (0: never).</summary>
        public readonly float ExtraChance;

        /// <summary>Seconds from the first call to the second.</summary>
        public readonly float ExtraDelay;

        /// <summary>Seconds the second call rests after it has been heard, so a rare call stays rare.</summary>
        public readonly float ExtraRest;

        public AnimalCall(CueSound sound, bool follows = false, bool onBear = false, bool cheers = false)
            : this(sound, follows, onBear, cheers, default, 0f, 0f, 0f)
        {
        }

        public AnimalCall(CueSound sound, bool follows, bool onBear, bool cheers, CueSound extra, float extraChance,
            float extraDelay, float extraRest)
        {
            Sound = sound;
            Follows = follows;
            OnBear = onBear;
            Cheers = cheers;
            Extra = extra;
            ExtraChance = extraChance;
            ExtraDelay = extraDelay;
            ExtraRest = extraRest;
        }

        /// <summary>A second call can follow this one.</summary>
        public bool HasExtra => ExtraChance > 0f;
    }

    /// <summary>
    /// What each piece of wildlife news sounds like: GameAudioDirector plays these, rolled off in
    /// the world like the toy sounds. Short and throttled, since there can be a lot of wildlife on
    /// a run: one call per flock or herd, never one per animal.
    /// </summary>
    public static class WildlifeSounds
    {
        // In WildlifeMoment order (Calls[(int)moment] is that moment)
        private static readonly AnimalCall[] Calls =
        {
            // FlockFlushed: one burst per flock; the gap folds trees flushing together into one
            new AnimalCall(new CueSound(SoundId.BirdFlush, 0.9f, 0.92f, 1.1f, 8f, 110f, 0.3f), follows: true),

            // HerdAlerted: a snort as the heads come up, and now and then the bull's bugle
            new AnimalCall(new CueSound(SoundId.ElkSnort, 0.8f, 0.92f, 1.08f, 8f, 90f, 0.4f), false, false, false,
                new CueSound(SoundId.ElkBugle, 0.9f, 0.97f, 1.03f, 30f, 400f, 0.9f), 0.35f, 0.45f, 20f),

            // HerdScattered: the gallop runs off with the herd
            new AnimalCall(new CueSound(SoundId.ElkHooves, 0.9f, 0.9f, 1.1f, 8f, 120f, 0.25f), follows: true),

            // FoxAlerted
            new AnimalCall(new CueSound(SoundId.FoxYip, 0.7f, 0.94f, 1.12f, 6f, 80f, 0.3f)),

            // FoxHidden: barely a whisper, close by only
            new AnimalCall(new CueSound(SoundId.FoxHide, 0.6f, 0.95f, 1.05f, 4f, 40f, 0.2f)),

            // FoxBolted
            new AnimalCall(new CueSound(SoundId.FoxYip, 0.75f, 0.94f, 1.12f, 6f, 80f, 0.3f), follows: true),

            // BearAppeared: the startle roar that starts the chase
            new AnimalCall(new CueSound(SoundId.BearRoar, 1f, 1f, 1f, 25f, 420f, 0.5f), onBear: true),

            // BearStumbled
            new AnimalCall(new CueSound(SoundId.BearStumble, 1f, 1f, 1f, 20f, 300f, 0.5f), onBear: true),

            // BearTagged: a grumble, and the rider cheers
            new AnimalCall(new CueSound(SoundId.BearGrowl, 0.9f, 0.95f, 1.05f, 12f, 200f, 0.5f), onBear: true, cheers: true),

            // BearGotAway: one last huff as it goes
            new AnimalCall(new CueSound(SoundId.BearHuff, 0.8f, 0.93f, 1.07f, 8f, 150f, 0.3f), onBear: true),

            // RabbitAlerted: one thump for the group, close by only
            new AnimalCall(new CueSound(SoundId.RabbitThump, 0.5f, 0.95f, 1.08f, 4f, 45f, 0.4f)),

            // RabbitBolted: the scurry goes with it
            new AnimalCall(new CueSound(SoundId.RabbitDash, 0.45f, 0.95f, 1.12f, 4f, 40f, 0.4f), follows: true),

            // RabbitVanished: the same feet, lower, going into the snow
            new AnimalCall(new CueSound(SoundId.RabbitDash, 0.4f, 0.85f, 1f, 4f, 40f, 0.4f)),

            // MooseWarned: heard as far off as it warns a fast rider, for this is what they turn away from
            new AnimalCall(new CueSound(SoundId.MooseSnort, 1f, 0.96f, 1.04f, 14f, 170f, 0.5f)),

            // MooseCharged: the hooves come with it
            new AnimalCall(new CueSound(SoundId.MooseHooves, 1f, 0.97f, 1.05f, 10f, 130f, 0.4f), follows: true),

            // MooseHit
            new AnimalCall(new CueSound(SoundId.MooseHit, 0.9f, 0.95f, 1.05f, 10f, 100f, 0.5f)),

            // MooseLeft: the same hooves, going
            new AnimalCall(new CueSound(SoundId.MooseHooves, 0.75f, 0.88f, 1f, 8f, 110f, 0.4f), follows: true),

            // OwlFlew: a breath of air, and only for whoever is right under it
            new AnimalCall(new CueSound(SoundId.OwlWings, 0.3f, 0.92f, 1.05f, 3f, 26f, 0.4f), follows: true),

            // OwlHooted: far through the trees, and never in a hurry
            new AnimalCall(new CueSound(SoundId.OwlHoot, 0.55f, 0.95f, 1.04f, 14f, 170f, 0.9f)),

            // DogWoofed
            new AnimalCall(new CueSound(SoundId.DogBark, 0.95f, 0.96f, 1.05f, 12f, 130f, 0.5f), follows: true)
        };

        /// <summary>The chased bear's breathing, every 0.6-1.0 s through the chase (BearPanting paces it).</summary>
        public static readonly CueSound Panting = new CueSound(SoundId.BearHuff, 0.7f, 0.94f, 1.06f, 6f, 90f, 0f);

        /// <summary>How many moments have a call.</summary>
        public static int Count => Calls.Length;

        /// <summary>The call for a moment; false for a value that is not a moment, or one that nobody gave a call.</summary>
        public static bool TryGet(WildlifeMoment moment, out AnimalCall call)
        {
            int index = (int)moment;
            if (index < 0 || index >= Calls.Length)
            {
                call = default;
                return false;
            }
            call = Calls[index];
            return call.Sound.Volume > 0f;
        }
    }
}
