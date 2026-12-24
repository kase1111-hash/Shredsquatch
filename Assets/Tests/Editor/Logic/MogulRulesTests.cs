using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The business mogul's rules: placed once in each mogul section, out of sight ahead of the
    /// player, riding slower than the player so anyone can catch him, bumped within 3 m, and
    /// tumbling into the snow when mugged.
    /// </summary>
    [TestFixture]
    public class MogulRulesTests
    {
        private const float Start = (float)(CourseMap.HighCountryZ + CourseMap.MogulsOffset);
        private const float End = Start + (float)CourseMap.MogulsLength;
        private const float Lap = (float)CourseMap.CycleLength;

        [Test]
        public void EveryMogulSection_OfTheCourse_IsFound_WithItsCycle()
        {
            // Walk the course: each mogul section is found once, in order, a cycle apart
            int found = 0;
            float lastStart = float.NaN;
            for (float z = 0f; z < CourseMap.CycleStart(5); z += 10f)
            {
                if (!MogulRules.TryGetSection(z, out float start, out float end, out int cycle)) continue;
                Assert.That(z, Is.InRange(start, end), "z is inside its section");
                Assert.Greater(end - start, MogulRules.EntryWindow + MogulRules.AheadMax + MogulRules.EndRoom - 1f,
                    "room for the entry window, the start ahead and a field to catch him on");
                if (start != lastStart)
                {
                    Assert.AreEqual(found, cycle, "cycles count from 0");
                    found++;
                    lastStart = start;
                }
            }
            Assert.GreaterOrEqual(found, 5, "a mogul section in every cycle of the high country");
            Assert.IsFalse(MogulRules.TryGetSection(5000f, out _, out _, out _), "none below the glacier");
            Assert.IsFalse(MogulRules.TryGetSection(float.NaN, out _, out _, out _));
        }

        [Test]
        public void HeIsPlaced_OncePerSection_InItsEntryWindow()
        {
            Assert.IsFalse(MogulRules.Due(Start - 1f, Start, End, 0, -1), "not before the section");
            Assert.IsTrue(MogulRules.Due(Start, Start, End, 0, -1), "as the player enters it");
            Assert.IsTrue(MogulRules.Due(Start + MogulRules.EntryWindow, Start, End, 0, -1), "to the end of the window");
            Assert.IsFalse(MogulRules.Due(Start + MogulRules.EntryWindow + 1f, Start, End, 0, -1), "not after it");

            Assert.IsFalse(MogulRules.Due(Start + 10f, Start, End, 0, 0), "this section has had him");
            Assert.IsFalse(MogulRules.Due(Start + 10f, Start, End, 0, 3), "a teleport back does not bring him again");
            Assert.IsTrue(MogulRules.Due(Start + Lap + 10f, Start + Lap, End + Lap, 1, 0), "the next section does");
            Assert.IsFalse(MogulRules.Due(float.NaN, Start, End, 0, -1));
        }

        [Test]
        public void HeStarts_JustBeyondTheFog_WithAFieldLeftToCatchHimOn()
        {
            foreach (float visibility in new[] { SkyModel.DawnVisibility, SkyModel.MiddayVisibility, SkyModel.DuskVisibility,
                SkyModel.NightVisibility, SkyModel.NightVisibilityNoLamp, SkyModel.StormVisibility })
            {
                float hidden = NpcSpawnRules.FogHiddenDistance(SkyModel.FogDensity(visibility));
                float ahead = MogulRules.SpawnAhead(hidden);
                Assert.That(ahead, Is.InRange(MogulRules.AheadMin, MogulRules.AheadMax), "visibility " + visibility);
                if (hidden + MogulRules.HiddenMargin <= MogulRules.AheadMax)
                {
                    Assert.GreaterOrEqual(ahead, hidden + MogulRules.HiddenMargin - 0.01f, "hidden in the fog at " + visibility);
                }

                // From anywhere in the window he starts with most of the field still ahead
                for (float z = Start; z <= Start + MogulRules.EntryWindow; z += 50f)
                {
                    Assert.LessOrEqual(z + ahead, End - MogulRules.EndRoom, "at " + z);
                }
            }

            Assert.AreEqual(MogulRules.AheadMax, MogulRules.SpawnAhead(float.MaxValue), "no fog: as far as he may");
            Assert.AreEqual(MogulRules.AheadMax, MogulRules.SpawnAhead(float.NaN));
            Assert.AreEqual(End - MogulRules.StopShort, MogulRules.StopZ(End));
        }

        [Test]
        public void HeRides_SlowerThanThePlayer_AndNeverFastEnoughToTuck()
        {
            foreach (float player in new[] { 12.5f, 17.8f, 26.3f, 33.3f, 47.2f })
            {
                float last = float.MaxValue;
                for (float gap = -20f; gap <= 400f; gap += 10f)
                {
                    float speed = MogulRules.TargetSpeed(player, gap);
                    Assert.LessOrEqual(speed, MogulRules.TopSpeed);
                    Assert.GreaterOrEqual(speed, NpcSteering.MinSpeed);
                    if (player * MogulRules.NearFactor > NpcSteering.MinSpeed)
                    {
                        Assert.Less(speed, player, $"slower than the player at {player} m/s, gap {gap}");
                    }
                    Assert.LessOrEqual(speed, last + 1e-4f, "never faster further ahead");
                    last = speed;
                }
            }

            // Riders tuck from NpcPose.TuckFrom: he rides upright
            Assert.Less(MogulRules.TopSpeed, NpcPose.TuckFrom);
            Assert.Less(MogulRules.TopSpeed, 33.3f * 0.7f, "well under a tucked rider (120 km/h)");
            Assert.AreEqual(NpcSteering.MinSpeed, MogulRules.TargetSpeed(0f, 50f), "he rides on when the player stops");
            Assert.AreEqual(NpcSteering.MinSpeed, MogulRules.TargetSpeed(-5f, 50f));
        }

        [Test]
        public void HeWaitsAhead_AndLeavesOnlyOnceLeftBehind()
        {
            // However far ahead (the player down in the snow while he rides on), he stays for them
            foreach (float ahead in new[] { 0f, 120f, 350f, 1000f })
            {
                Assert.IsFalse(MogulRules.ShouldLeave(ahead, -9f), $"{ahead} m ahead");
                Assert.IsTrue(NpcSpawnRules.ShouldDespawn(ahead + 10f, ahead, -9f) || ahead < NpcSpawnRules.DespawnDistance,
                    "where a roaming rider would have gone");
            }

            // Passed, or sat in the snow, he goes as any rider goes
            Assert.IsFalse(MogulRules.ShouldLeave(-NpcSpawnRules.FarBehind + 1f, -20f));
            Assert.IsTrue(MogulRules.ShouldLeave(-NpcSpawnRules.FarBehind - 1f, -20f), "left behind");
            Assert.IsFalse(MogulRules.ShouldLeave(-NpcSpawnRules.FarBehind - 1f, 3f), "unless the player is coming back to him");
            Assert.IsTrue(MogulRules.ShouldLeave(-NpcSpawnRules.LostBehind - 1f, 3f), "lost behind");
            Assert.IsTrue(MogulRules.ShouldLeave(float.NaN, 0f));
        }

        [Test]
        public void ABump_IsWithinThreeMetresAcross_AndTwoAndAHalfUpOrDown()
        {
            Assert.AreEqual(3f, MogulRules.BumpRadius);
            Assert.AreEqual(2.5f, MogulRules.BumpHeight);
            Assert.IsTrue(MogulRules.InBumpReach(0f, 0f));
            Assert.IsTrue(MogulRules.InBumpReach(MogulRules.BumpRadius, MogulRules.BumpHeight));
            Assert.IsTrue(MogulRules.InBumpReach(2f, -2f), "on the face below him");
            Assert.IsFalse(MogulRules.InBumpReach(MogulRules.BumpRadius + 0.01f, 0f), "too far across");
            Assert.IsFalse(MogulRules.InBumpReach(1f, MogulRules.BumpHeight + 0.01f), "jumped over him");
            Assert.IsFalse(MogulRules.InBumpReach(1f, -3f));
        }

        [Test]
        public void ABump_SeesAPassBetweenFrames_ButNotATeleport()
        {
            // A pass 2.9 m to his side, 2.8 m a frame (a 10 fps frame at 28 m/s closing): seen
            // wherever in the frame it falls; the same pass 3.2 m off never is
            for (int k = 0; k < 50; k++)
            {
                float from = -0.2f - 2.8f * k / 50f;
                Assert.IsTrue(MogulRules.Bumped(2.9f, 0f, from, 2.9f, 0f, from + 2.8f), "phase " + k);
                Assert.IsFalse(MogulRules.Bumped(3.2f, 0f, from, 3.2f, 0f, from + 2.8f), "phase " + k);
            }

            // Riding past him high in the air is no bump
            Assert.IsFalse(MogulRules.Bumped(0.5f, 3f, -2f, 0.5f, 3f, 2f));

            // Put there from far away: only where the step ends counts
            Assert.IsFalse(MogulRules.Bumped(0f, 0f, -80f, 0f, 0f, 20f), "a teleport through him");
            Assert.IsTrue(MogulRules.Bumped(0f, 0f, -80f, 0f, 0f, 1f), "a teleport onto him");

            // Standing still beside him
            Assert.IsTrue(MogulRules.Bumped(1f, 0f, 1f, 1f, 0f, 1f));
        }

        [Test]
        public void Mugged_HeCurlsSomersaultsOnceAndSitsWithinASecond()
        {
            Assert.AreEqual(0f, MogulRules.TumbleAngle(0f));
            Assert.AreEqual(360f, MogulRules.TumbleAngle(MogulRules.TumbleSeconds), 1e-3f);
            Assert.AreEqual(360f, MogulRules.TumbleAngle(5f), 1e-3f);
            Assert.AreEqual(0f, MogulRules.TumbleLift(0f));
            Assert.AreEqual(0f, MogulRules.TumbleLift(MogulRules.TumbleSeconds));
            Assert.AreEqual(MogulRules.TumbleHop, MogulRules.TumbleLift(MogulRules.TumbleSeconds / 2f), 1e-4f);
            Assert.AreEqual(0f, MogulRules.Curl(0f));
            Assert.AreEqual(1f, MogulRules.Curl(MogulRules.CurlSeconds), 1e-5f);

            float angle = 0f;
            for (float t = 0f; t <= MogulRules.TumbleSeconds; t += 0.01f)
            {
                float next = MogulRules.TumbleAngle(t);
                Assert.GreaterOrEqual(next, angle - 1e-4f, "forward all the way");
                angle = next;
            }

            // From his top speed he slides a few metres and stops in about a second
            float speed = MogulRules.TopSpeed, slid = 0f, time = 0f;
            const float dt = 1f / 60f;
            while (speed > 0f && time < 5f)
            {
                slid += speed * dt;
                speed = MogulRules.TumbleSpeed(speed, time, dt);
                time += dt;
            }
            Assert.That(slid, Is.InRange(4f, 8f), "slides " + slid);
            Assert.Less(time, 1.5f, "sits within " + time);
            Assert.AreEqual(5f, MogulRules.TumbleSpeed(5f, 0.1f, 0f), "no time, no change");
        }

        [Test]
        public void ThePoints_SitBetweenTheStunAndTheBear()
        {
            Assert.Greater(MogulRules.MugPoints, Shredsquatch.Core.Constants.Targets.SasquatchStun);
            Assert.Less(MogulRules.MugPoints, Shredsquatch.Core.Constants.Targets.BearTag);
        }

        [Test]
        public void HisSalts_AreUnique_AndInsideTheBlockForHim()
        {
            // The batch's salt registry gives the business mogul 89 and 170-173
            int[] salts = { MogulRules.Salt };
            var seen = new HashSet<int>();
            foreach (int salt in salts)
            {
                Assert.IsTrue(salt == 89 || (salt >= 170 && salt <= 173), "salt " + salt + " is outside the block");
                Assert.IsTrue(seen.Add(salt), "salt " + salt + " is used twice");
            }
        }
    }
}
