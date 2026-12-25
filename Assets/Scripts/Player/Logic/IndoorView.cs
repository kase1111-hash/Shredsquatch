using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The view indoors, engine-free: under a low roof the chase view gives way to the rider's eyes, and
    /// each change is held for a moment so a doorway never makes the picture flap; and how high the
    /// chase and crash lenses may sit under a roof.
    /// </summary>
    public sealed class IndoorView
    {
        /// <summary>Seconds a view stays before the building may change it again.</summary>
        public const float HoldSeconds = 0.5f;
        /// <summary>Metres the lens stays under a ceiling.</summary>
        public const float UnderRoof = 0.35f;
        /// <summary>The floor under the lens is looked for from this far over it indoors...</summary>
        public const float ProbeAbove = 1.5f;
        /// <summary>...but from at least this far under the ceiling, so a roof is never taken for the floor...</summary>
        public const float ProbeUnderRoof = 0.1f;
        /// <summary>...and from this far over it out on the mountain, where nothing is overhead.</summary>
        public const float ProbeOutdoors = 30f;

        /// <summary>A tunnel's mouth is seen this far ahead of the rider (m): the lens comes down to its roof on the way there...</summary>
        public const float MouthAhead = 12f;
        /// <summary>...with this much more room over it for every metre still to go.</summary>
        public const float MouthSlack = 0.35f;
        /// <summary>m/s the lens comes up again once the roof is behind it.</summary>
        public const float RiseSpeed = 4f;

        private float _since = HoldSeconds;
        private float _duck;            // m the lens is held under the height it would have in the open

        /// <summary>The eyes' view is forced: the rider is (or has just been) under a low roof.</summary>
        public bool Forced { get; private set; }

        /// <summary>One frame. True when Forced changed.</summary>
        public bool Step(bool lowRoof, float dt)
        {
            if (dt > 0f) _since = Math.Min(HoldSeconds, _since + dt);
            if (lowRoof == Forced || _since < HoldSeconds) return false;
            Forced = lowRoof;
            _since = 0f;
            return true;
        }

        /// <summary>Put down somewhere else: nothing forced, and the next step may change it at once.</summary>
        public void Reset()
        {
            Forced = false;
            _since = HoldSeconds;
            _duck = 0f;
        }

        /// <summary>
        /// One frame of a lens that wants to be at a height, under a ceiling (+infinity for none): at once under it, and gently
        /// up again when it is gone. snap: the view was cut to somewhere else.
        /// </summary>
        public float Duck(float want, float ceilingY, bool snap, float dt)
        {
            float need = Math.Max(0f, want - (ceilingY - UnderRoof));
            _duck = snap || need >= _duck ? need : Math.Max(need, _duck - RiseSpeed * Math.Max(0f, dt));
            return want - _duck;
        }

        /// <summary>A lens height kept under a ceiling (+infinity for none).</summary>
        public static float UnderCeiling(float lensY, float ceilingY) => Math.Min(lensY, ceilingY - UnderRoof);

        /// <summary>
        /// The height the ray for the floor under the lens starts from. above: the higher of the lens and
        /// the rider's chest. ceilingY: +infinity where there is no roof.
        /// </summary>
        public static float ProbeTop(float above, bool indoors, float ceilingY)
        {
            return indoors ? Math.Min(above + ProbeAbove, ceilingY - ProbeUnderRoof) : above + ProbeOutdoors;
        }
    }
}
