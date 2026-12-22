using System.Runtime.InteropServices;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// One point of a see-through effect: where it is, its colour (linear light, not multiplied by
    /// the alpha), where on SoftAtlas's picture it looks, and how much of it adds its light to what
    /// is behind it (1) instead of covering it (0). Laid out as the graphics card reads it.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SoftVertex
    {
        public float X, Y, Z;
        public float R, G, B, A;
        public float U, V, Add;
    }
}
