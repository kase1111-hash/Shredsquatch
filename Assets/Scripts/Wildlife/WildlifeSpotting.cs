using System;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The rider's eyes for animals: five times a second it asks the species to show what they
    /// have out (WildlifeSpecies.Show), looks whether one of a kind not seen yet is in plain view,
    /// and puts new kinds on the list (SpottingBook), in PlayerPrefs (SpottingRules.Keys, which the
    /// account carries too) and on the HUD (RideNews). Once all eight are on it, it rests for good.
    ///
    /// A new species needs one line in its own Show: eyes.Look(kind, where its head is) for every
    /// one that is out; and its moments a case in SpottingRules.Met, if meeting it is seeing it.
    /// </summary>
    public sealed class WildlifeSpotting
    {
        private readonly WildlifeDirector _director;
        private readonly SpottingBook _book = new SpottingBook();
        private float _sinceLook;
        private bool _open;
        private bool _listening;

        /// <summary>A new kind is on the list: how many there are on it now. Subscribers must unsubscribe in OnDestroy.</summary>
        public static event Action<AnimalKind, int> Spotted;

        // With domain reload off in the editor, statics outlive the objects that subscribed
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Spotted = null;
        }

        internal WildlifeSpotting(WildlifeDirector director)
        {
            _director = director;
        }

        /// <summary>The kinds seen so far, a bit each (1 &lt;&lt; AnimalKind).</summary>
        public int Seen => _book.Seen;

        #region What is kept

        /// <summary>The kinds this browser's rider has seen, a bit each.</summary>
        public static int Load()
        {
            int seen = 0;
            for (int i = 0; i < SpottingRules.KindCount; i++)
            {
                if (PlayerPrefs.GetInt(SpottingRules.Keys[i], 0) != 0) seen |= 1 << i;
            }
            return seen;
        }

        /// <summary>Nothing seen yet (resetting the achievements, tests).</summary>
        public static void Forget()
        {
            for (int i = 0; i < SpottingRules.KindCount; i++) PlayerPrefs.DeleteKey(SpottingRules.Keys[i]);
        }

        private static void Keep(int seen)
        {
            for (int i = 0; i < SpottingRules.KindCount; i++)
            {
                if ((seen & (1 << i)) != 0) PlayerPrefs.SetInt(SpottingRules.Keys[i], 1);
            }
            PlayerPrefs.Save();
        }

        #endregion

        internal void Listen()
        {
            if (_listening) return;
            _listening = true;
            WildlifeEvents.Happened += HandleNews;
        }

        internal void Close()
        {
            if (!_listening) return;
            _listening = false;
            WildlifeEvents.Happened -= HandleNews;
        }

        /// <summary>A run starts, or is over: the list is read again at the next frame of a run (the account may have brought more).</summary>
        internal void ResetRun()
        {
            _open = false;
            _sinceLook = 0f;
        }

        /// <summary>One frame of a run, after the animals have moved.</summary>
        internal void Tick(float dt, WildlifeSpecies[] species, bool[] speciesOff)
        {
            Open();
            if (_book.IsFull) return;

            int before = _book.Seen;
            _sinceLook += dt;
            if (_sinceLook >= SpottingRules.LookInterval && before != SpottingRules.All)
            {
                if (_director.ViewCamera != null)
                {
                    for (int i = 0; i < species.Length; i++)
                    {
                        if (!speciesOff[i]) species[i].Show(this);
                    }
                }
                _book.EndLook(_sinceLook);
                _sinceLook = 0f;
                if (_book.Seen != before) Keep(_book.Seen);
            }

            if (!_book.TryAnnounce(dt, out AnimalKind kind, out int count)) return;
            RideNews.Raise(new RideNote(RideNoteKind.AnimalSpotted, SpottingRules.Line(kind, count)));
            Spotted?.Invoke(kind, count);
        }

        private void Open()
        {
            if (_open) return;
            _open = true;
            _book.Open(Load());
        }

        /// <summary>An animal of this kind is out, its head (or the middle of it) at at: is it in plain sight?</summary>
        internal void Look(AnimalKind kind, Vector3 at)
        {
            if (_book.Wants(kind) && Sees(kind, at)) _book.Sight(kind);
        }

        /// <summary>This look has nothing to gain from this kind: a species with many animals can save itself the trouble.</summary>
        internal bool Wants(AnimalKind kind)
        {
            return _book.Wants(kind);
        }

        // In view, near enough, out of the fog, and nothing between
        private bool Sees(AnimalKind kind, Vector3 at)
        {
            Camera camera = _director.ViewCamera;
            if (camera == null) return false;

            Vector3 eye = camera.transform.position;
            Vector3 way = at - eye;
            float distance = way.magnitude;
            if (distance > SpottingRules.RangeOf(kind)) return false;
            if (_director.ViewDepth(at) > SpottingRules.FogShare * _director.FogHidden) return false;

            Vector3 screen = camera.WorldToViewportPoint(at);
            const float half = 0.5f * SpottingRules.ScreenShare;
            if (screen.z <= 0f || Mathf.Abs(screen.x - 0.5f) > half || Mathf.Abs(screen.y - 0.5f) > half) return false;
            if (distance <= SpottingRules.StopShort) return true;

            if (_director.BehindRise(at, 0f)) return false;
            Vector3 end = at - way * (SpottingRules.StopShort / distance);
            return !_director.IsSolidBetween(eye, end, 0.05f);
        }

        // The rider had to do with it: seen, however briefly. Only noted here (the list is read out in Tick), as this is inside somebody's news
        private void HandleNews(WildlifeNews news)
        {
            if (!_open || !_director.Playing) return;
            float distance = Vector3.Distance(news.Position, _director.RiderPosition);
            if (!SpottingRules.Met(news.Moment, news.WasHidden, out AnimalKind kind)
                && !SpottingRules.MetClose(news.Moment, news.Animal, distance, out kind)) return;
            if (_book.Add(kind)) Keep(_book.Seen);
        }
    }
}
