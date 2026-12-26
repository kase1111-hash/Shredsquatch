using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Where on a tree an owl can sit: the birds' own spots (BirdPerch) with room over them for
    /// something ten times as big, the highest and most open first. An evergreen's boughs lie too
    /// close over each other for that, so there it sits on the very top, as owls like to.
    /// </summary>
    public static class OwlPerch
    {
        /// <summary>The room an owl's body needs about its middle and its head, and how far over its feet those are.</summary>
        private const float Room = 0.18f;
        private static readonly float[] RoomAt = { 0.3f, 0.5f, 0.72f };

        /// <summary>On the tip of an evergreen it sits this far below the point, with the thin leader inside it.</summary>
        private const float TipGrip = 0.6f;

        /// <summary>
        /// The seats of the Art kit's tree of kind and variant out of its birds' spots: each where the
        /// owl's feet are, with the way out from the tree. Worked out once a tree (BirdCrowns keeps them).
        /// </summary>
        public static BirdPerchSpot[] Seats(ArtKind kind, int variant, BirdPerchSpot[] spots)
        {
            ArtModel model = ArtLibrary.Build(kind, variant);
            var seats = new List<BirdPerchSpot>();
            for (int i = 0; i < spots.Length; i++)
            {
                BirdPerchSpot spot = spots[i];
                spot.Y -= BirdRig.PerchHeight;
                if (!HasRoom(model, spot)) continue;
                spot.Yaw = spot.X * spot.X + spot.Z * spot.Z > 0.01f ? MathF.Atan2(spot.X, spot.Z) : spot.Yaw;
                seats.Add(spot);
            }

            if (seats.Count == 0 && TryTip(model, out BirdPerchSpot tip)) seats.Add(tip);
            return seats.ToArray();
        }

        private static bool HasRoom(ArtModel model, in BirdPerchSpot feet)
        {
            for (int i = 0; i < RoomAt.Length; i++)
            {
                if (!BirdPerch.Clear(model, new Vec3(feet.X, feet.Y + RoomAt[i], feet.Z), Room)) return false;
            }
            return true;
        }

        // The highest point of the tree
        private static bool TryTip(ArtModel model, out BirdPerchSpot tip)
        {
            tip = new BirdPerchSpot(0f, float.MinValue, 0f, 0f);
            for (int p = 0; p < model.Parts.Count; p++)
            {
                List<Vec3> vertices = model.Parts[p].Vertices;
                for (int i = 0; i < vertices.Count; i++)
                {
                    if (vertices[i].Y > tip.Y) tip = new BirdPerchSpot(vertices[i].X, vertices[i].Y, vertices[i].Z, 0f);
                }
            }
            if (tip.Y <= 1f) return false;
            tip.Y -= TipGrip;
            return true;
        }

        /// <summary>The best of the seats, high and on the side toward (towardX, towardZ); the seed settles between those as good. False: there is none.</summary>
        public static bool Choose(BirdPerchSpot[] seats, int seed, float towardX, float towardZ, out BirdPerchSpot seat)
        {
            seat = default;
            if (seats == null || seats.Length == 0) return false;

            var random = new ArtRandom(seed);
            float length = MathF.Sqrt(towardX * towardX + towardZ * towardZ);
            float tx = length > 1e-4f ? towardX / length : 0f;
            float tz = length > 1e-4f ? towardZ / length : 0f;

            float top = 0.1f;
            for (int i = 0; i < seats.Length; i++) top = MathF.Max(top, seats[i].Y);

            float best = float.MinValue;
            for (int i = 0; i < seats.Length; i++)
            {
                BirdPerchSpot spot = seats[i];
                float reach = MathF.Sqrt(spot.X * spot.X + spot.Z * spot.Z);
                float facing = reach > 0.05f ? (spot.X * tx + spot.Z * tz) / reach : 0f;
                float score = 0.5f * random.Next() + 0.6f * facing + 1.2f * spot.Y / top;
                if (score <= best) continue;
                best = score;
                seat = spot;
            }
            return true;
        }
    }
}
