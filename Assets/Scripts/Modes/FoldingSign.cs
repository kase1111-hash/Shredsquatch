using UnityEngine;
using Shredsquatch.Toys;

namespace Shredsquatch.Modes
{
    /// <summary>One of FoldingSigns' signs: what a snowball or a pellet finds on its collider. FoldingSigns does everything.</summary>
    public sealed class FoldingSign : MonoBehaviour, IShotTarget
    {
        internal FoldingSigns Owner;
        internal int Slot;

        public bool OnShot(ShotInfo shot) => Owner != null && Owner.Shot(Slot, shot);
    }
}
