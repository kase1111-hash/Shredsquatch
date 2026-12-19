using UnityEngine;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Words in the world: the points that pop up over a target the rider hits, and the speech
    /// bubbles over riders who shout (with a caption at the screen edge when they are out of view).
    /// </summary>
    public class WorldLabels : MonoBehaviour
    {
        public static WorldLabels Instance { get; private set; }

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
    }
}
