namespace Shredsquatch.Core
{
    /// <summary>What the engine is told so that it draws no more than the limit: these two numbers go together.</summary>
    public readonly struct FramePlan
    {
        /// <summary>QualitySettings.vSyncCount: one frame for this many of the screen's own, 0 for no waiting on the screen.</summary>
        public readonly int VSyncCount;

        /// <summary>Application.targetFrameRate, or -1 where the screen keeps the time.</summary>
        public readonly int TargetFrameRate;

        public FramePlan(int vSyncCount, int targetFrameRate)
        {
            VSyncCount = vSyncCount;
            TargetFrameRate = targetFrameRate;
        }
    }
}
