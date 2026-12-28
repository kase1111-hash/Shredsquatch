using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using Shredsquatch.UI;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The Sasquatch gives signs of itself before it comes, in every run that has a chase: a roar from up the slope
    /// behind the rider, twice (SignSchedule), and before each a line of giant footprints down the snow ahead
    /// (SignPrints). A rider who has never met it reads a line about each as well. It lives apart from the
    /// Sasquatch, which is made late and switched off until it hunts.
    /// </summary>
    public sealed class FirstSigns : MonoBehaviour
    {
        /// <summary>PlayerPrefs key: this rider has had a Sasquatch after them.</summary>
        public const string MetKey = "SasquatchMet";

        // How long a line may wait for the prompts before it (s), and how often a place for the prints is looked for
        private const float LineWaits = 12f;
        private const float LookEvery = 0.25f;

        // Pressed in no deeper than this: they are there for who looks where they ride, not painted on the slope
        private const float PrintStrength = 0.6f;
        private const float ClearRadius = 0.5f;

        private readonly SignSchedule _schedule = new SignSchedule();
        private readonly Vector3[] _at = new Vector3[SignPrints.Count];
        private readonly float[] _yaw = new float[SignPrints.Count];
        private GameManager _gameManager;
        private SasquatchAI _sasquatch;
        private TutorialPrompts _prompts;
        private Transform _player;
        private SnowboardPhysics _physics;
        private float _nextLook;
        private SignAim _aim;
        private bool _met;

        /// <summary>The roars and the lines of footprints given this run.</summary>
        public int Roars { get; private set; }
        public int Lines { get; private set; }

        /// <summary>The Sasquatch whose coming is what a rider meets (none is fine).</summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            if (_sasquatch != null) _sasquatch.OnSpawn -= HandleSpawn;
            _sasquatch = sasquatch;
            if (_sasquatch != null) _sasquatch.OnSpawn += HandleSpawn;
        }

        /// <summary>Who puts the lines on the HUD, in turn with its own (none is fine).</summary>
        public void SetPrompts(TutorialPrompts prompts) { _prompts = prompts; }

        /// <summary>The rider the footprints are laid in front of.</summary>
        public void SetPlayer(GameObject player)
        {
            _player = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
        }

        private void Start()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager == null) return;
            _gameManager.OnRunStarted += HandleRunStarted;
            _gameManager.OnRunContinued += HandleRunContinued;
        }

        private void OnDestroy()
        {
            SetSasquatch(null);
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted -= HandleRunStarted;
                _gameManager.OnRunContinued -= HandleRunContinued;
            }
            _gameManager = null;
        }

        private void HandleRunStarted()
        {
            _schedule.Reset();
            _nextLook = 0f;
            _aim = default;
            Roars = Lines = 0;

            // Who has ever ridden as far as it comes has met it, also before this was written down
            _met = PlayerPrefs.GetInt(MetKey, 0) != 0 || _gameManager.Progress.BestDistance >= ChaseRules.SpawnKm;
        }

        private void HandleRunContinued(KeptRun run)
        {
            _schedule.Continue(_gameManager.CurrentRun.Distance, Tuning().SpawnKm);
        }

        private void HandleSpawn()
        {
            if (_met) return;
            _met = true;
            PlayerPrefs.SetInt(MetKey, 1);
        }

        private ChaseTuning Tuning() => ChaseTuning.For(_gameManager.CurrentDifficulty);

        private void Update()
        {
            if (_gameManager == null || _gameManager.CurrentState != GameState.Playing || _schedule.Next >= SignSchedule.Count) return;
            if (!GameModes.HasSasquatch(_gameManager.CurrentMode, _gameManager.CurrentDifficulty)) return;

            if (_physics != null) _aim.Feed(_physics.Velocity.x, _physics.Velocity.z, Time.deltaTime);
            float km = _gameManager.CurrentRun.Distance;
            float spawnKm = Tuning().SpawnKm;
            if (_schedule.WantsPrints(km, spawnKm) && Time.time >= _nextLook)
            {
                _nextLook = Time.time + LookEvery;
                if (TryLayPrints(_schedule.Next, _schedule.LastPrints(km, spawnKm))) _schedule.NotePrints();
            }

            int sign = _schedule.Roar(km, spawnKm);
            if (sign < 0) return;
            Roars++;
            if (GameAudioDirector.Instance != null && _player != null) GameAudioDirector.Instance.RoarFromBehind(_player.position, sign > 0);
            if (sign == 0) Say(ChaseText.FarSign);
        }

        private void Say(string line)
        {
            if (!_met && _prompts != null) _prompts.Tell(line, LineWaits);
        }

        /// <summary>
        /// Lay the line of footprints down the rider's way, all of it at once. False where too little of it, or of
        /// its middle, would be on open snow: a little further on there may be more. A rider heading far across the
        /// slope is waited for, unless it is the last chance.
        /// </summary>
        private bool TryLayPrints(int sign, bool last)
        {
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (tracks == null || _physics == null) return false;

            Vector3 velocity = _physics.Velocity;
            if (velocity.z < 3f) return false;
            float ahead = SignPrints.Ahead(velocity.z);
            if (!last && !_aim.Settled(ahead)) return false;
            Vector3 rider = _player.position;
            float x = rider.x + _aim.Aside(ahead);
            float z = rider.z + ahead;

            int open = 0, middle = 0;
            for (int i = 0; i < SignPrints.Count; i++)
            {
                // The far one's walker went one way, the near one's the other
                SignPrints.At(i, sign == 0, out float across, out float down, out _yaw[i]);
                _at[i] = new Vector3(x + across, float.NaN, z + down);
                if (!TryOpenSnow(tracks, ref _at[i])) continue;
                open++;
                if (SignPrints.IsMiddle(i)) middle++;
            }
            if (open < SignPrints.LeastOpen || middle < SignPrints.LeastMiddle) return false;

            for (int i = 0; i < SignPrints.Count; i++)
            {
                if (float.IsNaN(_at[i].y)) continue;
                tracks.Stamp(_at[i], _yaw[i], SignPrints.Length, SignPrints.Width, TrackKind.GiantPrint, PrintStrength, TrackProfile.PrintLife);
                for (int t = 0; t < SignPrints.Toes; t++)
                {
                    SignPrints.ToeAt(t, _yaw[i], out float across, out float down);
                    tracks.Stamp(_at[i] + new Vector3(across, 0f, down), _yaw[i], SignPrints.ToeLength, SignPrints.ToeWidth,
                        TrackKind.GiantPrint, PrintStrength, TrackProfile.PrintLife);
                }
            }
            Lines++;

            // They are in front of the rider now
            if (sign > 0) Say(ChaseText.NearSign);
            return true;
        }

        // Snow that is loaded, not ice, off the jumps, chutes and buildings, and nothing standing on it
        private static bool TryOpenSnow(SnowTrackSystem tracks, ref Vector3 at)
        {
            if (!tracks.TryGetSurface(RiverLevel.None, at.x, at.z, out float height, out _)) return false;
            var ground = new Vector3(at.x, height, at.z);
            if (tracks.IsIceAt(ground)) return false;
            WildlifeDirector wildlife = WildlifeDirector.Instance;
            if (wildlife != null && !(wildlife.IsFreeSnow(at.x, at.z) && wildlife.IsClear(ground, ClearRadius))) return false;
            at = ground;
            return true;
        }
    }
}
