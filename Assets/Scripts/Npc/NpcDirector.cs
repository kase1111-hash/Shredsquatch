using UnityEngine;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The other riders on the mountain: a few skiers and boarders at a time, out of the old ski
    /// films, riding near the player. They shout at the player, flee the Sasquatch, and swerve
    /// away and yell when a snowball or pellet hits them.
    /// </summary>
    public class NpcDirector : MonoBehaviour
    {
        public static NpcDirector Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetPlayer(GameObject player)
        {
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
        }

        public void SetSasquatch(SasquatchAI sasquatch)
        {
        }
    }
}
