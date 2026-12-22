using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// How a player gets at a picture of his own. A browser opens its file window only from inside the
    /// tap or key press itself, so there the page does it for the box it is told of (Arm); in the Editor
    /// the game opens a window (Open); a desktop game has none, so it steps through a folder (Step).
    /// </summary>
    public interface IPictureSource
    {
        /// <summary>Pictures are stepped through in a folder.</summary>
        bool HasFolder { get; }

        /// <summary>The browser opens the window itself, in the box last armed; Open has nothing to do.</summary>
        bool OpensItself { get; }

        /// <summary>The files it gives were made by the game's own page: sound, small and the right way up.</summary>
        bool Clean { get; }

        PictureState State { get; }

        /// <summary>The name of the folder's picture chosen now, or null.</summary>
        string Name { get; }

        /// <summary>Whether there is more than one in the folder.</summary>
        bool HasMore { get; }

        /// <summary>
        /// The box, in shares of the screen from its bottom left, where a tap or a click opens the window,
        /// and whether Enter and Space do as well.
        /// </summary>
        void Arm(Rect box, bool byKey);

        /// <summary>No box, and no picture wanted any more: one still being read is dropped.</summary>
        void Disarm();

        void Open();

        void Step(int direction);

        /// <summary>Look into the folder again.</summary>
        void Refresh();

        /// <summary>Show the folder to the player.</summary>
        void OpenFolder();

        /// <summary>The file chosen, once, when State is Ready.</summary>
        bool TryTake(out byte[] file);
    }
}
