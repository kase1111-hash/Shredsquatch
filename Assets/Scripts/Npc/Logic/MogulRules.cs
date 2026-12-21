using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The business mogul: once in each mogul section a businessman on gold skis rides the bumps
    /// ahead of the player. His rules, with no engine: when and where he is placed, how fast he
    /// rides, when the player has bumped him, and how he tumbles once mugged. NpcDirector and
    /// NpcRider apply them.
    /// </summary>
    public static class MogulRules
    {
        /// <summary>
        /// His hash salt (TerrainFeatures.U01): which side he starts on, how far out, his weave
        /// and his mugged line, all from the seed and the section's cycle. D's salts are 89 and 170-173.
        /// </summary>
        public const int Salt = 89;

        // When and where he is placed

        /// <summary>He is placed while the player is no more than this far past a mogul section's start, metres.</summary>
        public const float EntryWindow = 400f;

        /// <summary>He starts this far beyond where the fog hides a rider...</summary>
        public const float HiddenMargin = 15f;

        /// <summary>...kept between these distances ahead of the player, metres.</summary>
        public const float AheadMin = 90f;
        public const float AheadMax = 300f;

        /// <summary>He starts at least this far before the section's end, so there is a field to catch him on.</summary>
        public const float EndRoom = 450f;

        /// <summary>He pulls up this far before the section's end.</summary>
        public const float StopShort = 12f;

        /// <summary>He starts this far to one side of the player's line, metres: near enough to ride at.</summary>
        public const float LateralMin = 3f;
        public const float LateralMax = 9f;

        /// <summary>Where he would pop into view, he waits up to this long for a hidden moment, then comes anyway.</summary>
        public const float VisibleGrace = 3f;

        // How he rides

        /// <summary>His top speed, m/s (72 km/h): well under a tucked rider, and under the 24 m/s at which riders tuck.</summary>
        public const float TopSpeed = 20f;

        /// <summary>His speed against the player's: NearFactor within NearGap metres ahead, easing to FarFactor at FarGap and beyond.</summary>
        public const float NearFactor = 0.8f;
        public const float FarFactor = 0.55f;
        public const float NearGap = 30f;
        public const float FarGap = 180f;

        // The bump

        /// <summary>The player bumps him from this close across the snow (planar), metres...</summary>
        public const float BumpRadius = 3f;

        /// <summary>...and no more than this far above or below him.</summary>
        public const float BumpHeight = 2.5f;

        /// <summary>A player who moved further than this in a frame was put there (a teleport), not riding past.</summary>
        public const float TeleportStep = 50f;

        // The mug

        /// <summary>Points for mugging him: between the Sasquatch stun (500) and the bear tag (2000).</summary>
        public const int MugPoints = 1000;

        /// <summary>Mugged, he curls up over CurlSeconds while he somersaults once over TumbleSeconds...</summary>
        public const float CurlSeconds = 0.25f;
        public const float TumbleSeconds = 0.8f;

        /// <summary>...slowing by this rate per second (about 6 m of slide from 19 m/s), then sits in the snow.</summary>
        public const float TumbleStopRate = 3f;

        /// <summary>The somersault turns him about this point (rig space, metres) and lifts him this high at its middle.</summary>
        public const float PivotHeight = 0.7f;
        public const float PivotForward = 0.2f;
        public const float TumbleHop = 0.55f;

        /// <summary>Sat in the snow, he shakes his fist at the player this long.</summary>
        public const float FistSeconds = 3f;

        /// <summary>
        /// Is it time to place him? The player is in the entry window of a mogul section running
        /// from start to end (cycle: its number, from 0), and no earlier placing this run was in
        /// this section or a later one (lastCycle: the last that had him, -1 for none).
        /// </summary>
        public static bool Due(float playerZ, float start, float end, int cycle, int lastCycle)
        {
            if (float.IsNaN(playerZ) || cycle <= lastCycle || end <= start) return false;
            if (playerZ < start || playerZ > start + EntryWindow) return false;
            return playerZ + AheadMin <= end - EndRoom;
        }

        /// <summary>How far ahead of the player he starts: just past where the fog hides him (fogHidden, metres), within AheadMin..AheadMax.</summary>
        public static float SpawnAhead(float fogHidden)
        {
            if (float.IsNaN(fogHidden)) return AheadMax;
            return Clamp(fogHidden + HiddenMargin, AheadMin, AheadMax);
        }

        /// <summary>
        /// The mogul section at z, if z is in one: where it starts and ends, and which one it is
        /// (cycle, from 0). The one place the business mogul reads the course map.
        /// </summary>
        public static bool TryGetSection(float z, out float start, out float end, out int cycle)
        {
            start = end = 0f;
            cycle = -1;
            if (float.IsNaN(z) || CourseMap.SectionAt(z) != CourseSection.Moguls) return false;
            cycle = CourseMap.CycleOf(z);
            start = (float)CourseMap.SectionStart(CourseSection.Moguls, cycle);
            end = (float)CourseMap.SectionEnd(CourseSection.Moguls, cycle);
            return true;
        }

        /// <summary>Where he pulls up: StopShort before the section's end.</summary>
        public static float StopZ(float sectionEnd)
        {
            return sectionEnd - StopShort;
        }

        /// <summary>
        /// His target speed, m/s, for the player's speed (m/s) and how far ahead of the player he
        /// is (gap, metres): NearFactor to FarFactor of the player's, so anyone riding faster than
        /// MinSpeed / NearFactor (11.25 m/s, 40 km/h) closes on him, tucked or not; never under
        /// NpcSteering.MinSpeed or over TopSpeed. A slower player finds him at his stop line.
        /// </summary>
        public static float TargetSpeed(float playerSpeed, float gap)
        {
            float far = Clamp01((gap - NearGap) / (FarGap - NearGap));
            float factor = NearFactor + (FarFactor - NearFactor) * far;
            return Clamp(Math.Max(0f, playerSpeed) * factor, NpcSteering.MinSpeed, TopSpeed);
        }

        /// <summary>
        /// Should he leave the slope? Only once the player has left him behind, as any rider
        /// does (NpcSpawnRules.FarBehind and not catching up, or LostBehind): never for being far
        /// ahead, where he rides on to his stop line and waits (aheadOfPlayer: his z less the
        /// player's, metres; closingSpeed: how fast the gap between them shrinks, m/s, as NpcRider
        /// measures it: positive while he is behind and catching the player up).
        /// </summary>
        public static bool ShouldLeave(float aheadOfPlayer, float closingSpeed)
        {
            if (float.IsNaN(aheadOfPlayer)) return true;
            if (aheadOfPlayer < -NpcSpawnRules.LostBehind) return true;
            return aheadOfPlayer < -NpcSpawnRules.FarBehind && !(closingSpeed > 0.5f);
        }

        /// <summary>A player planar metres from him and rise metres above him has bumped him.</summary>
        public static bool InBumpReach(float planar, float rise)
        {
            return planar <= BumpRadius && Math.Abs(rise) <= BumpHeight;
        }

        /// <summary>
        /// Did the player bump him this frame? (ax, ay, az) is where the player was against him
        /// last frame and (bx, by, bz) where the player is now (x and z across the snow, y up):
        /// the nearest the player came across the snow between the two, at the height there. A
        /// step longer than TeleportStep counts only where it ends.
        /// </summary>
        public static bool Bumped(float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = bx - ax;
            float dz = bz - az;
            float step2 = dx * dx + dz * dz;
            float t = 1f;
            if (step2 > 1e-8f && step2 <= TeleportStep * TeleportStep)
            {
                t = Clamp01(-(ax * dx + az * dz) / step2);
            }

            float x = ax + dx * t;
            float z = az + dz * t;
            float y = ay + (by - ay) * t;
            return InBumpReach(MathF.Sqrt(x * x + z * z), y);
        }

        /// <summary>How far he has curled up into a sitting ball, 0..1, t seconds after the mug.</summary>
        public static float Curl(float t)
        {
            return SmoothStep(t / CurlSeconds);
        }

        /// <summary>His somersault, degrees forward (0 to 360), t seconds after the mug.</summary>
        public static float TumbleAngle(float t)
        {
            return 360f * SmoothStep(t / TumbleSeconds);
        }

        /// <summary>How high the somersault carries him off the snow, metres, t seconds after the mug.</summary>
        public static float TumbleLift(float t)
        {
            if (!(t > 0f) || t >= TumbleSeconds) return 0f;
            return TumbleHop * MathF.Sin(MathF.PI * t / TumbleSeconds);
        }

        /// <summary>His speed after dt more seconds, t seconds after the mug: it bleeds away in the tumble, then he stops.</summary>
        public static float TumbleSpeed(float speed, float t, float dt)
        {
            if (!(dt > 0f)) return Math.Max(0f, speed);
            if (t < TumbleSeconds) return Math.Max(0f, speed) * MathF.Exp(-TumbleStopRate * dt);
            return NpcSteering.MoveTowards(Math.Max(0f, speed), 0f, NpcSteering.Brake * dt);
        }

        private static float SmoothStep(float u)
        {
            u = Clamp01(u);
            return u * u * (3f - 2f * u);
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
