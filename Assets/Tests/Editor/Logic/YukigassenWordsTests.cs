using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.UI;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What a snow gauntlet says: the throwers' lines, the banners, and the score's row on the HUD (YukigassenMeter).</summary>
    [TestFixture]
    public class YukigassenWordsTests
    {
        [Test]
        public void EveryTopic_HasShortLines_AndNoneTwice()
        {
            var seen = new HashSet<string>();
            for (int topic = 0; topic < YukigassenLines.TopicCount; topic++)
            {
                int count = YukigassenLines.Count((YukigassenTopic)topic);
                Assert.GreaterOrEqual(count, 3, ((YukigassenTopic)topic).ToString());
                for (int i = 0; i < count; i++)
                {
                    string line = YukigassenLines.Line((YukigassenTopic)topic, i);
                    Assert.That(line.Length, Is.InRange(3, NpcLines.MaxLength), line);
                    Assert.IsTrue(seen.Add(line), line);
                }
            }
            Assert.AreEqual(System.Enum.GetValues(typeof(YukigassenTopic)).Length, YukigassenLines.TopicCount);
        }

        [Test]
        public void TheResult_SaysHowItStands_AndWhatItPaid()
        {
            var won = new YukigassenScore(6, 1);
            Assert.AreEqual("6 landed, 1 taken   +1,500   15 coins", YukigassenText.ResultSubtitle(won, YukigassenPay.Points(won.Result), YukigassenPay.Coins(won.Result)));
            Assert.AreEqual("0 landed, 4 taken   +300", YukigassenText.ResultSubtitle(new YukigassenScore(0, 4), 300, 0));
            Assert.AreEqual("6 landed, 1 taken", YukigassenText.ResultSubtitle(won, 0, 0), "a river that has paid before");
            Assert.AreEqual(3, new HashSet<string>
            {
                YukigassenText.ResultTitle(YukigassenResult.Won), YukigassenText.ResultTitle(YukigassenResult.Even), YukigassenText.ResultTitle(YukigassenResult.Lost)
            }.Count);
        }

        [Test]
        public void TheRow_CountsBothSides_FlashesAHit_AndGoesAMomentAfterTheFinish()
        {
            const float dt = 0.1f;
            var meter = new YukigassenMeter();
            meter.Update(YukigassenPhase.Waiting, default, 0f, dt);
            Assert.IsFalse(meter.Visible, "not before the start line");

            meter.Update(YukigassenPhase.Running, default, 0.1f, dt);
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual("YOU 0", meter.You);
            Assert.AreEqual("THEM 0", meter.Them);
            Assert.IsFalse(meter.YouFlash || meter.ThemFlash);
            Assert.AreEqual(0.1f, meter.Fill, 1e-6f);

            meter.Update(YukigassenPhase.Running, new YukigassenScore(1, 0), 0.2f, dt);
            Assert.AreEqual("YOU 1", meter.You);
            Assert.IsTrue(meter.YouFlash);
            Assert.IsFalse(meter.ThemFlash);
            Assert.AreEqual(YukigassenResult.Won, meter.Standing);
            string you = meter.You;
            for (float t = 0f; t <= YukigassenMeter.FlashSeconds; t += dt) meter.Update(YukigassenPhase.Running, new YukigassenScore(1, 0), 0.3f, dt);
            Assert.IsFalse(meter.YouFlash);
            Assert.AreSame(you, meter.You, "a text is made only when its number changes");

            meter.Update(YukigassenPhase.Running, new YukigassenScore(1, 2), 0.9f, dt);
            Assert.IsTrue(meter.ThemFlash);
            Assert.AreEqual(YukigassenResult.Lost, meter.Standing);

            meter.Update(YukigassenPhase.Done, new YukigassenScore(1, 2), 1f, dt);
            Assert.IsTrue(meter.Visible, "the count stays to be read");
            for (float t = 0f; t <= YukigassenMeter.DoneSeconds; t += dt) meter.Update(YukigassenPhase.Done, new YukigassenScore(1, 2), 1f, dt);
            Assert.IsFalse(meter.Visible);

            meter.Update(YukigassenPhase.Running, default, 0f, dt);
            Assert.IsTrue(meter.Visible, "the next river");
            Assert.IsFalse(meter.YouFlash || meter.ThemFlash);
            meter.Update(YukigassenPhase.Off, default, 0.4f, dt);
            Assert.IsFalse(meter.Visible, "whoever leaves it has no row");
        }
    }
}
