using System.Reflection;
using UnityEngine.InputSystem;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The input test fixture's clock starts near zero and runs a 60th of a second a frame. In the
    /// Editor the Input System drops key and mouse events stamped between leaving Edit Mode and
    /// entering Play Mode (on the Input System's own clock), so a test whose presses come several
    /// seconds in can see them vanish when that stretch happens to fall there. Moving the fixture's
    /// clock past the stretch keeps every press.
    /// </summary>
    internal static class InputClock
    {
        public static void PastPlayModeEntry(InputTestFixture fixture)
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            object system = typeof(InputSystem).GetField("s_SystemObject", any)?.GetValue(null);
            object runtime = typeof(InputTestFixture).GetProperty("runtime", any)?.GetValue(fixture);
            if (system == null || runtime == null) return;

            FieldInfo exitField = system.GetType().GetField("exitEditModeTime", any);
            FieldInfo enterField = system.GetType().GetField("enterPlayModeTime", any);
            PropertyInfo clock = runtime.GetType().GetProperty("currentTime", any);
            if (exitField == null || enterField == null || clock == null) return;

            double exit = (double)exitField.GetValue(system);
            double enter = (double)enterField.GetValue(system);
            double now = (double)clock.GetValue(runtime);
            if (exit > 0.0 && enter > exit && now < enter) clock.SetValue(runtime, enter + 1.0);
        }
    }
}
