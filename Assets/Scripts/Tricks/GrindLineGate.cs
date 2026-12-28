using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Player;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Opens the deck colliders of the grind lines near the rider only when riding onto them makes
    /// sense (GrindLineRules.Open): coming down onto the line from the air, stepping onto its low
    /// end from the snow, or riding it now. Closed, a line's deck holds nobody up. A rail with a solid
    /// side (GrindSurface.SideColliders) stops a rider beside it, and the gate takes that side away for its
    /// whole group while they ride it, hop on it or have only just come off it (GrindLineRules.SidesAway).
    /// Runs before SnowboardPhysics' ground check. Added by RailGrindController.Awake; others do not add it.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GrindLineGate : MonoBehaviour
    {
        // The lines near the rider this frame (one rider, so one shared list)
        private static readonly List<GrindSurface> _near = new List<GrindSurface>(16);

        private readonly List<GrindSurface> _open = new List<GrindSurface>(8);
        private readonly List<GrindSurface> _away = new List<GrindSurface>(8);   // lines whose solid side is away
        private SnowboardPhysics _physics;
        private RailGrindController _rails;
        private GrindSurface _dropped;
        private int _droppedGroup;           // The dropped line's LineGroup, closed whole for the drop time
        private float _droppedAt;

        /// <summary>The line dropped last, kept closed until GrindLineRules.DropOver.</summary>
        public GrindSurface Dropped => _dropped;

        private void Awake()
        {
            _physics = GetComponent<SnowboardPhysics>();
            _rails = GetComponent<RailGrindController>();
        }

        /// <summary>
        /// Closes the line now; it stays closed until GrindLineRules.DropOver. Every other line of its
        /// LineGroup closes with it, for the whole drop time: the next piece of a long line does not
        /// catch the rider who has just fallen off this one.
        /// </summary>
        public void Drop(GrindSurface line)
        {
            if (line == null) return;
            _dropped = line;
            _droppedGroup = line.IsLine ? line.LineGroup : 0;
            _droppedAt = Time.time;
            line.SetDeckOpen(false);
            _open.Remove(line);

            if (_droppedGroup == 0) return;
            for (int i = _open.Count - 1; i >= 0; i--)
            {
                GrindSurface other = _open[i];
                if (other == null || other.LineGroup != _droppedGroup) continue;
                other.SetDeckOpen(false);
                _open.RemoveAt(i);
            }
        }

        private void Update()
        {
            if (_physics == null || _rails == null) return;

            Vector3 feet = transform.position;
            GrindLineIndex.Query(feet, GrindLineRules.QueryRadius, _near);

            // Lines left behind (or unloaded) close
            for (int i = _open.Count - 1; i >= 0; i--)
            {
                GrindSurface line = _open[i];
                if (line == null || !_near.Contains(line))
                {
                    if (line != null) line.SetDeckOpen(false);
                    _open.RemoveAt(i);
                }
            }
            // A dropped line that was unloaded reads null: forget it
            if (_dropped == null) _dropped = null;

            float sinceDrop = Time.time - _droppedAt;
            GrindSurface grinding = _rails.CurrentSurface;
            GrindSurface locked = _physics.CurrentGrindSurface;
            float yaw = transform.eulerAngles.y;
            bool down = _physics.MovementLocked || _physics.Ride.IsSled;      // no line holds a dogsled up

            for (int i = 0; i < _near.Count; i++)
            {
                GrindSurface line = _near[i];
                float above = feet.y - line.LineHeightAt(feet);

                bool dropped = line == _dropped;
                if (dropped && GrindLineRules.DropOver(above, sinceDrop, line.High))
                {
                    _dropped = null;
                    dropped = false;
                }
                // The rest of its group waits out the time, however far below it the rider is
                if (_droppedGroup != 0 && line != _dropped && line.LineGroup == _droppedGroup
                    && !GrindLineRules.DropOver(0f, sinceDrop, line.High))
                {
                    dropped = true;
                }

                Vector3 local = line.transform.InverseTransformPoint(feet);
                bool lockedElsewhere = locked != null && locked != line && !locked.CarriesOnTo(line);

                // The pieces a grind carries on to open with the one ridden, so a fast rider meets the
                // next deck already there rather than falling onto it a frame late
                bool ridden = line == grinding || (grinding != null && grinding.CarriesOnTo(line));
                bool open = !down && GrindLineRules.Open(local.z, line.LineLength, local.x, above, _physics.IsGrounded,
                    Mathf.DeltaAngle(yaw, line.AxisYaw), lockedElsewhere, ridden, dropped);

                line.SetDeckOpen(open);
                if (open)
                {
                    if (!_open.Contains(line)) _open.Add(line);
                }
                else
                {
                    _open.Remove(line);
                }
            }

            UpdateSides(feet);
        }

        /// <summary>
        /// The solid sides of the lines near the rider: away for a line in use and the rest of its group, back
        /// once the rider is clear of it. A line left behind gets its own back.
        /// </summary>
        private void UpdateSides(Vector3 feet)
        {
            for (int i = _away.Count - 1; i >= 0; i--)
            {
                GrindSurface line = _away[i];
                if (line != null && _near.Contains(line)) continue;
                if (line != null) line.SetSidesAway(false);
                _away.RemoveAt(i);
            }

            GrindSurface held = _rails.IsHopHeld ? _rails.LastLine : null;
            GrindSurface last = _rails.LastLine;
            float sinceLeft = _rails.SinceLeftLine;
            for (int i = 0; i < _near.Count; i++)
            {
                GrindSurface line = _near[i];
                if (!line.HasSides) continue;

                bool inUse = line.DeckOpen || SameLine(line, held);
                for (int k = 0; k < _open.Count && !inUse; k++) inUse = SameLine(line, _open[k]);

                float since = SameLine(line, last) ? sinceLeft : float.PositiveInfinity;
                Vector3 local = line.transform.InverseTransformPoint(feet);
                bool away = GrindLineRules.SidesAway(line.SidesAway, inUse, since, local.z, line.LineLength,
                    local.x, line.SideHalfWidth, feet.y - line.LineHeightAt(feet));
                if (away == line.SidesAway) continue;
                line.SetSidesAway(away);
                if (away) _away.Add(line);
                else _away.Remove(line);
            }
        }

        // The same line, or two pieces of one
        private static bool SameLine(GrindSurface a, GrindSurface b)
        {
            return b != null && (a == b || (a.LineGroup != 0 && a.LineGroup == b.LineGroup));
        }

        private void OnDisable()
        {
            for (int i = 0; i < _away.Count; i++)
            {
                if (_away[i] != null) _away[i].SetSidesAway(false);
            }
            _away.Clear();

            for (int i = 0; i < _open.Count; i++)
            {
                if (_open[i] != null) _open[i].SetDeckOpen(false);
            }
            _open.Clear();
        }
    }
}
