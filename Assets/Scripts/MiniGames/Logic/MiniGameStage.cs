using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The camera round the mini games that is not a game's own (IMiniGame.Stage): a look at the place while its
    /// card is up, and the glide from one picture to the next. Engine-free.
    /// </summary>
    public sealed class MiniGameStage
    {
        /// <summary>A picture has mostly gone over into the next after this long (s): quick, for a throw waits for it.</summary>
        public const float GlideSeconds = 0.16f;

        /// <summary>...and as long as the card is up it takes its time.</summary>
        public const float CardGlideSeconds = 0.35f;

        /// <summary>In the world.</summary>
        public Vec3 Eye { get; private set; }
        public Vec3 Look { get; private set; }
        public float FieldOfView { get; private set; }

        /// <summary>Start from here at once: the rider's own view.</summary>
        public void From(Vec3 eye, Vec3 look, float fieldOfView)
        {
            Eye = eye;
            Look = look;
            FieldOfView = fieldOfView;
        }

        public void Glide(Vec3 eye, Vec3 look, float fieldOfView, float seconds, bool card)
        {
            float t = seconds <= 0f ? 0f : 1f - MathF.Exp(-seconds / (card ? CardGlideSeconds : GlideSeconds));
            Eye = Vec3.Lerp(Eye, eye, t);
            Look = Vec3.Lerp(Look, look, t);
            FieldOfView += (fieldOfView - FieldOfView) * t;
        }

        /// <summary>
        /// The place as it lies there while its card is up, in its set's space. The card covers the right of a wide screen
        /// and the lower half of a tall one, so the picture's middle is what it leaves. side: MiniGamePlace.Side.
        /// </summary>
        public static void Card(MiniGameKind kind, int side, bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView)
        {
            fieldOfView = tall ? 66f : 50f;
            switch (kind)
            {
                case MiniGameKind.Marshmallow:
                    eye = new Vec3(-0.9f, 1.75f, tall ? -3.4f : -3.0f);
                    look = tall ? new Vec3(0f, 0.1f, 0.4f) : new Vec3(1.0f, 0.95f, 0.4f);
                    break;
                case MiniGameKind.Shuffleboard:
                    // From the room, over the near end and down the table
                    float room = -side;
                    eye = new Vec3(room * 1.5f, 2.5f, -1.9f);
                    look = tall ? new Vec3(room * 0.2f, -0.2f, 3f) : new Vec3(room * 0.2f, 0.7f, 3f) + Aside(eye, 0.9f);
                    break;
                case MiniGameKind.IceFishing:
                    eye = new Vec3(-1.6f, 2.0f, -3.6f);
                    look = tall ? new Vec3(0f, -0.4f, 0.3f) : new Vec3(0f, 0.7f, 0.3f) + Aside(eye, 1.1f);
                    break;
                default:
                    eye = tall ? new Vec3(-1.5f, 1.85f, -2.3f) : new Vec3(-1.5f, 1.85f, -1.9f);
                    look = tall ? new Vec3(0.38f, 0.7f, 2f) : new Vec3(1.65f, 1.45f, 2f);
                    break;
            }
        }

        // To the picture's right by this much, seen from the eye down its own z
        private static Vec3 Aside(Vec3 eye, float metres)
        {
            Vec3 way = new Vec3(-eye.X, 0f, 1.5f - eye.Z).Normalized();
            return new Vec3(way.Z, 0f, -way.X) * metres;
        }
    }
}
