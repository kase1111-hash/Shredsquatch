using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// The player's progress as the account holds it: everything that is the player's and nothing that is
    /// the device's (volumes, frame rate, the player's own pictures, a run that was cut off). Two of them
    /// become one with SaveMerge. JsonUtility writes it, so everything is a public field; it says nothing of
    /// a field it does not know, so a new one needs a higher SaveText.Version and a rule in SaveMerge.
    /// </summary>
    [Serializable]
    public sealed class SaveFile
    {
        /// <summary>The bests and what is unlocked. Its four totals are 0 here: they are the sum of Devices.</summary>
        public PlayerProgress Progress = new PlayerProgress();

        /// <summary>What was counted on each device, by Id. A device only ever adds to its own.</summary>
        public List<DeviceCounts> Devices = new List<DeviceCounts>();

        /// <summary>AchievementId numbers in rising order, those nobody knows yet too.</summary>
        public List<int> Achievements = new List<int>();

        public LocalLeaderboardData Board = new LocalLeaderboardData();

        /// <summary>The best run's pace by Difficulty (GhostCodec, base64), empty where there is none.</summary>
        public string[] Tapes = NoTapes();

        /// <summary>A place for every difficulty's tape, all of them empty.</summary>
        public static string[] NoTapes()
        {
            var tapes = new string[Difficulties.Order.Length];
            for (int i = 0; i < tapes.Length; i++) tapes[i] = string.Empty;
            return tapes;
        }

        /// <summary>The one-time hints that were shown (their PlayerPrefs keys), in order.</summary>
        public List<string> Hints = new List<string>();

        /// <summary>What the rider and the board look like (SaveLooks), and when that was last changed (UTC ticks, 0 never).</summary>
        public long LooksStamp;
        public string Looks = string.Empty;
    }

    /// <summary>
    /// What one device has counted, ever. Kept apart so that two copies of a save can be put together any
    /// number of times and nothing counts twice: of one device the higher count is the later one, and the
    /// player's total is the sum of the devices.
    /// Lengths are whole millimetres, so that sums are exact; the game's own totals are floats.
    /// </summary>
    [Serializable]
    public sealed class DeviceCounts
    {
        public string Id = string.Empty;
        public long Runs;
        public long DistanceMm;
        public long Coins;
        public long Paid;
        public long Tricks;
        public long Bears;
        public long Flocks;
        public long RailMm;

        /// <summary>The snow bike was bought on this device (not brought to it), so its price is in Paid.</summary>
        public bool Bike;

        // Far past anything ridden, and far enough from the end of a long for any number of devices
        private const long Most = 1000000000000000L;
        private const double MmInKm = 1000000.0, MmInMetre = 1000.0;

        public bool IsNothing => Runs == 0 && DistanceMm == 0 && Coins == 0 && Paid == 0 && Tricks == 0 && Bears == 0
            && Flocks == 0 && RailMm == 0 && !Bike;

        /// <summary>
        /// The totals the game keeps, in these units. A length is rounded to the nearest millimetre, half
        /// away from 0; Bike is whether it is owned at all.
        /// </summary>
        public static DeviceCounts Read(PlayerProgress progress, AchievementSaveData achievements)
        {
            return new DeviceCounts
            {
                Runs = Sound(progress.TotalRuns),
                DistanceMm = Millimetres(progress.TotalDistance, MmInKm),
                Coins = Sound(progress.TotalCoins),
                Paid = Sound(progress.CoinsPaid),
                Bike = progress.SnowBikeUnlocked,
                Tricks = Sound(achievements.TotalTricksLanded),
                Bears = Sound(achievements.TotalBearsTagged),
                Flocks = Sound(achievements.TotalFlocksFlushed),
                RailMm = Millimetres(achievements.TotalRailMeters, MmInMetre)
            };
        }

        /// <summary>Make these the totals the game keeps: a length as the float nearest to it, a count no higher than an int goes.</summary>
        public void Write(PlayerProgress progress, AchievementSaveData achievements)
        {
            progress.TotalRuns = Int(Runs);
            progress.TotalDistance = (float)(DistanceMm / MmInKm);
            progress.TotalCoins = Int(Coins);
            progress.CoinsPaid = Int(Paid);
            progress.SnowBikeUnlocked |= Bike;
            achievements.TotalTricksLanded = Int(Tricks);
            achievements.TotalBearsTagged = Int(Bears);
            achievements.TotalFlocksFlushed = Int(Flocks);
            achievements.TotalRailMeters = (float)(RailMm / MmInMetre);
        }

        /// <summary>
        /// What all these devices make together. The bike is paid for once however many of them bought it
        /// before they heard of each other: the others' price comes back.
        /// </summary>
        public static DeviceCounts Sum(List<DeviceCounts> devices)
        {
            var sum = new DeviceCounts();
            int bikes = 0;
            foreach (DeviceCounts device in devices)
            {
                sum = Each(sum, device, (a, b) => a + b);
                if (device.Bike) bikes++;
            }
            sum.Bike = bikes > 0;
            // Bought with coins of a run that is still open, a bike is not in Paid yet: nobody has less than nothing paid
            sum.Paid = Math.Max(0L, sum.Paid - Math.Max(0, bikes - 1) * (long)BikeShopRules.Price);
            return sum;
        }

        /// <summary>The same device in two copies: each count's higher one.</summary>
        public static DeviceCounts Later(DeviceCounts a, DeviceCounts b)
        {
            DeviceCounts later = Each(a, b, Math.Max);
            later.Id = a.Id;
            later.Bike = a.Bike || b.Bike;
            return later;
        }

        /// <summary>A copy with nothing in it that cannot be.</summary>
        public DeviceCounts Copy()
        {
            DeviceCounts copy = Each(this, this, (a, _) => Sound(a));
            copy.Id = Id ?? string.Empty;
            copy.Bike = Bike;
            return copy;
        }

        /// <summary>Every count by the same rule. Id and Bike are the caller's.</summary>
        public static DeviceCounts Each(DeviceCounts a, DeviceCounts b, Func<long, long, long> rule)
        {
            return new DeviceCounts
            {
                Runs = rule(a.Runs, b.Runs),
                DistanceMm = rule(a.DistanceMm, b.DistanceMm),
                Coins = rule(a.Coins, b.Coins),
                Paid = rule(a.Paid, b.Paid),
                Tricks = rule(a.Tricks, b.Tricks),
                Bears = rule(a.Bears, b.Bears),
                Flocks = rule(a.Flocks, b.Flocks),
                RailMm = rule(a.RailMm, b.RailMm)
            };
        }

        /// <summary>Whether the counts and the bike are the same, whosever they are.</summary>
        public bool Same(DeviceCounts other)
        {
            return Runs == other.Runs && DistanceMm == other.DistanceMm && Coins == other.Coins && Paid == other.Paid
                && Tricks == other.Tricks && Bears == other.Bears && Flocks == other.Flocks && RailMm == other.RailMm
                && Bike == other.Bike;
        }

        private static long Sound(long count) => Math.Min(Most, Math.Max(0L, count));

        private static int Int(long count) => (int)Math.Min(int.MaxValue, Math.Max(0L, count));

        private static long Millimetres(float length, double perUnit)
        {
            if (!(length > 0f)) return 0L;      // NaN too
            return (long)Math.Round(Math.Min(Most, length * perUnit), MidpointRounding.AwayFromZero);
        }
    }
}
