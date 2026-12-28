using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>The way before the sled: what is under the team, and what stands in front of it.</summary>
    public sealed partial class PlayerDogSled
    {
        #region The trail

        /// <summary>
        /// Round the bend the sled is in (DogBendTrail), over whatever is ridden there: the snow, a kicker, a deck, the floor of a hall. Past a
        /// lip everybody flies in their turn (DogSledPath), and the dogs step aside for a tree.
        /// </summary>
        private sealed class Trail : IDogTrail
        {
            private const float RayUp = 1.3f, RayDown = 3f, DeckOver = 0.07f, FlatEnough = 0.35f;

            private readonly PlayerDogSled _own;
            private readonly DogSledPath _path = new DogSledPath();
            private readonly bool[] _deck = new bool[DogSledPath.Places];
            private DogBendTrail _bend;
            private TerrainGenerator _terrain;
            private Vector3 _at;
            private float _gap;             // what the rider's root stands over the drawn snow
            private bool _jump;

            /// <summary>How far to the side the leaders step round something (m, + right).</summary>
            public float Aside;

            /// <summary>Most of the team is off the snow.</summary>
            public bool Flying { get; private set; }

            public Trail(PlayerDogSled own)
            {
                _own = own;
            }

            /// <summary>There is a way: it has been followed for a frame.</summary>
            public bool Ready => _bend != null;

            /// <summary>The way as the sled goes it, with no step aside: so far ahead of its middle, and so high over what is run on there.</summary>
            public Vector3 Over(float along, float over, out float heading)
            {
                _bend.Place(along, out float x, out float z, out heading);
                return new Vector3(x, _path.Height(along) + over, z);
            }

            public void Jump() => _jump = true;

            public void Shift(Vector3 delta)
            {
                _at += delta;
                _bend?.Shift(delta);
                _path.Shift(delta.y);
            }

            /// <summary>Where it all was, going nowhere.</summary>
            public void Hold(float dt)
            {
                Aside = Mathf.Lerp(Aside, 0f, 1f - Mathf.Exp(-4f * dt));
                Flying = false;
            }

            /// <summary>A frame on: the sled's middle over there, facing that way, at a speed (m/s).</summary>
            public void Follow(float dt, Vector3 at, float yaw, float speed, bool down, bool fresh)
            {
                if (_bend == null || _terrain != _own._terrain)
                {
                    _terrain = _own._terrain;
                    _bend = new DogBendTrail(_terrain);
                    fresh = true;
                }
                if (fresh || _jump) _bend.Put(at, yaw);
                else _bend.Follow(dt, at, yaw, speed);
                if (fresh) Aside = 0f;
                _jump = false;
                _at = at;
                Look(down, speed);
            }

            public void Place(float ahead, out float x, out float z, out float heading)
            {
                _bend.Place(ahead, out x, out z, out heading);
                float aside = DogSledPath.Aside(Aside, ahead);
                x += Mathf.Cos(heading) * aside;
                z -= Mathf.Sin(heading) * aside;
            }

            public bool Snow(float x, float z, out float height)
            {
                float dx = x - _at.x, dz = z - _at.z, along = Mathf.Sqrt(dx * dx + dz * dz);
                _bend.Place(0f, out _, out _, out float yaw);
                if (dx * Mathf.Sin(yaw) + dz * Mathf.Cos(yaw) < 0f) along = -along;
                height = _path.Height(along);
                int place = Mathf.Clamp(Mathf.RoundToInt((along + DogSledPath.Back) / DogSledPath.Spacing), 0, DogSledPath.Places - 1);
                // On the snow it leans across the hill as well
                if (!_deck[place] && _terrain != null && _terrain.TryGetSurfaceHeight(x, z, out float snow)) height = snow + _path.Over(along);
                return true;
            }

            // What is under the team this frame, and who of it is in the air
            private void Look(bool down, float speed)
            {
                SnowboardPhysics physics = _own._physics;
                Vector3 root = _own.transform.position;
                bool inAir = !physics.IsGrounded && !down;
                int mask = physics.GroundMask;
                float from = root.y;
                for (int i = DogSledPath.Boards; i < DogSledPath.Places; i++) from = Floor(i, from, mask, (i & 1) != 0);
                Floor(0, _path.Snow[DogSledPath.Boards], mask, false);
                _deck[0] = _deck[DogSledPath.Boards];
                if (_deck[0]) _path.Snow[0] = 2f * _path.Snow[DogSledPath.Boards] - _path.Snow[DogSledPath.Boards + 1];

                float floor = _path.Snow[DogSledPath.Boards], boards, climb;
                if (inAir)
                {
                    Vector3 velocity = physics.Velocity;
                    boards = Mathf.Max(floor, root.y - _gap);
                    climb = Mathf.Clamp(velocity.y / Mathf.Max(3f, new Vector2(velocity.x, velocity.z).magnitude), -0.9f, 0.5f);
                }
                else
                {
                    if (Mathf.Abs(root.y - floor) < 0.4f) _gap = Mathf.Clamp(root.y - floor, 0f, 0.15f);
                    boards = floor;
                    climb = Mathf.Clamp((_path.Snow[DogSledPath.Boards + 1] - floor) / DogSledPath.Spacing, -1.2f, 1.2f);
                }
                _path.Fly(boards, climb, speed, physics.Gravity, inAir);

                int rows = _own._team.Rows, off = 0;
                for (int row = 0; row < rows; row++)
                {
                    if (_path.Over(DogTeamRig.RowAt(row)) > DogSledPath.InTheAir) off++;
                }
                Flying = 2 * off > rows;
            }

            // The height to run at there, from what was under the place before it
            private float Floor(int place, float from, int mask, bool ray)
            {
                _bend.Place(DogSledPath.At(place), out float x, out float z, out _);
                float height = 0f;
                bool snow = _terrain != null && _terrain.TryGetSurfaceHeight(x, z, out height) && height < from + RayUp;     // higher, it is a hill they are under
                float best = snow ? height : from;
                bool deck = !snow;
                if (ray)
                {
                    if (Physics.Raycast(new Vector3(x, from + RayUp, z), Vector3.down, out RaycastHit hit, RayUp + RayDown, mask, QueryTriggerInteraction.Ignore)
                        && hit.normal.y > FlatEnough && (!snow || hit.point.y > best + DeckOver))
                    {
                        best = hit.point.y;
                        deck = true;
                    }
                }
                else if (place > 0 && _deck[place - 1])
                {
                    // Between two rays: level with the last, or down on the snow if that is all there is
                    best = Mathf.Max(best, from);
                    deck = true;
                }
                _path.Snow[place] = best;
                _deck[place] = deck;
                return best;
            }
        }

        #endregion

        #region What stands in the way

        private const float FeelRadius = 0.42f, FeelHeight = 0.62f, Feels = 8.4f;
        private const float SledBow = 1.5f, SledSide = 0.42f;       // from the sled's middle: nearer than this, and no further aside, it runs into it
        private const float ThingSize = 4f;                         // wider than this it is a wall, not a thing to go round
        private const float CapAtBow = 7.5f, CapPerMetre = 1.1f;    // m/s: how fast they still go at something so far before the bow
        private const float StartleGap = 2.5f;

        private static readonly RaycastHit[] s_felt = new RaycastHit[12];
        private int _solid;
        private float _startled = -10f;

        // The team feels its way: it steps round what the sled is steered at, pulls the sled a little after it and slows down. What the sled
        // meets all the same is the rider's to pay for, as with a board
        private void Watch(float dt, float speed, bool riding)
        {
            float aside = 0f, pull = 0f, cap = float.PositiveInfinity;
            if (riding && speed > 1f && _trail.Ready && Feel(out RaycastHit hit, out float along))
            {
                Bounds room = hit.collider.bounds;
                bool thing = room.extents.x < ThingSize && room.extents.z < ThingSize;
                Vector3 middle = thing ? room.center : hit.point;
                float half = thing ? Mathf.Clamp(Mathf.Min(room.extents.x, room.extents.z), 0.12f, 1.6f) : 0f;
                Vector3 on = _trail.Over(along, 0f, out float heading);
                float off = (middle.x - on.x) * Mathf.Cos(heading) - (middle.z - on.z) * Mathf.Sin(heading);

                float steer = _input != null ? _input.SteerInput : 0f;
                aside = DogSledPath.StepAside(off, half, steer);
                if (aside != 0f)
                {
                    bool sledToo = Mathf.Abs(off) < half + SledSide;
                    pull = Mathf.Sign(aside) * (sledToo ? 0.55f : 0.2f);
                    if (sledToo) cap = CapAtBow + CapPerMetre * Mathf.Max(0f, along - SledBow);
                    if (sledToo && speed > 7f && Time.time - _startled > StartleGap)
                    {
                        _startled = Time.time;
                        Startle();
                    }
                    if (sledToo && along < SledBow && _crash != null) _crash.HandleObstacleHit(hit.collider.gameObject, hit.point, speed);
                }
            }
            _trail.Aside = Mathf.Lerp(_trail.Aside, aside, 1f - Mathf.Exp(-(aside != 0f ? 9f : 2.5f) * dt));
            _physics.SledPull = Mathf.MoveTowards(_physics.SledPull, pull, 3f * dt);
            _physics.SledCap = cap;
        }

        // The first thing solid along their way, and how far before the sled's middle it is
        private bool Feel(out RaycastHit first, out float along)
        {
            first = default;
            along = 0f;
            if (_solid == 0)
            {
                int obstacles = LayerMask.GetMask("Obstacles");
                _solid = 1 | (obstacles != 0 ? obstacles : 1 << 10);
            }
            int mask = _solid | (_physics.GroundMask.value == ~0 ? 0 : _physics.GroundMask.value);

            const int parts = 3;
            Vector3 from = _trail.Over(-0.6f, FeelHeight, out _);
            float begin = -0.6f;
            for (int part = 1; part <= parts; part++)
            {
                float end = Mathf.Lerp(-0.6f, Feels, part / (float)parts);
                Vector3 to = _trail.Over(end, FeelHeight, out _), way = to - from;
                float length = way.magnitude;
                if (length < 0.01f) return false;
                int count = Physics.SphereCastNonAlloc(from, FeelRadius, way / length, s_felt, length, mask, QueryTriggerInteraction.Ignore);
                int best = -1;
                for (int i = 0; i < count; i++)
                {
                    // What it begins in is behind them already; what looks up is ridden over
                    if (s_felt[i].distance <= 0f || s_felt[i].normal.y > 0.5f || s_felt[i].collider.transform.IsChildOf(transform)) continue;
                    if (best < 0 || s_felt[i].distance < s_felt[best].distance) best = i;
                }
                if (best >= 0)
                {
                    first = s_felt[best];
                    along = begin + (end - begin) * first.distance / length;
                    return true;
                }
                from = to;
                begin = end;
            }
            return false;
        }

        #endregion
    }
}
