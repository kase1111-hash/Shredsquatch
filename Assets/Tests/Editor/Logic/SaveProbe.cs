using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using Shredsquatch.Core;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the tests of the save need where there is no JsonUtility: everything that JsonUtility would write
    /// of an object, as text and back, and saves made up at random.
    /// </summary>
    internal static class SaveProbe
    {
        private static readonly Dictionary<string, SaveFile> s_written = new Dictionary<string, SaveFile>();

        /// <summary>The object's public fields as text, the same for the same content.</summary>
        public static string Dump(object value)
        {
            var text = new StringBuilder();
            Dump(value, text);
            return text.ToString();
        }

        public static string ToJson(SaveFile file)
        {
            string text = Dump(file);
            s_written[text] = Clone(file);
            return text;
        }

        /// <summary>A text ToJson gave; it throws at any other, as JsonUtility does at half a file.</summary>
        public static SaveFile FromJson(string text)
        {
            if (!s_written.TryGetValue(text, out SaveFile file)) throw new ArgumentException("Not JSON");
            return Clone(file);
        }

        public static T Clone<T>(T value) => (T)CloneOf(value);

        private static object CloneOf(object value)
        {
            if (value == null || value is string || value.GetType().IsValueType) return value;
            Type type = value.GetType();
            if (value is Array array)
            {
                var copy = (Array)array.Clone();
                for (int i = 0; i < copy.Length; i++) copy.SetValue(CloneOf(copy.GetValue(i)), i);
                return copy;
            }
            object made = Activator.CreateInstance(type);
            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry entry in dictionary) ((IDictionary)made)[entry.Key] = CloneOf(entry.Value);
            }
            else if (value is IList list)
            {
                foreach (object item in list) ((IList)made).Add(CloneOf(item));
            }
            else
            {
                foreach (FieldInfo field in Fields(type)) field.SetValue(made, CloneOf(field.GetValue(value)));
            }
            return made;
        }

        public static FieldInfo[] Fields(Type type) => type.GetFields(BindingFlags.Public | BindingFlags.Instance);

        private static void Dump(object value, StringBuilder text)
        {
            switch (value)
            {
                case null: text.Append("null"); return;
                case string word: text.Append('"').Append(word).Append('"'); return;
                case Enum number: text.Append(Convert.ToInt32(number)); return;
                case bool yes: text.Append(yes ? "true" : "false"); return;
                case float real: text.Append(real.ToString("R", CultureInfo.InvariantCulture)); return;
                case IFormattable number: text.Append(number.ToString(null, CultureInfo.InvariantCulture)); return;
                case IDictionary dictionary:
                    foreach (DictionaryEntry entry in dictionary) text.Append(entry.Key).Append(':').Append(entry.Value).Append(',');
                    return;
                case IEnumerable list:
                    text.Append('[');
                    foreach (object item in list)
                    {
                        Dump(item, text);
                        text.Append(',');
                    }
                    text.Append(']');
                    return;
            }
            text.Append('{');
            foreach (FieldInfo field in Fields(value.GetType()))
            {
                text.Append(field.Name).Append(':');
                Dump(field.GetValue(value), text);
                text.Append(',');
            }
            text.Append('}');
        }

        // ---- Tapes -----------------------------------------------------------------------

        /// <summary>A run at one speed (m/s) to this distance (m), as it is saved.</summary>
        public static string Tape(double metres, double speed)
        {
            var recorder = new GhostRecorder();
            double time = 0.0, at = 0.0;
            while (at < metres)
            {
                time += 0.1;
                at = Math.Min(metres, at + speed * 0.1);
                recorder.Add(time, at);
            }
            return Convert.ToBase64String(GhostCodec.Encode(recorder.Finish(GameMode.Standard)));
        }

        // Near each other and far apart, so that every rule decides now and then; and two that are no tapes
        private static readonly string[] Tapes =
        {
            string.Empty, "no tape", "bm8gdGFwZQ==", Tape(900, 20), Tape(908, 20.4), Tape(916, 19), Tape(924, 21), Tape(924, 19),
            Tape(930, 20), Tape(1500, 12), Tape(1501, 12)
        };

        // ---- Saves at random -------------------------------------------------------------

        /// <summary>
        /// A save out of a small world, so that two of them often have the same devices, runs and words. Not as the
        /// game leaves one: anything can be missing, twice, out of order or below 0.
        /// </summary>
        public static SaveFile Random(Random random)
        {
            var file = new SaveFile();
            foreach (FieldInfo field in Fields(typeof(PlayerProgress)))
            {
                if (random.Next(3) == 0) continue;
                if (field.FieldType == typeof(int)) field.SetValue(file.Progress, random.Next(-2, 30));
                else if (field.FieldType == typeof(float)) field.SetValue(file.Progress, random.Next(-2, 30) / 7f);
                else if (field.FieldType == typeof(bool)) field.SetValue(file.Progress, random.Next(4) == 0);
                else if (field.FieldType == typeof(string[])) field.SetValue(file.Progress, new[] { Word(random), Word(random) });
            }
            if (random.Next(20) == 0) file.Progress.BestDistance = float.NaN;

            for (int i = random.Next(5); i > 0; i--)
            {
                file.Devices.Add(new DeviceCounts
                {
                    Id = Word(random), Runs = random.Next(9), DistanceMm = random.Next(-5, 1000), Coins = random.Next(3000), Paid = random.Next(2500),
                    Tricks = random.Next(900), Bears = random.Next(4), Flocks = random.Next(20), RailMm = random.Next(900000), Bike = random.Next(3) == 0
                });
            }
            for (int i = random.Next(8); i > 0; i--) file.Achievements.Add(random.Next(30));
            for (int i = random.Next(3); i > 0; i--) file.Hints.Add(Word(random));
            foreach (List<LeaderboardEntry> board in new[] { file.Board.DistanceEntries, file.Board.TrickScoreEntries, file.Board.DailyEntries })
            {
                for (int i = random.Next(10) == 0 ? 220 : random.Next(6); i > 0; i--)
                {
                    board.Add(random.Next(30) == 0 ? null : new LeaderboardEntry
                    {
                        PlayerName = Word(random), Score = random.Next(40) == 0 ? float.NaN : random.Next(60) / 3f, Rank = random.Next(9),
                        TimestampTicks = 640000000000000000L + random.Next(9), GameMode = (GameMode)random.Next(6), Difficulty = (Difficulty)random.Next(4)
                    });
                }
            }
            for (int i = 0; i < file.Tapes.Length; i++) file.Tapes[i] = Tapes[random.Next(Tapes.Length)];
            file.LooksStamp = random.Next(3);
            file.Looks = file.LooksStamp == 0 ? string.Empty : "GearHat=" + random.Next(3) + ";";

            switch (random.Next(40))
            {
                case 0: file.Devices = null; break;
                case 1: file.Tapes = new[] { Tapes[4] }; break;
                case 2: file.Looks = null; break;
                case 3: file.Board.DailyEntries = null; break;
                case 4: file.Board = null; break;
                case 5: file.Progress = null; break;
                case 6: file.Achievements = null; break;
                case 7: file.Hints = null; break;
            }
            return file;
        }

        private static string Word(Random random) => random.Next(12) == 0 ? null : ((char)('a' + random.Next(4))).ToString();
    }
}
