using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// One account and the devices that share it: whatever they do, in whatever order, and however often a page
    /// closes in the middle of it, the player ends with what the player has ridden for, everywhere, once.
    /// </summary>
    [TestFixture]
    public class AccountCopyTests
    {
        // ---- A device and an account ------------------------------------------------------------

        /// <summary>
        /// A browser. What is saved is on its disk at once, or, when it is slow, only when Settle is called; a page
        /// that closes before that comes back to the disk as it was.
        /// </summary>
        private sealed class Shelf : IAccountShelf
        {
            public LocalSave Saved = new LocalSave();
            public bool Slow;
            public bool Full;           // the next save fails

            private LocalSave _disk = new LocalSave();

            public string FirstId { get; set; } = string.Empty;

            public LocalSave Read() => Copy(Saved);

            public void KeepLink(LocalSave save)
            {
                Fail();
                LocalSave all = Copy(Saved);
                all.Link = SaveProbe.Clone(save.Link);
                all.DeviceId = save.DeviceId;
                Put(all);
            }

            public void Keep(LocalSave save)
            {
                Fail();
                Put(save);
            }

            public string ToJson(SaveFile file) => SaveProbe.ToJson(file);

            public SaveFile FromJson(string json) => SaveProbe.FromJson(json);

            public void Put(LocalSave save)
            {
                Saved = Copy(save);
                if (!Slow) Settle();
            }

            public void Settle()
            {
                _disk = Copy(Saved);
            }

            public void Close()
            {
                Saved = Copy(_disk);
                Full = false;
            }

            private void Fail()
            {
                if (!Full) return;
                Full = false;
                throw new InvalidOperationException("The store is full");
            }

            // Its properties are made from its fields
            private static LocalSave Copy(LocalSave save) => SaveProbe.Clone(save);
        }

        private sealed class Device
        {
            public readonly Shelf Shelf = new Shelf();
            public AccountCopy Copy;
            public int Longest = SaveText.Longest;

            private readonly World _world;

            public Device(World world)
            {
                _world = world;
                Open();
            }

            public LocalSave Save => Shelf.Saved;

            public DeviceCounts Counts => Shelf.Saved.Counts;

            /// <summary>The page is opened again: only what was saved is still there.</summary>
            public void Open()
            {
                Shelf.Close();
                Copy = new AccountCopy(Shelf, () => ++_world.Clock, _world.NewId, Longest);
            }

            /// <summary>The page hears of the account, the title takes it over, and the answer goes to the account. False when there is none.</summary>
            public bool Exchange()
            {
                Copy.Take(_world.Account);
                Copy.Apply();
                string answer = Copy.Answer();
                if (answer == null) return false;
                _world.Account = answer;
                return true;
            }

            /// <summary>A run, saved as the game saves one.</summary>
            public void Ride(float km = 1.5f, int coins = 40, int spent = 0, int tricks = 3, Difficulty difficulty = Difficulty.Normal)
            {
                LocalSave save = Shelf.Read();
                var run = new RunStats { Distance = km, TrickScore = (int)(km * 100f), CoinsCollected = coins, CoinsSpent = spent, MaxCombo = tricks };
                Record(save, run, tricks, difficulty);
            }

            /// <summary>A run on which the snow bike is bought, if the coins are there and it is not owned.</summary>
            public bool RideAndBuy(int coins)
            {
                LocalSave save = Shelf.Read();
                var run = new RunStats { Distance = 0.5f, CoinsCollected = coins };
                if (!save.Progress.BuySnowBike(run)) return false;
                Shelf.Put(save);
                _world.Bikes++;
                _world.True.Paid += BikeShopRules.Price;
                Record(save, run, 0, Difficulty.Normal);
                return true;
            }

            private void Record(LocalSave save, RunStats run, int tricks, Difficulty difficulty)
            {
                save.Progress.RecordRun(run, RunEndReason.Caught, difficulty);
                save.Achievements.TotalTricksLanded += tricks;
                save.Achievements.TotalFlocksFlushed++;
                save.Achievements.TotalRailMeters += tricks * 0.5f;
                save.Achievements.Add((AchievementId)(tricks % 5));
                var entry = new LeaderboardEntry { PlayerName = "Player", Score = run.Distance, TimestampTicks = ++_world.Clock, Difficulty = difficulty };
                LeaderboardRules.Add(save.Board.DistanceEntries, entry, LeaderboardRules.Most);
                Shelf.Put(save);

                DeviceCounts truth = _world.True;
                truth.Runs++;
                truth.DistanceMm += (long)Math.Round(run.Distance * 1e6);
                truth.Coins += run.CoinsCollected;
                truth.Paid += run.CoinsSpent;
                truth.Tricks += tricks;
                truth.Flocks++;
                truth.RailMm += tricks * 500L;
                _world.Best = Math.Max(_world.Best, run.Distance);
            }
        }

        private sealed class World
        {
            public string Account = string.Empty;
            public long Clock = 640000000000000000L;
            public readonly DeviceCounts True = new DeviceCounts();
            public int Bikes;
            public float Best;

            private int _ids;

            public string NewId() => "device" + ++_ids;

            /// <summary>What the player should see: all that was ridden, and one bike paid for.</summary>
            public DeviceCounts Due()
            {
                DeviceCounts due = True.Copy();
                due.Paid -= Math.Max(0, Bikes - 1) * BikeShopRules.Price;
                due.Bike = Bikes > 0;
                return due;
            }

            /// <summary>All devices opened one after the other until none has anything more to say.</summary>
            public void Settle(IList<Device> devices)
            {
                for (int round = 0; round < 6; round++)
                {
                    bool said = false;
                    foreach (Device device in devices)
                    {
                        device.Open();
                        said |= device.Exchange();
                    }
                    if (!said) return;
                }
                Assert.Fail("the devices keep answering each other");
            }
        }

        private static void AreSame(DeviceCounts due, DeviceCounts has, string where)
        {
            Assert.AreEqual(SaveProbe.Dump(due), SaveProbe.Dump(has), where);
        }

        // ---- Whatever happens ---------------------------------------------------------------

        [Test]
        public void ThreeDevices_ThatRideBuyMergeAndCrash_EndWithWhatWasRidden_ToTheLastCoin()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var random = new Random(seed);
                var world = new World();
                var devices = new[] { new Device(world), new Device(world), new Device(world) };
                var history = new List<string> { string.Empty };
                var onItsWay = new List<string>();

                // Some of them have a save from before there was an account
                foreach (Device device in devices)
                {
                    for (int i = random.Next(3) * random.Next(20); i > 0; i--) AnyRide(device, random);
                }

                for (int step = 0; step < 140; step++)
                {
                    Device device = devices[random.Next(devices.Length)];
                    try
                    {
                        switch (random.Next(12))
                        {
                            case 0:
                            case 1:
                            case 2: AnyRide(device, random); break;
                            case 3: device.RideAndBuy(random.Next(1200)); break;
                            case 4: device.Copy.Take(world.Account); break;
                            // Late, or one that has come before
                            case 5: device.Copy.Take(history[random.Next(history.Count)]); break;
                            case 6: device.Copy.Apply(); break;
                            case 7:
                            case 8:
                                string answer = device.Copy.Answer();
                                if (answer != null) onItsWay.Add(answer);
                                break;
                            case 9:
                                // What the page sends arrives sooner or later, in another's place, or not at all
                                if (onItsWay.Count == 0) break;
                                int which = random.Next(onItsWay.Count);
                                if (random.Next(4) != 0) history.Add(world.Account = onItsWay[which]);
                                onItsWay.RemoveAt(which);
                                break;
                            case 10: device.Open(); break;
                            case 11:
                                device.Shelf.Full = true;
                                if (random.Next(2) == 0) device.Copy.Apply();
                                else device.Copy.Answer();
                                device.Shelf.Full = false;
                                break;
                        }
                    }
                    catch (InvalidOperationException)
                    {
                        device.Open();
                    }
                    NeverMore(world, device, "seed " + seed + ", step " + step);
                }

                world.Settle(devices);
                foreach (Device device in devices)
                {
                    AreSame(world.Due(), device.Counts, "seed " + seed);
                    Assert.AreEqual(world.Best, device.Save.Progress.BestDistance, "seed " + seed);
                    Assert.AreEqual(Math.Min(100, world.True.Runs), device.Save.Board.DistanceEntries.Count, "seed " + seed);
                    Assert.AreEqual(SaveProbe.Dump(devices[0].Save.ToFile()), SaveProbe.Dump(device.Save.ToFile()), "seed " + seed);
                }
            }
        }

        // Lengths that a float holds exactly, so that the sums are exact too
        private static void AnyRide(Device device, Random random)
        {
            int coins = random.Next(4) * 25;
            device.Ride(random.Next(1, 40) / 8f, coins, random.Next(coins + 1), random.Next(9), Difficulty.Normal);
        }

        private static void NeverMore(World world, Device device, string when)
        {
            DeviceCounts has = device.Counts, most = world.Due();
            Assert.LessOrEqual(has.Runs, most.Runs, when);
            Assert.LessOrEqual(has.Coins, most.Coins, when);
            Assert.LessOrEqual(has.DistanceMm, most.DistanceMm, when);
            Assert.LessOrEqual(has.Tricks, most.Tricks, when);
            Assert.LessOrEqual(has.RailMm, most.RailMm, when);
        }

        // A browser writes the save out a moment after the game has saved it, and a page can close in that moment
        [Test]
        public void SaveThatNeverReachedTheDisk_CostsNoMoreThanItself_AndNothingIsCountedTwice()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var random = new Random(1000 + seed);
                var world = new World();
                var devices = new[] { new Device(world), new Device(world), new Device(world) };
                foreach (Device device in devices)
                {
                    for (int i = random.Next(6); i > 0; i--) AnyRide(device, random);
                    device.Shelf.Slow = true;
                }

                for (int step = 0; step < 80; step++)
                {
                    Device device = devices[random.Next(devices.Length)];
                    switch (random.Next(6))
                    {
                        case 0:
                        case 1: AnyRide(device, random); break;
                        case 2: device.Exchange(); break;
                        case 3: device.Copy.Take(world.Account); break;
                        case 4: device.Shelf.Settle(); break;
                        case 5: device.Open(); break;
                    }
                    NeverMore(world, device, "seed " + seed + ", step " + step);
                }

                foreach (Device device in devices) device.Shelf.Settle();
                long[] own = devices.Select(device => device.Save.Counts.Runs).ToArray();
                foreach (Device device in devices) device.Shelf.Slow = false;
                world.Settle(devices);
                foreach (Device device in devices)
                {
                    NeverMore(world, device, "seed " + seed);
                    AreSame(devices[0].Counts, device.Counts, "seed " + seed);
                    foreach (long runs in own) Assert.GreaterOrEqual(device.Counts.Runs, runs, "nothing that was on a disk is lost, seed " + seed);
                }
            }
        }

        // ---- One thing at a time ----------------------------------------------------------------

        [Test]
        public void TwoDevicesWithASaveEach_ComeToTheSumOfTheTwo()
        {
            var world = new World();
            Device desk = new Device(world), phone = new Device(world);
            for (int i = 0; i < 7; i++) desk.Ride(2f, 100, 10);
            for (int i = 0; i < 4; i++) phone.Ride(12f, 50);
            Assert.IsTrue(desk.Exchange());
            Assert.IsTrue(phone.Exchange());
            Assert.IsFalse(desk.Exchange(), "the phone had said it all");

            AreSame(world.Due(), desk.Counts, "the desk");
            AreSame(world.Due(), phone.Counts, "the phone");
            Assert.AreEqual(11, desk.Save.Progress.TotalRuns);
            Assert.AreEqual(62f, desk.Save.Progress.TotalDistance);
            Assert.AreEqual(900, desk.Save.Progress.TotalCoins);
            Assert.AreEqual(830, desk.Save.Progress.Purse);
            Assert.IsTrue(desk.Save.Progress.NightModeUnlocked, "what the phone unlocked");
            Assert.AreEqual(11, desk.Save.Board.DistanceEntries.Count);
        }

        [Test]
        public void SnowBike_BoughtOnBothBeforeTheyMet_IsPaidForOnce_AndTheCoinsComeBack()
        {
            var world = new World();
            Device desk = new Device(world), phone = new Device(world);
            Assert.IsTrue(desk.RideAndBuy(1300));
            Assert.IsTrue(phone.RideAndBuy(1100));
            world.Settle(new[] { desk, phone });
            Assert.AreEqual(1400, desk.Save.Progress.Purse);
            Assert.AreEqual(1400, phone.Save.Progress.Purse);
            Assert.IsFalse(desk.RideAndBuy(2000), "it is owned");

            desk.Ride(1f, 100, 100);
            world.Settle(new[] { desk, phone });
            Assert.AreEqual(1400, phone.Save.Progress.Purse, "a coffee is paid for as ever");
        }

        [Test]
        public void SnowBike_BroughtFromAnotherDevice_CostsNothingMore()
        {
            var world = new World();
            Device desk = new Device(world), phone = new Device(world);
            desk.RideAndBuy(1000);
            phone.Ride(1f, 300);
            world.Settle(new[] { desk, phone });
            Assert.IsTrue(phone.Save.Progress.SnowBikeUnlocked);
            phone.Ride(1f, 10);
            world.Settle(new[] { desk, phone });
            Assert.AreEqual(310, desk.Save.Progress.Purse);
            Assert.AreEqual(1, desk.Save.Link.Devices.Count(device => device.Bike));
        }

        [Test]
        public void NothingIsSent_BeforeTheAccountHasSpoken_NorWhenItHoldsItAll()
        {
            var world = new World();
            var device = new Device(world);
            device.Ride();
            device.Copy.Changed();
            Assert.IsNull(device.Copy.Answer());
            Assert.IsNull(device.Save.Link, "nor is a player without an account given a device");
            Assert.IsFalse(device.Copy.Apply());

            device.Copy.Take(string.Empty);
            string first = device.Copy.Answer();
            Assert.IsNotNull(first);
            Assert.IsFalse(device.Copy.Agreed, "it is on its way");
            Assert.IsNull(device.Copy.Answer(), "it is known to be there");
            device.Copy.Take(first);
            Assert.IsFalse(device.Copy.Agreed, "that has still to be looked at");
            Assert.IsNull(device.Copy.Answer());
            Assert.IsTrue(device.Copy.Agreed);
            Assert.IsFalse(device.Copy.Apply(), "and it changes nothing here");

            device.Ride();
            Assert.IsNotNull(device.Copy.Answer());
            Assert.IsFalse(device.Copy.Agreed);
        }

        [Test]
        public void NewPlayer_WritesNothingIntoAnEmptyAccount()
        {
            var device = new Device(new World());
            device.Copy.Take(string.Empty);
            Assert.IsNull(device.Copy.Answer());
            Assert.IsFalse(device.Copy.Agreed, "nothing is saved there");
        }

        [Test]
        public void AccountOfALaterVersion_IsLeftAlone()
        {
            var device = new Device(new World());
            device.Ride();
            Assert.AreEqual(SaveTextKind.Newer, device.Copy.Take("SQ" + (SaveText.Version + 1) + ".AAAA"));
            device.Copy.Changed();
            Assert.IsNull(device.Copy.Answer());
            Assert.IsFalse(device.Copy.Agreed, "what was ridden here is not in it");
            Assert.IsFalse(device.Copy.Apply());
            Assert.AreEqual(1, device.Save.Progress.TotalRuns);
        }

        [Test]
        public void DamagedCopy_IsWrittenOver_OnlyOnceTheGameHasSomethingNew()
        {
            var device = new Device(new World());
            device.Ride();
            Assert.AreEqual(SaveTextKind.Damaged, device.Copy.Take("SQ" + SaveText.Version + ".AAAA"));
            Assert.IsNull(device.Copy.Answer());
            Assert.IsFalse(device.Copy.Agreed);
            device.Ride();
            device.Copy.Changed();
            Assert.AreEqual(SaveTextKind.Good, SaveText.Read(device.Copy.Answer(), SaveProbe.FromJson, out SaveFile file));
            Assert.AreEqual(2, DeviceCounts.Sum(file.Devices).Runs);
        }

        [Test]
        public void SaveThatWasDamagedHere_ComesBackFromTheAccount_AndCountsWhatWasRiddenSince()
        {
            var world = new World();
            Device desk = new Device(world), phone = new Device(world);
            desk.Ride(3f, 100);
            phone.Ride(4f, 200);
            world.Settle(new[] { desk, phone });

            // The game cannot read it and starts from nothing; the link is still there
            LocalSave broken = desk.Shelf.Read();
            broken.Progress = new PlayerProgress();
            desk.Shelf.Put(broken);
            desk.Open();
            desk.Ride(1f, 7);
            desk.Exchange();
            AreSame(world.Due(), desk.Counts, "all of it, once");
        }

        [Test]
        public void ClearedBrowser_IsANewDevice_ThatGetsEverythingBack()
        {
            var world = new World();
            var desk = new Device(world);
            for (int i = 0; i < 5; i++) desk.Ride();
            world.Settle(new[] { desk });

            var cleared = new Device(world);
            cleared.Ride();
            world.Settle(new[] { cleared });
            AreSame(world.Due(), cleared.Counts, "six runs");
            Assert.AreEqual(2, cleared.Save.Link.Devices.Count);
        }

        [Test]
        public void LinkThatIsLostWhileTheProgressStays_DoublesNothing()
        {
            for (int late = 0; late < 2; late++)
            {
                var world = new World();
                Device desk = new Device(world), phone = new Device(world);
                desk.RideAndBuy(1500);
                phone.RideAndBuy(1300);
                desk.Ride();
                world.Settle(new[] { desk, phone });
                if (late == 1)
                {
                    phone.Ride();
                    phone.Exchange();
                }

                LocalSave broken = desk.Shelf.Read();
                broken.Link = null;
                desk.Shelf.Put(broken);
                world.Settle(new[] { desk, phone });
                AreSame(world.Due(), desk.Counts, "the desk");
                AreSame(world.Due(), phone.Counts, "the phone");
            }
        }

        [Test]
        public void FirstLink_WhosePageClosedBeforeItWasWrittenOut_IsNotASecondDevice()
        {
            var world = new World();
            var desk = new Device(world);
            desk.Ride();
            desk.Ride();
            desk.Shelf.Slow = true;
            Assert.IsTrue(desk.Exchange());
            desk.Open();
            Assert.IsNull(desk.Save.Link, "the old save, as it was");

            desk.Shelf.Slow = false;
            desk.Ride();
            world.Settle(new[] { desk });
            AreSame(world.Due(), desk.Counts, "three runs");
            Assert.AreEqual(1, desk.Save.Link.Devices.Count);
            Assert.IsEmpty(desk.Shelf.FirstId, "the note is not needed any more");
        }

        [Test]
        public void AccountThatWasEmptied_IsFilledAgain_WithEveryDevicesPart()
        {
            var world = new World();
            Device desk = new Device(world), phone = new Device(world);
            desk.Ride();
            phone.Ride();
            world.Settle(new[] { desk, phone });
            world.Account = string.Empty;
            Assert.IsTrue(desk.Exchange());
            var third = new Device(world);
            third.Exchange();
            AreSame(world.Due(), third.Counts, "both runs");
        }

        [Test]
        public void FailedSave_ChangesNothing_AndTheNextOneMakesUpForIt()
        {
            var world = new World();
            Device desk = new Device(world), phone = new Device(world);
            desk.Ride();
            desk.Exchange();
            phone.Ride();
            phone.Copy.Take(world.Account);
            phone.Copy.Answer();        // the link is made
            string before = SaveProbe.Dump(phone.Save.ToFile());
            phone.Shelf.Full = true;
            Assert.Throws<InvalidOperationException>(() => phone.Copy.Apply());
            Assert.AreEqual(before, SaveProbe.Dump(phone.Save.ToFile()));
            Assert.IsTrue(phone.Copy.HasNews);
            Assert.IsTrue(phone.Copy.Apply());
            AreSame(world.Due(), phone.Counts, "both runs");
        }

        [Test]
        public void Lengths_AreRightToAFloat_HoweverOftenTheyGoRound()
        {
            var random = new Random(77);
            var world = new World();
            var devices = new[] { new Device(world), new Device(world), new Device(world) };
            for (int i = 0; i < 600; i++)
            {
                Device device = devices[random.Next(3)];
                device.Ride((float)(random.NextDouble() * 30.0));
                if (random.Next(3) == 0) device.Exchange();
            }
            world.Settle(devices);
            double km = world.True.DistanceMm / 1e6;
            Assert.Greater(km, 7000.0);
            // The game adds up in floats itself: up to half of 0.0005 km out at each run this far on, either way
            Assert.AreEqual(km, devices[0].Save.Progress.TotalDistance, 0.05);
            foreach (Device device in devices) Assert.AreEqual(devices[0].Counts.DistanceMm, device.Counts.DistanceMm);

            string said = world.Account;
            for (int i = 0; i < 20; i++) devices[i % 3].Exchange();
            Assert.AreEqual(said, world.Account, "nothing creeps up by being passed on");
        }

        [Test]
        public void Looks_PickedLast_AreEveryones_ButAPictureStaysWhereItIs()
        {
            var world = new World();
            Device desk = new Device(world), phone = new Device(world);
            var all = new[] { desk, phone };
            Pick(desk, "RiderSkin", 2);
            Pick(desk, "GearTop", 100);
            Pick(phone, "GearTop", 4);
            world.Settle(all);
            Assert.AreEqual(4, phone.Save.Looks["GearTop"]);
            Assert.IsFalse(desk.Save.Looks.ContainsKey("RiderSkin"), "the phone was linked last, with looks of its own");
            Assert.AreEqual(100, desk.Save.Looks["GearTop"]);

            Pick(desk, "GearHat", 3);
            world.Settle(all);
            Assert.AreEqual(3, phone.Save.Looks["GearHat"]);
            Assert.AreEqual(4, phone.Save.Looks["GearTop"], "no word of a picture");

            // Picked while the account was out of reach, and older than what the other picked since
            Pick(phone, "GearHat", 5);
            phone.Open();
            Assert.IsNull(phone.Copy.Answer());
            Pick(desk, "GearHat", 6);
            world.Settle(all);
            Assert.AreEqual(6, phone.Save.Looks["GearHat"]);

            // A clock that is a year behind
            world.Clock -= 315360000000000L;
            Pick(phone, "GearHat", 1);
            world.Settle(all);
            Assert.AreEqual(1, desk.Save.Looks["GearHat"]);
        }

        private static void Pick(Device device, string key, int value)
        {
            LocalSave save = device.Shelf.Read();
            save.Looks[key] = value;
            device.Shelf.Put(save);
        }

        [Test]
        public void SaveTooLongForTheAccount_StillSettles_AndStaysWholeWhereItIs()
        {
            for (int longest = 3000; longest < 40000; longest += 1700)
            {
                var world = new World();
                var devices = new[] { new Device(world) { Longest = longest }, new Device(world) { Longest = longest } };
                foreach (Device device in devices)
                {
                    for (int i = 0; i < 90; i++) device.Ride(1f + i / 8f);
                }
                LocalSave taped = devices[0].Shelf.Read();
                taped.Tapes[1] = SaveProbe.Tape(9000, 20);
                devices[0].Shelf.Put(taped);
                taped = devices[1].Shelf.Read();
                taped.Tapes[1] = SaveProbe.Tape(700, 20);
                devices[1].Shelf.Put(taped);

                world.Settle(devices);
                foreach (Device device in devices)
                {
                    AreSame(world.Due(), device.Counts, "longest " + longest);
                    Assert.GreaterOrEqual(device.Save.Board.DistanceEntries.Count, 90);
                }
                Assert.LessOrEqual(world.Account.Length, longest);
                Assert.AreEqual(SaveProbe.Tape(9000, 20), devices[0].Save.Tapes[1]);
            }
        }

        [Test]
        public void SameAnswer_IsNotGivenForEver()
        {
            var world = new World();
            var device = new Device(world);
            device.Ride();
            int said = 0;
            for (int i = 0; i < 50; i++)
            {
                // Somebody keeps emptying it
                device.Copy.Take(string.Empty);
                if (device.Copy.Answer() != null) said++;
            }
            Assert.That(said, Is.InRange(2, 10));
            device.Ride();
            Assert.IsNotNull(device.Copy.Answer(), "a new run is worth another word");
        }
    }
}
