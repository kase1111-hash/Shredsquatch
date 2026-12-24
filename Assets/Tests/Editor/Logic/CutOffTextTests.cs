using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What the title says of a run that was cut off and can be ridden on.</summary>
    [TestFixture]
    public class CutOffTextTests
    {
        [Test]
        public void TheRow_SaysHowFarTheRunHadCome_AndNeverFurther()
        {
            Assert.AreEqual("CONTINUE 8.20 KM", CutOffText.Row(new KeptRun { Metres = 8200.0 }));
            Assert.AreEqual("CONTINUE 8.19 KM", CutOffText.Row(new KeptRun { Metres = 8199.0 }));
            Assert.AreEqual("CONTINUE 0.05 KM", CutOffText.Row(new KeptRun { Metres = 50.0 }), "the shortest that is kept");
            Assert.AreEqual("CONTINUE 123.45 KM", CutOffText.Row(new KeptRun { Metres = 123456.0 }));
            Assert.AreEqual("CONTINUE 0.00 KM", CutOffText.Row((KeptRun)null));
        }

        [Test]
        public void ItsLine_NamesTheRun_AndSaysThatItCountsEitherWay()
        {
            var progress = new PlayerProgress();
            string hard = CutOffText.RowHint(new KeptRun { Mode = GameMode.Storm, Difficulty = Difficulty.Hard }, progress);
            StringAssert.Contains("(Storm, Hard)", hard);
            StringAssert.Contains("it still counts", hard);
            StringAssert.Contains("(Standard)", CutOffText.RowHint(new KeptRun(), progress));
            StringAssert.Contains("(Ski Rescue, Easy)", CutOffText.RowHint(new KeptRun { Mode = GameMode.Rescue, Difficulty = Difficulty.Easy }, progress));
            StringAssert.Contains("counted first", CutOffText.DropInHint);
        }

        [Test]
        public void AModeTheTitleDoesNotList_IsNotNamedHereEither()
        {
            var run = new KeptRun { Mode = GameMode.Ghost };
            foreach (PlayerProgress progress in new[] { null, new PlayerProgress() })
            {
                string line = CutOffText.RowHint(run, progress);
                Assert.Less(line.IndexOf("ghost", StringComparison.OrdinalIgnoreCase), 0, line);
                StringAssert.StartsWith("Your last run was cut off.", line);
            }
            StringAssert.StartsWith("Your last run was cut off.", CutOffText.RowHint(null, new PlayerProgress()));

            // Nor a difficulty
            run = new KeptRun { Mode = GameMode.Storm, Difficulty = Difficulty.Extreme };
            StringAssert.StartsWith("Your last run was cut off.", CutOffText.RowHint(run, new PlayerProgress()));
            StringAssert.Contains("(Storm, Extreme)", CutOffText.RowHint(run, new PlayerProgress { BeatenHard = true }));
        }
    }
}
