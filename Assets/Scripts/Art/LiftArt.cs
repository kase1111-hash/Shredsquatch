using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The lifts' models: towers stretched to their seat height, the cables between them, the
    /// terminals, the gondola cabin and a light chair. Workstream H owns this file: until it lands
    /// AddTower builds the chairlift tower at the asked seat and the rest are stubs.
    /// </summary>
    public static class LiftArt
    {
        /// <summary>
        /// A lift tower into b: the chairlift tower stretched to seat (the cable's height), its
        /// wheels halfGauge either side; gondolas get a fatter mast and a 7 m arm, and a beacon
        /// ball on top. Stub: the chairlift tower at seat, the gondola flag unused.
        /// </summary>
        public static void AddTower(ModelBuilder b, float seat, float halfGauge, bool gondola)
        {
            ArtLibrary.AddChairliftTower(b, seat, halfGauge, 0.3f, 0.19f, 5.6f);
        }

        /// <summary>
        /// A cable into b at x: a steel tube along the parabola from (yA, zA) to (yB, zB) sagging
        /// sag metres at the middle. Stub: adds nothing.
        /// </summary>
        public static void AddCable(ModelBuilder b, float x, float yA, float zA, float yB, float zB, float sag,
            int segments, int sides, float radius)
        {
        }

        /// <summary>A terminal: a bull-wheel housing on 4 legs, an operator hut, 2 lamps and a roof beacon. Stub: null.</summary>
        public static ArtModel Terminal(LiftKind kind, float seat, int look)
        {
            return null;
        }

        /// <summary>A gondola cabin hung from y 0 (the grip) to -3.45. Stub: null.</summary>
        public static ArtModel Cabin(int look)
        {
            return null;
        }

        /// <summary>The chair in one part (seat colour), for phones. Stub: null.</summary>
        public static ArtModel ChairLite()
        {
            return null;
        }
    }
}
