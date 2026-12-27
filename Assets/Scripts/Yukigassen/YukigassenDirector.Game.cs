using System;
using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;
using Shredsquatch.Throwing;
using Shredsquatch.Toys;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Yukigassen
{
    /// <summary>
    /// What the snow gauntlet does with the rider: the game's news turned into swerves, points, words, snow and noise. The listeners
    /// belong to others, so a fault there only makes it quiet.
    /// </summary>
    public sealed partial class YukigassenDirector
    {
        // A hit pushes the board aside at so many m/s and turns its nose so far (degrees); it never leaves less than this speed for it (km/h)
        private const float HitPush = 2.6f, HitTurn = 11f, HitKeepsKmh = 40f;

        // Riding a wall down costs this, and leaves at least this (km/h)
        private const float WallCostKmh = 14f, WallKeepsKmh = 40f;

        // Their arms and their misses are heard from this near (m), and the horn from this
        private const float ThrowReach = 45f, BurstReach = 40f, HornReach = 260f, HornVolume = 0.85f;

        private bool _muted, _aimOpen;

        #region The game

        private void Play(float dt, float now)
        {
            Vector3 from = _riderPosition - _origin;
            float h = from.y + YukigassenLayout.Fall * from.z;
            bool on = h > OnIce && Mathf.Abs(from.x) < IceRiverLayout.SheetHalf, isDown = _crash != null && _crash.IsDown;
            var rider = new YukigassenRider
            {
                U = from.x, W = from.z, H = h, VU = _riderVelocity.x, VW = _riderVelocity.z, On = on, Vulnerable = _crash == null || _crash.Vulnerable
            };
            // Nobody throws at somebody who is down in the snow
            _sim.Step(dt, rider, IsTowing, isDown || BeastIsNear());

            bool near = on && from.z > -BannerAhead && _sim.Counts;
            OpenAim(near);
            if (near && !_announced && _sim.Phase == YukigassenPhase.Waiting) Announce();
            if (on && !_greeted) Greet(now);
            if (_sim.Escape != 0 && _sim.Level.Warns && HUDController.Instance != null)
                HUDController.Instance.ShowHazard(_sim.Escape < 0, _sim.Escape > 0, _sim.Escape < 0 ? HazardText.GoLeft : HazardText.GoRight);

            for (int i = 0; i < _sim.Beats.Count; i++) Tell(_sim.Beats[i], now);
        }

        private bool BeastIsNear()
        {
            return _sasquatch != null && _sasquatch.IsActive && !_sasquatch.IsGone
                && (_sasquatch.transform.position - _riderPosition).sqrMagnitude < BeastReach * BeastReach;
        }

        // The quick throw's help reaches wider while there is somebody on both sides to throw at
        private void OpenAim(bool open)
        {
            if (open == _aimOpen) return;
            _aimOpen = open;
            if (_thrower != null) _thrower.ConeWide = open ? QuickAim.GauntletWide : 1f;
        }

        private void Announce()
        {
            HUDController hud = HUDController.Instance;
            bool truce = IsTowing;
            // Not over the Sasquatch's: again in a moment
            if (hud != null && !hud.AnnounceAs(AnnounceSource.Course, truce ? YukigassenText.TruceTitle : YukigassenText.Title,
                truce ? YukigassenText.TruceSubtitle : YukigassenText.Subtitle, YukigassenText.AheadSeconds, UiFactory.ToColor(UiColors.Ice))) return;
            _announced = true;
        }

        // The first of them the rider comes near has a word for them
        private void Greet(float now)
        {
            YukigassenActor first = FirstStanding();
            if (first == null || first.RiderDistance > YukigassenActor.HearingRange * 0.9f) return;
            _greeted = true;
            first.Ask(IsTowing ? YukigassenTopic.Truce : YukigassenTopic.Here, now);
        }

        private void Tell(in YukigassenBeat beat, float now)
        {
            Vector3 at = _field.At(beat.U, beat.W, beat.H);
            switch (beat.Moment)
            {
                case YukigassenMoment.Started:
                    Horn(at, 1f);
                    break;
                case YukigassenMoment.Thrown:
                    Sound(ToyCue.SnowballThrow, at, 0.75f * Fades(at, ThrowReach));
                    break;
                case YukigassenMoment.RiderHit:
                    TakeHit(beat, at, now);
                    break;
                case YukigassenMoment.CloseCall:
                    Sound(ToyCue.NpcWhoosh, at, 0.7f);
                    if (Next01() < 0.3f && _at[beat.Who] != null) _at[beat.Who].Ask(YukigassenTopic.Missed, now);
                    break;
                case YukigassenMoment.BallEnded:
                    float near = Fades(at, BurstReach);
                    if (near <= 0f) break;
                    Puff(at, Vector3.zero, Vector3.up);
                    Sound(ToyCue.SnowballHit, at, 0.5f * near);
                    break;
                case YukigassenMoment.WallBroken:
                    BreakWall(beat, now);
                    break;
                case YukigassenMoment.Finished:
                    Finish(at, now);
                    break;
            }
        }

        // It turns them aside, the way it flew, and they lose a little; nobody goes over for a snowball
        private void TakeHit(in YukigassenBeat beat, Vector3 at, float now)
        {
            if (_physics != null)
            {
                float kmh = _physics.CurrentSpeedKmh, keep = kmh > HitKeepsKmh ? Mathf.Max(_sim.Level.Keep, HitKeepsKmh / kmh) : 1f;
                _physics.SlipOff(new Vector3(beat.VU >= 0f ? 1f : -1f, 0f, 0f), HitPush, HitTurn, keep);
            }
            Vector3 way = new Vector3(beat.VU, beat.VH, beat.VW).normalized;
            Puff(at, _riderVelocity, way);
            Puff(at + Vector3.up * 0.15f, _riderVelocity, Vector3.up);
            Sound(ToyCue.SnowballHit, at, 1f);
            if (GameFeedback.Instance != null)
            {
                GameFeedback.Instance.TriggerScreenShake(1.4f);
                GameFeedback.Instance.TriggerRumble(0.25f, 0.35f, 0.14f);
            }
            if (HUDController.Instance != null) HUDController.Instance.ShowCallout(YukigassenText.Taken, 0);
            YukigassenActor thrower = _at[beat.Who];
            if (thrower == null) return;
            thrower.Cheer(now, 1.6f);
            thrower.Ask(YukigassenTopic.GotYou, now);
        }

        /// <summary>One of the rider's snowballs found one of them. False when there is nothing to find: they are out, or the run is over.</summary>
        internal bool TakeShot(YukigassenActor actor, in ShotInfo shot)
        {
            if (_failed || !_begun || _quiet || _manager == null || _manager.CurrentState != GameState.Playing) return false;
            int spot = actor.Spot;
            bool counts = _sim.Counts;
            if (!_sim.KnockOut(spot)) return false;

            Splat(shot);
            Sound(ToyAudio.HitOf(shot.Ammo), shot.Point, Mathf.Lerp(0.35f, 0.9f, Fades(shot.Point, 60f)));
            actor.Ask(YukigassenTopic.Hit, Time.time);
            if (!counts) return true;

            _manager.AddBonusScore(YukigassenPay.HitPoints, ScoreSource.GauntletHit);
            if (HUDController.Instance != null)
                HUDController.Instance.ShowBonus(_sim.TeamOut(_layout.Spot[spot].Side) ? YukigassenText.TeamOut : YukigassenText.Landed, YukigassenPay.HitPoints);
            return true;
        }

        private void BreakWall(in YukigassenBeat beat, float now)
        {
            _field.SetWall(beat.Who, false);
            Vector3 wall = _field.At(beat.U, beat.W, 0.5f), along = new Vector3(Mathf.Cos(_layout.Fort[beat.Who].Yaw), 0f, -Mathf.Sin(_layout.Fort[beat.Who].Yaw));
            for (int i = -1; i <= 1; i++) Puff(wall + along * (i * 0.9f), _riderVelocity * 0.5f, Vector3.up);
            Sound(ToyCue.SnowmanTopple, wall, 1f);
            Sound(ToyCue.SnowballHit, wall, 1f);
            if (_crash != null) _crash.Bump(wall, WallCostKmh, WallKeepsKmh);
            if (GameFeedback.Instance != null)
            {
                GameFeedback.Instance.TriggerScreenShake(2.2f);
                GameFeedback.Instance.TriggerRumble(0.5f, 0.3f, 0.2f);
            }
            if (HUDController.Instance != null) HUDController.Instance.ShowCallout(YukigassenText.WallDown, 0);
            for (int i = 0; i < _at.Length; i++)
            {
                if (_at[i] == null || _layout.Spot[i].Fort != beat.Who) continue;
                _at[i].Ask(YukigassenTopic.Wall, now);
                break;
            }
        }

        private void Finish(Vector3 at, float now)
        {
            YukigassenScore score = _sim.Score;
            YukigassenResult result = score.Result;
            Horn(at, result == YukigassenResult.Won ? 1.12f : 0.9f);
            bool paid = _manager.FinishYukigassen(_layout.River, score);
            if (HUDController.Instance != null)
            {
                HUDController.Instance.AnnounceAs(AnnounceSource.Course, YukigassenText.ResultTitle(result),
                    YukigassenText.ResultSubtitle(score, paid ? YukigassenPay.Points(result) : 0, paid ? YukigassenPay.Coins(result) : 0), YukigassenText.ResultSeconds,
                    UiFactory.ToColor(result == YukigassenResult.Won ? UiColors.Gold : result == YukigassenResult.Even ? UiColors.Ice : UiColors.Warning));
            }
            for (int i = 0; i < _at.Length; i++) if (_at[i] != null) _at[i].Cheer(now, 3f);
        }

        // The one furthest up the hill of those who are out and on their feet
        private YukigassenActor FirstStanding()
        {
            YukigassenActor nearest = null;
            float least = float.PositiveInfinity;
            for (int i = 0; i < _at.Length; i++)
            {
                if (_at[i] == null || _sim.Throwers[i].Act == YukigassenAct.Out || _layout.Spot[i].W >= least) continue;
                nearest = _at[i];
                least = _layout.Spot[i].W;
            }
            return nearest;
        }

        #endregion

        #region Snow and noise

        private static void PrepareSounds()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PrepareIceRiverClips();
        }

        /// <summary>A line about something, never the one just heard.</summary>
        internal string PickLine(YukigassenTopic topic)
        {
            int pick = NpcLines.Pick(YukigassenLines.Count(topic), Next01(), _lastLine[(int)topic]);
            if (pick < 0) return null;
            _lastLine[(int)topic] = pick;
            return YukigassenLines.Line(topic, pick);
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

        private void Sound(ToyCue cue, Vector3 at, float volume)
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

        private void Horn(Vector3 at, float pitch)
        {
            if (_muted || AudioManager.Instance == null) return;
            try
            {
                // From the gate overhead
                AudioManager.Instance.PlayAt(SoundId.GauntletHorn, at + Vector3.up * 5f, HornVolume, pitch, 12f, HornReach);
            }
            catch (Exception e)
            {
                Mute(e);
            }
        }

        private void Mute(Exception e)
        {
            _muted = true;
            Report("The snow gauntlet's voices and sounds switched off after an error: ", e);
        }

        // 1 beside the rider, 0 from reach metres on
        private float Fades(Vector3 at, float reach) => Mathf.Clamp01(1f - (at - _riderPosition).magnitude / reach);

        /// <summary>What a throw knocks off somebody: the riders' own puff.</summary>
        private static void Splat(in ShotInfo shot)
        {
            if (NpcDirector.Instance != null) NpcDirector.Instance.Splat(shot, Vector3.zero);
        }

        private static void Puff(Vector3 at, Vector3 velocity, Vector3 way)
        {
            if (NpcDirector.Instance == null) return;
            NpcDirector.Instance.Splat(new ShotInfo(AmmoKind.Snowball, at, Vector3.up, way, 0f, Color.white, at - way), velocity);
        }

        #endregion
    }
}
