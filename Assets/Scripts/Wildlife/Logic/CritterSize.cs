namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// How big each animal is, standing, in metres: what its body is built to, what its hit
    /// capsule covers and how big its prints are. A little larger than life where that helps
    /// the animal read at riding speed (the fox, the bear), in the toy-box style.
    /// </summary>
    public readonly struct CritterSize
    {
        /// <summary>Ground to the top of the back at the shoulders.</summary>
        public readonly float Shoulder;

        /// <summary>Ground to the top of the head (antlers included), head up: where a word over it goes.</summary>
        public readonly float Height;

        /// <summary>Nose to rump, tail not included.</summary>
        public readonly float Length;

        /// <summary>Across the body at its widest.</summary>
        public readonly float Width;

        /// <summary>The trigger capsule that throws hit: along the body (+Z), centred this high over the root.</summary>
        public readonly float HitCentreY;
        public readonly float HitRadius;
        public readonly float HitLength;

        /// <summary>One foot's print in the snow: length along the way it faces, width across.</summary>
        public readonly float PrintLength;
        public readonly float PrintWidth;

        /// <summary>How far each foot sets down either side of the body's centre line.</summary>
        public readonly float PrintSpread;

        public CritterSize(float shoulder, float height, float length, float width,
            float hitCentreY, float hitRadius, float hitLength,
            float printLength, float printWidth, float printSpread)
        {
            Shoulder = shoulder;
            Height = height;
            Length = length;
            Width = width;
            HitCentreY = hitCentreY;
            HitRadius = hitRadius;
            HitLength = hitLength;
            PrintLength = printLength;
            PrintWidth = printWidth;
            PrintSpread = printSpread;
        }

        private static readonly CritterSize ElkBull = new CritterSize(1.45f, 2.75f, 2.45f, 0.62f, 1.15f, 0.55f, 2.6f, 0.13f, 0.11f, 0.22f);
        private static readonly CritterSize ElkCow = new CritterSize(1.3f, 2.05f, 2.2f, 0.56f, 1.05f, 0.5f, 2.4f, 0.11f, 0.1f, 0.2f);
        private static readonly CritterSize Bear = new CritterSize(1.1f, 1.45f, 2f, 0.85f, 0.75f, 0.6f, 2.3f, 0.3f, 0.18f, 0.26f);
        private static readonly CritterSize Fox = new CritterSize(0.36f, 0.62f, 0.72f, 0.24f, 0.3f, 0.35f, 0.95f, 0.08f, 0.06f, 0.07f);
        private static readonly CritterSize Reindeer = new CritterSize(1.25f, 2.2f, 2.1f, 0.54f, 1f, 0.5f, 2.3f, 0.13f, 0.12f, 0.17f);
        private static readonly CritterSize Moose = new CritterSize(2.05f, 2.75f, 2.9f, 0.8f, 1.45f, 0.65f, 3f, 0.17f, 0.15f, 0.23f);

        private static readonly CritterSize Dog = new CritterSize(0.55f, 0.9f, 0.98f, 0.36f, 0.45f, 0.45f, 1.2f, 0.1f, 0.085f, 0.1f);

        public static CritterSize Of(CritterKind kind)
        {
            return kind switch
            {
                CritterKind.ElkBull => ElkBull,
                CritterKind.ElkCow => ElkCow,
                CritterKind.Bear => Bear,
                CritterKind.Reindeer => Reindeer,
                CritterKind.Moose => Moose,
                CritterKind.Dog => Dog,
                _ => Fox
            };
        }
    }
}
