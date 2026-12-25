using UnityEngine;
using Shredsquatch.Toys;

namespace Shredsquatch.Yukigassen
{
    /// <summary>
    /// The wall of a snow fort, for whatever the rider throws: it bursts there as on any snow, and nothing comes of it. Whoever wants to
    /// hit somebody throws over it. The aim help never picks it (ProjectileThrower.InPlay).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class YukigassenWall : MonoBehaviour, IShotTarget
    {
        public bool OnShot(ShotInfo shot) => false;
    }
}
