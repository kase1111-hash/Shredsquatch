using System;
using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// Two copies of a player's progress as one. Nothing is lost and nothing counts twice, whichever is given
    /// first, in whatever order many are put together and however often the same one comes round again: the
    /// answer is always the same to the last letter. Every rule here is a "higher of", an "either", a union
    /// or the first by an order in which no two different things are equal, and has to stay one.
    /// </summary>
    public static class SaveMerge
    {
        /// <summary>The two together, in a new file: neither is changed. Null is a file with nothing in it.</summary>
        public static SaveFile Merge(SaveFile a, SaveFile b)
        {
            a = Tidy(a);
            b = Tidy(b);
            var both = new SaveFile
            {
                Progress = Bests(a.Progress, b.Progress),
                Devices = Devices(a.Devices, b.Devices),
                Board = new LocalLeaderboardData
                {
                    DistanceEntries = Entries(a.Board.DistanceEntries, b.Board.DistanceEntries),
                    TrickScoreEntries = Entries(a.Board.TrickScoreEntries, b.Board.TrickScoreEntries),
                    DailyEntries = Entries(a.Board.DailyEntries, b.Board.DailyEntries)
                }
            };

            for (int i = 0; i < both.Tapes.Length; i++) both.Tapes[i] = BetterTape(a.Tapes[i], b.Tapes[i]);

            var unlocked = new HashSet<int>(a.Achievements);
            unlocked.UnionWith(b.Achievements);
            both.Achievements.AddRange(unlocked);
            both.Hints = Words(a.Hints, b.Hints);

            // Ordinal: it only has to come out the same everywhere
            bool first = a.LooksStamp != b.LooksStamp ? a.LooksStamp > b.LooksStamp : string.CompareOrdinal(a.Looks, b.Looks) >= 0;
            both.LooksStamp = first ? a.LooksStamp : b.LooksStamp;
            both.Looks = first ? a.Looks : b.Looks;

            return Earned(both);
        }

        /// <summary>What a file says, with nothing missing in it, nothing twice, and everything in its order: Merge of it with itself.</summary>
        public static SaveFile Normal(SaveFile file) => Merge(file, null);

        // What the parts together have earned, though neither had: it follows from the rest, so it changes no order
        private static SaveFile Earned(SaveFile file)
        {
            DeviceCounts sum = DeviceCounts.Sum(file.Devices);
            LifetimeAchievements.Reached(sum.Tricks, sum.RailMm / 1000.0, sum.Bears, sum.Flocks, file.Achievements);
            WildlifeAchievements.ReachedSpotter(file.Hints, file.Achievements);
            file.Achievements.Sort();
            file.Progress.SnowBikeUnlocked |= sum.Bike;
            return file;
        }

        // Only what Merge itself could not read: JsonUtility and older builds can leave parts out
        private static SaveFile Tidy(SaveFile file)
        {
            var tidy = new SaveFile();
            if (file == null) return tidy;
            if (file.Progress != null) tidy.Progress = file.Progress;
            if (file.Devices != null) tidy.Devices = file.Devices;
            if (file.Achievements != null) tidy.Achievements = file.Achievements;
            if (file.Hints != null) tidy.Hints = file.Hints;
            if (file.Board != null) tidy.Board = file.Board;
            for (int i = 0; i < tidy.Tapes.Length; i++)
            {
                if (file.Tapes != null && i < file.Tapes.Length) tidy.Tapes[i] = file.Tapes[i] ?? string.Empty;
            }
            tidy.Looks = file.Looks ?? string.Empty;
            tidy.LooksStamp = Math.Max(0L, file.LooksStamp);
            return tidy;
        }

        private static PlayerProgress Bests(PlayerProgress a, PlayerProgress b)
        {
            var best = new PlayerProgress
            {
                // Normal's can be written nowhere but in the best of all (BestDistanceOn), which the other's may hide
                BestDistanceNormal = Longer(a.BestDistanceOn(Difficulty.Normal), b.BestDistanceOn(Difficulty.Normal)),
                BestDistanceEasy = Longer(a.BestDistanceEasy, b.BestDistanceEasy),
                BestDistanceHard = Longer(a.BestDistanceHard, b.BestDistanceHard),
                BestDistanceExtreme = Longer(a.BestDistanceExtreme, b.BestDistanceExtreme),
                BestTrickScoreNormal = Higher(a.BestTrickScoreOn(Difficulty.Normal), b.BestTrickScoreOn(Difficulty.Normal)),
                BestTrickScoreEasy = Higher(a.BestTrickScoreEasy, b.BestTrickScoreEasy),
                BestTrickScoreHard = Higher(a.BestTrickScoreHard, b.BestTrickScoreHard),
                BestTrickScoreExtreme = Higher(a.BestTrickScoreExtreme, b.BestTrickScoreExtreme),
                BestRescueScoreEasy = Higher(a.BestRescueScoreEasy, b.BestRescueScoreEasy),
                BestRescueScoreNormal = Higher(a.BestRescueScoreNormal, b.BestRescueScoreNormal),
                BestRescueScoreHard = Higher(a.BestRescueScoreHard, b.BestRescueScoreHard),
                BestRescueScoreExtreme = Higher(a.BestRescueScoreExtreme, b.BestRescueScoreExtreme),
                BestRescuedEasy = Higher(a.BestRescuedEasy, b.BestRescuedEasy),
                BestRescuedNormal = Higher(a.BestRescuedNormal, b.BestRescuedNormal),
                BestRescuedHard = Higher(a.BestRescuedHard, b.BestRescuedHard),
                BestRescuedExtreme = Higher(a.BestRescuedExtreme, b.BestRescuedExtreme),
                BestCombo = Higher(a.BestCombo, b.BestCombo),
                SnowBikeUnlocked = a.SnowBikeUnlocked || b.SnowBikeUnlocked,
                NightModeUnlocked = a.NightModeUnlocked || b.NightModeUnlocked,
                AvalancheModeUnlocked = a.AvalancheModeUnlocked || b.AvalancheModeUnlocked,
                StormModeUnlocked = a.StormModeUnlocked || b.StormModeUnlocked,
                GoldenSasquatchUnlocked = a.GoldenSasquatchUnlocked || b.GoldenSasquatchUnlocked,
                GhostModeUnlocked = a.GhostModeUnlocked || b.GhostModeUnlocked,
                BeatenEasy = a.BeatenEasy || b.BeatenEasy,
                BeatenNormal = a.BeatenNormal || b.BeatenNormal,
                BeatenHard = a.BeatenHard || b.BeatenHard,
                BeatenExtreme = a.BeatenExtreme || b.BeatenExtreme,
                BestFishGrams = Higher(a.BestFishGrams, b.BestFishGrams),
                BestDarts = Higher(a.BestDarts, b.BestDarts),
                BestToast = Higher(a.BestToast, b.BestToast),
                BestShuffle = Higher(a.BestShuffle, b.BestShuffle),
                DogStory = Higher(a.DogStory, b.DogStory),
                BestDogLapEasy = Quicker(a.BestDogLapEasy, b.BestDogLapEasy),
                BestDogLapNormal = Quicker(a.BestDogLapNormal, b.BestDogLapNormal),
                BestDogLapHard = Quicker(a.BestDogLapHard, b.BestDogLapHard),
                BestDogLapExtreme = Quicker(a.BestDogLapExtreme, b.BestDogLapExtreme),
                UnlockedSkins = Words(a.UnlockedSkins, b.UnlockedSkins).ToArray(),
                UnlockedTrails = Words(a.UnlockedTrails, b.UnlockedTrails).ToArray()
            };
            // The kind goes with its fish: of two as heavy the higher number, and of no fish none
            best.BestFishKind = best.BestFishGrams > 0 ? Higher(KindOf(a, best.BestFishGrams), KindOf(b, best.BestFishGrams)) : 0;
            best.BestDistance = Longer(Longer(a.BestDistance, b.BestDistance),
                Longer(Longer(best.BestDistanceNormal, best.BestDistanceEasy), Longer(best.BestDistanceHard, best.BestDistanceExtreme)));
            best.BestTrickScore = Higher(Higher(a.BestTrickScore, b.BestTrickScore),
                Higher(Higher(best.BestTrickScoreNormal, best.BestTrickScoreEasy), Higher(best.BestTrickScoreHard, best.BestTrickScoreExtreme)));
            return best;
        }

        private static int KindOf(PlayerProgress of, int grams) => of.BestFishGrams == grams ? of.BestFishKind : 0;

        private static float Longer(float a, float b) => Math.Max(Length(a), Length(b));

        private static float Length(float km) => km > 0f && !float.IsInfinity(km) ? km : 0f;

        private static int Higher(int a, int b) => Math.Max(0, Math.Max(a, b));

        // The shorter of two times, where none (0 or less) is no time at all
        private static int Quicker(int a, int b) => a <= 0 ? Math.Max(0, b) : b <= 0 ? a : Math.Min(a, b);

        private static List<DeviceCounts> Devices(List<DeviceCounts> a, List<DeviceCounts> b)
        {
            var byId = new Dictionary<string, DeviceCounts>(StringComparer.Ordinal);
            foreach (List<DeviceCounts> side in new[] { a, b })
            {
                foreach (DeviceCounts device in side)
                {
                    if (device == null || string.IsNullOrEmpty(device.Id)) continue;
                    DeviceCounts sound = device.Copy();
                    if (sound.IsNothing) continue;
                    byId[sound.Id] = byId.TryGetValue(sound.Id, out DeviceCounts other) ? DeviceCounts.Later(other, sound) : sound;
                }
            }
            var devices = new List<DeviceCounts>(byId.Values);
            devices.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
            return devices;
        }

        private static List<string> Words(IEnumerable<string> a, IEnumerable<string> b)
        {
            var all = new HashSet<string>(StringComparer.Ordinal);
            if (a != null) all.UnionWith(a);
            if (b != null) all.UnionWith(b);
            all.Remove(null);
            all.Remove(string.Empty);
            var words = new List<string>(all);
            words.Sort(string.CompareOrdinal);
            return words;
        }

        // ---- The boards ------------------------------------------------------------------

        // A run is known by when it was ridden, on what and how far: there is no other mark on it
        private static List<LeaderboardEntry> Entries(List<LeaderboardEntry> a, List<LeaderboardEntry> b)
        {
            var all = new List<LeaderboardEntry>();
            foreach (List<LeaderboardEntry> side in new[] { a, b })
            {
                if (side == null) continue;
                foreach (LeaderboardEntry entry in side)
                {
                    if (entry == null || float.IsNaN(entry.Score) || float.IsInfinity(entry.Score)) continue;
                    all.Add(new LeaderboardEntry
                    {
                        PlayerName = entry.PlayerName ?? string.Empty,
                        Score = entry.Score,
                        TimestampTicks = entry.TimestampTicks,
                        GameMode = entry.GameMode,
                        Difficulty = entry.Difficulty
                    });
                }
            }
            all.Sort(Order);

            var kept = new List<LeaderboardEntry>(all.Count);
            var ofDifficulty = new Dictionary<int, int>();
            LeaderboardEntry last = null;
            foreach (LeaderboardEntry entry in all)
            {
                if (last != null && OrderOfRuns(last, entry) == 0) continue;
                last = entry;
                ofDifficulty.TryGetValue((int)entry.Difficulty, out int count);
                if (count >= LeaderboardRules.Most) continue;
                ofDifficulty[(int)entry.Difficulty] = count + 1;
                kept.Add(entry);
            }
            return kept;
        }

        // As LeaderboardRules has them: best first, and of two as good the older
        private static int OrderOfRuns(LeaderboardEntry a, LeaderboardEntry b)
        {
            int order = b.Score.CompareTo(a.Score);
            if (order == 0) order = a.TimestampTicks.CompareTo(b.TimestampTicks);
            if (order == 0) order = ((int)a.GameMode).CompareTo((int)b.GameMode);
            if (order == 0) order = ((int)a.Difficulty).CompareTo((int)b.Difficulty);
            return order;
        }

        private static int Order(LeaderboardEntry a, LeaderboardEntry b)
        {
            int order = OrderOfRuns(a, b);
            return order != 0 ? order : string.CompareOrdinal(a.PlayerName, b.PlayerName);
        }

        // ---- The tapes -------------------------------------------------------------------

        // Runs that end in the same stretch of this length came as far as each other. GhostTape.Beats allows as
        // much, but by how far apart two runs are, and by that rule a can beat b, b beat c and c beat a: which
        // one is left would depend on who met whom first. Every lap of the course has its own, laid so that the
        // mat a finished run ends on (LodgePlan.MatV0 to MatV1, 24 m) is in the middle of one.
        private const double Stretch = 30.0;

        private static string BetterTape(string a, string b)
        {
            if (string.Equals(a, b, StringComparison.Ordinal)) return Decode(a) != null ? a : string.Empty;
            GhostTape one = Decode(a), other = Decode(b);
            if (one == null) return other != null ? b : string.Empty;
            if (other == null) return a;

            double end = StretchOf(one), otherEnd = StretchOf(other);
            if (end != otherEnd) return end > otherEnd ? a : b;

            // As far: the one that was quicker to where the stretch begins, which both have reached
            long time = Milliseconds(one, end), otherTime = Milliseconds(other, end);
            if (time != otherTime) return time < otherTime ? a : b;
            if (one.Metres != other.Metres) return one.Metres > other.Metres ? a : b;
            return string.CompareOrdinal(a, b) >= 0 ? a : b;
        }

        // Where the stretch the run ended in begins (m); at the start of the course for the shortest
        private static double StretchOf(GhostTape tape)
        {
            int cycle = Math.Max(0, CourseMap.CycleOf(tape.Metres));
            double lap = cycle > 0 ? CourseMap.CycleStart(cycle) : 0.0;
            double mat = CourseMap.SectionStart(CourseSection.Lodge, cycle) + 0.5 * (LodgePlan.MatV0 + LodgePlan.MatV1 - Stretch);
            return Math.Max(lap, mat + Stretch * Math.Floor((tape.Metres - mat) / Stretch));
        }

        private static long Milliseconds(GhostTape tape, double metres) => (long)Math.Round(tape.TimeAt(metres) * 1000.0);

        private static GhostTape Decode(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            try
            {
                return GhostCodec.TryDecode(Convert.FromBase64String(text), out GhostTape tape) ? tape : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
