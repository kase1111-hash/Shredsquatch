using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Lifts;
using Shredsquatch.Modes;
using Shredsquatch.Sasquatch;
using Shredsquatch.Slalom;
using Shredsquatch.Terrain;
using Shredsquatch.Town;

namespace Shredsquatch.Audio
{
    // The chase's, the slalom's, the town's and the lifts' news, heard through their events (the
    // raisers never call the audio themselves): the Sasquatch's fading howl as it loses the
    // trail, a missed gate's buzz and the finish, the horns and the plows' scrape from where they
    // are, the hops and close calls, and the bells over the town's streets. The town's clips are
    // rendered when the rider first gets there, and the light show's carol on the way to it.
    public partial class GameAudioDirector
    {
        private const float HornVolume = 0.9f;
        private const float HornMinDistance = 8f;
        private const float HornMaxDistance = 120f;
        private const float PlowHornPitch = 0.8f;      // a plow's horn is deeper
        private const float ScrapeVolume = 0.8f;
        private const float ScrapeMinDistance = 10f;
        private const float ScrapeMaxDistance = 140f;
        private const float ScrapeRepeatGap = 1.2f;

        private bool _hearingTown;
        private float _bellTimer = TownSounds.FirstBell;
        private int _bells;
        private int _bellSeed = 1;
        private bool _townClipsAsked;

        private void HearTown()
        {
            if (_hearingTown) return;
            ChaseEvents.Happened += HandleChaseNews;
            SlalomEvents.OnNews += HandleSlalomNews;
            TrafficEvents.OnNews += HandleTrafficNews;
            LiftEvents.OnNews += HandleLiftNews;
            RescueEvents.OnNews += HandleRescueNews;
            HearDogRace(true);
            _hearingTown = true;
        }

        private void StopHearingTown()
        {
            if (!_hearingTown) return;
            ChaseEvents.Happened -= HandleChaseNews;
            SlalomEvents.OnNews -= HandleSlalomNews;
            TrafficEvents.OnNews -= HandleTrafficNews;
            LiftEvents.OnNews -= HandleLiftNews;
            RescueEvents.OnNews -= HandleRescueNews;
            HearDogRace(false);
            _hearingTown = false;
        }

        /// <summary>
        /// The Sasquatch, before it comes (FirstSigns): its howl from far up the slope behind the rider, dull with the
        /// distance, or its roar from nearer by. Quieter than the one it comes with, which fills the valley.
        /// </summary>
        public void RoarFromBehind(Vector3 rider, bool near)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null || !IsRiding() || _falling) return;

            float behind = near ? SignNearBehind : SignFarBehind;
            audio.PlayAt(near ? SoundId.SasquatchRoar : SoundId.EscapeRoar, rider + new Vector3(0f, 0.25f * behind, -behind), 1f, 1f,
                SignFullWithin, SignSilentFrom);
        }

        // m: how far up the slope the two signs' roars are, and where a sound of theirs starts to fade and is gone:
        // the rider hears about a third of the far one and 0.6 of the near one, and rides on out of it
        private const float SignFarBehind = 210f, SignNearBehind = 130f;
        private const float SignFullWithin = 30f, SignSilentFrom = 300f;

        private void HandleChaseNews(ChaseNews news)
        {
            if (!IsRiding() || _falling) return;

            // It is far behind: heard at the listener, not from where it stands. Its roar on a
            // spawn comes from OnSpawn (HandleSasquatchSpawn)
            if (news.Moment == ChaseMoment.Escaped || news.Moment == ChaseMoment.GaveUp) Play(SoundId.EscapeRoar, 0.8f);

            // Ten more kilometres, paid
            else if (news.Moment == ChaseMoment.SteppedUp) Play(SoundId.NewBest);
        }

        // A ski rescue: the sled goes on with a click and a chime, a skier brought in gets a fanfare
        private void HandleRescueNews(RescueNews news)
        {
            if (!IsRiding() || _falling) return;

            switch (news.Moment)
            {
                case RescueMoment.PickedUp:
                    Play(SoundId.PerfectPop, 0.8f);
                    break;
                case RescueMoment.Delivered:
                    Play(SoundId.NewBest, 0.9f);
                    break;
                case RescueMoment.Missed:
                    Play(SoundId.GateMiss, 0.7f);
                    break;
            }
        }

        private void HandleSlalomNews(SlalomNews news)
        {
            if (!IsRiding() || _falling) return;

            // A passed gate rings through HandleTargetScored, up the ladder
            switch (news.Moment)
            {
                case SlalomMoment.GateMissed:
                    Play(SoundId.GateMiss);
                    break;
                case SlalomMoment.Finished:
                    Play(news.Clean ? SoundId.TrickBig : SoundId.TrickSmall);
                    break;
            }
        }

        private void HandleTrafficNews(TrafficNews news)
        {
            if (news.Moment == TrafficMoment.TownEntered) PrepareTownClips();
            if (!IsRiding() || _falling) return;

            AudioManager audio = AudioManager.Instance;
            switch (news.Moment)
            {
                case TrafficMoment.Horn:
                    if (audio != null)
                    {
                        float pitch = (news.IsPlow ? PlowHornPitch : 1f) * Random.Range(0.95f, 1.05f);
                        audio.PlayAt(SoundId.CarHorn, new Vector3(news.X, news.Y, news.Z), HornVolume, pitch,
                            HornMinDistance, HornMaxDistance);
                    }
                    break;
                case TrafficMoment.PlowScrape:
                    if (audio != null)
                    {
                        audio.PlayAt(SoundId.PlowScrape, new Vector3(news.X, news.Y, news.Z), ScrapeVolume, 1f,
                            ScrapeMinDistance, ScrapeMaxDistance, ScrapeRepeatGap);
                    }
                    break;
                case TrafficMoment.CarHop:
                case TrafficMoment.PlowHop:
                    Play(SoundId.TrickSmall);
                    break;
                case TrafficMoment.CloseCall:
                    Play(SoundId.NearMiss);
                    break;
            }
        }

        private void HandleLiftNews(LiftNews news)
        {
            if (!IsRiding() || _falling) return;

            // A knock off the cable plays the crash's own sounds
            if (news.Moment == LiftMoment.ChairHop || news.Moment == LiftMoment.CabinHop) Play(SoundId.TrickSmall);
        }

        /// <summary>Every frame of a run: in the town, its clips are made (once) and its bells ring now and then.</summary>
        private void UpdateTown(float dt)
        {
            if (_physics == null || _falling) return;

            double z = CourseOrigin.CourseZ(_physics.transform.position.z);
            if (CourseMap.SectionAt(z) != CourseSection.Town)
            {
                _bellTimer = TownSounds.FirstBell;
                return;
            }

            PrepareTownClips();
            _bellTimer -= dt;
            if (_bellTimer > 0f) return;

            Play(SoundId.TownBells, TownSounds.BellVolume);
            _bellTimer = TownSounds.NextBellGap(_bellSeed, _bells);
            _bells = _bells < int.MaxValue ? _bells + 1 : 0;
        }

        /// <summary>Every frame of a run: the light show's carol is made on the way down to it, and heard in it (UpdateMusic).</summary>
        private void UpdateLightShow(AudioManager audio)
        {
            if (_physics == null || _falling) return;

            double z = CourseOrigin.CourseZ(_physics.transform.position.z);
            _inLightShow = LightShowSounds.Hears(z);
            if (LightShowSounds.IsNear(z)) audio.PrepareCarol();
        }

        private bool _inLightShow;

        private void PrepareTownClips()
        {
            if (_townClipsAsked || AudioManager.Instance == null) return;
            _townClipsAsked = true;
            AudioManager.Instance.PrepareTownClips();
        }

        // A run's bells start afresh, in the course's own order
        private void ResetTown()
        {
            _bellTimer = TownSounds.FirstBell;
            _bells = 0;
            _inLightShow = false;
            TerrainGenerator terrain = FindAnyObjectByType<TerrainGenerator>();
            _bellSeed = terrain != null ? terrain.Seed : 1;
        }
    }
}
