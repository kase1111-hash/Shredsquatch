using Shredsquatch.Core;

namespace Shredsquatch.Sasquatch
{
    /// <summary>What a banana does to it: no daze and no points for anybody, it loses its temper.</summary>
    public partial class SasquatchAI
    {
        private readonly AngerWindow _anger = new AngerWindow();

        /// <summary>Raised when it loses its temper, and again for a later hit once that roar is over.</summary>
        public event System.Action OnAngered;

        /// <summary>A banana hit it a moment ago: it is faster for that, and looks it.</summary>
        public bool IsAngry => _isActive && _anger.On;

        /// <summary>
        /// A banana hit it. Unlike a daze this takes every time, dazed or not, and starts its few seconds over.
        /// Returns whether it was there to be hit: on the hunt, in a run.
        /// </summary>
        public bool Anger()
        {
            if (!_isActive || !isActiveAndEnabled) return false;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return false;
            if (_anger.Start()) SafeExecution.TryInvoke(OnAngered, "SasquatchAI.OnAngered");
            return true;
        }

        /// <summary>
        /// The pace of its temper (m/s), held to what its difficulty and the distance let it run at all:
        /// ChaseRules.TopPace, and the tuning's own limit at a rider who is down.
        /// </summary>
        private float Hurried(float pace)
        {
            if (!_anger.On) return pace;
            float most = ChaseRules.TopPace(RunKm());
            if (RiderDown() && _tuning.DownPaceMost < most) most = _tuning.DownPaceMost;
            return _anger.Hurry(pace, most);
        }
    }
}
