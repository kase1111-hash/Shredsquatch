using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Every run counts once, whenever the page closes. A game as GameManager and KeptRunStore play it, over a
    /// file that reaches the disk late and a page's copy that is written at once, closed at any moment: hundreds
    /// of players who ride, pause, buy, give up, are caught, close the page and come back in any order.
    /// </summary>
    [TestFixture]
    public class KeptRunOrderTests
    {
        /// <summary>What one write of PlayerPrefs holds: all of it is on the disk, or none.</summary>
        private sealed class File
        {
            public PlayerProgress Progress = new PlayerProgress();
            public KeptRun Kept;
            public string Banked = string.Empty;
            public List<string> Counted = new List<string>();      // the test's own: which runs are in the progress
            public int Coins;                                       // and the coins they brought

            public File Copy() => new File
            {
                Progress = new PlayerProgress
                {
                    TotalCoins = Progress.TotalCoins,
                    CoinsPaid = Progress.CoinsPaid,
                    TotalRuns = Progress.TotalRuns,
                    SnowBikeUnlocked = Progress.SnowBikeUnlocked
                },
                Kept = KeptRunOrderTests.Copy(Kept),
                Banked = Banked,
                Counted = new List<string>(Counted),
                Coins = Coins
            };
        }

        private static KeptRun Copy(KeptRun run)
        {
            if (run == null) return null;
            var copy = new KeptRun
            {
                RunId = run.RunId, Serial = run.Serial, Over = run.Over, EndReason = run.EndReason,
                CourseZ = run.CourseZ, Metres = run.Metres
            };
            copy.Stats.CopyFrom(run.Stats);
            return copy;
        }

        private sealed class Player
        {
            // What outlives the page
            public File Disk = new File();
            public KeptRun Page;

            // The visit
            public File Now;
            private readonly Queue<File> _writing = new Queue<File>();
            private KeptRun _cutOff, _also;
            private readonly RunStats _run = new RunStats();
            private string _id = string.Empty;
            private int _serial;
            private bool _recorded = true;
            public bool Riding;

            // What the test knows of the runs
            public readonly Dictionary<string, int> Kept = new Dictionary<string, int>();    // the coins last written down or counted
            private int _runs;
            private readonly bool _hasPage;

            public Player(bool hasPage) => _hasPage = hasPage;

            public bool AtTheTitle => Now != null && !Riding;
            public bool HasCutOff => _cutOff != null;

            public void Open()
            {
                Now = Disk.Copy();
                _writing.Clear();
                Riding = false;
                _recorded = true;
                _id = string.Empty;
                _cutOff = KeptRunRules.Pick(Now.Kept, _hasPage ? Page : null, Now.Banked, out _also);
                _cutOff = Copy(_cutOff);
                _also = Copy(_also);
                bool settled = KeptRunRules.SettleBike(_also, Now.Progress) | KeptRunRules.SettleBike(_cutOff, Now.Progress);
                if (settled) Save();
                // A few frames on: what cannot be ridden on is counted
                Bank(ref _also);
                if (_cutOff != null && !KeptRunRules.CanRideOn(_cutOff, 0)) Bank(ref _cutOff);
            }

            /// <summary>The page goes, with whatever is still on its way to the disk.</summary>
            public void Close()
            {
                Now = null;
                _writing.Clear();
                Riding = false;
            }

            private void Save() => _writing.Enqueue(Now.Copy());

            /// <summary>One more write reaches the disk.</summary>
            public bool Flush()
            {
                if (_writing.Count == 0) return false;
                Disk = _writing.Dequeue();
                return true;
            }

            public void Start()
            {
                if (Riding) Record(RunEndReason.Quit);
                else
                {
                    Bank(ref _also);
                    Bank(ref _cutOff);
                }
                Begin();
            }

            private void Begin()
            {
                _run.Reset();
                _id = string.Empty;
                _serial = 0;
                _recorded = false;
                Riding = true;
            }

            public void Continue()
            {
                KeptRun run = _cutOff;
                Assert.IsTrue(KeptRunRules.CanRideOn(run, 0));
                Bank(ref _also);
                _cutOff = null;
                Begin();
                _run.CopyFrom(run.Stats);
                _id = run.RunId;
                _serial = run.Serial;
            }

            public void Ride(int coins)
            {
                if (_recorded) return;
                _run.CoinsCollected += coins;
                _run.Distance += 0.3f;
                _run.RunSeconds += 12.0;
            }

            private KeptRun Describe()
            {
                if (_id.Length == 0) _id = "run" + _runs++;
                var run = new KeptRun { RunId = _id, Serial = ++_serial, CourseZ = _run.Distance * 1000.0, Metres = _run.Distance * 1000.0 };
                run.Stats.CopyFrom(_run);
                return run;
            }

            private bool WriteDown()
            {
                if (_recorded || _run.Distance < KeptRunRules.LeastKm) return false;
                KeptRun run = Describe();
                if (_hasPage) Page = run;
                Now.Kept = run;
                Kept[_id] = _run.CoinsCollected;
                return true;
            }

            public void Keep(bool toDisk)
            {
                if (WriteDown() && toDisk) Save();
            }

            public void Lose()
            {
                if (_recorded || _run.Distance < KeptRunRules.LeastKm) return;
                KeptRun run = Describe();
                run.Over = true;
                run.EndReason = RunEndReason.Crevasse;
                if (_hasPage) Page = run;
                Now.Kept = run;
                Kept[_id] = _run.CoinsCollected;
                Save();
            }

            public void Buy()
            {
                if (_recorded || _run.Distance < KeptRunRules.LeastKm || !Now.Progress.BuySnowBike(_run)) return;
                WriteDown();
                Save();
            }

            public void End(RunEndReason reason, bool leave)
            {
                Record(reason);
                if (leave) Riding = false;
            }

            private void Record(RunEndReason reason)
            {
                if (_recorded) return;
                _recorded = true;
                if (reason == RunEndReason.Quit && _run.Distance < KeptRunRules.LeastKm && _serial == 0) return;

                Now.Progress.RecordRun(_run, reason);
                if (_hasPage && Riding)
                {
                    KeptRun run = Describe();
                    run.Over = true;
                    run.EndReason = reason;
                    Page = run;
                }
                // Without a page, one that was never written down has no name: here it gets one
                string name = _id.Length > 0 ? _id : "run" + _runs++;
                Now.Counted.Add(name);
                if (Riding) Kept[name] = _run.CoinsCollected;
                Now.Coins += _run.CoinsCollected;
                Now.Banked = KeptRunRules.AddBanked(Now.Banked, _id);
                Now.Kept = Copy(_cutOff);
                Save();
            }

            private void Bank(ref KeptRun cutOff)
            {
                KeptRun run = cutOff;
                if (run == null) return;
                cutOff = null;
                _run.Reset();
                _run.CopyFrom(run.Stats);
                _id = run.RunId;
                _serial = run.Serial;
                _recorded = false;
                Record(run.Over ? run.EndReason : RunEndReason.Quit);
            }
        }

        // One player's life. late: a write can be on its way for a while, where otherwise it only fails to arrive
        // when the page closes in that very moment
        private static Player Live(int seed, bool hasPage, bool late)
        {
            var random = new Random(seed);
            var player = new Player(hasPage);
            player.Open();
            for (int i = 0; i < 160; i++)
            {
                if (player.Now == null) player.Open();
                else if (player.AtTheTitle)
                {
                    int pick = random.Next(5);
                    if (pick < 2 && player.HasCutOff) player.Continue();
                    else if (pick < 4) player.Start();
                }
                else
                {
                    switch (random.Next(12))
                    {
                        case 0: player.End(random.Next(2) == 0 ? RunEndReason.Caught : RunEndReason.Quit, true); break;
                        case 1: player.End(RunEndReason.Coffee, false); break;      // the receipt is up: the run is over, and nobody has left
                        case 2: player.Start(); break;
                        case 3: player.Buy(); break;
                        case 4: player.Lose(); break;
                        case 5: case 6: player.Keep(true); break;
                        case 7: case 8: player.Keep(false); break;
                        default: player.Ride(random.Next(300)); break;
                    }
                }

                AssertCountedOnce(player, seed, i);
                if (player.Now != null && random.Next(6) == 0) player.Close();
                if (late)
                {
                    if (random.Next(3) == 0) player.Flush();
                }
                else while (player.Flush()) { }
            }

            // The last visit, in peace
            if (player.Now != null)
            {
                while (player.Flush()) { }
                player.Close();
            }
            player.Open();
            while (player.Flush()) { }
            player.Start();
            while (player.Flush()) { }
            AssertCountedOnce(player, seed, -1);
            return player;
        }

        private static void AssertCountedOnce(Player player, int seed, int step)
        {
            foreach (File file in new[] { player.Disk, player.Now })
            {
                if (file == null) continue;
                string when = "player " + seed + ", step " + step;
                Assert.AreEqual(file.Counted.Count, file.Counted.Distinct().Count(), when + ": a run counted twice");
                Assert.AreEqual(file.Coins, file.Progress.TotalCoins, when);
                Assert.IsFalse(file.Kept != null && file.Counted.Contains(file.Kept.RunId), when + ": kept and counted in one file");
            }
        }

        [Test]
        public void WithThePagesCopy_EveryRunWrittenDown_CountsOnce_WithAllItsCoins()
        {
            int bikes = 0;
            for (int seed = 0; seed < 800; seed++)
            {
                Player player = Live(seed, true, false);
                if (player.Disk.Progress.SnowBikeUnlocked) bikes++;
                CollectionAssert.AreEquivalent(player.Kept.Keys, player.Disk.Counted, "player " + seed);
                Assert.AreEqual(player.Kept.Values.Sum(), player.Disk.Progress.TotalCoins, "player " + seed);
                int spent = player.Disk.Progress.SnowBikeUnlocked ? BikeShopRules.Price : 0;
                Assert.AreEqual(spent, player.Disk.Progress.CoinsPaid, "player " + seed + ": the bike is paid for once, in full");
            }
            Assert.Greater(bikes, 200, "enough of them bought one for that to mean something");
        }

        [Test]
        public void WithoutAPage_OrWithASlowDisk_NoRunCountsTwice()
        {
            for (int seed = 0; seed < 800; seed++)
            {
                foreach (bool hasPage in new[] { false, true })
                {
                    Player player = Live(seed, hasPage, seed % 2 == 0);
                    CollectionAssert.IsSubsetOf(player.Disk.Counted, player.Kept.Keys.ToList(), "player " + seed);
                    Assert.LessOrEqual(player.Disk.Progress.TotalCoins, player.Kept.Values.Sum(), "player " + seed);
                }
            }
        }
    }
}
