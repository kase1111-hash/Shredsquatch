using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Player;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Opens the deck colliders of the grind lines near the rider only when riding onto them makes
    /// sense (GrindLineRules.Open): coming down onto the line from the air, stepping onto its low
    /// end from the snow, or riding it now. Closed, a line is drawn only, so the rider passes under
    /// or beside it. Runs before SnowboardPhysics' ground check. Added by RailGrindController.Awake;
    /// others do not add it.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GrindLineGate : MonoBehaviour
    {
        // The lines near the rider this frame (one rider, so one shared list)
        private static readonly List<GrindSurface> _near = new List<GrindSurface>(16);

        private readonly List<GrindSurface> _open = new List<GrindSurface>(8);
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
            bool down = _physics.MovementLocked;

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
        }

        private void OnDisable()
        {
            for (int i = 0; i < _open.Count; i++)
            {
                if (_open[i] != null) _open[i].SetDeckOpen(false);
            }
            _open.Clear();
        }
    }
}
