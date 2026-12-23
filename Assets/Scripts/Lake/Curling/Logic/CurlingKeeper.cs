using System;
using Shredsquatch.Art;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// How the Keeper of the ice plays: a stone to the middle, or, when the player's stone lies closest and near
    /// the middle, straight at that stone. Then the hand strays as far as the difficulty says.
    /// </summary>
    public static class CurlingKeeper
    {
        /// <summary>A player's stone lying closest is knocked at from this near the middle; one farther out is simply beaten.</summary>
        public const float HitWithin = 1.1f;

        /// <summary>Faster than the way there needs, so the stone struck is carried off.</summary>
        private const float HitSpeed = 6.1f;

        public static CurlingThrow Plan(CurlingSim sim, CurlingLevel level, ref ArtRandom random)
        {
            int curl = random.Next() < 0.5f ? -1 : 1;
            float x = 0f, z = CurlingRink.TeeZ;
            float speed = CurlingSim.SpeedFor(CurlingRink.TeeDistance);

            int closest = CurlingScore.Of(sim).Closest;
            if (closest >= 0 && sim.Stones[closest].Side == CurlingSide.Player && sim.Stones[closest].FromTee < HitWithin)
            {
                x = sim.Stones[closest].X;
                z = sim.Stones[closest].Z;
                speed = HitSpeed;
            }

            float aim = CurlingSim.AimAt(x, z, speed, curl) + level.KeeperAim * Stray(ref random);
            speed *= 1f + level.KeeperSpeed * Stray(ref random);
            return new CurlingThrow(aim, speed, curl);
        }

        /// <summary>About a normal spread of 1, never past 2.4: nobody throws at the shacks.</summary>
        private static float Stray(ref ArtRandom random)
        {
            float sum = 0f;
            for (int i = 0; i < 6; i++) sum += random.Next();
            return Math.Clamp((sum - 3f) * 1.4142f, -2.4f, 2.4f);
        }
    }
}
