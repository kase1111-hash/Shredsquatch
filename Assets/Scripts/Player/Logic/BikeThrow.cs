using System;

namespace Shredsquatch.Player
{
    /// <summary>Where a thrown snow bike lies: its place and its turn, seen from the rider's root.</summary>
    public struct BikeThrowPlace
    {
        public float X, Y, Z;       // metres: to the right, over the snow, ahead
        public float Yaw, Roll;     // degrees: turned to the right, tipped onto its right side

        /// <summary>1 while the bike is on its own, 0 under the rider.</summary>
        public float Away;
    }

    /// <summary>
    /// What the snow bike does in a wipeout: it lets go of the rider, drifts to the other side and a
    /// little ahead of him, tips onto its side with one bounce, spins to a stop and lies there; as he
    /// stands up it slides back under him, upright. Worked out from how far the wipeout has got, never
    /// from the frame before, so it is the same at any frame rate; and it is seen from the rider, so it
    /// needs no telling when the world is moved. It has no body and hits nobody. No UnityEngine.
    /// </summary>
    public static class BikeThrow
    {
        public const float Aside = 1.4f, Ahead = 0.8f;      // metres it drifts over the tumble
        public const float Tip = 80f;                       // degrees: lying on its side
        public const float LyingLift = 0.17f;               // metres: the bars and a peg hold it off the snow
        public const float BounceHeight = 0.25f;
        public const float SpinRate = 200f;                 // degrees a second as it lets go, slowing to nothing

        public const float SlipAside = 2f;                  // slipped: this far from the rider, both going round
        public const float SlipTip = 24f;                   // degrees: it leans out of the spin on its skis

        private const float TipShare = 0.45f;       // of the tumble: on its side by here, and down on the snow
        private const float BounceShare = 0.8f;     // and still after the one bounce by here

        /// <summary>
        /// Where the bike is, a share (0..1) through a part of the wipeout. bodySide is the side the
        /// rider rolls onto (TumblePlan.Side: +1 right, -1 left, 0 head over heels): the bike goes the
        /// other way. sink: how deep the rider goes into the water (TumblePlan.Sink), 0 on the snow; then the
        /// bike goes down with them, a little to one side, and is not thrown. spin: the whole turns the rider
        /// goes round flat on the snow (TumblePlan.Spin): the bike goes round as often beside them, on its skis.
        /// </summary>
        public static BikeThrowPlace At(WipeoutPhase phase, float progress, int bodySide, float tumbleSeconds, float sink = 0f, float spin = 0f)
        {
            var place = new BikeThrowPlace();
            if (phase == WipeoutPhase.None) return place;

            float u = progress > 0f ? (progress < 1f ? progress : 1f) : 0f;     // NaN reads as 0
            float back = 0f;
            if (phase == WipeoutPhase.GetUp)
            {
                back = Ease((u - WipeoutRules.KneesEnd) / (WipeoutRules.StandEnd - WipeoutRules.KneesEnd));
                u = 1f;
            }
            else if (phase == WipeoutPhase.Settle)
            {
                u = 1f;
            }

            float side = bodySide > 0 ? -1f : 1f;
            float gone = 1f - (1f - u) * (1f - u);      // quick at first, still at the end
            float tip = Ease(u / TipShare);
            float seconds = tumbleSeconds > 0f ? Math.Min(tumbleSeconds, 5f) : WipeoutRules.TumbleMinSeconds;

            place.X = side * Aside * gone;
            place.Z = Ahead * gone;
            place.Roll = side * Tip * tip;
            place.Yaw = side * 0.5f * SpinRate * seconds * gone;
            place.Y = LyingLift * tip + Hop(u, 0f, TipShare, BounceHeight) + Hop(u, TipShare, BounceShare, BounceHeight * 0.5f);
            place.Away = 1f;

            if (sink > 0f && phase == WipeoutPhase.Tumble)
            {
                place.X = side * 0.5f * gone;
                place.Z = 0f;
                place.Yaw = 0f;
                place.Roll = side * 15f * tip;
                place.Y = -WipeoutRules.Sink(u, sink);
                return place;
            }

            if (spin != 0f)
            {
                place.X = side * SlipAside * gone;
                place.Z = 0f;
                place.Roll = side * SlipTip * tip * (1f - gone * gone);
                place.Y = Hop(u, 0f, TipShare, BounceHeight * 0.5f);
                // Whole turns, so it has nothing to turn back as it slides under the rider again
                place.Yaw = phase == WipeoutPhase.Tumble ? spin * WipeoutRules.SpinShare(u) : 0f;
            }

            if (back > 0f)
            {
                float stay = 1f - back;
                place.X *= stay;
                place.Z *= stay;
                place.Y *= stay;
                place.Roll *= stay;
                place.Yaw *= stay;
                place.Away = stay;
            }
            return place;
        }

        private static float Hop(float u, float from, float to, float height)
        {
            float t = (u - from) / (to - from);
            return t > 0f && t < 1f ? 4f * height * t * (1f - t) : 0f;
        }

        private static float Ease(float t)
        {
            if (!(t > 0f)) return 0f;
            return t < 1f ? t * t * (3f - 2f * t) : 1f;
        }
    }
}
