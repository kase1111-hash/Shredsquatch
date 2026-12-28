using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>A kept run through JsonUtility and PlayerPrefs: what is read back is what was written, to the last digit.</summary>
    [TestFixture]
    public class KeptRunStoreTests
    {
        private static readonly string[] Keys = { KeptRunStore.Key, KeptRunStore.BankedKey };

        private readonly Dictionary<string, string> _saved = new Dictionary<string, string>();

        [SetUp]
        public void SetUp()
        {
            _saved.Clear();
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key)) _saved[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            KeptRunStore.Enabled = true;
            KeptRunStore.HasPage = false;
            KeptRunStore.PageText = string.Empty;
        }

        [TearDown]
        public void TearDown()
        {
            KeptRunStore.Enabled = false;
            KeptRunStore.HasPage = false;
            KeptRunStore.PageText = string.Empty;
            foreach (string key in Keys)
            {
                if (_saved.TryGetValue(key, out string text)) PlayerPrefs.SetString(key, text);
                else PlayerPrefs.DeleteKey(key);
            }
        }

        // Something else in every field, however many there come to be
        private static KeptRun Full()
        {
            var run = new KeptRun();
            Fill(run, 5);
            Fill(run.Stats, 400);
            run.Version = KeptRun.CurrentVersion;
            run.Mode = GameMode.Rescue;
            run.Difficulty = Difficulty.Hard;
            run.EndReason = RunEndReason.PatientHurt;
            run.StartCourseZ = 1.2345678901234;
            run.CourseZ = 104512.345678901;
            run.Metres = 104523.987654321;
            run.Stats.RunSeconds = 36123.4567890123;        // ten hours, to the microsecond and better
            run.Points = Enumerable.Range(0, 29).Select(i => i * 1001).ToArray();
            run.Times = Enumerable.Range(0, 29).Select(i => i * 3).ToArray();
            return run;
        }

        private static void Fill(object target, int from)
        {
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                Type type = field.FieldType;
                if (type == typeof(int)) field.SetValue(target, from);
                else if (type == typeof(float)) field.SetValue(target, from + 0.1234567f);
                else if (type == typeof(double)) field.SetValue(target, from + 0.123456789012);
                else if (type == typeof(bool)) field.SetValue(target, true);
                else if (type == typeof(string)) field.SetValue(target, "text " + from);
                else if (type == typeof(long)) field.SetValue(target, 640000000000000001L + from);
                else if (type == typeof(string[])) field.SetValue(target, new[] { "one " + from, "two" });
                else if (type == typeof(int[])) field.SetValue(target, new[] { from, -1, from + 2 });
                else if (type == typeof(double[])) field.SetValue(target, new[] { from + 0.123456789012, 0, from * 1000.25 });
                else if (type == typeof(KeptRace))
                {
                    var race = new KeptRace();
                    Fill(race, from);
                    field.SetValue(target, race);
                }
                else Assert.IsTrue(type.IsEnum || type == typeof(RunStats), field.Name + ": Full() has to fill a " + type.Name);
                from += 7;
            }
        }

        private static void AssertSame(object expected, object actual)
        {
            foreach (FieldInfo field in expected.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object a = field.GetValue(expected), b = field.GetValue(actual);
                string what = expected.GetType().Name + "." + field.Name;
                if (a is RunStats || a is KeptRace) AssertSame(a, b);
                else if (a is double[] numbers)
                {
                    var read = (double[])b;
                    Assert.AreEqual(numbers.Length, read.Length, what);
                    for (int i = 0; i < numbers.Length; i++) Assert.AreEqual(numbers[i], read[i], Math.Abs(numbers[i]) * 1e-13, what);
                }
                else if (a is double number) Assert.AreEqual(number, (double)b, Math.Abs(number) * 1e-13, what);
                else if (a is float small) Assert.AreEqual(small, (float)b, Math.Abs(small) * 1e-6f, what);
                else if (a is int[] list) CollectionAssert.AreEqual(list, (int[])b, what);
                else Assert.AreEqual(a, b, what);
            }
        }

        [Test]
        public void ARun_ComesBackAsItWas()
        {
            KeptRun run = Full();
            KeptRunStore.Write(run);
            AssertSame(run, KeptRunStore.Read());
        }

        [Test]
        public void ARunJustBegun_ComesBackToo()
        {
            var run = new KeptRun { RunId = "a" };
            KeptRunStore.Write(run);
            KeptRun back = KeptRunStore.Read();
            AssertSame(run, back);
            Assert.AreEqual(-1, back.CurledCycle, "nothing visited");
            Assert.AreEqual(RunEndReason.Quit, back.EndReason);
        }

        [Test]
        public void AFieldThatWasNotWritten_IsWhatANewRunHas()
        {
            PlayerPrefs.SetString(KeptRunStore.Key, "{\"RunId\":\"old\",\"Serial\":3,\"Later\":[1,2]}");
            KeptRun run = KeptRunStore.Read();
            Assert.AreEqual("old", run.RunId);
            Assert.AreEqual(-1, run.CoffeeCycle);
            Assert.IsNotNull(run.Stats);
            Assert.AreEqual(0, run.Points.Length);
        }

        [Test]
        public void ATenHourTape_ComesBackAsItWas()
        {
            var recorder = new GhostRecorder();
            for (int i = 1; i <= 72000; i++) recorder.Add(i * 0.5, i * 9.0 + 4.0 * Math.Sin(i * 0.05));
            GhostTape tape = recorder.Finish(GameMode.Standard);
            var run = new KeptRun { RunId = "a", Tape = Convert.ToBase64String(GhostCodec.Encode(tape)) };
            KeptRunStore.Write(run);
            Assert.AreEqual(run.Tape, KeptRunStore.Read().Tape);
        }

        [Test]
        public void DamagedText_IsNoRun()
        {
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("cannot be read"));
            PlayerPrefs.SetString(KeptRunStore.Key, "{\"RunId\":\"a");
            Assert.IsNull(KeptRunStore.Read());
        }

        [Test]
        public void ThePagesCopy_IsWrittenEveryTime_AndCountsWhenItIsNewer()
        {
            KeptRunStore.HasPage = true;
            var run = new KeptRun { RunId = "a", Serial = 4 };
            KeptRunStore.Write(run);
            string file = PlayerPrefs.GetString(KeptRunStore.Key);
            Assert.AreEqual(file, KeptRunStore.PageText);

            // The page closed before the file's next write arrived
            run.Serial = 5;
            KeptRunStore.Write(run);
            PlayerPrefs.SetString(KeptRunStore.Key, file);
            Assert.AreEqual(5, KeptRunStore.Read().Serial);

            // Counted: the page's copy is of no use to anyone
            KeptRunStore.Settle("a", null);
            Assert.IsFalse(PlayerPrefs.HasKey(KeptRunStore.Key));
            Assert.IsNull(KeptRunStore.Read());
            Assert.AreEqual(string.Empty, KeptRunStore.PageText, "and goes");
        }

        [Test]
        public void SettlingOneRun_LeavesTheOneAfterIt()
        {
            var later = new KeptRun { RunId = "b", Serial = 2 };
            KeptRunStore.Write(new KeptRun { RunId = "a", Serial = 9 });
            KeptRunStore.Settle("a", later);
            Assert.AreEqual("b", KeptRunStore.Read().RunId);
            Assert.AreEqual("a", PlayerPrefs.GetString(KeptRunStore.BankedKey));
        }

        [Test]
        public void SwitchedOff_ItTouchesNothing()
        {
            KeptRunStore.Write(new KeptRun { RunId = "a", Serial = 1 });
            string file = PlayerPrefs.GetString(KeptRunStore.Key);
            KeptRunStore.Enabled = false;
            KeptRunStore.Write(new KeptRun { RunId = "b", Serial = 1 });
            KeptRunStore.Settle("a", null);
            KeptRunStore.Drop();
            Assert.AreEqual(file, PlayerPrefs.GetString(KeptRunStore.Key));
            Assert.IsNull(KeptRunStore.Read());
        }
    }
}
