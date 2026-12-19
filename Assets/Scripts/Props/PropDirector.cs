using UnityEngine;

namespace Shredsquatch.Props
{
    /// <summary>
    /// Keeps the props near the rider awake (snowmen, signs, decorated trees and balloons) and
    /// the far ones asleep, so a mountain full of them costs little.
    /// </summary>
    public class PropDirector : MonoBehaviour
    {
        public static PropDirector Instance { get; private set; }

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
    }
}
