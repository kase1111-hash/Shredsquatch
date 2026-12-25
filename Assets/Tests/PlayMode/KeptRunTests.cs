using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A run that is cut off by the page closing is not lost: on a mountain and a rider built in code, the game is
    /// closed in the middle of a run and opened again, as often as a test likes. The run is ridden on from where it
    /// was, or counted as a new one starts, and either way it counts once. Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class KeptRunTests
    {
        private const float Frame = 1f / 60f;
        private const float StartZ = 40f;
        private const double Mountain = 5400.0;     // a course z on the open runs
        private const double Far = 104500.0;        // one past 100 km

        private const string ProgressKey = "PlayerProgress";

        // The player's own, set aside
        private static readonly string[] Keys =
        {
            ProgressKey, "Achievements", "LocalLeaderboard", GhostTapeStore.Key, GhostTapeStore.EasyKey, GhostTapeStore.HardKey, GhostTapeStore.ExtremeKey,
            KeptRunStore.Key, KeptRunStore.BankedKey
        };

        private readonly Dictionary<string, string> _savedPrefs = new Dictionary<string, string>();
        private readonly List<Object> _made = new List<Object>();
        private HashSet<GameObject> _before;
        private float _savedCaptureDeltaTime;

        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private CourseOriginShifter _shifter;

        // What the game said, since it was opened last
        private readonly List<string> _news = new List<string>();
        private RunStats _recorded;
        private GameMode _recordedMode;
        private Difficulty _recordedDifficulty;
        private KeptRun _continued;
        private float _continuedDistance;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedPrefs.Clear();
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key)) _savedPrefs[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            KeptRunStore.Enabled = true;
            KeptRunStore.HasPage = false;
            KeptRunStore.PageText = string.Empty;

            CourseOrigin.Reset();
            _before = new HashSet<GameObject>(Roots());
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            yield return Open();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            KeptRunStore.Enabled = false;
            KeptRunStore.HasPage = false;
            KeptRunStore.PageText = string.Empty;
            yield return Close();
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.Destroy(root);
            }
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            yield return null;

            foreach (string key in Keys)
            {
                if (_savedPrefs.TryGetValue(key, out string kept)) PlayerPrefs.SetString(key, kept);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        #region Ridden on

        [UnityTest]
        public IEnumerator ACutOffRun_IsRiddenOn_FromWhereItWas()
        {
            Assert.IsNull(_manager.CutOffRun, "nothing to ride on at first");
            Assert.IsFalse(_manager.ContinueRun());

            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Hard);
            Collect(23);
            _manager.AddTrickScore(450, 3);
            _manager.RecordWipeout();
            _manager.CurrentRun.RunSeconds = 1234.5678901;
            RunStats was = CopyOf(_manager.CurrentRun);
            double metres = _manager.RunMetres;
            double z = CourseOrigin.CourseZ(_rider.transform.position.z);
            float x = _rider.transform.position.x;
            _manager.KeepRun();

            yield return Close();
            yield return Open();
            KeptRun kept = _manager.CutOffRun;
            Assert.IsNotNull(kept, "the title has it");
            Assert.AreEqual(Difficulty.Hard, kept.Difficulty);
            Assert.AreEqual(metres, kept.Metres, 0.001);
            Assert.AreEqual(GameState.MainMenu, _manager.CurrentState);
            Assert.AreEqual(0, _manager.Progress.TotalRuns, "it has not counted");

            Assert.IsTrue(_manager.ContinueRun());
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            CollectionAssert.AreEqual(new[] { "started", "continued" }, _news, "as every run starts, and then this one's own");
            Assert.AreEqual(kept.RunId, _continued.RunId);
            Assert.IsNull(_manager.CutOffRun, "it is being ridden");
            Assert.IsFalse(_manager.ContinueRun(), "once");

            // Everything as it was, in the same frame
            RunStats run = _manager.CurrentRun;
            Assert.AreEqual(GameMode.Standard, _manager.CurrentMode);
            Assert.AreEqual(Difficulty.Hard, _manager.CurrentDifficulty);
            Assert.AreEqual(23, run.CoinsCollected);
            Assert.AreEqual(was.TrickScore, run.TrickScore);
            Assert.AreEqual(450, run.PointsFrom(ScoreSource.Trick));
            Assert.AreEqual(23, run.TimesFrom(ScoreSource.Coin));
            Assert.AreEqual(3, run.MaxCombo);
            Assert.AreEqual(1, run.Wipeouts);
            Assert.AreEqual(1234.5678901, run.RunSeconds, 1e-6);
            Assert.AreEqual(x, _rider.transform.position.x, 25f, "across the slope");
            Assert.AreEqual(z, CourseOrigin.CourseZ(_rider.transform.position.z), 60.0, "down the slope");
            Assert.AreEqual(metres / 1000.0, run.Distance, 0.06);
            Assert.AreEqual(run.Distance, _continuedDistance, "whoever takes a part back finds the distance there");
            Assert.AreEqual(_manager.RunMetres / 1000.0, run.Distance, 0.001);
            Assert.AreEqual(50f, _physics.CurrentSpeedKmh, 1f, "and on the move");
            Assert.IsTrue(_crash.IsInvincible, "with a moment to find one's feet");

            float distance = run.Distance;
            for (int i = 0; i < 90; i++) yield return null;
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.Greater(_manager.CurrentRun.Distance, distance, "the ride goes on");
            Assert.Less(_manager.CurrentRun.Distance, distance + 0.2f);
            Assert.AreEqual(1234.5678901 + 1.5, _manager.CurrentRun.RunSeconds, 0.1);

            // And counts once, as one run
            _manager.EndRun(RunEndReason.Caught);
            Assert.AreEqual(1, _manager.Progress.TotalRuns);
            Assert.AreEqual(23, _manager.Progress.TotalCoins);
            Assert.AreEqual(_manager.CurrentRun.Distance, _manager.Progress.TotalDistance, 0.001f);
            GhostTape tape = _manager.BestTapeFor(Difficulty.Hard);
            Assert.That(tape == null ? 0.0 : tape.Metres, Is.LessThan(5.0), "nobody rode down to where the test began, so the tape does not say so");
            yield return NothingIsLeft(1, 23);
        }

        [UnityTest]
        public IEnumerator WhatHasBeenPlayed_AndTheGauntletThatHasPaid_AreKept()
        {
            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
            long river = YukigassenPay.River(0, 1);
            Assert.IsTrue(_manager.FinishYukigassen(river, new YukigassenScore(2, 1)));
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.Darts, 0, 1));
            _manager.FinishMiniGame(new MiniGameResult { Kind = MiniGameKind.Darts, Outcome = MiniGameOutcome.Won, Score = 200 });

            // The page closes on the score
            yield return Close();
            yield return Open();
            Assert.IsTrue(_manager.ContinueRun());
            Assert.AreEqual(MiniGameKind.None, _manager.AtGame);
            Assert.AreEqual(1, _manager.CurrentRun.MiniGameWins);
            Assert.AreEqual(1, _manager.CurrentRun.GauntletWins);
            Assert.AreEqual(1000, _manager.CurrentRun.PointsFrom(ScoreSource.Darts));
            Assert.IsFalse(_manager.StartMiniGame(MiniGameKind.Darts, 0, 1), "it has had its game");
            Assert.IsFalse(_manager.FinishYukigassen(river, new YukigassenScore(5, 0)), "and the river has paid");
            Assert.IsTrue(_manager.StartMiniGame(MiniGameKind.Shuffleboard, 0, 1));
            _manager.ResumeGame();
        }

        [UnityTest]
        public IEnumerator PastAHundredKilometres_AndAgain_AndAgain()
        {
            yield return RideFrom(Far, GameMode.Storm, Difficulty.Normal);
            Collect(5);
            _manager.KeepRun();
            string id = null;
            double metres = _manager.RunMetres;
            for (int visit = 1; visit <= 3; visit++)
            {
                yield return Close();
                Assert.AreEqual(0.0, CourseOrigin.OffsetZ);
                yield return Open();
                KeptRun kept = _manager.CutOffRun;
                Assert.IsNotNull(kept, "visit " + visit);
                if (id != null) Assert.AreEqual(id, kept.RunId, "the same run still");
                id = kept.RunId;

                Assert.IsTrue(_manager.ContinueRun(), "visit " + visit);
                Assert.AreEqual(CourseOriginMath.OffsetZFor(CourseOrigin.CourseZ(_rider.transform.position.z)), CourseOrigin.OffsetZ, 0.001, "the world is where the rider is");
                Assert.Greater(CourseOrigin.OffsetZ, 90000.0);
                Assert.AreEqual(metres, _manager.RunMetres, 150.0, "visit " + visit);
                Assert.AreEqual(5 * visit, _manager.CurrentRun.CoinsCollected);
                Assert.IsTrue(_terrain.TryGetSurfaceHeight(_rider.transform.position.x, _rider.transform.position.z, out float snow), "there is snow there");
                Assert.That(_rider.transform.position.y - snow, Is.InRange(-0.2f, 2f), "and the rider stands on it");

                for (int i = 0; i < 60; i++) yield return null;
                Assert.AreEqual(GameState.Playing, _manager.CurrentState);
                Collect(5);
                _manager.KeepRun();
                metres = _manager.RunMetres;
            }
            _manager.ReturnToMenu();
            Assert.AreEqual(1, _manager.Progress.TotalRuns);
            Assert.AreEqual(20, _manager.Progress.TotalCoins);
            Assert.Greater(_manager.Progress.BestDistance, 100f);
            yield return NothingIsLeft(1, 20);
        }

        [UnityTest]
        public IEnumerator ItsPace_IsOneTape()
        {
            // From the start line, so there is a tape
            _manager.StartRun(GameMode.Standard);
            _physics.ApplyBoost(14f);
            for (int i = 0; i < 60 * 12; i++) yield return null;
            Assert.Greater(_manager.RunMetres, 60.0, "the ride down");
            double seconds = _manager.CurrentRun.RunSeconds;
            _manager.KeepRun();

            yield return Close();
            yield return Open();
            Assert.IsTrue(_manager.ContinueRun());
            for (int i = 0; i < 60 * 3; i++) yield return null;
            _manager.EndRun(RunEndReason.Caught);

            GhostTape tape = _manager.BestTape;
            Assert.IsNotNull(tape);
            Assert.AreEqual(_manager.CurrentRun.RunSeconds, tape.Seconds, 0.01);
            Assert.AreEqual(seconds + 3.0, tape.Seconds, 0.2);
            Assert.AreEqual(_manager.RunMetres, tape.Metres, 60.0);
            Assert.Greater(tape.DistanceAt(6.0), 5.0, "with the time before it was cut off");
        }

        #endregion

        #region Counted

        [UnityTest]
        public IEnumerator ANewRun_CountsTheCutOffOneFirst()
        {
            yield return RideFrom(Mountain, GameMode.Avalanche, Difficulty.Easy);
            Collect(12);
            float distance = _manager.CurrentRun.Distance;
            _manager.KeepRun();
            yield return Close();
            yield return Open();

            _manager.StartRun(GameMode.Standard, Difficulty.Hard);
            CollectionAssert.AreEqual(new[] { "recorded", "started" }, _news);
            Assert.AreEqual(12, _recorded.CoinsCollected, "whoever counts runs found it where they look");
            Assert.AreEqual(distance, _recorded.Distance, 0.01f);
            Assert.AreEqual(GameMode.Avalanche, _recordedMode);
            Assert.AreEqual(Difficulty.Easy, _recordedDifficulty);
            Assert.AreEqual(RunEndReason.Quit, _manager.LastEndReason);

            // The new run is new
            Assert.AreEqual(GameMode.Standard, _manager.CurrentMode);
            Assert.AreEqual(Difficulty.Hard, _manager.CurrentDifficulty);
            Assert.AreEqual(0, _manager.CurrentRun.CoinsCollected);
            Assert.AreEqual(0.0, _manager.CurrentRun.RunSeconds);
            Assert.AreEqual(0.0, _manager.RunMetres);
            yield return null;
            Assert.Less(_manager.CurrentRun.Distance, 0.01f);

            Assert.AreEqual(1, _manager.Progress.TotalRuns);
            Assert.AreEqual(12, _manager.Progress.TotalCoins);
            Assert.AreEqual(distance, _manager.Progress.BestDistanceEasy, 0.01f);
            _manager.ReturnToMenu();
            yield return NothingIsLeft(1, 12);
        }

        [UnityTest]
        public IEnumerator HoweverARunEnds_NothingOfItIsKept()
        {
            int runs = 0, coins = 0;
            foreach (string end in new[] { "caught", "crevasse", "quit", "menu", "again", "recovery" })
            {
                yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
                Collect(3);
                _manager.KeepRun();
                Assert.IsTrue(PlayerPrefs.HasKey(KeptRunStore.Key), end + ": kept");
                switch (end)
                {
                    case "caught": _manager.EndRun(RunEndReason.Caught); break;
                    case "crevasse": _manager.EndRun(RunEndReason.Crevasse); break;
                    case "quit":
                        _manager.PauseGame();
                        _manager.EndRun(RunEndReason.Quit);
                        break;
                    case "menu": _manager.ReturnToMenu(); break;
                    case "again": _manager.StartRun(GameMode.Standard); break;
                    case "recovery": _manager.AttemptRecovery(); break;
                }
                runs++;
                coins += 3;
                Assert.IsFalse(PlayerPrefs.HasKey(KeptRunStore.Key), end);
                Assert.AreEqual(runs, _manager.Progress.TotalRuns, end);

                // Being told again changes nothing
                _manager.KeepRun();
                Assert.IsFalse(PlayerPrefs.HasKey(KeptRunStore.Key), end + ", and told to keep it");
                yield return NothingIsLeft(runs, coins);
            }
        }

        [UnityTest]
        public IEnumerator TheCoffeeThatFinishesTheGame_IsNeverRiddenOnFrom()
        {
            KeptRunStore.HasPage = true;
            yield return RideFrom(Far, GameMode.Standard, Difficulty.Normal);
            Collect(120);
            _manager.CurrentRun.TrickScore = CoffeeRules.FinishScore;
            _manager.KeepRun();
            string before = PlayerPrefs.GetString(KeptRunStore.Key);

            Assert.AreEqual(CoffeeSale.SoldAndDone, _manager.BuyCoffee());
            Assert.AreEqual(GameState.Paused, _manager.CurrentState, "the receipt");
            Assert.IsFalse(PlayerPrefs.HasKey(KeptRunStore.Key));
            _manager.KeepRun();
            _manager.KeepRunInPassing();
            Assert.IsFalse(PlayerPrefs.HasKey(KeptRunStore.Key), "whoever asks");

            // The page closes on the receipt
            yield return Close();
            yield return Open();
            Assert.IsNull(_manager.CutOffRun);
            Assert.IsTrue(_manager.Progress.GhostModeUnlocked);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.AreEqual(1, _manager.Progress.TotalRuns);

            // Worse: it closed before the file was on the disk, which still has the run from before the sale
            yield return Close();
            PlayerPrefs.SetString(KeptRunStore.Key, before);
            PlayerPrefs.DeleteKey(KeptRunStore.BankedKey);
            PlayerPrefs.DeleteKey(ProgressKey);
            KeptRun end = JsonUtility.FromJson<KeptRun>(before);
            end.Serial += 1;
            end.Over = true;
            end.EndReason = RunEndReason.Coffee;
            KeptRunStore.PageText = JsonUtility.ToJson(end);
            yield return Open();
            Assert.IsNull(_manager.CutOffRun);
            Assert.IsFalse(_manager.ContinueRun());
            for (int i = 0; i < 6; i++) yield return null;
            Assert.AreEqual(1, _manager.Progress.TotalRuns, "counted as it ended");
            Assert.IsTrue(_manager.Progress.GhostModeUnlocked);
        }

        [UnityTest]
        public IEnumerator ALostRun_OrOneOfAnotherMountain_CountsByItself()
        {
            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
            Collect(8);
            _manager.OnRunKept += run =>
            {
                run.Over = true;
                run.EndReason = RunEndReason.Crevasse;
            };
            _manager.KeepRun();
            yield return Close();
            yield return Open();
            Assert.IsNull(_manager.CutOffRun, "lost: not to be ridden on");
            Assert.IsFalse(_manager.ContinueRun());
            for (int i = 0; i < 6; i++) yield return null;
            CollectionAssert.AreEqual(new[] { "recorded", "replaced" }, _news, "counted, and the title told");
            Assert.AreEqual(RunEndReason.Crevasse, _manager.LastEndReason);
            Assert.AreEqual(GameState.MainMenu, _manager.CurrentState);
            Assert.AreEqual(0f, _manager.CurrentRun.Distance, "the title is over the start");
            yield return NothingIsLeft(1, 8);

            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
            Collect(4);
            _manager.KeepRun();
            yield return Close();
            KeptRun moved = JsonUtility.FromJson<KeptRun>(PlayerPrefs.GetString(KeptRunStore.Key));
            Assert.AreEqual(42, moved.Seed);
            moved.Seed = 43;
            PlayerPrefs.SetString(KeptRunStore.Key, JsonUtility.ToJson(moved));
            yield return Open();
            Assert.IsNull(_manager.CutOffRun, "another mountain");
            for (int i = 0; i < 6; i++) yield return null;
            yield return NothingIsLeft(2, 12);
        }

        [UnityTest]
        public IEnumerator AskedTo_TheTitleCountsIt()
        {
            Assert.IsFalse(_manager.BankCutOffRun(), "there is none");
            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
            Collect(6);
            _manager.KeepRun();
            Assert.IsFalse(_manager.BankCutOffRun(), "nor in the middle of a run");
            yield return Close();
            yield return Open();
            Assert.IsNotNull(_manager.CutOffRun);
            Assert.IsTrue(_manager.BankCutOffRun());
            CollectionAssert.AreEqual(new[] { "recorded", "replaced" }, _news);
            Assert.IsNull(_manager.CutOffRun);
            Assert.IsFalse(_manager.BankCutOffRun());
            yield return NothingIsLeft(1, 6);
        }

        #endregion

        #region Written down

        [UnityTest]
        public IEnumerator WhenItIsWrittenDown()
        {
            // Not before it is worth anything
            _manager.KeepRun();
            Assert.IsFalse(PlayerPrefs.HasKey(KeptRunStore.Key), "at the title");
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _manager.KeepRun();
            _manager.PauseGame();
            Assert.IsFalse(PlayerPrefs.HasKey(KeptRunStore.Key), "at the start line");
            _manager.ResumeGame();

            // On a pause, with what it is then
            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
            Collect(1);
            _manager.PauseGame();
            Assert.AreEqual(1, Written().Stats.CoinsCollected);
            _manager.ResumeGame();

            // After a game of curling
            _manager.StartCurling();
            _manager.FinishCurling(Lake.Curling.CurlingResult.Won);
            Assert.AreEqual(1, Written().Stats.CurlingWins);
            _manager.ResumeGame();

            // As the page is hidden
            Collect(1);
            int coins = _manager.CurrentRun.CoinsCollected;
            Assert.Less(Written().Stats.CoinsCollected, coins);
            KeptRunKeeper keeper = Object.FindObjectOfType<KeptRunKeeper>();
            Assert.IsNotNull(keeper, "the game made its keeper");
            Assert.AreEqual(KeptRunKeeper.ObjectName, keeper.gameObject.name, "the page knows it by its name");
            keeper.gameObject.SendMessage("PageHidden");
            Assert.AreEqual(coins, Written().Stats.CoinsCollected);

            // And every few seconds
            Collect(1);
            int serial = Written().Serial;
            double until = Time.realtimeSinceStartupAsDouble + 4.0 * KeptRunKeeper.Every;
            while (Written().Serial == serial && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Assert.Greater(Written().Serial, serial);
            Assert.GreaterOrEqual(Written().Stats.CoinsCollected, coins + 1);
        }

        [UnityTest]
        public IEnumerator TheBike_AndTheCoinsForIt_AreWrittenTogether()
        {
            _manager.Progress.TotalCoins = 700;
            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
            Collect(400);
            _manager.KeepRun();
            Assert.IsTrue(_manager.BuySnowBike());
            Assert.AreEqual(300, Written().Stats.CoinsSpentOnGear);
            Assert.AreEqual(400, Written().Stats.CoinsCollected);

            yield return Close();
            yield return Open();
            Assert.IsTrue(_manager.Progress.SnowBikeUnlocked);
            Assert.IsTrue(_manager.ContinueRun());
            Assert.AreEqual(100, _manager.CurrentRun.CoinsHeld, "spent is spent");
            _manager.EndRun(RunEndReason.Caught);
            Assert.AreEqual(100, _manager.Progress.TotalCoins - _manager.Progress.CoinsPaid);
        }

        [UnityTest]
        public IEnumerator ThePagesCopy_SavesWhatTheFileMissed()
        {
            KeptRunStore.HasPage = true;
            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
            Collect(10);
            _manager.KeepRun();
            string file = PlayerPrefs.GetString(KeptRunStore.Key);
            Collect(7);
            _manager.KeepRun();

            // The last write never reached the disk
            yield return Close();
            PlayerPrefs.SetString(KeptRunStore.Key, file);
            yield return Open();
            Assert.AreEqual(17, _manager.CutOffRun.Stats.CoinsCollected);
            Assert.IsTrue(_manager.ContinueRun());
            _manager.EndRun(RunEndReason.Caught);
            Assert.AreEqual(17, _manager.Progress.TotalCoins);

            // Nor did the end of the run, though the next one was written down. Both count, once
            string page = KeptRunStore.PageText;
            Assert.IsTrue(JsonUtility.FromJson<KeptRun>(page).Over);
            yield return RideFrom(Mountain, GameMode.Standard, Difficulty.Normal);
            Collect(2);
            _manager.KeepRun();
            yield return Close();
            PlayerPrefs.SetString(KeptRunStore.Key, file);
            PlayerPrefs.DeleteKey(KeptRunStore.BankedKey);
            PlayerPrefs.DeleteKey(ProgressKey);
            yield return Open();
            Assert.AreEqual(2, _manager.CutOffRun.Stats.CoinsCollected);
            for (int i = 0; i < 6; i++) yield return null;
            Assert.AreEqual(1, _manager.Progress.TotalRuns, "the one before it counts by itself");
            Assert.AreEqual(10, _manager.Progress.TotalCoins);
            Assert.IsNotNull(_manager.CutOffRun, "and this one waits");
            Assert.AreEqual(2, Written().Stats.CoinsCollected, "in the file as well now");
            _manager.StartRun(GameMode.Standard);
            Assert.AreEqual(2, _manager.Progress.TotalRuns);
            Assert.AreEqual(12, _manager.Progress.TotalCoins);
        }

        [UnityTest]
        public IEnumerator TheProgress_CanBeReadAgain_ButNotUnderARun()
        {
            var other = new PlayerProgress { TotalCoins = 321, TotalRuns = 9 };
            PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(other));
            _manager.ReloadProgress();
            CollectionAssert.AreEqual(new[] { "replaced" }, _news);
            Assert.AreEqual(321, _manager.Progress.TotalCoins);

            _manager.StartRun(GameMode.Standard);
            yield return null;
            PlayerPrefs.DeleteKey(ProgressKey);
            _manager.ReloadProgress();
            Assert.AreEqual(321, _manager.Progress.TotalCoins);
        }

        #endregion

        #region The game, opened and closed

        // A mountain (bare: no kickers, trees or sections), a rider on its start line and the title
        private IEnumerator Open()
        {
            _news.Clear();
            _recorded = null;
            _continued = null;

            _manager = Make(new GameObject("GameManager")).AddComponent<GameManager>();
            _manager.OnRunStarted += () => _news.Add("started");
            _manager.OnRunRecorded += () =>
            {
                _news.Add("recorded");
                _recorded = CopyOf(_manager.CurrentRun);
                _recordedMode = _manager.CurrentMode;
                _recordedDifficulty = _manager.CurrentDifficulty;
            };
            _manager.OnProgressReplaced += () => _news.Add("replaced");
            _manager.OnRunContinued += run =>
            {
                _news.Add("continued");
                _continued = run;
                _continuedDistance = _manager.CurrentRun.Distance;
            };

            _rider = Make(new GameObject("Player"));
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);

            _terrain = Make(new GameObject("TerrainGenerator")).AddComponent<TerrainGenerator>();
            // Only the chunks round the rider: the default would build a hundred or more each time
            SetField(_terrain, "_loadDistance", 300f);
            SetField(_terrain, "_unloadDistance", 700f);
            _terrain.SetSeed(42);
            _terrain.Features.Enabled = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the start is on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<PlayerController>();
            _manager.SetPlayerReference(_rider.transform);

            _shifter = Make(new GameObject("CourseOriginShifter")).AddComponent<CourseOriginShifter>();
            _shifter.SetPlayer(_rider);
            _shifter.SetTerrain(_terrain);
            yield return null;
        }

        private IEnumerator Close()
        {
            foreach (Object o in _made)
            {
                if (o != null) Object.Destroy(o);
            }
            _made.Clear();
            CourseOrigin.Reset();
            Time.timeScale = 1f;
            yield return null;
            yield return null;
        }

        // A run that has come as far as courseZ, riding down open snow
        private IEnumerator RideFrom(double courseZ, GameMode mode, Difficulty difficulty)
        {
            _manager.StartRun(mode, difficulty);
            yield return null;
            _shifter.MoveCourseTo(courseZ);
            _physics.ApplyBoost(12f);
            for (int i = 0; i < 45; i++) yield return null;
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual((courseZ - StartZ) / 1000.0, _manager.CurrentRun.Distance, 0.1);
        }

        private void Collect(int coins)
        {
            for (int i = 0; i < coins; i++) _manager.CollectCoin();
        }

        // Closing and opening the game brings nothing back, and the progress is what it was
        private IEnumerator NothingIsLeft(int runs, int coins)
        {
            yield return Close();
            yield return Open();
            Assert.IsNull(_manager.CutOffRun);
            Assert.IsFalse(PlayerPrefs.HasKey(KeptRunStore.Key));
            for (int i = 0; i < 6; i++) yield return null;
            Assert.AreEqual(runs, _manager.Progress.TotalRuns, "runs counted");
            Assert.AreEqual(coins, _manager.Progress.TotalCoins, "coins");
            Assert.IsEmpty(_news);
        }

        private static KeptRun Written()
        {
            string text = PlayerPrefs.GetString(KeptRunStore.Key, string.Empty);
            Assert.IsNotEmpty(text, "written down");
            return JsonUtility.FromJson<KeptRun>(text);
        }

        private static RunStats CopyOf(RunStats run)
        {
            var copy = new RunStats();
            copy.CopyFrom(run);
            return copy;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, target.GetType().Name + "." + name);
            field.SetValue(target, value);
        }

        private T Make<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private static List<GameObject> Roots()
        {
            var roots = new List<GameObject>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.parent == null) roots.Add(t.gameObject);
            }
            return roots;
        }

        #endregion
    }
}
