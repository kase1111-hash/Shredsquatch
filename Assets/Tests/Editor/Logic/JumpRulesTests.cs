using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A jump off the snow (JumpRules): a tap is a small hop of the same size on any slope at any speed,
    /// high enough to come down on every rail; a full hold is the big jump it always was; and the slope a
    /// hop follows is the mountain's, not one mogul's.
    /// </summary>
    [TestFixture]
    public class JumpRulesTests
    {
        private const float G = 20f;
        private const float Radius = 0.3f, Skin = 0.08f;
        private static readonly float[] Grades = { 0f, 0.10f, 0.15f, 0.23f, 0.30f, 0.45f };

        [Test]
        public void Share_ATapIsNone_AFullHoldIsAll_AndItOnlyRises()
        {
            Assert.That(JumpRules.Share(0f), Is.EqualTo(0f));
            Assert.That(JumpRules.Share(JumpRules.TapSeconds), Is.EqualTo(0f), "an ordinary tap is the smallest hop");
            Assert.That(JumpRules.Share(JumpRules.FullSeconds), Is.EqualTo(1f));
            Assert.That(JumpRules.Share(99f), Is.EqualTo(1f));
            Assert.That(JumpRules.Share(float.NaN), Is.EqualTo(0f));
            float before = 0f;
            for (float t = JumpRules.TapSeconds + 0.01f; t < JumpRules.FullSeconds; t += 0.01f)
            {
                float share = JumpRules.Share(t);
                Assert.That(share, Is.GreaterThan(before), "the longer the hold, the bigger the jump");
                before = share;
            }
            Assert.That(JumpRules.Share(0.5f), Is.InRange(0.4f, 0.5f), "half a second already shows");
        }

        [Test]
        public void Heights_FromAHopToTheFullJump()
        {
            Assert.That(JumpRules.PlainHeight(0f, 0f), Is.EqualTo(1.25f));
            Assert.That(JumpRules.PlainHeight(0f, 1f), Is.EqualTo(1.25f), "a tap off a box is a hop too");
            Assert.That(JumpRules.PlainHeight(1f, 0f), Is.EqualTo(3f), "(2 m) x 1.5, as it always was");
            Assert.That(JumpRules.PlainHeight(1f, 1f), Is.EqualTo(4.5f), "off a box, (2 + 1) x 1.5");
            Assert.That(JumpRules.FullHeight, Is.EqualTo(JumpRules.PlainHeight(1f, 0f)));
        }

        [Test]
        public void ATap_HopsTheSame_OnEverySlope_AtEverySpeed()
        {
            foreach (float grade in Grades)
            foreach (float kmh in new[] { 20f, 40f, 60f, 90f, 130f })
            foreach (float dt in new[] { 1f / 60f, 1f / 30f })
            {
                Hop hop = Fly(grade, kmh, 0f, dt);
                string at = $"grade {grade}, {kmh} km/h, {1f / dt:F0} a second";
                Assert.That(hop.Apex, Is.InRange(1f, 1.35f), at + ": over the slope");
                Assert.That(hop.Seconds, Is.EqualTo(JumpRules.HopSeconds(G)).Within(0.07f), at);
            }
        }

        [Test]
        public void AFullHold_IsTheOldFullJump()
        {
            foreach (float grade in Grades)
            foreach (float kmh in new[] { 20f, 60f, 130f })
            {
                float rise = -grade * kmh / 3.6f;
                Assert.That(JumpRules.RiseSpeed(JumpRules.PlainHeight(1f, 0f), G, rise, rise, 1f), Is.EqualTo((float)Math.Sqrt(2f * G * 3f)).Within(1e-3f));
                Assert.That(JumpRules.FollowedFall(rise, 1f), Is.EqualTo(0f), "it leaves level and flies out over the slope");
            }
        }

        [Test]
        public void ASteepFastHop_FallsWithTheSlope_AndStillRisesOffIt()
        {
            float rise = -0.45f * 90f / 3.6f;   // the slope falls 11 m/s under the board
            float force = JumpRules.RiseSpeed(JumpRules.HopHeight, G, rise, rise, 0f);
            Assert.That(force, Is.LessThan(0f), "downward in the world");
            Assert.That(force + JumpRules.FollowedFall(rise, 0f), Is.EqualTo((float)Math.Sqrt(2f * G * JumpRules.HopHeight)).Within(1e-3f), "but up off the snow");
        }

        [Test]
        public void AJump_AlwaysLeavesTheSnowUnderTheBoard()
        {
            // Up a mogul's face at speed: the hop still clears it
            float face = 0.5f * 80f / 3.6f, slope = -0.23f * 80f / 3.6f;
            Assert.That(JumpRules.RiseSpeed(JumpRules.HopHeight, G, slope, face, 0f), Is.EqualTo(face + JumpRules.LeastRise).Within(1e-4f));
            Assert.That(JumpRules.FollowedFall(3f, 0f), Is.EqualTo(0f), "a slope that climbs is not followed");
        }

        [Test]
        public void SlopeRise_IsTheMountains_NotOneMoguls()
        {
            Assert.That(JumpRules.SlopeRise(-5f, -5f, -5f), Is.EqualTo(-5f), "an even slope");
            Assert.That(JumpRules.SlopeRise(8f, -5f, -5f), Is.EqualTo(-5f), "up a mogul's face");
            Assert.That(JumpRules.SlopeRise(-14f, -5f, -5f), Is.EqualTo(-5f), "down the back of one");
            Assert.That(JumpRules.SlopeRise(-5f, -5f, 0f), Is.EqualTo(0f), "onto a flat: not followed under it");
            Assert.That(JumpRules.SlopeRise(-1f, -1f, -30f), Is.EqualTo(-1f), "off a cliff's edge: a hop, not a dive");
        }

        [Test]
        public void ATap_LandsOnEveryRail_OnEverySlope()
        {
            // Each scattered rail at its own length; a long rail is longer than any hop
            var rails = new List<(float Height, float Length)> { (1f, 20f) };   // a terrace's edge
            foreach (RailKind kind in Enum.GetValues(typeof(RailKind))) rails.Add((RailArt.Spec(kind).Top, RailArt.Spec(kind).Length));
            foreach (RailLineLook look in Enum.GetValues(typeof(RailLineLook))) rails.Add(((float)RailLineLooks.Height(look), GrindLineRules.LongLine));

            foreach ((float height, float length) in rails)
            foreach (float grade in Grades)
            foreach (float kmh in new[] { 30f, 40f, 60f, 90f })
            foreach (float dt in new[] { 1f / 60f, 1f / 30f })
            {
                // Tapped anywhere from the rail's end back to a third of a second before it
                for (float early = 0f; early <= 0.34f; early += 0.05f)
                {
                    float before = early * kmh / 3.6f;
                    Assert.That(LandsOn(height, length, before, grade, kmh, 0f, dt), Is.True,
                        $"a {height} m rail, grade {grade}, {kmh} km/h, tapped {before:F1} m before it, {1f / dt:F0} a second");
                }
            }
        }

        [Test]
        public void ATap_LandsOnABench()
        {
            // Low and short, so it wants the tap half a second before it
            foreach (float grade in Grades)
            foreach (float kmh in new[] { 30f, 40f, 60f })
                Assert.That(LandsOn(0.48f, 3f, 0.5f * kmh / 3.6f, grade, kmh, 0f, 1f / 60f), Is.True, $"grade {grade}, {kmh} km/h");
        }

        [Test]
        public void AHigherLedge_WantsASlightHold()
        {
            Assert.That(LandsOn(1.35f, 12f, 3f, 0.15f, 60f, 0f, 1f / 60f), Is.False, "a tap is just too low for 1.35 m");
            Assert.That(LandsOn(1.35f, 12f, 3f, 0.15f, 60f, JumpRules.Share(0.35f), 1f / 60f), Is.True, "a third of a second's hold is not");
        }

        private struct Hop
        {
            public float Apex, Seconds;
        }

        // The board's flight off an even slope, stepped as SnowboardPhysics steps it: gravity, then the move.
        // Returns its height over the snow at the top and how long until it is back on it
        private static Hop Fly(float grade, float kmh, float share, float dt)
        {
            float speed = kmh / 3.6f, rise = -grade * speed;
            float vy = JumpRules.RiseSpeed(JumpRules.PlainHeight(share, 0f), G, rise, rise, share);
            var hop = new Hop();
            float over = 0f;
            for (int i = 1; i < 600; i++)
            {
                vy -= G * dt;
                over += (vy - rise) * dt;
                hop.Apex = Math.Max(hop.Apex, over);
                hop.Seconds = i * dt;
                if (over <= 0f) break;
            }
            return hop;
        }

        // Whether a jump before metres short of a rail that follows the slope at height comes down on it
        private static bool LandsOn(float height, float length, float before, float grade, float kmh, float share, float dt)
        {
            float speed = kmh / 3.6f, rise = -grade * speed;
            float vy = JumpRules.RiseSpeed(JumpRules.PlainHeight(share, 0f), G, rise, rise, share);
            float up = 1f / (float)Math.Sqrt(1f + grade * grade);
            float along = -before, over = 0f;
            for (int i = 0; i < 600 && over >= 0f; i++)
            {
                vy -= G * dt;
                along += speed * dt;
                over += (vy - rise) * dt;

                float gap = over - height;
                if (!GrindLineRules.Open(along, length, 0f, gap, false, 0f, false, false, false)) continue;
                if (CrestPop.Touchdown(false, gap, CrestPop.TouchdownReach(Radius, Skin, up), vy - rise)) return along >= -GrindLineRules.AlongMargin;
            }
            return false;
        }
    }
}
