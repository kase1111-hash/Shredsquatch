using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Has the run written down every few seconds while it is ridden (GameManager.KeepRun), and when the page is
    /// hidden or closed, or the game quits. A page that is killed says nothing, so most of it is done
    /// beforehand. GameManager makes the only one, by itself in the scene: the page knows it by its name.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KeptRunKeeper : MonoBehaviour
    {
        /// <summary>The object's name, which the page sends to.</summary>
        public const string ObjectName = "KeptRunKeeper";

        /// <summary>Seconds of riding between two times.</summary>
        public const float Every = 5f;

        private static KeptRunKeeper s_keeper;

        private float _next;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_keeper = null;
        }

        /// <summary>Make it, unless there is one already.</summary>
        public static void Ensure()
        {
            if (s_keeper == null) s_keeper = new GameObject(ObjectName).AddComponent<KeptRunKeeper>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            KeptRunStore.WatchPage(gameObject.name);
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing)
            {
                // Nothing changes while the run is paused, and pausing it has written it down
                _next = Time.unscaledTime + Every;
                return;
            }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Every;
            game.KeepRunInPassing();
        }

        /// <summary>The page is being hidden or closed: called by the page (KeptRun.jslib), between two frames.</summary>
        public void PageHidden()
        {
            Keep();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Keep();
        }

        private void OnApplicationQuit()
        {
            Keep();
        }

        private static void Keep()
        {
            if (GameManager.Instance != null) GameManager.Instance.KeepRun();
        }
    }
}
