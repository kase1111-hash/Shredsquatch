using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The dogsled as it is seen, with a musher on its runners or without: one mesh, its lamps' glow, and the person (Musher). It is put
    /// where a frame says (DogTeam.SledFrame, when it hangs under the team's object), or simply carried along by whatever it hangs under.
    /// Whoever rides it instead of a musher finds its boards and its handlebar in DogTeamRig. Nothing solid, nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DogSledBody : MonoBehaviour
    {
        private DogTeamBodies _bodies;
        private DogTeamBodies.SledBody _body;
        private MeshRenderer _drawn;
        private LightShowGlowSource _glow;
        private Musher _musher;
        private bool _shadows, _shown;

        /// <summary>Who stands on it; IsIn is false while nobody does.</summary>
        internal Musher Musher => _musher;
        public bool HasMusher => _musher != null && _musher.IsIn;

        /// <summary>A sled of a colour. lamps: with the glow of its lantern and its tail light (LightShowLamps draws them).</summary>
        public static DogSledBody Create(Transform parent, DogTeamBodies bodies, ShowPaint colour, bool light, Material material, bool shadows, bool lamps = true)
        {
            var body = new GameObject("Dogsled");
            body.transform.SetParent(parent, false);
            DogSledBody sled = body.AddComponent<DogSledBody>();
            sled.Build(bodies, bodies.Sled(colour, light), material, shadows, lamps);
            return sled;
        }

        private void Build(DogTeamBodies bodies, DogTeamBodies.SledBody made, Material material, bool shadows, bool lamps)
        {
            _bodies = bodies;
            _body = made;
            _shadows = shadows;
            gameObject.AddComponent<MeshFilter>().sharedMesh = made.Mesh;
            _drawn = gameObject.AddComponent<MeshRenderer>();
            _drawn.sharedMaterial = material;
            _drawn.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            _drawn.receiveShadows = shadows;
            _musher = new Musher(transform);
            if (lamps && made.Model.Lamps.Length > 0)
            {
                // The glow is drawn from an object that is never turned
                var glow = new GameObject("Glow");
                glow.transform.SetParent(transform, false);
                _glow = LightShowGlowSource.Add(glow, made.Model.Lamps.Length, 3.5f);
            }
            _shown = true;
        }

        /// <summary>One of MusherLooks steps on the runners. template: any lit material to copy. side: the arm they wave with, -1 or 1.</summary>
        public bool StepOn(int look, Material template, float side = 1f)
        {
            if (!_bodies.TryGetMusher(look, template, out Mesh mesh, out Material material)) return false;
            _musher.StepOn(look, mesh, material, _shadows, side);
            _musher.Body.gameObject.SetActive(_shown);
            return true;
        }

        /// <summary>Nobody on it.</summary>
        public void StepOff() => _musher.Leave();

        public void Show(bool shown)
        {
            _shown = shown;
            _drawn.enabled = shown;
            if (_glow != null) _glow.enabled = shown;
            _musher.Body.gameObject.SetActive(shown && _musher.IsIn);
        }

        /// <summary>Put it there, in the space of what it hangs under.</summary>
        public void Stand(in SleighFrame frame)
        {
            SleighOutfit.Place(transform, frame);
            Glow();
        }

        /// <summary>The musher's frame: how the sled goes (m/s, radians a second), what they do with their feet and knees (0 to 1), and who they look at.</summary>
        public void StepMusher(in SleighFrame frame, float speed, float turnRate, float push, float brake, float crouch, Vector3 rider, float dt, float now)
        {
            if (_musher.IsIn) _musher.Pose(frame, speed, turnRate, push, brake, crouch, rider, dt, now);
        }

        /// <summary>Its lamps where it is now: for a sled that is carried along and never told to Stand.</summary>
        public void Glow()
        {
            if (_glow == null) return;
            _glow.transform.SetPositionAndRotation(transform.position, Quaternion.identity);
            Vector3 up = transform.up;
            ShowLamp[] lamps = _body.Model.Lamps;
            for (int i = 0; i < lamps.Length; i++)
            {
                ShowLamp lamp = lamps[i];
                Vector3 at = transform.rotation * SleighOutfit.ToUnity(lamp.At);
                lamp.At = new Vec3(at.x, at.y, at.z);
                if (lamp.OnSnow && up.y > 0.2f)
                {
                    // The snow under it leans as the sled does
                    lamp.SlopeX = -up.x / up.y;
                    lamp.SlopeZ = -up.z / up.y;
                }
                _glow.Turn(i, lamp);
            }
        }
    }
}
