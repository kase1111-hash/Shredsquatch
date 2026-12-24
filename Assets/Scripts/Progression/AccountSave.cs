using System;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// Keeps the player's progress in the player's account as well as in this browser. Only the web build has
    /// one, and it makes itself; its name and its public methods are what the page calls (SendMessage).
    /// The page says what the account holds (Take), as soon as it knows and again whenever another device has
    /// written; until it does, nothing is sent, and a page without an account never does. It gets its answer
    /// within a moment, whatever is going on. Otherwise what the account should hold goes out soon after a run,
    /// a purchase, an achievement or a change of looks, but not while riding: putting it together takes a
    /// moment, and a frame of a run has none to spare. What comes in is taken over at the title. The rules are
    /// AccountCopy's.
    /// </summary>
    public sealed class AccountSave : MonoBehaviour
    {
        public const string ObjectName = "AccountSave";

        // Long enough for the browser to have written the save itself out first
        private const float SendSeconds = 1f;
        private const float LooksSeconds = 2f;      // a dragged colour changes them every frame

        public static AccountSave Instance { get; private set; }

        private IAccountPipe _pipe;
        private AccountCopy _copy;
        private GameManager _game;
        private AchievementManager _achievements;
        private float _sendIn;          // seconds left; 0 when nothing waits
        private bool _owesAnswer;       // to the page, which has just said what the account holds
        private bool _failed;

#if UNITY_WEBGL && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void MakeItself()
        {
            Make(new PagePipe());
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>The one there is, talking to this page. Tests have a page of their own.</summary>
        public static AccountSave Make(IAccountPipe pipe)
        {
            var obj = new GameObject(ObjectName);
            var save = obj.AddComponent<AccountSave>();
            save._pipe = pipe;
            save._copy = new AccountCopy(new AccountShelf(pipe), () => DateTime.UtcNow.Ticks, () => Guid.NewGuid().ToString("N").Substring(0, 16));
            Instance = save;
            DontDestroyOnLoad(obj);
            return save;
        }

        private void OnEnable()
        {
            GameSettings.Changed += HandleLooks;
            GearSettings.Changed += HandleLooks;
        }

        private void OnDisable()
        {
            GameSettings.Changed -= HandleLooks;
            GearSettings.Changed -= HandleLooks;
            Listen((GameManager)null);
            Listen((AchievementManager)null);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            Try(_pipe.Ready);
        }

        private void Update()
        {
            // Both are made by the scene, and may be made after this
            if (_game != GameManager.Instance) Listen(GameManager.Instance);
            if (_achievements != AchievementManager.Instance) Listen(AchievementManager.Instance);

            // A run of the last visit that has still to be counted may be in what has come in already
            if (_copy.HasNews && _game != null && _game.CurrentState == GameState.MainMenu && !_game.CutOffWaits) Try(TakeOver);

            if (_sendIn <= 0f || (!_owesAnswer && _game != null && _game.CurrentState == GameState.Playing)) return;
            _sendIn -= Time.unscaledDeltaTime;
            if (_sendIn <= 0f) SendNow();
        }

        /// <summary>The page: this is what the account holds, empty for nothing yet.</summary>
        [UnityEngine.Scripting.Preserve]
        public void Take(string text)
        {
            Try(() =>
            {
                SaveTextKind kind = _copy.Take(text);
                if (kind == SaveTextKind.Damaged) Debug.LogWarning("[AccountSave] The account's copy of the save cannot be read");
                else if (kind == SaveTextKind.Newer) Debug.LogWarning("[AccountSave] The account's copy of the save is from a later version of the game, and is left as it is");
                _owesAnswer = true;
                SendIn(SendSeconds);
            });
        }

        /// <summary>The page has been hidden, and may be closed next: what waits goes out now.</summary>
        [UnityEngine.Scripting.Preserve]
        public void Hidden()
        {
            if (_sendIn > 0f) SendNow();
        }

        private void SendNow()
        {
            _sendIn = 0f;
            _owesAnswer = false;
            Try(() =>
            {
                string text = _copy.Answer();
                if (text != null) _pipe.Send(text);
                else if (_copy.Agreed) _pipe.Agree();
            });
        }

        // The game reads the save again, in an order: the title shows the progress as soon as it is told
        // (GameManager.OnProgressReplaced), so all it shows is read before; and what the rider wears and rides
        // hangs on the progress, so those are told after
        private void TakeOver()
        {
            if (!_copy.Apply()) return;

            if (_achievements != null) _achievements.Reload();
            if (LeaderboardManager.Instance != null) LeaderboardManager.Instance.Reload();
            GameSettings.Forget();
            GearSettings.Forget();
            _game.ReloadProgress();
            GameSettings.Reload();
            GearSettings.Reload();
            SendIn(SendSeconds);
        }

        private void HandleSaved()
        {
            _copy.Changed();
            SendIn(SendSeconds);
        }

        private void HandleAchievement(Achievement achievement)
        {
            HandleSaved();
        }

        private void HandleLooks()
        {
            // Other settings come this way too: then there is nothing new to send
            SendIn(LooksSeconds);
        }

        private void SendIn(float seconds)
        {
            _sendIn = Mathf.Max(_sendIn, seconds);
        }

        private void Listen(GameManager game)
        {
            if (_game != null)
            {
                _game.OnRunRecorded -= HandleSaved;
                _game.OnSnowBikeBought -= HandleSaved;
            }
            _game = game;
            if (_game != null)
            {
                _game.OnRunRecorded += HandleSaved;
                _game.OnSnowBikeBought += HandleSaved;
            }
        }

        private void Listen(AchievementManager achievements)
        {
            if (_achievements != null) _achievements.OnAchievementUnlocked -= HandleAchievement;
            _achievements = achievements;
            if (_achievements != null) _achievements.OnAchievementUnlocked += HandleAchievement;
        }

        // The account is an extra: when it fails, the game goes on with the save in this browser
        private void Try(Action step)
        {
            if (_failed) return;
            try
            {
                step();
            }
            catch (Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[AccountSave] The save stays in this browser until the game starts again: " + ex.Message);
            }
        }
    }
}
