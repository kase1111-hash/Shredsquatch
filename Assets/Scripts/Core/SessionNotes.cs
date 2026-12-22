using System;
using UnityEngine;
using Shredsquatch.Player;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Every two seconds, tells the page around a web build what the game is doing. A browser that
    /// runs out of memory closes the page without a word, so the page's crash log can only show
    /// what was written down before. Does nothing in the Editor or a player of its own.
    /// </summary>
    public sealed class SessionNotes : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        private float _next;
        private SnowboardPhysics _rider;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + SessionNote.Every;
            WebPage.Note(Line());
        }

        private string Line()
        {
            GameManager game = GameManager.Instance;
            if (_rider == null) _rider = FindObjectOfType<SnowboardPhysics>();
            string[] names = QualitySettings.names;
            int level = QualitySettings.GetQualityLevel();

            return SessionNote.Line(
                game != null ? game.CurrentState.ToString() : "no game",
                game != null ? game.CurrentMode.ToString() : "",
                game != null ? game.RunMetres : 0.0,
                _rider != null ? _rider.CurrentSpeedKmh : 0.0,
                Time.realtimeSinceStartupAsDouble,
                Screen.width, Screen.height,
                GameSettings.SmoothEdges,
                level >= 0 && level < names.Length ? names[level] : "quality " + level,
                GC.GetTotalMemory(false));
        }
#endif
    }
}
