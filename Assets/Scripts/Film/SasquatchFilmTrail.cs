using UnityEngine;
using Shredsquatch.Tracks;

namespace Shredsquatch.Film
{
    /// <summary>
    /// What one of the two leaves in the snow and throws up from it, with the systems the game has for the
    /// player's own board: the line (SnowTrackSystem), the lumps (CarveSpray), the dust (SnowDust), and the
    /// smear and the dent of a fall. The Sasquatch's board is twice as wide, and so is its line.
    /// </summary>
    internal sealed class SasquatchFilmTrail
    {
        private const float MarkFrom = 1.5f;        // m/s, as BoardTracks
        private const float NoseReach = 0.7f, EdgeReach = 0.15f, SkidReach = 0.5f, BodyReach = 0.3f;
        private const float RingSize = 1.3f, RingSpread = 3f;
        private const float DentStrength = 0.9f;

        private readonly float _wide;
        private CarveSpray _spray = new CarveSpray();
        private SnowTrackSystem _system;
        private int _stroke = -1;
        private bool _slid;

        public SasquatchFilmTrail(float wide)
        {
            _wide = wide;
        }

        /// <summary>One frame of a board at feet, going along travel (flat, one long) at velocity.</summary>
        public void Step(Vector3 feet, Vector3 travel, Vector3 velocity, in SasquatchFilmRider rider, bool grounded, Camera cam, float dt)
        {
            SnowTrackSystem system = SnowTrackSystem.Instance;
            if (system == null) return;
            if (system != _system)
            {
                _system = system;
                _stroke = -1;
            }
            if (_stroke < 0) _stroke = system.OpenStroke();

            float speed = (float)rider.Speed, lean = (float)rider.Lean, kmh = speed * 3.6f;
            bool down = rider.Fall == SasquatchFilmFall.Tumble || rider.Fall == SasquatchFilmFall.Sit;
            Vector3 mark = feet + travel * (NoseReach * _wide);
            bool ice = system.IsIceAt(mark.x, mark.z);
            bool contact = grounded && speed >= MarkFrom;

            TrackLook look = down ? TrackProfile.BodySlide() : TrackProfile.Board(lean, rider.Braking, ice);
            look.Width *= _wide;
            float heading = Mathf.Atan2(travel.x, travel.z);
            if (_stroke >= 0) system.Mark(_stroke, mark, heading, look, contact);

            if (cam != null)
            {
                float thrown = contact && !down ? kmh : 0f;
                _spray.Step(feet, travel, velocity, thrown, lean, 0f, rider.Braking, ice ? 1f : 0f, cam, dt);
            }

            Dent(system, feet, heading, grounded, rider.Fall == SasquatchFilmFall.Sit && speed < MarkFrom);
            Dust(feet, travel, velocity, speed, kmh, lean, contact, down, rider.Braking);
        }

        // Where the slide came to rest, once a fall
        private void Dent(SnowTrackSystem system, Vector3 feet, float heading, bool grounded, bool rests)
        {
            if (rests && !_slid && grounded)
            {
                Lift();
                system.Stamp(feet, heading, TrackProfile.SitzmarkLength * _wide, TrackProfile.SitzmarkWidth * _wide,
                    TrackKind.Slide, DentStrength, TrackProfile.SlideLife);
                Puff(feet, Vector3.zero, SnowDustRules.RestPuffs, RingSpread * 0.6f);
            }
            _slid = rests;
        }

        private void Dust(Vector3 feet, Vector3 travel, Vector3 velocity, float speed, float kmh, float lean, bool contact, bool down, bool braking)
        {
            SnowDust dust = SnowDust.Instance;
            if (dust == null) return;
            DustSurface surface = contact ? SnowDust.SurfaceAt(feet) : DustSurface.None;
            if (down)
            {
                dust.Plume(feet, travel, velocity, SnowDustRules.SlideRate(speed, surface), 0f, BodyReach * _wide, SnowDustRules.SlideStrength);
                return;
            }
            dust.Plume(feet, travel, velocity, SnowDustRules.Rate(kmh, lean, 0f, braking, surface),
                braking ? 0f : SnowDustRules.Side(lean), (braking ? SkidReach : EdgeReach) * _wide, SnowDustRules.Strength(kmh, lean, 0f, braking));
        }

        /// <summary>Down again after so long in the air: a ring of dust.</summary>
        public void Land(Vector3 feet, Vector3 velocity, float airTime)
        {
            SnowDust dust = SnowDust.Instance;
            if (dust == null) return;
            Puff(feet, velocity * SnowDustRules.Carry, SnowDustRules.LandingPuffs(airTime, SnowDust.SurfaceAt(feet), dust.IsLight), RingSpread);
        }

        private void Puff(Vector3 at, Vector3 push, int count, float spread)
        {
            if (SnowDust.Instance != null && count > 0) SnowDust.Instance.Puff(at, push, count, RingSize * Mathf.Sqrt(_wide), spread);
        }

        private void Lift()
        {
            if (_system != null && _stroke >= 0) _system.Lift(_stroke);
        }

        /// <summary>Somewhere else on the mountain: the line ends here, and nothing is left in the air.</summary>
        public void Cut()
        {
            Lift();
            _spray.Clear();
            _slid = false;
        }

        public void Shift(Vector3 delta) => _spray.Shift(delta);

        public void Close()
        {
            if (_system != null && _stroke >= 0) _system.CloseStroke(_stroke);
            _stroke = -1;
            _spray.Dispose();
        }
    }
}
