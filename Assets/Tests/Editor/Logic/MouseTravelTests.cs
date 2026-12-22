using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The mouse turns the view and the rider as far for the same hand movement, however sharply the page is drawn.</summary>
    [TestFixture]
    public class MouseTravelTests
    {
        [Test]
        public void TheSameHandMovement_LooksAndSpinsAlike_AtEveryDrawingRatio()
        {
            foreach (float css in new[] { 2f, 8f, -14f, 60f })
            {
                float plain = 0f;
                float spin = MouseSpin.Take(ref plain, css, 1f / 60f);
                foreach (float ratio in new[] { 1f, 1.5f, 2f })
                {
                    // As the engine hands it over
                    float moved = MouseTravel.Undrawn(css * ratio, ratio);
                    Assert.That(moved, Is.EqualTo(css).Within(1e-4f), css + " at " + ratio + ": the look");

                    float carried = 0f;
                    Assert.That(MouseSpin.Take(ref carried, moved, 1f / 60f), Is.EqualTo(spin).Within(1e-4f), css + " at " + ratio + ": the spin");
                }
            }
        }

        [Test]
        public void ARatioNoPageHas_LeavesTheMovementAlone()
        {
            foreach (float ratio in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
            {
                Assert.AreEqual(7f, MouseTravel.Undrawn(7f, ratio));
            }
        }
    }
}
