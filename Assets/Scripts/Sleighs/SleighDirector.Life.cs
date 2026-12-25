using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Npc;
using Shredsquatch.Toys;
using Shredsquatch.Tracks;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// What a sleigh leaves in the snow, and what is heard and said from it: the runners' marks and the first pair's prints,
    /// the bells, a snort, the lines. Marks and listeners belong to others, so a fault there only leaves it silent.
    /// </summary>
    public sealed partial class SleighDirector
    {
        // The bells ring on as long as the team goes: the clip is four steps of the trot, and rings out over the next one's start
        private const float BellSeconds = 4f * SoundSynth.TrotSeconds, BellVolume = 0.55f, BellReach = 85f, SnortReach = 45f;
        private const float HearingRange = 45f, BubbleSeconds = 2.5f, BubbleHeight = 1.75f;

        /// <summary>The runners' marks last longer than a skier's: there are few of them, and they lead the eye to the sleigh.</summary>
        private const float RunnerLife = 26f, RunnerStrength = 0.72f, PrintLife = 18f;

        private readonly NpcLineGate _ownGate = new NpcLineGate();
        private readonly int[] _lastLine = new int[4 * PersonLines.MomentCount];
        private int _stroke = -1;
        private bool _muted, _markless, _asking;
        private float _nextBell, _nextSnort, _askUntil, _spokeAt = NpcLineGate.Never;
        private SleighRider _speaker;
        private PersonMoment _moment;

        private void PrepareSounds()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PrepareSleighClips();
        }

        private void ResetLines()
        {
            for (int i = 0; i < _lastLine.Length; i++) _lastLine[i] = -1;
            _asking = false;
            _spokeAt = NpcLineGate.Never;
        }

        #region In the snow

        private void LeaveMarks()
        {
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (_markless || tracks == null) return;
            try
            {
                if (_stroke < 0) _stroke = tracks.OpenStroke(TrackProfile.NpcMinSpacing, TrackProfile.NpcMaxSpacing);
                Vector3 origin = _out.transform.position;
                SleighFrame frame = _out.Frame;
                // From under the back of the runners, so that the marks come out behind it
                Vector3 at = origin + SleighOutfit.ToUnity(frame.Point(new Vec3(0f, 0f, SleighRig.RunnerBack)));
                var look = new TrackLook(TrackKind.Runners, 2f * (SleighRig.RunnerHalf + TrackProfile.SkiGroove), RunnerStrength, 0f, RunnerLife);
                if (_stroke >= 0) tracks.Mark(_stroke, at, _out.Yaw, look, true);

                // The first pair's prints only: whoever follows goes over them anyway
                CritterSize size = CritterSize.Of(CritterKind.Reindeer);
                int first = 2 * (_out.Pairs - 1);
                for (int d = first; d < first + 2; d++)
                {
                    CritterPose pose = _out.Team.Pose(d);
                    for (int i = 0; i < pose.FootfallCount; i++)
                    {
                        Vector3 foot = origin + SleighOutfit.ToUnity(_out.DeerFrame(d).Point(pose.Footfall(i)));
                        tracks.Stamp(foot, _out.Yaw, size.PrintLength, size.PrintWidth, TrackKind.Print, 0.7f, PrintLife);
                    }
                }
            }
            catch (Exception e)
            {
                _markless = true;
                Debug.LogWarning("[SleighDirector] Runners' marks switched off after an error: " + e.Message);
            }
        }

        private void LiftRunners()
        {
            if (_stroke >= 0 && SnowTrackSystem.Instance != null) SnowTrackSystem.Instance.CloseStroke(_stroke);
            _stroke = -1;
        }

        // Snow thrown up where somebody ran into it
        private void Puff(Vector3 at)
        {
            if (NpcDirector.Instance == null) return;
            NpcDirector.Instance.Splat(new ShotInfo(AmmoKind.Snowball, at, Vector3.up, Vector3.up, 0f, Color.white, at - Vector3.up), _out.Velocity);
        }

        #endregion

        #region Heard

        private void Ring(float now)
        {
            if (_drive.Speed > 0.8f && now >= _nextBell)
            {
                _nextBell = now + BellSeconds;
                Play(SoundId.SleighBells, BellVolume * Mathf.Lerp(0.5f, 1f, _drive.Speed / SleighDrive.RideSpeed), 0.97f + 0.06f * Next01(), BellReach);
            }
            // Waiting, they blow now and then
            if (_drive.Speed <= 0.1f && now >= _nextSnort) Snort(now);
        }

        private void Snort(float now)
        {
            _nextSnort = now + 5f + 6f * Next01();
            Play(SoundId.ElkSnort, 0.6f, 1.05f + 0.15f * Next01(), SnortReach);
        }

        private void Play(SoundId id, float volume, float pitch, float reach)
        {
            if (_muted || _quiet || AudioManager.Instance == null || IsAway(reach)) return;
            try
            {
                AudioManager.Instance.Follow(AudioManager.Instance.PlayAt(id, TeamAt(), volume, pitch, 7f, reach), _out.transform);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        private Vector3 TeamAt() => _out.transform.position + SleighOutfit.ToUnity(_out.PairFrame(0).At) + Vector3.up;

        private bool IsAway(float reach) => (TeamAt() - _riderPosition).sqrMagnitude > reach * reach;

        private void ThudSound(Vector3 at, float volume) => Sound(ToyCue.SnowballHit, at, volume);

        private void Sound(ToyCue cue, Vector3 at, float volume)
        {
            if (_muted || _quiet) return;
            try
            {
                ToyAudio.PlayAt(cue, at, volume);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        private void Mute(Exception e)
        {
            _muted = true;
            Debug.LogWarning("[SleighDirector] The sleighs' voices and sounds switched off after an error: " + e.Message);
        }

        #endregion

        #region Manners and words

        // Everybody waves once at a rider who comes by, one after the other, and one of them says something
        private void Greet(float now)
        {
            if ((_riderPosition - _out.transform.position).sqrMagnitude > WaveRange * WaveRange) return;
            bool first = false;
            for (int i = 0; i < _out.RiderCount; i++)
            {
                SleighRider rider = _out.RiderAt(i);
                if (!rider.IsIn || rider.Greeted) continue;
                rider.Greeted = true;
                rider.Do(NpcGesture.Wave, 2f + 0.8f * i, now);
                first = true;
            }
            if (first) Ask(PersonMoment.Hello, now);
        }

        private void Everybody(PersonMoment moment, NpcGesture gesture, float seconds, float now)
        {
            for (int i = 0; i < _out.RiderCount; i++)
            {
                SleighRider rider = _out.RiderAt(i);
                // Somebody has to hold the reins
                if (!rider.IsIn || (gesture == NpcGesture.Cheer && rider.Cast == SleighCast.Driver)) continue;
                rider.Do(gesture, seconds, now);
            }
            Ask(moment, now);
        }

        /// <summary>A throw found the team, or the people behind it.</summary>
        internal void HitBy(in ShotInfo shot, bool team)
        {
            float now = Time.time;
            if (NpcDirector.Instance != null) NpcDirector.Instance.Splat(shot, _out.Velocity);
            Sound(ToyAudio.HitOf(shot.Ammo), shot.Point, 0.6f);
            if (team) Snort(now);
            else Everybody(PersonMoment.Snowball, NpcGesture.Flinch, 0.45f, now);
        }

        private NpcLineGate Gate => NpcDirector.Instance != null ? NpcDirector.Instance.Gate : _ownGate;

        private void Ask(PersonMoment moment, float now)
        {
            // Whoever talks for them all: mostly the one at the reins
            int most = 0;
            for (int i = 0; i < _out.RiderCount; i++) if (_out.RiderAt(i).IsIn) most = i;
            int pick = most == 0 || Next01() < (_drive.Ride.Santa ? 0.8f : 0.45f) ? 0 : 1 + (int)(Next01() * most);
            _speaker = _out.RiderAt(Mathf.Min(pick, most));
            _moment = moment;
            _asking = _speaker.IsIn;
            _askUntil = now + NpcLineGate.WaitSeconds;
        }

        private void Speak(float now)
        {
            if (!_asking) return;
            if (now > _askUntil || _quiet || _speaker == null || !_speaker.IsIn || (_riderPosition - _out.transform.position).sqrMagnitude > HearingRange * HearingRange)
            {
                _asking = false;
                return;
            }
            if (!Gate.IsOpen(now, _spokeAt)) return;
            _asking = false;

            int slot = (int)_speaker.Cast * PersonLines.MomentCount + (int)_moment;
            int pick = NpcLines.Pick(SleighLines.Count(_speaker.Cast, _moment), Next01(), _lastLine[slot]);
            if (pick < 0) return;
            _lastLine[slot] = pick;
            Gate.Spoke(now);
            _spokeAt = now;
            if (_muted) return;
            try
            {
                ShoutMood mood = _moment == PersonMoment.Hello ? ShoutMood.Chatter : ShoutMood.Cheer;
                ToyEvents.Shout(new ShoutInfo(_speaker.Body, SleighLines.Get(_speaker.Cast, _moment, pick), mood, _speaker.Tint, BubbleHeight * _speaker.Size, BubbleSeconds));
                ToyAudio.Shout(_speaker.Body.position + Vector3.up * _speaker.Size, _speaker.Voice, mood);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        #endregion
    }
}
