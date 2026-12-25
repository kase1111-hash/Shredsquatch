using System;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where and when riders join the slope: from 300 m down, out of sight ahead or close behind,
    /// at speeds around the player's, and never on or near the glacier.
    /// </summary>
    [TestFixture]
    public class NpcSpawnRulesTests
    {
        private const float GlacierLimit = (float)(GlacierLayout.StartZ - 200.0);

        [Test]
        public void NoRider_IsEverPlacedPastTheGlacierLimit()
        {
            Assert.AreEqual(GlacierLimit, NpcSpawnRules.LimitZ, 1e-3f);
            Assert.Less(NpcSpawnRules.StopZ, NpcSpawnRules.LimitZ, "riders pull up short of the limit");

            int valid = 0;
            for (float playerZ = -500f; playerZ <= 12000f; playerZ += 7f)
            {
                foreach (bool behind in new[] { false, true })
                {
                    for (int r = 0; r <= 20; r++)
                    {
                        // The whole ahead window, and the fog windows the director may narrow it to
                        foreach (float hiddenBeyond in new[] { 0f, 105f, 158f, 198f, 400f })
                        {
                            float z = NpcSpawnRules.SpawnZ(playerZ, behind, hiddenBeyond, NpcSpawnRules.AheadMax, r / 20.0);
                            if (!NpcSpawnRules.IsValidSpawnZ(z, behind)) continue;

                            valid++;
                            Assert.LessOrEqual(z, GlacierLimit, $"player {playerZ} behind {behind}");
                            Assert.GreaterOrEqual(z, NpcSpawnRules.StartZ);
                            if (!behind)
                            {
                                Assert.LessOrEqual(z, NpcSpawnRules.StopZ - NpcSpawnRules.AheadRoom,
                                    "a rider ahead has room to ride before it pulls up");
                            }
                        }
                    }
                }
            }
            Assert.Greater(valid, 1000);

            foreach (bool behind in new[] { false, true })
            {
                Assert.IsFalse(NpcSpawnRules.IsValidSpawnZ(GlacierLimit + 0.5f, behind));
                Assert.IsFalse(NpcSpawnRules.IsValidSpawnZ((float)GlacierLayout.StartZ, behind));
                Assert.IsFalse(NpcSpawnRules.IsValidSpawnZ(float.NaN, behind));
                Assert.IsFalse(NpcSpawnRules.IsValidSpawnZ(float.PositiveInfinity, behind));
                Assert.IsFalse(NpcSpawnRules.IsValidSpawnZ(NpcSpawnRules.StartZ - 1f, behind));
                Assert.IsTrue(NpcSpawnRules.IsValidSpawnZ(2000f, behind));
            }
        }

        [Test]
        public void TheSlopeFills_From300m_AndEmptiesBeforeTheGlacier()
        {
            Assert.AreEqual(300f, NpcSpawnRules.StartZ);
            Assert.AreEqual(0, NpcSpawnRules.DesiredCount(0f));
            Assert.AreEqual(0, NpcSpawnRules.DesiredCount(299f));
            Assert.Greater(NpcSpawnRules.DesiredCount(300f), 0);
            Assert.AreEqual(0, NpcSpawnRules.DesiredCount(NpcSpawnRules.StopZ));
            Assert.AreEqual(0, NpcSpawnRules.DesiredCount(GlacierLimit));
            Assert.AreEqual(0, NpcSpawnRules.DesiredCount((float)GlacierLayout.StartZ + 500f));

            int previous = 0;
            for (float z = NpcSpawnRules.StartZ; z < NpcSpawnRules.StopZ - 40f; z += 10f)
            {
                int count = NpcSpawnRules.DesiredCount(z);
                Assert.GreaterOrEqual(count, previous, "the slope gets busier further down");
                Assert.LessOrEqual(count, NpcSpawnRules.MaxActive);
                previous = count;
            }
            Assert.AreEqual(7, NpcSpawnRules.MaxActive);
            Assert.AreEqual(NpcSpawnRules.MaxActive, previous);
            Assert.AreEqual(3, NpcSpawnRules.DesiredCount(300f));
            Assert.AreEqual(5, NpcSpawnRules.DesiredCount(1500f));

            // The mountain's own count stops at the glacier; the high country's zones have theirs (NpcZones)
            for (float z = NpcSpawnRules.StopZ - 39f; z <= 40000f; z += 50f)
            {
                Assert.AreEqual(0, NpcSpawnRules.DesiredCount(z), "at " + z);
            }
        }

        [Test]
        public void Riders_ComeFromAhead_80To300m_OrFromCloseBehind()
        {
            for (int r = 0; r <= 100; r++)
            {
                double roll = r / 100.0;
                float ahead = NpcSpawnRules.SpawnZ(1000f, false, NpcSpawnRules.AheadMin, NpcSpawnRules.AheadMax, roll) - 1000f;
                Assert.That(ahead, Is.InRange(80f, 300f));

                float behind = 1000f - NpcSpawnRules.SpawnZ(1000f, true, NpcSpawnRules.AheadMin, NpcSpawnRules.AheadMax, roll);
                Assert.That(behind, Is.InRange(NpcSpawnRules.BehindMin, NpcSpawnRules.BehindMax));
                Assert.Greater(behind, 30f, "out of the camera's view behind the rider");

                // A narrowed or nonsense window still lands within 80-300 m
                float fogged = NpcSpawnRules.SpawnZ(1000f, false, 150f, 200f, roll) - 1000f;
                Assert.That(fogged, Is.InRange(150f, 200f));
                float odd = NpcSpawnRules.SpawnZ(1000f, false, 360f, 90f, roll) - 1000f;
                Assert.That(odd, Is.InRange(80f, 300f));
                float wild = NpcSpawnRules.SpawnZ(1000f, false, -50f, 900f, roll) - 1000f;
                Assert.That(wild, Is.InRange(80f, 300f));
            }

            float atZero = NpcSpawnRules.SpawnZ(1000f, false, 80f, 200f, double.NaN) - 1000f;
            Assert.AreEqual(80f, atZero, 1e-3f);
            float atOne = NpcSpawnRules.SpawnZ(1000f, false, 80f, 200f, 7.0) - 1000f;
            Assert.AreEqual(200f, atOne, 1e-2f);
        }

        [Test]
        public void TheFog_HidesANewRider_WhereLittleOfItShows()
        {
            Assert.AreEqual(float.MaxValue, NpcSpawnRules.FogHiddenDistance(0f), "no fog hides nothing");
            Assert.AreEqual(float.MaxValue, NpcSpawnRules.FogHiddenDistance(-1f));

            // The game's fog: exponential squared, half the colour gone at the visibility distance
            double halfFog = Math.Sqrt(Math.Log(2.0));
            foreach (float visibility in new[] { 80f, 120f, 150f, 200f })
            {
                float density = (float)(halfFog / visibility);
                float hidden = NpcSpawnRules.FogHiddenDistance(density);
                double transmittance = Math.Exp(-Math.Pow(hidden * density, 2.0));
                Assert.AreEqual(NpcSpawnRules.HiddenTransmittance, transmittance, 1e-3, $"visibility {visibility}");
                Assert.Greater(hidden, visibility, "further out than where the fog is half thick");
            }

            Assert.IsTrue(NpcSpawnRules.FoggedAheadWindow(105f, out float min, out float max));
            Assert.AreEqual(105f, min);
            Assert.AreEqual(NpcSpawnRules.AheadMax, max);

            Assert.IsTrue(NpcSpawnRules.FoggedAheadWindow(30f, out min, out max));
            Assert.AreEqual(NpcSpawnRules.AheadMin, min, "never nearer than 80 m");

            Assert.IsFalse(NpcSpawnRules.FoggedAheadWindow(360f, out _, out _), "clear day: the fog hides nothing in range");
        }

        [Test]
        public void Riders_RideAroundThePlayersSpeed_OvertakersFaster()
        {
            for (int r = 0; r <= 100; r++)
            {
                double roll = r / 100.0;
                Assert.That(NpcSpawnRules.SpeedFactor(false, roll), Is.InRange(0.8f, 0.95f));
                Assert.That(NpcSpawnRules.SpeedFactor(true, roll), Is.InRange(1.15f, 1.3f));
                Assert.That(NpcSpawnRules.CruiseFactor(roll), Is.InRange(0.92f, 1.04f));

                for (int i = 0; i < NpcArchetypes.Count; i++)
                {
                    float pace = NpcArchetypes.Get((NpcArchetype)i).Pace;
                    float ahead = NpcSpawnRules.RideFactor(NpcSpawnRules.SpeedFactor(false, roll), pace, false);
                    float cruise = NpcSpawnRules.RideFactor(NpcSpawnRules.CruiseFactor(roll), pace, false);
                    float overtaker = NpcSpawnRules.RideFactor(NpcSpawnRules.SpeedFactor(true, roll), pace, true);
                    Assert.That(ahead, Is.InRange(0.8f, 1.1f));
                    Assert.That(cruise, Is.InRange(0.8f, 1.1f));
                    Assert.GreaterOrEqual(overtaker, NpcSpawnRules.OvertakeFactor);
                    Assert.Greater(overtaker, 1.1f, "an overtaker comes past the player");
                    Assert.Less(ahead, 1.02f, "a rider ahead lets the player catch up");
                }
            }

            // Out-of-range rolls stay in range
            Assert.AreEqual(0.8f, NpcSpawnRules.SpeedFactor(false, double.NaN), 1e-4f);
            Assert.AreEqual(1.3f, NpcSpawnRules.SpeedFactor(true, 4.0), 1e-4f);
        }

        [Test]
        public void NewRiders_SpreadOverTheSnow_OvertakersPassClose()
        {
            bool left = false;
            bool right = false;
            for (int r = 0; r <= 100; r++)
            {
                double roll = r / 100.0;
                float behind = NpcSpawnRules.LateralOffset(true, roll);
                float ahead = NpcSpawnRules.LateralOffset(false, roll);
                Assert.That(Math.Abs(behind), Is.InRange(3f, 14f));
                Assert.That(Math.Abs(ahead), Is.InRange(6f, 40f));
                left |= ahead < 0f;
                right |= ahead > 0f;
            }
            Assert.IsTrue(left && right, "both sides of the player");
        }

        [Test]
        public void Riders_Leave_WhenFarAway_OrLeftBehind()
        {
            Assert.IsTrue(NpcSpawnRules.ShouldDespawn(NpcSpawnRules.DespawnDistance + 1f, 300f, 0f), "too far away");
            Assert.IsFalse(NpcSpawnRules.ShouldDespawn(NpcSpawnRules.DespawnDistance - 1f, 300f, -5f), "far ahead but in range");
            Assert.IsFalse(NpcSpawnRules.ShouldDespawn(20f, -20f, 0f));

            Assert.IsTrue(NpcSpawnRules.ShouldDespawn(140f, -140f, 0f), "left behind and not catching up");
            Assert.IsFalse(NpcSpawnRules.ShouldDespawn(140f, -140f, 4f), "an overtaker still coming");
            Assert.IsTrue(NpcSpawnRules.ShouldDespawn(210f, -210f, 4f), "too far behind to ever catch up");
            Assert.Greater(NpcSpawnRules.FarBehind, NpcSpawnRules.BehindMax, "a new overtaker is not dropped at once");
        }

        [Test]
        public void TheBodies_AreBuiltAhead_OnlyWhileNoRiderCanJoin()
        {
            Assert.IsTrue(NpcSpawnRules.CanWarmUp(false, 1500f), "at the title, paused or on the results");
            Assert.IsTrue(NpcSpawnRules.CanWarmUp(true, 0f), "the start of a run");
            Assert.IsTrue(NpcSpawnRules.CanWarmUp(true, NpcSpawnRules.StartZ - 1f));
            Assert.IsFalse(NpcSpawnRules.CanWarmUp(true, NpcSpawnRules.StartZ), "riders start joining");
            Assert.IsFalse(NpcSpawnRules.CanWarmUp(true, 2000f));

            // Never while a rider might be placed, in the high country either: building one would hitch the
            // frame it joins in
            for (float z = -100f; z <= CourseMap.HighCountryZ + 2 * CourseMap.CycleLength; z += 25f)
            {
                if (NpcSpawnRules.CanWarmUp(true, z)) Assert.AreEqual(0, NpcSpawnRules.DesiredOnCourse(z), $"z {z}");
            }
        }

        [Test]
        public void APhone_HasFewerRiders_ButNeverNone()
        {
            Assert.AreEqual(5, NpcSpawnRules.MaxActiveLight);
            bool fewer = false;
            for (double z = -100; z <= CourseMap.HighCountryZ + 2 * CourseMap.CycleLength; z += 20)
            {
                int full = NpcSpawnRules.DesiredOnCourse(z);
                int light = NpcSpawnRules.DesiredOnCourse(z, NpcSpawnRules.MaxActiveLight);
                Assert.LessOrEqual(full, NpcSpawnRules.MaxActive, "at " + z);
                Assert.LessOrEqual(light, Math.Min(full, NpcSpawnRules.MaxActiveLight), "at " + z);
                Assert.AreEqual(full > 0, light > 0, "at " + z);
                fewer |= light < full;
            }
            Assert.IsTrue(fewer);
        }

        [Test]
        public void TheMogulAndThePatrol_HavePlacesNoCrowdCanTake()
        {
            // The slope rolls for places 0 .. MaxActive - 1 only
            Assert.AreEqual(NpcSpawnRules.MaxActive, NpcSpawnRules.MogulSlot);
            Assert.AreEqual(1, NpcSpawnRules.MogulSlots);
            Assert.AreEqual(NpcSpawnRules.MogulSlot + 1, NpcSpawnRules.FirstPatrolSlot);
            Assert.AreEqual(NpcSpawnRules.Slots, NpcSpawnRules.FirstPatrolSlot + NpcSpawnRules.PatrolSlots);
            // One riding and one at a post at the same time, on a phone too
            Assert.That(NpcSpawnRules.PatrolSlotsLight, Is.InRange(2, NpcSpawnRules.PatrolSlots));
        }

        [Test]
        public void InTheHighCountry_RidersArePlacedOnlyInTheZones_WithRoomToRide()
        {
            int zones = 0;
            for (int cycle = 0; cycle < 3; cycle++)
            {
                foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
                {
                    if (section == CourseSection.Mountain) continue;
                    double start = CourseMap.SectionStart(section, cycle), end = CourseMap.SectionEnd(section, cycle);
                    bool rides = NpcZones.Count(section) > 0;
                    if (rides) zones++;
                    for (double z = start; z < end; z += 5)
                    {
                        bool ahead = NpcSpawnRules.TryPlace(z, false, out float stopZ, out float topSpeed);
                        bool behind = NpcSpawnRules.TryPlace(z, true, out _, out _);
                        string what = section + " " + cycle + " at " + (z - start);
                        if (!rides) Assert.IsFalse(ahead || behind, what);
                        if (behind) Assert.AreEqual(CourseSection.Moguls, section, what + ": only there is room to pass");
                        if (!ahead) continue;

                        Assert.Greater(z, start, what);
                        Assert.LessOrEqual(stopZ, end - NpcZones.StopShort + 0.5, what + ": pulls up in its own section");
                        Assert.GreaterOrEqual(stopZ - z, NpcSpawnRules.AheadRoom - 0.5, what);
                        Assert.That(topSpeed, Is.InRange(NpcSteering.MinSpeed, NpcSteering.MaxSpeed), what);
                    }
                    if (rides) Assert.IsTrue(NpcSpawnRules.TryPlace((start + end) / 2, false, out _, out _), section + ": there is a place");
                }
            }
            Assert.AreEqual(21, zones, "seven sections of the high country, three times over");

            // Above it, as before
            Assert.IsTrue(NpcSpawnRules.TryPlace(2000, false, out float stop, out float top));
            Assert.AreEqual(NpcSpawnRules.StopZ, stop);
            Assert.AreEqual(NpcSteering.MaxSpeed, top);
            Assert.IsFalse(NpcSpawnRules.TryPlace(NpcSpawnRules.StopZ - 10, false, out _, out _));
        }

        [Test]
        public void RidersFarAhead_WaitForThePlayer()
        {
            Assert.AreEqual(1f, NpcSpawnRules.WaitFactor(-50f));
            Assert.AreEqual(1f, NpcSpawnRules.WaitFactor(NpcSpawnRules.WaitFrom));
            Assert.AreEqual(1f - NpcSpawnRules.WaitMost, NpcSpawnRules.WaitFactor(NpcSpawnRules.WaitFull), 1e-4f);
            Assert.AreEqual(1f - NpcSpawnRules.WaitMost, NpcSpawnRules.WaitFactor(5000f), 1e-4f);
            Assert.AreEqual(1f, NpcSpawnRules.WaitFactor(float.NaN));
            for (float a = 0f; a < 300f; a += 5f)
            {
                Assert.LessOrEqual(NpcSpawnRules.WaitFactor(a + 5f), NpcSpawnRules.WaitFactor(a), "slower the further ahead");
            }
        }
    }
}
