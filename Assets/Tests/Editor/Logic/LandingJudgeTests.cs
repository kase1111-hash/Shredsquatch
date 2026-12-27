using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The landing judge (batch 8): stomp, clean, sketchy or crash by the worse of the yaw and the tilt.</summary>
    [TestFixture]
    public class LandingJudgeTests
    {
        [Test]
        public void TheGrades_ByTheWorseError()
        {
            Assert.That(LandingJudge.Grade(10f, 0f, true), Is.EqualTo(LandingGrade.Stomp));
            Assert.That(LandingJudge.Grade(0f, 10.01f, true), Is.EqualTo(LandingGrade.Clean));
            Assert.That(LandingJudge.Grade(25f, 3f, true), Is.EqualTo(LandingGrade.Clean));
            Assert.That(LandingJudge.Grade(25.01f, 3f, true), Is.EqualTo(LandingGrade.Sketchy));
            Assert.That(LandingJudge.Grade(5f, 45f, true), Is.EqualTo(LandingGrade.Sketchy));
            Assert.That(LandingJudge.Grade(45.01f, 0f, true), Is.EqualTo(LandingGrade.Crash));
            Assert.That(LandingJudge.Grade(float.NaN, 0f, true), Is.EqualTo(LandingGrade.Crash));
            Assert.That(LandingJudge.Grade(0f, 0f, false), Is.EqualTo(LandingGrade.Clean), "a plain air is never stomped");
            Assert.That(LandingJudge.SketchyLimit, Is.EqualTo(SpinRules.TierSlack), "a landing that is not a crash faces the half turn it is paid as");
        }

        [Test]
        public void TheYaw_FoldsToTheNearestHalfTurn_SoSwitchIsFine()
        {
            Assert.That(LandingJudge.YawError(180f), Is.EqualTo(0f));
            Assert.That(LandingJudge.YawError(-540f), Is.EqualTo(0f));
            Assert.That(LandingJudge.YawError(200f), Is.EqualTo(20f).Within(1e-4f), "the old 200 degree drop");
            Assert.That(LandingJudge.Judge(200f, 0f, true, false, true).Grade, Is.EqualTo(LandingGrade.Clean), "still lands its 180");
            Assert.That(LandingJudge.Judge(270f, 0f, true, false, true).Grade, Is.EqualTo(LandingGrade.Crash), "sideways");
            Assert.That(LandingJudge.SignedYawError(-170f), Is.EqualTo(10f).Within(1e-4f));
            Assert.That(LandingJudge.SignedYawError(100f), Is.EqualTo(-80f).Within(1e-4f));
        }

        [Test]
        public void TheTilt_IsTheFlipsDistanceFromUpright()
        {
            Assert.That(LandingJudge.TiltError(360f), Is.EqualTo(0f));
            Assert.That(LandingJudge.TiltError(340f), Is.EqualTo(20f).Within(1e-4f));
            Assert.That(LandingJudge.Judge(0f, 330f, true, false, true).Grade, Is.EqualTo(LandingGrade.Sketchy));
            Assert.That(LandingJudge.Judge(0f, 300f, true, false, true).Grade, Is.EqualTo(LandingGrade.Crash));
            Assert.That(LandingJudge.Judge(0f, 419f, true, false, true).Grade, Is.EqualTo(LandingGrade.Crash), "the old committed flip off a medium kicker");
            Assert.That(LandingJudge.SignedTilt(330f), Is.EqualTo(-30f).Within(1e-4f), "short of a front flip: nose up");
            Assert.That(LandingJudge.SignedTilt(-330f), Is.EqualTo(30f).Within(1e-4f), "short of a back flip: nose down");
        }

        [Test]
        public void ACrash_SaysWhatWasWrong()
        {
            void Is_(BailReason expected, float yaw, float pitch)
            {
                LandingResult r = LandingJudge.Judge(yaw, pitch, true, false, true);
                Assert.That(r.Grade, Is.EqualTo(LandingGrade.Crash), yaw + " / " + pitch);
                Assert.That(r.Bail, Is.EqualTo(expected), yaw + " / " + pitch);
            }

            foreach (float way in new[] { 1f, -1f })     // front and back, right and left
            {
                Is_(BailReason.UpsideDown, 0f, way * 180f);
                Is_(BailReason.UpsideDown, 0f, way * 235f);
                Is_(BailReason.UpsideDown, 0f, way * 540f);
                Is_(BailReason.UnderTurned, 0f, way * 300f);
                Is_(BailReason.UnderTurned, 0f, way * 60f);     // hardly begun
                Is_(BailReason.UnderTurned, 0f, way * 660f);    // the second one
                Is_(BailReason.OverTurned, 0f, way * 420f);
                Is_(BailReason.OverTurned, 0f, way * 800f);
                Is_(BailReason.SpinShort, way * 125f, 0f);
                Is_(BailReason.SpinShort, way * 300f, 0f);
                Is_(BailReason.OverSpun, way * 235f, 0f);
                Is_(BailReason.OverSpun, way * 410f, 0f);
                Is_(BailReason.Sideways, way * 90f, 0f);
                Is_(BailReason.Sideways, way * 270f, 0f);
                Is_(BailReason.Sideways, way * 60f, 0f);        // no spin to speak of
                Is_(BailReason.UnderTurned, way * 230f, 300f);  // the worse of the two
                Is_(BailReason.OverSpun, way * 240f, 310f);
            }

            // Only a crash has one
            Assert.That(LandingJudge.Judge(30f, 0f, true, false, true).Bail, Is.EqualTo(BailReason.None));
            Assert.That(LandingJudge.Judge(90f, 180f, true, false, true, true).Bail, Is.EqualTo(BailReason.None), "Easy");
            Assert.That(LandingJudge.Judge(90f, 180f, true, true, true).Bail, Is.EqualTo(BailReason.None), "onto a box");
            Assert.That(LandingJudge.Reason(float.NaN, 0f, true), Is.EqualTo(BailReason.Sideways));
            Assert.That(LandingJudge.Reason(0f, float.NaN, true), Is.EqualTo(BailReason.UpsideDown));
        }

        [Test]
        public void AHop_IsJudgedOnItsTiltOnly_AndAGrindNotAtAll()
        {
            var hop = LandingJudge.Judge(50f, 0f, false, false, false);
            Assert.That(hop.Grade, Is.EqualTo(LandingGrade.Clean));
            Assert.That(hop.YawError, Is.EqualTo(0f));
            var box = LandingJudge.Judge(90f, 180f, true, true, true);
            Assert.That(box.Grade, Is.EqualTo(LandingGrade.Clean));
            Assert.That(box.Judged, Is.False);
        }

        [Test]
        public void OnEasy_NothingIsUnderClean_AndAStompIsStillAStomp()
        {
            for (float yaw = -360f; yaw <= 360f; yaw += 7.5f)
            for (float pitch = -360f; pitch <= 360f; pitch += 30f)
            {
                LandingGrade grade = LandingJudge.Judge(yaw, pitch, true, false, true, true).Grade;
                LandingGrade otherwise = LandingJudge.Judge(yaw, pitch, true, false, true).Grade;
                string at = $"yaw {yaw}, pitch {pitch}";
                Assert.That(grade, Is.EqualTo(LandingGrade.Clean).Or.EqualTo(LandingGrade.Stomp), at);
                if (otherwise == LandingGrade.Clean || otherwise == LandingGrade.Stomp) Assert.That(grade, Is.EqualTo(otherwise), at);
                else Assert.That(grade, Is.EqualTo(LandingGrade.Clean), at + ": ridden away, but not stomped");
            }
        }

        [Test]
        public void ACrash_FallsTheWayItWasOff()
        {
            var yawLed = LandingJudge.Judge(-80f, 0f, true, false, true);
            Assert.That(yawLed.YawLed, Is.True);
            Assert.That(yawLed.Side, Is.EqualTo(-1));
            var noseDown = LandingJudge.Judge(0f, -250f, true, false, true);
            Assert.That(noseDown.YawLed, Is.False);
            Assert.That(noseDown.Side, Is.EqualTo(1), "a back flip short of upright falls forward");
        }

        [Test]
        public void ThePoints_ByGrade()
        {
            int clean = Constants.Score.CleanLandBonus;
            Assert.That(LandingJudge.Pay(2000, LandingGrade.Stomp, clean), Is.EqualTo(3250));
            Assert.That(LandingJudge.Pay(2000, LandingGrade.Clean, clean), Is.EqualTo(2500));
            Assert.That(LandingJudge.Pay(2000, LandingGrade.Sketchy, clean), Is.EqualTo(1200));
            Assert.That(LandingJudge.Pay(2000, LandingGrade.Crash, clean), Is.EqualTo(0));
            Assert.That(LandingJudge.PayPlain(Constants.Score.BasicJump, LandingGrade.Clean), Is.EqualTo(100));
            Assert.That(LandingJudge.PayPlain(Constants.Score.BasicJump, LandingGrade.Sketchy), Is.EqualTo(60));
            for (int total = 150; total <= 60000; total += 150)
            {
                int stomp = LandingJudge.Pay(total, LandingGrade.Stomp, clean), ok = LandingJudge.Pay(total, LandingGrade.Clean, clean), sk = LandingJudge.Pay(total, LandingGrade.Sketchy, clean);
                Assert.That(stomp, Is.GreaterThan(ok), "a stomp pays more");
                Assert.That(sk, Is.LessThan(total), "a sketchy landing pays less than the trick's normal amount");
            }
        }

        [Test]
        public void TheStompBoost_IsSmallAndShort()
        {
            Assert.That(LandingJudge.StompScaleAt(LandingJudge.StompSeconds), Is.EqualTo(1.08f));
            Assert.That(LandingJudge.StompScaleAt(0.6f), Is.EqualTo(1.08f));
            Assert.That(LandingJudge.StompScaleAt(0.3f), Is.EqualTo(1.04f).Within(1e-5f));
            Assert.That(LandingJudge.StompScaleAt(0f), Is.EqualTo(1f));
            Assert.That(LandingJudge.StompScaleAt(float.NaN), Is.EqualTo(1f));
            Assert.That(BoardSpeed.ClampSource(LandingJudge.StompScale), Is.EqualTo(LandingJudge.StompScale), "inside what SetSpeedScale accepts");
        }

        [Test]
        public void TheSway_SwingsAndDiesAway()
        {
            Assert.That(LandingJudge.SwayRoll(0f, 1), Is.EqualTo(0f));
            Assert.That(LandingJudge.SwayRoll(0.1f, 1), Is.EqualTo(7.9f).Within(0.1f));
            Assert.That(LandingJudge.SwayRoll(0.1f, -1), Is.EqualTo(-7.9f).Within(0.1f));
            Assert.That(LandingJudge.SwayRoll(0.3f, 1), Is.LessThan(0f), "it swings back");
            Assert.That(LandingJudge.SwayRoll(LandingJudge.SwaySeconds, 1), Is.EqualTo(0f));
            for (float t = 0f; t < 1f; t += 0.01f) Assert.That(System.Math.Abs(LandingJudge.SwayRoll(t, 1)), Is.LessThanOrEqualTo(LandingJudge.SwayDegrees));
        }
    }
}
