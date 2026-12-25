using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests
{
    /// <summary>
    /// For every test of this assembly: runs are not kept. A test ends in the middle of a run as often as not, and
    /// neither the next test nor whoever plays in this editor is to be offered it. The tests of kept runs turn it
    /// on for themselves, and off again.
    /// </summary>
    [SetUpFixture]
    public class NoKeptRuns
    {
        private static bool s_was;

        [OneTimeSetUp]
        public static void Off()
        {
            s_was = KeptRunStore.Enabled;
            KeptRunStore.Enabled = false;
        }

        [OneTimeTearDown]
        public static void Back()
        {
            KeptRunStore.Enabled = s_was;
        }
    }
}
