using System;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// What to go for next, for the second half of the unlock pop-up: the achievement a player is nearest to, and
    /// how far along it they are. Never a hidden one, and none that is a surprise to be come upon: naming it would
    /// give it away.
    /// </summary>
    public static class AchievementGoals
    {
        /// <summary>What belongs together: with one of them just unlocked, another of its kind goes first.</summary>
        public enum Family { Distance, Tricks, Rails, Modes, Skill, Chase, Animals, Lake, Lodge, Tunnels, Score, Surprise }

        /// <summary>What a goal's progress is counted in.</summary>
        public enum Measure
        {
            /// <summary>Done or not.</summary>
            None,
            /// <summary>"640 of 1,000".</summary>
            Count,
            /// <summary>"640 of 1,000 m".</summary>
            Metres,
            /// <summary>The best run's: "best 7.42 km".</summary>
            BestKm,
            /// <summary>"best 312,450".</summary>
            BestPoints
        }

        public readonly struct Goal
        {
            public readonly AchievementId Id;
            public readonly Family Family;
            /// <summary>How likely a next run is to bring it, 0 to 1, with nothing known of the progress. 0: never named.</summary>
            public readonly float Ease;
            /// <summary>What it is for in at most LongestShort letters: a phone has one line for it.</summary>
            public readonly string Short;
            public readonly Measure Measure;

            public Goal(AchievementId id, Family family, float ease, string shortText, Measure measure = Measure.None)
            {
                Id = id;
                Family = family;
                Ease = ease;
                Short = shortText;
                Measure = measure;
            }

            public bool IsNamed => Ease > 0f;
        }

        public const int LongestShort = 16;

        /// <summary>Another of the kind just unlocked is worth this much of the way to a goal.</summary>
        private const float SameFamily = 0.15f;

        /// <summary>One row for every achievement (AchievementGoalsTests).</summary>
        public static readonly Goal[] Table =
        {
            new Goal(AchievementId.FirstRun, Family.Distance, 1f, "Finish one run"),
            new Goal(AchievementId.Distance5K, Family.Distance, 0.40f, "5 km in one run", Measure.BestKm),
            new Goal(AchievementId.Distance10K, Family.Distance, 0.20f, "10 km in one run", Measure.BestKm),
            new Goal(AchievementId.Distance20K, Family.Distance, 0.08f, "20 km in one run", Measure.BestKm),
            new Goal(AchievementId.Distance30K, Family.Distance, 0.03f, "30 km in one run", Measure.BestKm),
            new Goal(AchievementId.TrickNovice, Family.Tricks, 0.35f, "Land 100 tricks", Measure.Count),
            new Goal(AchievementId.TrickMaster, Family.Tricks, 0.05f, "1,000 tricks", Measure.Count),
            new Goal(AchievementId.ComboKing, Family.Tricks, 0.28f, "A combo of 10"),
            new Goal(AchievementId.RailRider, Family.Rails, 0.30f, "1,000 m of rails", Measure.Metres),
            new Goal(AchievementId.NightOwl, Family.Modes, 0.24f, "Night till dawn"),
            new Goal(AchievementId.AvalancheSurvivor, Family.Modes, 0.22f, "5 km, Avalanche"),
            new Goal(AchievementId.StormChaser, Family.Modes, 0.23f, "5 km in a storm"),
            new Goal(AchievementId.SpeedDemon, Family.Skill, 0.34f, "Reach 135 km/h"),
            new Goal(AchievementId.CloseCall, Family.Chase, 0.32f, "Out of the red"),
            new Goal(AchievementId.OldFriend, Family.Surprise, 0f, "The Classic Yeti"),
            new Goal(AchievementId.GoldenLegend, Family.Surprise, 0f, "The golden one"),
            new Goal(AchievementId.GetMeOff, Family.Surprise, 0f, "An old joke"),
            new Goal(AchievementId.BearTag, Family.Animals, 0.36f, "Tag a bear"),
            new Goal(AchievementId.BearTracker, Family.Animals, 0.10f, "Tag 5 bears", Measure.Count),
            new Goal(AchievementId.Birdwatcher, Family.Animals, 0.20f, "Flush 25 flocks", Measure.Count),
            new Goal(AchievementId.FoxSpotter, Family.Animals, 0.21f, "A hidden fox"),
            new Goal(AchievementId.HostileTakeover, Family.Surprise, 0f, "Mug the mogul"),
            new Goal(AchievementId.EscapeArtist, Family.Chase, 0.26f, "1000 m clear"),
            new Goal(AchievementId.SlalomAce, Family.Skill, 0.38f, "All 10 gates"),
            new Goal(AchievementId.SkiPatrol, Family.Modes, 0.25f, "3 skiers home"),
            new Goal(AchievementId.CurlingWin, Family.Lake, 0.27f, "Win at curling"),
            new Goal(AchievementId.SnowBike, Family.Lodge, 0.12f, "Get a snow bike"),
            new Goal(AchievementId.WholeRail, Family.Rails, 0.29f, "All 250 m of it"),
            new Goal(AchievementId.NotWaldo, Family.Surprise, 0f, "Tag the hiker"),
            new Goal(AchievementId.SnowGauntlet, Family.Tunnels, 0.19f, "Win a gauntlet"),
            new Goal(AchievementId.GoneFishing, Family.Lake, 0.25f, "A 5 kg fish"),
            new Goal(AchievementId.Bullseye, Family.Lodge, 0.31f, "Hit the middle"),
            new Goal(AchievementId.HouseChampion, Family.Lodge, 0.11f, "Win all three"),
            new Goal(AchievementId.UnderTheIce, Family.Tunnels, 0.18f, "The ice tunnel"),
            new Goal(AchievementId.SecondRail, Family.Tunnels, 0.17f, "The other rail"),
            new Goal(AchievementId.Score100K, Family.Score, 0.15f, "100,000 points", Measure.BestPoints),
            new Goal(AchievementId.Score500K, Family.Score, 0.04f, "500,000 points", Measure.BestPoints),
            new Goal(AchievementId.Score1M, Family.Score, 0.01f, "1,000,000 points", Measure.BestPoints),
            new Goal(AchievementId.WildlifeSpotter, Family.Animals, 0.16f, "See every kind", Measure.Count)
        };

        public static bool TryFind(AchievementId id, out Goal goal)
        {
            foreach (Goal row in Table)
            {
                if (row.Id != id) continue;
                goal = row;
                return true;
            }
            goal = default;
            return false;
        }

        /// <summary>
        /// The goal to name after one was unlocked: the nearest to done of those still open, by their progress or, for
        /// one without any, by how readily it comes. share gives how much of one is done, 0 to 1. False when none is left.
        /// </summary>
        public static bool TryNext(AchievementId unlocked, Func<AchievementId, bool> isOpen, Func<AchievementId, float> share, out Goal next)
        {
            Family family = TryFind(unlocked, out Goal done) ? done.Family : Family.Surprise;
            float best = 0f;
            next = default;
            foreach (Goal goal in Table)
            {
                if (!goal.IsNamed || goal.Id == unlocked || !isOpen(goal.Id)) continue;
                float near = Math.Max(goal.Ease, goal.Measure == Measure.None ? 0f : share(goal.Id));
                if (goal.Family == family) near += SameFamily;
                if (near <= best) continue;
                best = near;
                next = goal;
            }
            return best > 0f;
        }

        /// <summary>How far along it is, in words, or null with nothing done yet: a goal is not started off with a nought.</summary>
        public static string Progress(Measure measure, float progress, float target)
        {
            if (!(progress > 0f)) return null;
            switch (measure)
            {
                case Measure.Count: return (int)progress < 1 ? null : Whole(progress) + " of " + Whole(target);
                case Measure.Metres: return (int)progress < 1 ? null : Whole(progress) + " of " + Whole(target) + " m";
                case Measure.BestPoints: return "best " + Whole(progress);
                case Measure.BestKm:
                {
                    // Cut, not rounded: 4.999 km is not five
                    int hundredths = (int)(progress * 100f);
                    return hundredths < 1 ? null : "best " + Two(hundredths) + " km";
                }
                default: return null;
            }
        }

        /// <summary>The line under a goal's name, where there is room: "Land 1,000 tricks: 640 of 1,000".</summary>
        public static string Line(string description, string progress)
        {
            return string.IsNullOrEmpty(progress) ? description : description + ": " + progress;
        }

        private static string Whole(float value) => ((int)value).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        private static string Two(int hundredths) => (hundredths / 100f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }
}
