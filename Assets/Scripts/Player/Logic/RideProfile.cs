using System;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// How what the rider is on differs from the snowboard, whose numbers live where they always have:
    /// everything here is a share of them, or a limit that is the board's own on the board. The board's
    /// shares are exactly 1, so it rides bit for bit as it did. The snow bike is steady and strong: easy to
    /// hold and hard to knock over, but slow to turn and to spin. It gets away from a stand by itself, up to
    /// cruising speed, and is never faster: the Sasquatch, the bests and the slalom are all tuned to one
    /// speed. No UnityEngine.
    /// </summary>
    public readonly struct RideProfile
    {
        public readonly RideKind Kind;

        /// <summary>Of the steering's degrees a second.</summary>
        public readonly float TurnShare;
        /// <summary>Seconds the steering takes to follow the stick (a time constant); 0 at once.</summary>
        public readonly float SteerEase;
        /// <summary>Of how quickly the lean follows.</summary>
        public readonly float LeanShare;
        /// <summary>Degrees a second taken off what the stick tightens a deep carve by (CarveRules.DeepTrim).</summary>
        public readonly float TrimLess;
        /// <summary>Of a full jump's height and of a ramp's launch; a tap's hop is the same for all, as it has rails and fences to clear.</summary>
        public readonly float JumpShare;
        /// <summary>Of the degrees a second a spin and a flip turn.</summary>
        public readonly float SpinShare, FlipShare;
        /// <summary>Degrees off square within which a landing is clean, and sketchy.</summary>
        public readonly float CleanLimit, SketchyLimit;
        /// <summary>km/h a bump into a tree or a rock costs.</summary>
        public readonly float BumpCostKmh;
        /// <summary>km/h straight into a wall past which it is a wipeout.</summary>
        public readonly float WallCrashKmh;
        /// <summary>Of the grip that ice takes away.</summary>
        public readonly float SlipShare;
        /// <summary>It can be ridden either way round. A bike landed backwards hops round to face ahead.</summary>
        public readonly bool HasSwitch;
        /// <summary>The push away from a stand, at a standstill (m/s per second); 0 for none (Started).</summary>
        public readonly float StartPush;

        /// <summary>
        /// A dogsled: it goes, turns and hops by rules of its own (DogSledRules), its rider does no tricks and it rides over rails, boxes
        /// and ramps as over snow, with no launch and no points for it.
        /// </summary>
        public bool IsSled => Kind == RideKind.DogSled;

        /// <summary>Slower than this (km/h) is a stand to be pushed away from...</summary>
        public const float StandKmh = 10f;

        /// <summary>...up to this speed (km/h), with this share of the push left when it gets there.</summary>
        public const float StartPushKmh = Constants.Speed.Cruise, StartPushLeft = 0.2f;

        /// <summary>No push up a slope steeper than this (degrees; below 0 climbs): BoardSpeed has its own rule for a climb.</summary>
        public const float StartPushClimb = -3f;

        private RideProfile(RideKind kind, float turn, float steerEase, float lean, float trimLess, float jump, float spin,
            float flip, float clean, float sketchy, float bump, float wall, float slip, bool hasSwitch, float startPush)
        {
            Kind = kind;
            TurnShare = turn;
            SteerEase = steerEase;
            LeanShare = lean;
            TrimLess = trimLess;
            JumpShare = jump;
            SpinShare = spin;
            FlipShare = flip;
            CleanLimit = clean;
            SketchyLimit = sketchy;
            BumpCostKmh = bump;
            WallCrashKmh = wall;
            SlipShare = slip;
            HasSwitch = hasSwitch;
            StartPush = startPush;
        }

        public static readonly RideProfile Board = new RideProfile(RideKind.Snowboard, 1f, 0f, 1f, 0f, 1f, 1f, 1f,
            LandingJudge.CleanLimit, LandingJudge.SketchyLimit, TreeBump.CostKmh, WallRules.CrashKmh, 1f, true, 0f);

        /// <summary>88 degrees a second of steering for the board's 100, a full jump of 2.64 m for its 3, spins at 210 for 270 and flips at 260 for 300; from a stand to 50 km/h in under 5 seconds on the flat.</summary>
        public static readonly RideProfile SnowBike = new RideProfile(RideKind.SnowBike, 0.88f, 0.1f, 0.8f, 10f, 0.88f, 210f / 270f, 260f / 300f,
            32f, 55f, 14f, 45f, 0.85f, false, 6f);

        /// <summary>
        /// The steering follows the hand over a quarter of a second. A bump costs it little speed, as the team pulls it round, and it is a
        /// match for most walls; dogs' claws hold better on ice than edges do. Its own pull and turn are DogSledRules'.
        /// </summary>
        public static readonly RideProfile DogSled = new RideProfile(RideKind.DogSled, 0.66f, 0.24f, 0.55f, 0f, 1f, 0f, 0f,
            LandingJudge.CleanLimit, LandingJudge.SketchyLimit, 14f, 48f, 0.6f, false, 0f);

        public static RideProfile Of(RideKind ride) => ride == RideKind.SnowBike ? SnowBike : ride == RideKind.DogSled ? DogSled : Board;

        /// <summary>One frame of the steering following the stick. On the board it is the stick.</summary>
        public float Steer(float steer, float stick, float dt)
        {
            if (!(SteerEase > 0f) || float.IsNaN(steer)) return stick;
            if (!(dt > 0f)) return steer;
            float to = steer + (stick - steer) * (1f - MathF.Exp(-dt / SteerEase));
            // All the way there, so a stick let go leaves no trace of a turn
            return MathF.Abs(stick - to) < 0.002f ? stick : to;
        }

        /// <summary>
        /// The speed (m/s) after a frame of getting away from a stand. before: the speed the frame began
        /// with; after: what the slope made of it, and it is never less than that: the stronger of the two
        /// counts, so once the slope pulls harder all is as it was. The push begins under StandKmh, carries on to
        /// StartPushKmh and ends for a rider who brakes: one who has slowed down on purpose and
        /// rolls on is left alone. pushing: the state, kept by the caller.
        /// </summary>
        public float Started(ref bool pushing, float before, float after, float slopeAngle, bool braking, float dt)
        {
            const float most = StartPushKmh / 3.6f;
            if (!(StartPush > 0f) || braking || !(before < most))
            {
                pushing = false;
                return after;
            }
            if (before < StandKmh / 3.6f) pushing = true;
            if (!pushing || slopeAngle < StartPushClimb || !(dt > 0f)) return after;
            float push = StartPush * (1f - (1f - StartPushLeft) * before / most);
            return MathF.Max(after, MathF.Min(most, before + push * dt));
        }

        /// <summary>The grip left where the board has this much (IceGrip.Grip).</summary>
        public float Grip(float boardGrip) => SlipShare == 1f ? boardGrip : 1f - (1f - boardGrip) * SlipShare;
    }
}
