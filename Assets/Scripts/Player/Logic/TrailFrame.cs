using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>The board this frame, as a board trail needs to know it.</summary>
    public struct TrailFrame
    {
        /// <summary>On the snow under the board's middle; the way it is travelling (one long, along the snow); right of that; out of the snow.</summary>
        public Vec3 At, Travel, Side, Up;

        /// <summary>From the board's middle to the end that trails, and across to its right edge.</summary>
        public Vec3 ToTail, ToEdge;

        /// <summary>Metres a second.</summary>
        public Vec3 Velocity;

        /// <summary>On the snow and moving: more trail is laid.</summary>
        public bool Laying;

        /// <summary>0 to 1: how hard it carves.</summary>
        public float Carve;

        /// <summary>0 in daylight, 1 at night: how much the trail glows rather than covers.</summary>
        public float Dark;
    }
}
