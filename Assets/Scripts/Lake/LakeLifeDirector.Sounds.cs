using System;
using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Npc;
using Shredsquatch.Toys;

namespace Shredsquatch.Lake
{
    /// <summary>
    /// What is heard and said on the ice: blades, sticks, the puck, the goal horn, a puff of snow and the lines. The
    /// listeners belong to others, so a fault there only makes the lake quiet.
    /// </summary>
    public sealed partial class LakeLifeDirector
    {
        private bool _muted;
        private float _nextScrape;

        private void PrepareSounds()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PrepareLakeLifeClips();
        }

        /// <summary>A line for a cast at a moment, never the one just heard.</summary>
        internal string PickLine(LakeCast cast, LakeMoment moment)
        {
            int slot = (int)cast * LakeLines.MomentCount + (int)moment;
            int pick = NpcLines.Pick(LakeLines.Count(cast, moment), Next01(), _lastLine[slot]);
            if (pick < 0) return null;
            _lastLine[slot] = pick;
            return LakeLines.Line(cast, moment, pick);
        }

        internal void Say(in ShoutInfo shout, Vector3 from, int voice)
        {
            if (_muted) return;
            try
            {
                ToyEvents.Shout(shout);
                ToyAudio.Shout(from, voice, shout.Mood);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        internal void Sound(ToyCue cue, Vector3 at, float volume)
        {
            if (_muted || _quiet || volume <= 0.01f) return;
            try
            {
                ToyAudio.PlayAt(cue, at, volume);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        private void ThudSound(Vector3 at, float volume)
        {
            Sound(ToyCue.SnowballHit, at, volume);
        }

        private void PlayAt(SoundId id, Vector3 at, float volume, float pitch, float reach)
        {
            if (_muted || _quiet || AudioManager.Instance == null || (at - _riderPosition).sqrMagnitude > reach * reach) return;
            try
            {
                AudioManager.Instance.PlayAt(id, at, volume, pitch, 6f, reach);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        private void GameSound(in HockeyNews news, Vector3 at)
        {
            float vary = 0.94f + 0.12f * Next01();
            switch (news.Moment)
            {
                case HockeyMoment.Pass:
                case HockeyMoment.Steal:
                case HockeyMoment.FaceOff:
                    PlayAt(SoundId.StickTap, at, LakeLifeSounds.TapVolume, vary, LakeLifeSounds.TapReach);
                    break;
                case HockeyMoment.Catch:
                    PlayAt(SoundId.StickTap, at, LakeLifeSounds.TapVolume * 0.6f, vary * 0.85f, LakeLifeSounds.TapReach);
                    break;
                case HockeyMoment.Shot:
                case HockeyMoment.Kick:
                    PlayAt(SoundId.PuckHit, at, LakeLifeSounds.HitVolume, vary, LakeLifeSounds.HitReach);
                    break;
                case HockeyMoment.Save:
                    PlayAt(SoundId.PuckHit, at, LakeLifeSounds.HitVolume, vary * 0.78f, LakeLifeSounds.HitReach);
                    break;
                case HockeyMoment.Boards:
                    PlayAt(SoundId.PuckHit, at, LakeLifeSounds.HitVolume * 0.45f, vary * 0.7f, LakeLifeSounds.HitReach);
                    break;
                case HockeyMoment.Goal:
                    PlayAt(SoundId.GoalHorn, at, LakeLifeSounds.HornVolume, 1f, LakeLifeSounds.HornReach);
                    break;
            }
        }

        // The nearest who is going at a pace is heard to push
        private void Scrapes(float now)
        {
            if (now < _nextScrape) return;
            _nextScrape = now + LakeLifeSounds.ScrapeGap * (0.8f + 0.5f * Next01());
            LakeActor nearest = null;
            float reach = LakeLifeSounds.ScrapeReach, pace = 0f;
            for (int i = 0; i < _count; i++)
            {
                SkateBody body = _slots[i].Body;
                LakeActor actor = _slots[i].Actor;
                if (!actor.IsShown || !body.InControl || body.Speed < 1.2f || actor.RiderDistance >= reach) continue;
                nearest = actor;
                reach = actor.RiderDistance;
                pace = body.Speed;
            }
            if (nearest == null) return;
            PlayAt(SoundId.SkateScrape, nearest.transform.position, LakeLifeSounds.ScrapeVolume * Mathf.Clamp01(0.4f + pace * 0.12f), 0.9f + 0.25f * Next01(),
                LakeLifeSounds.ScrapeReach);
        }

        private void Mute(Exception e)
        {
            _muted = true;
            Report("The lake's voices and sounds switched off after an error: ", e);
        }

        /// <summary>What a throw knocks off somebody: the riders' own puff.</summary>
        internal void Splat(in ShotInfo shot)
        {
            if (NpcDirector.Instance != null) NpcDirector.Instance.Splat(shot, Vector3.zero);
        }

        // Snow thrown up where somebody goes over
        private void Puff(Vector3 at, Vector3 velocity)
        {
            Splat(new ShotInfo(AmmoKind.Snowball, at, Vector3.up, Vector3.up, 0f, Color.white, at - velocity.normalized));
        }
    }
}
