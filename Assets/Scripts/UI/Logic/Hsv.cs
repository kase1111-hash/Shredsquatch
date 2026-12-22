namespace Shredsquatch.UI
{
    /// <summary>
    /// A colour as the wheel holds it: the hue in degrees round it, the strength from its middle (0) to
    /// its rim (1), and the brightness beside it.
    /// </summary>
    public struct Hsv
    {
        public float H;     // 0 to 360, 0 is red
        public float S;     // 0 to 1
        public float V;     // 0 to 1

        public Hsv(float h, float s, float v)
        {
            H = h;
            S = s;
            V = v;
        }
    }
}
