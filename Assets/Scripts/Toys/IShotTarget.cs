using UnityEngine;

namespace Shredsquatch.Toys
{
    /// <summary>What the rider throws or fires.</summary>
    public enum AmmoKind
    {
        Snowball,   // every outfit but the toy soldier: lobbed, it arcs and bursts into powder
        Pellet,     // the toy soldier: a small plastic bullet in its own colour, fast and nearly flat
        Banana      // every outfit once SecretCode is on: flies as a snowball does, and leaves a peel on the snow
    }

    /// <summary>One projectile arriving at something.</summary>
    public readonly struct ShotInfo
    {
        public readonly AmmoKind Ammo;

        /// <summary>Where it struck, in world space.</summary>
        public readonly Vector3 Point;

        /// <summary>The surface normal there (from the sweep that found the hit).</summary>
        public readonly Vector3 Normal;

        /// <summary>The way it was travelling (normalised).</summary>
        public readonly Vector3 Direction;

        /// <summary>How fast it was going, m/s.</summary>
        public readonly float Speed;

        /// <summary>The colour of the projectile (white for snowballs, the toy colour for pellets).</summary>
        public readonly Color Tint;

        /// <summary>Where the rider stood when it was thrown, so a target can turn toward them.</summary>
        public readonly Vector3 ShooterPosition;

        public ShotInfo(AmmoKind ammo, Vector3 point, Vector3 normal, Vector3 direction, float speed,
            Color tint, Vector3 shooterPosition)
        {
            Ammo = ammo;
            Point = point;
            Normal = normal;
            Direction = direction;
            Speed = speed;
            Tint = tint;
            ShooterPosition = shooterPosition;
        }
    }

    /// <summary>
    /// Anything a snowball or a pellet can hit and do something to: snowmen, signs, balloons,
    /// Christmas trees, NPC riders. Put it on the object that has the collider or on one of its
    /// parents; the thrower finds it with GetComponentInParent. Targets are usually trigger
    /// colliders on the Default layer, which the rider rides through. (The Sasquatch is not an
    /// IShotTarget: the thrower stuns it through SasquatchAI.Stun.)
    /// </summary>
    public interface IShotTarget
    {
        /// <summary>
        /// A projectile arrived. Return true when the target reacted (it shows the hit marker),
        /// false when it ignores the shot (already knocked down, already popped). Paying points
        /// is the target's own job: GameManager.ScoreTarget, once per object.
        /// </summary>
        bool OnShot(ShotInfo shot);
    }

    /// <summary>
    /// Something that moves while a throw is on its way to it (a running animal): the aim leads
    /// it by its velocity. Put it on the object that has the collider or on one of its parents;
    /// the thrower finds it with GetComponentInParent. (The Sasquatch and the NPC riders are led
    /// without it.)
    /// </summary>
    public interface IMovingTarget
    {
        /// <summary>How it goes on from where it is now, metres a second in world space.</summary>
        Vector3 Velocity { get; }

        /// <summary>
        /// True for something that goes over the snow as a board does (the bear): it keeps its
        /// speed along the snow, so it crosses the ground more slowly on a steep pitch than on
        /// the flat. False for one that keeps its pace across the ground whatever the slope.
        /// The aim leads each as it goes (Ballistics.LeadOverSnow).
        /// </summary>
        bool GoesLikeABoard { get; }
    }
}
