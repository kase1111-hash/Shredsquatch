using System;
using System.IO;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the game's own files are, for the tests that read them.</summary>
    internal static class GameSources
    {
        /// <summary>The project's folder, or null when these tests run somewhere without it.</summary>
        public static string Root()
        {
            for (var at = new DirectoryInfo(AppContext.BaseDirectory); at != null; at = at.Parent)
            {
                if (File.Exists(Path.Combine(at.FullName, "README.md")) && Directory.Exists(Path.Combine(at.FullName, "Assets", "Scripts"))) return at.FullName;
            }
            return null;
        }
    }
}
