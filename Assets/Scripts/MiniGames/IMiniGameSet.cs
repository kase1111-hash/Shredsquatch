using UnityEngine;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// What a mini game looks like in the world: its furniture, its figures and the things that move, one for each game
    /// (as CurlingSet is the curling's). The director says where it stands and hands it the game to show. A set makes its
    /// meshes and materials when it is first placed, once, and allocates nothing while it is shown.
    /// </summary>
    public interface IMiniGameSet
    {
        /// <summary>The root of everything drawn, in whose space IMiniGame.Stage speaks. Null before the first Place.</summary>
        Transform Root { get; }

        /// <summary>
        /// Stand it here: world position and way it faces, and the side of the room or the lake (+1 or -1) its place is on.
        /// Again after the world has moved (CourseOrigin.Shifted).
        /// </summary>
        void Place(Vector3 at, Quaternion facing, int side);

        /// <summary>
        /// The picture of this moment. game: the one being played, or null when nobody plays and it only stands there.
        /// seconds: 0 while a question is up.
        /// </summary>
        void Show(IMiniGame game, float seconds);

        /// <summary>Out of sight, and nothing thrown away.</summary>
        void Hide();

        /// <summary>For good, with every mesh and material that is its own.</summary>
        void Destroy();
    }
}
