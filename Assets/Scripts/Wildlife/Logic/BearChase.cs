using System;
using Shredsquatch.Core;
using Shredsquatch.Throwing;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// What a bear knows of the rider (and of the Sasquatch) in one frame of its chase. Start
    /// from At and set whatever else applies; the rest means "not so".
    /// </summary>
    public struct BearView
    {
        /// <summary>Metres from the rider down the slope to the bear (bear z - rider z): negative once the rider is past it.</summary>
        public float Gap;

        /// <summary>Metres from the rider to the bear across the snow (planar): for the startle and the tag.</summary>
        public float Planar;

        /// <summary>How far the rider is above the bear, metres (negative: below): for the tag.</summary>
        public float Rise;

        /// <summary>The rider is down: tumbling, getting up, or falling into a crevasse.</summary>
        public bool RiderDown;

        /// <summary>The rider can see the waiting bear now (in view, not lost in the fog, not behind a rise).</summary>
        public bool Seen;

        /// <summary>The Sasquatch is out on the slope, SasquatchDistance metres from the bear.</summary>
        public bool SasquatchOut;
        public float SasquatchDistance;

        /// <summary>The gap at which it gets away (0 or less: the widest, BearChase.MaxEscapeGap).</summary>
        public float EscapeGap;

        /// <summary>The bear's own z, as WildlifeRange.MountainZ gives it (it stops at the end of its stretch of snow).</summary>
        public float Z;

        /// <summary>The rider gap metres up the slope from the bear and planar metres from it, rise metres above it.</summary>
        public static BearView At(float gap, float planar, float rise = 0f)
        {
            return new BearView
            {
                Gap = gap,
                Planar = planar,
                Rise = rise,
                EscapeGap = BearChase.MaxEscapeGap
            };
        }
    }

    /// <summary>
    /// One bear chase, from the bear waiting ahead to the end of it: when it startles, how fast
    /// it runs for the gap the rider leaves it, how a throw trips it, when the rider tags it, and
    /// how the chase ends when the rider does not.
    ///
    /// The speed is the mirror of the Sasquatch's rubber band, as a share of the rider's top
    /// speed in a tuck: it dawdles when the rider has fallen far behind, runs in the middle, and
    /// sprints when the rider is close, always a little slower than a flawless tuck. So an
    /// average line never closes the gap, a near-perfect one does, and a throw (a stumble) buys
    /// a good rider the last metres, just as only a crash lets the Sasquatch catch the rider.
    ///
    /// The bear's MonoBehaviour (BearActor) feeds Step what it sees every frame, moves the bear
    /// by Speed (in the board's terms while it is chased: it goes over the slope the way the
    /// board does, BearPath.OnSnow, so the slope slows it as it slows the rider) and tells the
    /// game what happened; this class decides. A board's top speed rises on steeper snow
    /// (BoardSpeed.TopScale), and OnSnow raises the bear's pace alike.
    /// </summary>
    public sealed class BearChase
    {
        // How fast it runs: shares of the rider's top speed, by the gap the rider leaves it

        /// <summary>
        /// The rider's top speed in a tuck, m/s, on snow no steeper than the bunny slope's 0.15 grade:
        /// every speed band is a share of it. Steeper snow raises both alike (BoardSpeed.TopScale); the
        /// gold skis and Nitro raise the rider's alone.
        /// </summary>
        public const float RiderTop = Constants.Speed.TuckMax / 3.6f;

        /// <summary>Beyond FarGap it dawdles; within CloseGap it sprints; in between it runs.</summary>
        public const float FarGap = 120f;
        public const float CloseGap = 30f;

        public const float DawdleShare = 0.80f;
        public const float RunShare = 0.90f;
        public const float SprintShare = 0.96f;

        /// <summary>While the rider is down it simply runs on (a crash loses the bear).</summary>
        public const float DownShare = 0.90f;

        /// <summary>How quickly its speed follows the band, per second.</summary>
        public const float SpeedRate = 3f;

        // The startle

        /// <summary>The waiting bear startles when the rider comes this close across the snow...</summary>
        public const float StartleGap = 85f;

        /// <summary>...or once the rider has had it in view this long, seconds (while nearer than the escape gap).</summary>
        public const float SeenSeconds = 3f;

        /// <summary>It rears and huffs this long before it runs, seconds.</summary>
        public const float StartleSeconds = 0.5f;

        // The stumble: a throw trips it

        /// <summary>No stumble in the first seconds of its run (a stumble from a standstill would be a free tag).</summary>
        public const float FirstStumbleAfter = 2f;

        /// <summary>A stumble lasts this long; then hits only puff snow off its fur for StumbleImmunity seconds.</summary>
        public const float StumbleSeconds = 0.6f;
        public const float StumbleImmunity = 4f;

        /// <summary>A stumble keeps this share of its speed at once, then slows it at StumbleStopRate per second.</summary>
        public const float StumbleSpeedKept = 0.5f;
        public const float StumbleStopRate = 6f;

        // The tag

        /// <summary>The rider tags it from this close across the snow (planar)...</summary>
        public const float TagRadius = 3.5f;

        /// <summary>...and no more than this far above or below it.</summary>
        public const float TagHeight = 2.5f;

        /// <summary>Tagged, it tumbles this long (slowing at TumbleStopRate), then sits up this long before it lumbers off.</summary>
        public const float TumbleSeconds = 0.8f;
        public const float SitSeconds = 1.2f;
        public const float TumbleStopRate = 2.5f;

        // How it gets away

        /// <summary>It gives up after this long running, seconds.</summary>
        public const float MaxSeconds = 45f;

        /// <summary>The rider has gone past it, beside it, by this far.</summary>
        public const float PassedBy = 10f;

        /// <summary>It gets away at the fog line, kept within these (metres).</summary>
        public const float MinEscapeGap = 140f;
        public const float MaxEscapeGap = 200f;

        /// <summary>The Sasquatch this close to it: it veers off and flees.</summary>
        public const float SasquatchFlee = 150f;

        /// <summary>It goes no further than this down the slope (100 m short of where animals stop).</summary>
        public const float EndOfSnowZ = WildlifeRules.LimitZ - 100f;

        // Leaving

        /// <summary>Once the chase is over it lopes off (or after a tag lumbers off), reaching this speed at LeaveRate.</summary>
        public const float LopeSpeed = 13f;
        public const float LumberSpeed = 7f;
        public const float LeaveRate = 1.5f;

        private readonly StunWindow _stumble = new StunWindow(StumbleImmunity);
        private float _seen;

        public BearChase()
        {
            Reset();
        }

        public BearState State { get; private set; }

        /// <summary>How the chase ended (None while it waits or runs).</summary>
        public BearEnd End { get; private set; }

        /// <summary>
        /// Metres a second: in the board's terms while it is chased (the speed a rider's
        /// speedometer would read on its heading; BearPath.OnSnow lays it onto the slope), across
        /// the snow along its way once the chase is over.
        /// </summary>
        public float Speed { get; private set; }

        /// <summary>Seconds since it startled.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Seconds since it broke into its run (after the startle).</summary>
        public float RunTime { get; private set; }

        /// <summary>Seconds since the chase ended.</summary>
        public float SinceEnd { get; private set; }

        /// <summary>The chase is on: from the startle until it ends.</summary>
        public bool Active => State == BearState.Startled || State == BearState.Running || State == BearState.Stumbling;

        public bool IsStumbling => State == BearState.Stumbling;

        /// <summary>How dazed it looks, 0..1: up fast when tripped, eased off as it gets going again.</summary>
        public float Daze => State == BearState.Stumbling ? _stumble.Daze : 0f;

        /// <summary>A hit now would trip it.</summary>
        public bool CanStumble => State == BearState.Running && RunTime >= FirstStumbleAfter && _stumble.CanStun;

        /// <summary>The speed it runs at for a gap (metres down the slope from the rider to it).</summary>
        public static float TargetSpeed(float gap, bool riderDown)
        {
            float share;
            if (riderDown) share = DownShare;
            else if (gap > FarGap) share = DawdleShare;
            else if (gap >= CloseGap) share = RunShare;
            else share = SprintShare;
            return share * RiderTop;
        }

        /// <summary>The gap at which it gets away: where the fog hides it (fogHidden), kept between MinEscapeGap and MaxEscapeGap.</summary>
        public static float EscapeGapFor(float fogHidden)
        {
            if (float.IsNaN(fogHidden)) return MaxEscapeGap;
            return Math.Clamp(fogHidden, MinEscapeGap, MaxEscapeGap);
        }

        /// <summary>A rider planar metres from it and rise metres above it is close enough to tag it.</summary>
        public static bool InTagRange(float planar, float rise)
        {
            return planar <= TagRadius && Math.Abs(rise) <= TagHeight;
        }

        /// <summary>
        /// True for the news that ends a chase: tagged, or it got away. The one rule for every
        /// listener that follows a chase by its news (the breathing, the bear hint).
        /// </summary>
        public static bool EndedBy(WildlifeMoment moment)
        {
            return moment == WildlifeMoment.BearTagged || moment == WildlifeMoment.BearGotAway;
        }

        /// <summary>A bear waiting to be found: no chase, no speed, no stumble.</summary>
        public void Reset()
        {
            State = BearState.Waiting;
            End = BearEnd.None;
            Speed = 0f;
            Elapsed = 0f;
            RunTime = 0f;
            SinceEnd = 0f;
            _seen = 0f;
            _stumble.Reset();
        }

        /// <summary>The waiting bear startles now: it rears, then runs. False unless it was waiting.</summary>
        public bool Startle()
        {
            if (State != BearState.Waiting) return false;

            State = BearState.Startled;
            Elapsed = 0f;
            RunTime = 0f;
            Speed = 0f;
            return true;
        }

        /// <summary>
        /// A throw hit it. True when it trips (it keeps StumbleSpeedKept of its speed and slows
        /// on for StumbleSeconds); false while it is not running, in the first seconds of its run,
        /// already stumbling, or still shaking off the last stumble.
        /// </summary>
        public bool TryStumble()
        {
            if (State != BearState.Running || RunTime < FirstStumbleAfter) return false;
            if (!_stumble.TryStun(StumbleSeconds)) return false;

            Speed *= StumbleSpeedKept;
            State = BearState.Stumbling;
            return true;
        }

        /// <summary>End the chase now as end (RunOver when the run ends). False when no chase is on.</summary>
        public bool Stop(BearEnd end)
        {
            if (!Active || end == BearEnd.None) return false;
            Finish(end);
            return true;
        }

        /// <summary>The bear has left the slope.</summary>
        public void Vanish()
        {
            State = BearState.Gone;
            Speed = 0f;
            _stumble.Reset();
        }

        /// <summary>
        /// One frame. A waiting bear startles when the rider comes within StartleGap, or once it
        /// has been in the rider's view for SeenSeconds (while nearer than the escape gap); a
        /// rider who goes by further off leaves it waiting. In a
        /// chase the speed follows its band (or slows while it stumbles), then the first of these
        /// that holds ends the chase: the tag, the Sasquatch near it, the end of the snow, the
        /// rider past it, the rider out of sight behind, the time up. Once over, a tagged bear
        /// tumbles and sits, then it leaves. Returns how the chase ended this frame (None if it
        /// did not).
        /// </summary>
        public BearEnd Step(float dt, in BearView view)
        {
            if (!(dt > 0f)) return BearEnd.None;

            switch (State)
            {
                case BearState.Waiting:
                    if (view.Seen) _seen += dt;
                    float escape = view.EscapeGap > 0f ? view.EscapeGap : MaxEscapeGap;
                    if (view.Planar <= StartleGap || (_seen >= SeenSeconds && view.Planar < escape)) Startle();
                    return BearEnd.None;

                case BearState.Startled:
                case BearState.Running:
                case BearState.Stumbling:
                    return Chase(dt, view);

                case BearState.Tagged:
                    SinceEnd += dt;
                    Speed = BearPath.Ease(Speed, 0f, TumbleStopRate, dt);
                    if (SinceEnd >= TumbleSeconds + SitSeconds) State = BearState.Leaving;
                    return BearEnd.None;

                case BearState.Leaving:
                    SinceEnd += dt;
                    Speed = BearPath.Ease(Speed, End == BearEnd.Tagged ? LumberSpeed : LopeSpeed, LeaveRate, dt);
                    return BearEnd.None;

                default:
                    return BearEnd.None;
            }
        }

        private BearEnd Chase(float dt, in BearView view)
        {
            Elapsed += dt;

            if (State == BearState.Startled)
            {
                // Up on its hind legs: it has not started to run yet
                Speed = 0f;
                if (Elapsed >= StartleSeconds) State = BearState.Running;
            }
            else
            {
                RunTime += dt;
                _stumble.Tick(dt);
                bool stumbling = _stumble.IsStunned;
                State = stumbling ? BearState.Stumbling : BearState.Running;

                float target = stumbling ? 0f : TargetSpeed(view.Gap, view.RiderDown);
                Speed = BearPath.Ease(Speed, target, stumbling ? StumbleStopRate : SpeedRate, dt);
            }

            // A tag counts before anything else that happens in the same frame
            if (!view.RiderDown && InTagRange(view.Planar, view.Rise))
            {
                Finish(BearEnd.Tagged);
                return BearEnd.Tagged;
            }

            BearEnd end = Ending(view);
            if (end != BearEnd.None) Finish(end);
            return end;
        }

        // How the chase ends without a tag, in order: the first that holds
        private BearEnd Ending(in BearView view)
        {
            if (view.SasquatchOut && view.SasquatchDistance <= SasquatchFlee) return BearEnd.Sasquatch;
            if (view.Z >= EndOfSnowZ) return BearEnd.EndOfSnow;
            if (view.Gap < -PassedBy) return BearEnd.Passed;

            float escape = view.EscapeGap > 0f ? view.EscapeGap : MaxEscapeGap;
            if (view.Gap > escape) return BearEnd.Outran;
            if (RunTime > MaxSeconds) return BearEnd.TimedOut;
            return BearEnd.None;
        }

        private void Finish(BearEnd end)
        {
            End = end;
            State = end == BearEnd.Tagged ? BearState.Tagged : BearState.Leaving;
            SinceEnd = 0f;
            _stumble.Reset();
        }
    }
}
