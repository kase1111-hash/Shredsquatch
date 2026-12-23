using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Marks something built and solid (tagged Rock) whose top may be landed on: CrashHandler takes a
    /// contact with its top (WallRules.IsRidableTop) for a surface, never a hit, its sides as ever. Rocks
    /// and trees do not carry it. A marker: it holds nothing. Put it on the collider's object or a parent.
    /// </summary>
    public class RidableTop : MonoBehaviour
    {
    }
}
