using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>Hattie Burr: sits on her box with a leg in a cast, turns her head to a rider who is near, waves and talks with her hands.</summary>
    internal sealed class CampMusher : SleighRider
    {
        private readonly NpcPose _pose = new NpcPose();

        public CampMusher(Transform seat) : base(seat, 5)
        {
        }

        public void SitDown(in PersonLooks.Look look, Mesh mesh, Material material, bool shadows) => Sit(look, SleighCast.Guest, new Vec3(0f, 0f, 0f), mesh, material, shadows, 1f);

        /// <summary>One frame. yaw: the way she faces (radians about up from +z).</summary>
        public void Step(Vector3 rider, float yaw, float dt, float now)
        {
            Ease(rider, yaw, dt, now);
            _pose.SolveCast(new NpcPoseInput { Gesture = Shown, GestureWeight = Weight, GestureSide = Side, LookYaw = Look, Time = Beat(now) });
            Move(_pose.Position, _pose.Axis, _pose.Front);
        }
    }

    /// <summary>
    /// The sled camp as it is seen (SledCamp says where everything goes): the things, the musher and her hurt dog. There is one, made a piece a
    /// frame the first time a river's head comes near, and moved from river to river. All of it hangs under one object.
    /// </summary>
    internal sealed class SledCampScene
    {
        // From this near a rider is something to wag at (m), and how far round about a flat thing the snow is felt for
        private const float WagRange = 16f, Feel = 0.9f;

        private readonly Transform _root;
        private readonly ShowThing[] _things = new ShowThing[SledCamp.Things];
        private readonly DogTeamBodies _bodies = new DogTeamBodies();
        private readonly PersonBodyCache _people = new PersonBodyCache("Camp musher", PersonLooks.ShapeCount, 1, look => (int)SledCamp.Hattie.Shape,
            (look, tone) => SledCamp.Hattie.Tone(tone), shape => NpcArt.BuildPerson((PersonShape)shape), look => 0.14f);

        private ShowThing _cast;
        private CampMusher _hattie;
        private DogTeam _dog;
        private DogBendTrail _bed;
        private int _made;
        private float _yaw;

        public SledCampScene(Transform parent)
        {
            _root = new GameObject("Sled camp").transform;
            _root.SetParent(parent, false);
        }

        /// <summary>It stands on the mountain now, at Place.</summary>
        public bool Stands { get; private set; }
        public DogRacePlace Place { get; private set; }

        public CampMusher Hattie => _hattie;

        /// <summary>Everything is made.</summary>
        public bool Made => _made > SledCamp.Things + 2;

        /// <summary>One piece of it a call; true when there is nothing left to make.</summary>
        public bool Make(TerrainGenerator terrain, bool light, bool shadows, Func<Material> template)
        {
            if (Made) return true;
            Material material = LightShowBodies.MaterialOf(terrain.PlainMaterial);
            if (_made < SledCamp.Things)
            {
                var thing = (SledCampThing)_made;
                var made = new ShowThing("Camp " + thing, _root, SledCamp.Model(thing, light), material, shadows && thing != SledCampThing.Mat);
                if (SledCamp.TrySolid(thing, out double halfWidth, out double halfLength, out double high))
                {
                    made.Solid(new Vector3(0f, (float)high * 0.5f - 0.3f, 0f), new Vector3(2f * (float)halfWidth, (float)high + 0.6f, 2f * (float)halfLength));
                }
                _things[_made] = made;
            }
            else if (_made == SledCamp.Things)
            {
                _cast = new ShowThing("Camp cast", _root, SledCampArt.Cast(light), material, shadows);
            }
            else if (_made == SledCamp.Things + 1)
            {
                if (_people.TryGet(0, template(), out Mesh mesh, out Material worn))
                {
                    // On the snow, where the box is: her pose has the box's height in it
                    var seat = new GameObject("Hattie").transform;
                    seat.SetParent(_root, false);
                    _hattie = new CampMusher(seat);
                    _hattie.SitDown(SledCamp.Hattie, mesh, worn, shadows);
                    seat.gameObject.SetActive(false);
                }
            }
            else
            {
                var look = new DogTeamLook { Dogs = 1, Loose = true, OwnLeader = true, Leader = DogCoat.Copper, Hurt = true, Colour = ShowPaint.Red, Light = light };
                if (!_bodies.Warm(look)) return false;
                _dog = DogTeam.Create(_root, _bodies, look, material, shadows);
                _bed = new DogBendTrail(terrain);
            }
            _made++;
            return Made;
        }

        /// <summary>Put it up at a river's head. False, and nothing to be seen, while the snow is not all there.</summary>
        public bool Stand(TerrainGenerator terrain, in DogRacePlace place)
        {
            Hide();
            _root.position = Vector3.zero;
            for (int i = 0; i < _things.Length; i++)
            {
                var thing = (SledCampThing)i;
                SledCamp.Place(place, thing, out double x, out double z, out double yaw);
                float reach = thing == SledCampThing.Tent || thing == SledCampThing.Mat ? 1.6f : Feel;
                if (!ShowThing.TrySnow(terrain, (float)x, CourseOrigin.WorldZ(z), reach, out Vector3 at, out Vector3 up))
                {
                    Hide();
                    return false;
                }

                // Her box and the board are set level, everything else lies as the snow does
                bool level = thing == SledCampThing.Seat || thing == SledCampThing.Board;
                Vector3 way = new Vector3((float)Math.Sin(yaw), 0f, (float)Math.Cos(yaw));
                Quaternion turn = level ? Quaternion.LookRotation(way, Vector3.up) : Quaternion.LookRotation(Vector3.ProjectOnPlane(way, up).normalized, up);
                _things[i].Stand(at, turn, up);
                if (thing == SledCampThing.Seat)
                {
                    _yaw = (float)yaw;
                    float size = SledCamp.Hattie.Size;
                    _things[i].Root.localScale = _cast.Root.localScale = new Vector3(size, size, size);
                    _cast.Stand(at, turn, up);
                    if (_hattie != null)
                    {
                        _hattie.Body.parent.SetPositionAndRotation(at, turn);
                        _hattie.Body.parent.gameObject.SetActive(true);
                    }
                }
                else if (thing == SledCampThing.Blanket && _dog != null)
                {
                    _dog.Begin();
                    _bed.Put(at, (float)yaw);
                }
            }
            Place = place;
            Stands = true;
            return true;
        }

        /// <summary>One frame of the two who are there.</summary>
        public void Step(Vector3 rider, float dt, float now)
        {
            if (!Stands) return;
            if (_hattie != null) _hattie.Step(rider, _yaw, dt, now);
            if (_dog == null) return;
            bool near = (rider - _dog.transform.position).sqrMagnitude < WagRange * WagRange;
            _dog.Rest = DogRest.Lie;
            _dog.Watched = rider;
            _dog.Eager = Mathf.MoveTowards(_dog.Eager, near ? 1f : 0.25f, dt);
            _dog.Step(dt, 0f, _bed);
        }

        public void Hide()
        {
            Stands = false;
            for (int i = 0; i < _things.Length; i++) _things[i]?.Show(false);
            _cast?.Show(false);
            if (_hattie != null) _hattie.Body.parent.gameObject.SetActive(false);
            if (_dog != null) _dog.Hide();
        }

        /// <summary>The world moved (CourseOrigin.Shifted).</summary>
        public void Shift(Vector3 delta)
        {
            _root.position += delta;
            _bed?.Shift(delta);
        }

        public void Clear()
        {
            for (int i = 0; i < _things.Length; i++) _things[i]?.Clear();
            _cast?.Clear();
            _bodies.Clear();
            _people.Clear();
        }
    }
}
