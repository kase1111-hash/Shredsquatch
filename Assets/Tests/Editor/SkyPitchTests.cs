using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// SkyDome.Pitch is worked out without the engine, for the tests that lay the pitched
    /// backdrop's horizon on the slope; SkyBackdrop turns the meshes with Quaternion.Euler. These
    /// check that both turn a direction the same way, and that the foothills take their parallax
    /// turn about the built slope's up before the pitch, as SkyBackdrop.Follow composes them.
    /// </summary>
    [TestFixture]
    public class SkyPitchTests
    {
        // Back up a little, the main slope, and the couloir's floor
        private static readonly float[] Tilts = { -5f, 4.42f, 8.17f };

        private static Vector3 ToVector(Vec3 v)
        {
            return new Vector3(v.X, v.Y, v.Z);
        }

        [Test]
        public void SkyDomePitch_TurnsAsTheBackdropsRotation()
        {
            foreach (float tilt in Tilts)
            {
                Quaternion pitch = Quaternion.Euler(tilt, 0f, 0f);
                for (float azimuth = 0f; azimuth < 360f; azimuth += 30f)
                {
                    for (float above = -20f; above <= 80f; above += 20f)
                    {
                        Vec3 d = SkyDome.Direction(above, azimuth);
                        Vector3 turned = pitch * ToVector(d);
                        Vec3 expected = SkyDome.Pitch(d, tilt);
                        string where = $"tilt {tilt}, azimuth {azimuth}, {above} above";
                        Assert.AreEqual(expected.X, turned.x, 1e-5f, where);
                        Assert.AreEqual(expected.Y, turned.y, 1e-5f, where);
                        Assert.AreEqual(expected.Z, turned.z, 1e-5f, where);
                    }
                }
            }
        }

        [Test]
        public void TheFoothills_TurnForParallax_ThenPitch()
        {
            Vec3 axis = SkyFoothills.ParallaxAxis;
            Quaternion turn = Quaternion.AngleAxis(3f, ToVector(axis));
            foreach (float tilt in Tilts)
            {
                Quaternion both = Quaternion.Euler(tilt, 0f, 0f) * turn;
                for (float azimuth = 0f; azimuth < 360f; azimuth += 30f)
                {
                    Vector3 v = ToVector(SkyDome.Direction(0f, azimuth));
                    Vector3 turned = turn * v;
                    Vec3 expected = SkyDome.Pitch(new Vec3(turned.x, turned.y, turned.z), tilt);
                    Vector3 got = both * v;
                    string where = $"tilt {tilt}, azimuth {azimuth}";
                    Assert.AreEqual(expected.X, got.x, 1e-5f, where);
                    Assert.AreEqual(expected.Y, got.y, 1e-5f, where);
                    Assert.AreEqual(expected.Z, got.z, 1e-5f, where);
                }
            }
        }
    }
}
