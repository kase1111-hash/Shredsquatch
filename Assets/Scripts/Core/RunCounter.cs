using Shredsquatch.Slalom;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Counts what the animals and the slaloms report into the run being ridden, for the receipt
    /// and the credits. The GameManager owns the one there is. Bears, gates and everything else
    /// that pays points are counted with their points (RunStats.TimesFrom).
    /// </summary>
    public sealed class RunCounter
    {
        private GameManager _manager;

        /// <summary>Start counting for this manager's runs. Stop must follow: the events are static.</summary>
        public void Listen(GameManager manager)
        {
            Stop();
            _manager = manager;
            WildlifeEvents.Happened += HandleWildlife;
            SlalomEvents.OnNews += HandleSlalom;
        }

        public void Stop()
        {
            if (ReferenceEquals(_manager, null)) return;
            _manager = null;
            WildlifeEvents.Happened -= HandleWildlife;
            SlalomEvents.OnNews -= HandleSlalom;
        }

        private void HandleWildlife(WildlifeNews news)
        {
            RunStats run = _manager != null ? _manager.LiveRun : null;
            if (run == null) return;

            if (news.Moment == WildlifeMoment.FlockFlushed) run.Flocks++;
            else if (news.Moment == WildlifeMoment.HerdScattered) run.Herds++;
            else if (news.Moment == WildlifeMoment.FoxBolted) run.Foxes++;
        }

        private void HandleSlalom(SlalomNews news)
        {
            RunStats run = _manager != null ? _manager.LiveRun : null;
            if (run == null || news.Moment != SlalomMoment.Finished) return;

            run.Slaloms++;
            if (news.Clean) run.CleanSlaloms++;
        }
    }
}
