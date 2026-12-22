using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Keeps the game to the frame rate limit picked in Settings (GameSettings.FrameRateLimit, 60
    /// until the player picks another), and is the only thing that does. Made by SceneInitializer
    /// with the scene, and puts back what it found when it goes, so nothing it set outlives it.
    /// </summary>
    public sealed class FrameRateLimiter : MonoBehaviour
    {
        // The screen can change (a window dragged to another one) and a change of quality level puts
        // its own vSyncCount back, so both are looked at again this often (real seconds)
        private const float CheckSeconds = 1f;

        private int _foundVSyncCount;
        private int _foundTargetFrameRate;
        private float _nextCheck;

        /// <summary>Frames the screen shows a second, 0 where it is not known (in a browser it never is).</summary>
        public static double ScreenRate
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return 0.0;
#else
                // The whole number is near enough (FrameRateRules.Tolerance), and is there in every
                // version of the engine the project is compiled against; refreshRateRatio is not
#pragma warning disable CS0618
                return Screen.currentResolution.refreshRate;
#pragma warning restore CS0618
#endif
            }
        }

        private void Awake()
        {
            _foundVSyncCount = QualitySettings.vSyncCount;
            _foundTargetFrameRate = Application.targetFrameRate;
            GameSettings.Changed += Apply;
            Apply();
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= Apply;
            QualitySettings.vSyncCount = _foundVSyncCount;
            Application.targetFrameRate = _foundTargetFrameRate;
            WebPage.LimitFrames(0);
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + CheckSeconds;
            Apply();
        }

        /// <summary>Tell the engine, or the page in a browser, the limit. Safe to call any time: what is right already is left alone.</summary>
        private void Apply()
        {
            int limit = GameSettings.FrameRateLimit;
#if UNITY_WEBGL && !UNITY_EDITOR
            FramePlan plan = FrameRateRules.PagePlan();
            WebPage.LimitFrames(limit);
#else
            FramePlan plan = FrameRateRules.Plan(limit, ScreenRate, !Application.isMobilePlatform);
#endif
            if (QualitySettings.vSyncCount != plan.VSyncCount) QualitySettings.vSyncCount = plan.VSyncCount;
            if (Application.targetFrameRate != plan.TargetFrameRate) Application.targetFrameRate = plan.TargetFrameRate;
        }
    }
}
