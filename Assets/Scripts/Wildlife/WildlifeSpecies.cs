using UnityEngine;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One kind of animal on the mountain (the birds, the elk, the foxes, the bear, the rabbits, the owls, the dog): it places its
    /// animals, runs them and takes them away again. The WildlifeDirector owns one of each and
    /// calls them from its own Update, so they all share its view of the rider, the terrain, the
    /// camera and the fog. A species that throws is switched off on its own (one warning); the
    /// others carry on.
    /// </summary>
    public abstract class WildlifeSpecies
    {
        protected WildlifeSpecies(WildlifeDirector director)
        {
            Director = director;
        }

        /// <summary>The director, for the rider, the ground, the view and the shared services.</summary>
        protected WildlifeDirector Director { get; }

        /// <summary>Its name in a warning ("Birds", "Elk", ...).</summary>
        public abstract string Name { get; }

        /// <summary>How many of its animals (flocks, herds) are out on the slope.</summary>
        public abstract int ActiveCount { get; }

        /// <summary>
        /// One frame of a run (dt clamped to 0.1 s): place new animals (only while
        /// Director.Spawning), think, move, pose, and take away the ones that are done.
        /// </summary>
        internal abstract void Tick(float dt);

        /// <summary>
        /// The run is over (the results are up): animals already out carry on with what they were
        /// doing, quietly. Place nothing, pay nothing, raise nothing.
        /// </summary>
        internal virtual void Coast(float dt)
        {
        }

        /// <summary>The world moved by delta (CourseOrigin): every animal out, and every place remembered, goes with it.</summary>
        internal abstract void Shift(Vector3 delta);

        /// <summary>Every animal gone at once (ClearAll, a failure).</summary>
        internal abstract void DespawnAll();

        /// <summary>
        /// A run starts, or the game is back at the title: every animal gone and the run's own
        /// state (schedules, counters, what has been seen) back at its start.
        /// </summary>
        internal virtual void ResetRun()
        {
            DespawnAll();
        }

        /// <summary>
        /// The rider has a look round for kinds of animal not seen yet (WildlifeSpotting): call
        /// eyes.Look for every animal that is out, with where its head is.
        /// </summary>
        internal virtual void Show(WildlifeSpotting eyes)
        {
        }

        /// <summary>
        /// Build one thing ahead of time (a body, a mesh) at a quiet moment, so the first animal
        /// mid-run costs no more than a spawn. True when there is nothing left to build.
        /// </summary>
        internal virtual bool WarmUp()
        {
            return true;
        }
    }
}
