using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Puts up a course section's banner (THE COULOIR, TREE LINE, MOGULS) once each time the rider
    /// rides into one, in every mode. CourseBanner says when one is due. It waits while another
    /// line is up, so it never cuts a time of day's banner or the Sasquatch's line short, and is
    /// tried again every frame until 400 m into its section. A dogsled race names each section with its split instead.
    /// </summary>
    public class CourseAnnouncer : MonoBehaviour
    {
        private Transform _rider;
        private int _lastShown = -1;

        /// <summary>True once SetPlayer has been given a rider.</summary>
        public bool HasPlayer => _rider != null;

        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
            }
        }

        private void HandleRunStarted()
        {
            _lastShown = -1;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || _rider == null || gm.CurrentState != GameState.Playing || gm.CurrentMode == GameMode.DogSled) return;

            HUDController hud = HUDController.Instance;
            if (hud == null || hud.IsAnnouncing) return;

            if (CourseBanner.TryGetDue(CourseOrigin.CourseZ(_rider.position.z), _lastShown, out CourseSection section, out int key)
                && hud.AnnounceAs(AnnounceSource.Course, CourseMap.Title(section), CourseBanner.Subtitle(section),
                    CourseBanner.Seconds, Color.white))
            {
                _lastShown = key;
            }
        }
    }
}
