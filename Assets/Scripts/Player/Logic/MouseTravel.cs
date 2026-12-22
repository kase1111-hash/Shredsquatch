namespace Shredsquatch.Player
{
    /// <summary>
    /// How far the hand moved the mouse. In a browser the engine multiplies the movement by the pixels
    /// it draws for one of the page's, which changes with the window and the settings (ViewPlan.Ratio),
    /// and the mouse must turn the view and the rider alike whatever that is.
    /// </summary>
    public static class MouseTravel
    {
        /// <summary>The movement in the page's own pixels, for one that came at this drawing ratio. A ratio no page has leaves it alone.</summary>
        public static float Undrawn(float moved, float ratio)
        {
            return ratio > 0f && !float.IsInfinity(ratio) ? moved / ratio : moved;
        }
    }
}
