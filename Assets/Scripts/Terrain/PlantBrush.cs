using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Tracks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A board running through a chunk's plants (PlantSpots): a puff of the snow that lay on them and a rustle. That is
    /// all it does; nothing stops, slows or scores. It sits on the plants' own object, so it goes with the chunk, and
    /// it does nothing at all while the rider is on another one.
    /// </summary>
    public class PlantBrush : MonoBehaviour
    {
        // A plant's own puff: a few bits, small, carried a little way along with the board
        private const int Bits = 3;
        private const float PuffSize = 0.8f;
        private const float PuffSpread = 1.6f;
        private const float Carry = 0.35f;
        private const float FullSpeed = 22f;        // m/s: as loud as it gets

        private PlantSpots _spots;
        private Transform _rider;
        private Vector3 _was;
        private bool _here;
        private float _quietUntil;

        /// <summary>How many plants have been brushed (for tests).</summary>
        public int Brushed { get; private set; }

        public void Init(PlantSpots spots, Transform rider)
        {
            _spots = spots;
            _rider = rider;
        }

        private void Update()
        {
            if (_spots == null || _rider == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // The chunk is only ever moved, never turned or scaled
            Step(_rider.position - transform.position, Time.deltaTime);
        }

        /// <summary>The rider is at local (chunk space) now, seconds after the last call.</summary>
        public void Step(Vector3 local, float seconds)
        {
            Vector3 from = _was;
            bool known = _here;
            _was = local;
            _here = true;
            if (!known || !(seconds > 0f)) return;

            Vector3 move = local - from;
            float speed = move.magnitude / seconds;
            if (move.sqrMagnitude > PlantSpots.LongestStep * PlantSpots.LongestStep || speed < PlantSpots.SlowestRustle) return;

            int hit = _spots.Through(from.x, from.z, local.x, local.y, local.z, Time.time, out float x, out float y, out float z);
            if (hit < 0 || Time.time < _quietUntil) return;
            _quietUntil = Time.time + PlantSpots.Gap;
            Brushed++;

            Vector3 at = transform.position + new Vector3(x, y + 0.2f, z);
            if (SnowDust.Instance != null) SnowDust.Instance.Puff(at, move / seconds * Carry, Bits, PuffSize, PuffSpread);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.PlantRustle, Mathf.Lerp(0.2f, 0.55f, speed / FullSpeed));
        }
    }
}
