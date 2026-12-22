using Shredsquatch.Art;

namespace Shredsquatch.Tracks
{
    /// <summary>The snow under (x, z): its height and the way it faces. False where there is none.</summary>
    public delegate bool DustGround(float x, float z, out float height, out Vec3 normal);
}
