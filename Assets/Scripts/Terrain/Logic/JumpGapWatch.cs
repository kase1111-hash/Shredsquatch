using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>A jump gap near the rider, and how high its take-off is in the scene (m); not a number while nobody knows.</summary>
    public struct JumpGapPlace
    {
        public JumpGap Gap;
        public float Top;
    }

    /// <summary>The rider at one moment, as far as the gaps need to know. Course metres; the height is the scene's.</summary>
    public struct JumpGapStep
    {
        public double X, Z;
        public float Y;

        /// <summary>The board is on the snow, or on anything else that holds it up; or it grinds.</summary>
        public bool OnGround, OnRail;

        /// <summary>The rider jumped, and did not only roll off an edge (SnowboardPhysics.Launched).</summary>
        public bool Launched;

        /// <summary>Nobody clears a gap now: down, in a crevasse, carried, stood up again.</summary>
        public bool Blocked;

        public float Delta;
    }

    /// <summary>
    /// Follows one rider over the jump gaps: remembers where the board last touched something, and when it comes down again looks whether that
    /// was a gap's take-off and this is past its far edge. It pays after a moment, once it is known that the landing held, and every gap once
    /// a run. A miss is no news. No engine, and nothing allocated but for a gap that is cleared.
    /// </summary>
    public sealed class JumpGapWatch
    {
        // A touch this soon after leaving the ground is the same take-off (s)
        private const float Blink = 0.1f;

        private readonly HashSet<long> _cleared = new HashSet<long>();
        private bool _known, _inAir, _jumped, _offRail;
        private double _fromX, _fromZ;
        private float _fromY, _air, _hold;
        private bool _waiting;
        private JumpGap _landed;

        /// <summary>The gaps cleared since the run began.</summary>
        public int Count => _cleared.Count;

        /// <summary>True for a gap that has paid in this run.</summary>
        public bool IsCleared(in JumpGap gap) => _cleared.Contains(gap.Key);

        /// <summary>A new run: every gap can be cleared again.</summary>
        public void Reset()
        {
            _cleared.Clear();
            Cancel();
        }

        /// <summary>The rider fell, or is somewhere else now: whatever was under way is off.</summary>
        public void Cancel()
        {
            _known = _inAir = _waiting = false;
        }

        /// <summary>The scene was moved by so much up.</summary>
        public void Shift(float up) => _fromY += up;

        /// <summary>One frame. True when a gap is cleared now, for good: which one.</summary>
        public bool Step(in JumpGapStep step, JumpGapPlace[] places, int count, Difficulty difficulty, out JumpGap cleared)
        {
            cleared = default;
            if (step.Blocked)
            {
                Cancel();
                return false;
            }

            if (step.OnGround || step.OnRail)
            {
                if (_inAir && _air < Blink)
                {
                    // Still the take-off: the ground is felt for a frame or two after the board has left it
                    _air += step.Delta;
                    _jumped |= step.Launched;
                }
                else
                {
                    if (_inAir && _air <= JumpGapRules.LongestFlight) Land(in step, places, count, difficulty);
                    _inAir = false;
                    _known = true;
                    _offRail = step.OnRail;
                    _fromX = step.X;
                    _fromZ = step.Z;
                    _fromY = step.Y;
                }
            }
            else if (_known)
            {
                if (!_inAir)
                {
                    _inAir = true;
                    _air = 0f;
                    _jumped = false;
                }
                _air += step.Delta;
                _jumped |= step.Launched;
            }

            if (!_waiting) return false;
            _hold -= step.Delta;
            if (_hold > 0f) return false;
            _waiting = false;
            if (!_cleared.Add(_landed.Key)) return false;
            cleared = _landed;
            return true;
        }

        // The first touch after a flight
        private void Land(in JumpGapStep step, JumpGapPlace[] places, int count, Difficulty difficulty)
        {
            for (int i = 0; i < count; i++)
            {
                ref readonly JumpGapPlace place = ref places[i];
                if (!JumpGapRules.LeftFrom(in place.Gap, _fromX, _fromZ) || !JumpGapRules.LandedPast(in place.Gap, step.X, step.Z, difficulty)) continue;
                if (place.Gap.NeedsJump && !_jumped && !_offRail || _cleared.Contains(place.Gap.Key)) continue;

                // The street under a roof, the river's bed under its ice
                float off = _fromY - place.Top;
                if (off > JumpGapRules.TakeoffHeight || off < -JumpGapRules.TakeoffHeight) continue;

                // Two that begin at one place: the longer one is the one that counts
                if (_waiting && _landed.Length >= place.Gap.Length) continue;
                _landed = place.Gap;
                _hold = JumpGapRules.Hold;
                _waiting = true;
            }
        }
    }
}
