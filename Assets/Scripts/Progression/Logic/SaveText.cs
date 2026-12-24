using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Shredsquatch.Progression
{
    /// <summary>What a text from the account turned out to be.</summary>
    public enum SaveTextKind
    {
        /// <summary>The account has nothing yet.</summary>
        Empty,
        Good,
        /// <summary>Not a save, or not a whole one.</summary>
        Damaged,
        /// <summary>From a later version of the game, which knows things this one would drop.</summary>
        Newer
    }

    /// <summary>
    /// A SaveFile as the text the account holds: "SQ", the version, a dot, and its JSON in base64. The JSON is
    /// the caller's (JsonUtility in the game). A text that would be too long for the account goes without the
    /// longest tapes, and then without the ends of the boards; the device they are on keeps them.
    /// </summary>
    public static class SaveText
    {
        /// <summary>Raise it when anything is added to SaveFile, or a rule of SaveMerge changes.</summary>
        public const int Version = 2;

        /// <summary>The longest text the account is given (characters).</summary>
        public const int Longest = 200000;

        private const string Mark = "SQ";
        private const char End = '.';

        // How much of each difficulty a board that has to be cut keeps
        private static readonly int[] BoardSteps = { 75, 50, 30, 20, 10, 5, 0 };

        /// <summary>
        /// The file as text, no longer than most characters, and what of the file is in it (kept). Null, which
        /// takes thousands of devices, when even the counts are too long.
        /// </summary>
        public static string Write(SaveFile file, Func<SaveFile, string> toJson, out SaveFile kept, int most = Longest)
        {
            kept = SaveMerge.Normal(file);
            string text = Encode(toJson(kept));

            while (text.Length > most)
            {
                int longest = 0;
                for (int i = 1; i < kept.Tapes.Length; i++)
                {
                    if (kept.Tapes[i].Length > kept.Tapes[longest].Length) longest = i;
                }
                if (kept.Tapes[longest].Length == 0) break;
                kept.Tapes[longest] = string.Empty;
                text = Encode(toJson(kept));
            }

            for (int i = 0; text.Length > most && i < BoardSteps.Length; i++)
            {
                Cut(kept.Board.DistanceEntries, BoardSteps[i]);
                Cut(kept.Board.TrickScoreEntries, BoardSteps[i]);
                Cut(kept.Board.DailyEntries, BoardSteps[i]);
                text = Encode(toJson(kept));
            }
            return text.Length <= most ? text : null;
        }

        /// <summary>The file in a text; null with anything but a good one.</summary>
        public static SaveTextKind Read(string text, Func<string, SaveFile> fromJson, out SaveFile file)
        {
            file = null;
            text = (text ?? string.Empty).Trim();
            if (text.Length == 0) return SaveTextKind.Empty;

            int end = text.IndexOf(End);
            if (end <= Mark.Length || !text.StartsWith(Mark, StringComparison.Ordinal)
                || !int.TryParse(text.Substring(Mark.Length, end - Mark.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int version)
                || version < 1)
            {
                return SaveTextKind.Damaged;
            }
            if (version > Version) return SaveTextKind.Newer;

            try
            {
                string json = Encoding.UTF8.GetString(Convert.FromBase64String(text.Substring(end + 1)));
                if (json.Length < 2 || json[0] != '{' || json[json.Length - 1] != '}') return SaveTextKind.Damaged;
                file = fromJson(json);
            }
            catch (Exception)
            {
                // Whatever the reader of JSON throws at half a file
                file = null;
            }
            if (file == null) return SaveTextKind.Damaged;
            file = SaveMerge.Normal(file);
            return SaveTextKind.Good;
        }

        private static string Encode(string json)
        {
            return Mark + Version.ToString(CultureInfo.InvariantCulture) + End + Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        // Best first, so the ends are the least of each difficulty
        private static void Cut(List<LeaderboardEntry> entries, int most)
        {
            var count = new Dictionary<int, int>();
            entries.RemoveAll(entry =>
            {
                count.TryGetValue((int)entry.Difficulty, out int before);
                count[(int)entry.Difficulty] = before + 1;
                return before >= most;
            });
        }
    }
}
