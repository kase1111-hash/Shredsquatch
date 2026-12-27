namespace Shredsquatch.Player
{
    /// <summary>
    /// A button that a menu page and the ride share (SPACE and the gamepad's A close a page and
    /// jump). The press that closed the page is still down as the ride goes on, and must not reach
    /// it: after a page the button counts for nothing until it has been let go once. No UnityEngine.
    /// </summary>
    public struct ReleaseFirst
    {
        /// <summary>The button is still the page's.</summary>
        public bool Waiting { get; private set; }

        /// <summary>Not riding this frame: whatever is held now belongs to the page.</summary>
        public void Page()
        {
            Waiting = true;
        }

        /// <summary>
        /// Not riding yet but about to, with the page gone (the count before a ride goes on): once the page's press
        /// has been let go, one that comes after it is the ride's, though it is not heard until then.
        /// </summary>
        public void Count(bool held)
        {
            if (!held) Waiting = false;
        }

        /// <summary>
        /// Once every frame of riding: whether the button must be ignored in it. It is free again in
        /// the first frame it is up. A press landing in this frame also frees it, since the button
        /// has to come up to be pressed again.
        /// </summary>
        public bool Ignores(bool held, bool pressed)
        {
            if (!held || pressed) Waiting = false;
            return Waiting;
        }
    }
}
