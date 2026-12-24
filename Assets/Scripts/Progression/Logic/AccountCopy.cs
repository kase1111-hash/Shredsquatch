using System;

namespace Shredsquatch.Progression
{
    /// <summary>Where a device's save is kept, for AccountCopy: PlayerPrefs in the game (AccountShelf).</summary>
    public interface IAccountShelf
    {
        /// <summary>What is saved now, with all that has been counted. A copy: changing it changes nothing.</summary>
        LocalSave Read();

        /// <summary>Save the link and the id, in one go, with whatever else waits to be saved.</summary>
        void KeepLink(LocalSave save);

        /// <summary>Save everything in one go, or nothing of it: then it throws.</summary>
        void Keep(LocalSave save);

        /// <summary>
        /// The id this device was given as it was linked, kept somewhere else than the save and at once. A browser
        /// writes the save out a moment later, and one closed in that moment would come back with its old totals
        /// and no link, and count them again as another device. Empty when there is none.
        /// </summary>
        string FirstId { get; set; }

        string ToJson(SaveFile file);

        /// <summary>Null, or any exception, for what cannot be read.</summary>
        SaveFile FromJson(string json);
    }

    /// <summary>
    /// The player's progress on this device and the copy in the player's account, kept the same. The account's
    /// text comes in (Take), at any time and any number of times; what the account should hold goes out
    /// (Answer); and at the title the game itself takes over what has come in (Apply). It knows nothing of
    /// Unity, of the page or of time.
    /// What a device sends it has saved first, so whatever is lost on the way, or half done when the page
    /// closes, is made good by the next exchange.
    /// </summary>
    public sealed class AccountCopy
    {
        // The same text again and again means that another device keeps answering it with something else, which
        // two builds of the game could do for ever
        private const int MostTheSame = 5;

        private readonly IAccountShelf _shelf;
        private readonly Func<long> _utcTicks;
        private readonly Func<string> _newId;
        private readonly int _longest;

        private bool _heard;            // the account has said what it has
        private bool _newer;            // and it is from a later version of the game: hands off
        private bool _waitForOwn;       // or damaged: not to be written over before there is something new to save
        private SaveFile _account;      // all that has come from it, null when it has nothing
        private SaveFile _held;         // what it holds now
        private bool _toApply;
        private bool _linkSeen;         // the link was there as the game started, so it is safely saved
        private string _lastSent;
        private int _sent;

        /// <param name="utcTicks">The time, for looks: the last ones picked win.</param>
        /// <param name="newId">A new device's name for itself: another each time, among all devices there are.</param>
        /// <param name="longest">The longest text to send.</param>
        public AccountCopy(IAccountShelf shelf, Func<long> utcTicks, Func<string> newId, int longest = SaveText.Longest)
        {
            _shelf = shelf;
            _utcTicks = utcTicks;
            _newId = newId;
            _longest = longest;
        }

        /// <summary>Something has come from the account that the game has not taken over yet (Apply).</summary>
        public bool HasNews => _toApply;

        /// <summary>The account is known to hold all there is to save here: the last Answer was null for that reason.</summary>
        public bool Agreed { get; private set; }

        /// <summary>The account's text, as it is now. Empty when it has none.</summary>
        public SaveTextKind Take(string text)
        {
            SaveTextKind kind = SaveText.Read(text, _shelf.FromJson, out SaveFile file);
            _heard = true;
            Agreed = false;
            _newer = kind == SaveTextKind.Newer;
            _waitForOwn = kind == SaveTextKind.Damaged;
            _held = file;
            if (kind == SaveTextKind.Good)
            {
                // An older text can come after a newer one: together they are the newer one
                _account = SaveMerge.Merge(_account, file);
                _toApply = true;
            }
            return kind;
        }

        /// <summary>The player has done something on this device that is worth saving.</summary>
        public void Changed()
        {
            _waitForOwn = false;
        }

        /// <summary>
        /// The text the account should hold, or null when it holds that already, has said nothing yet, or is to
        /// be left alone. The answer is taken for sent. Looks that were changed are stamped here in any case.
        /// </summary>
        public string Answer()
        {
            Agreed = false;
            LocalSave local = _shelf.Read();
            if (!Advance(local)) return null;
            if (!_heard || _newer || _waitForOwn) return null;

            SaveFile all = SaveMerge.Merge(local.ToFile(), _account);
            string text = SaveText.Write(all, _shelf.ToJson, out SaveFile kept, _longest);
            // Not what is different from it but what it lacks: a text that had to be cut says less than another
            // device's may, and the two would answer each other for ever
            if (text == null) return null;
            if (Same(SaveMerge.Merge(kept, _held), SaveMerge.Normal(_held)))
            {
                Agreed = _held != null;
                return null;
            }

            _sent = string.Equals(text, _lastSent, StringComparison.Ordinal) ? _sent + 1 : 1;
            _lastSent = text;
            if (_sent > MostTheSame) return null;
            _held = kept;
            return text;
        }

        /// <summary>
        /// Save what has come from the account together with what is here. Only while no run is going, as a run
        /// writes the progress it began with. True when that changed what is saved: the game has to read it again.
        /// </summary>
        public bool Apply()
        {
            if (!_toApply || _account == null) return false;

            LocalSave local = _shelf.Read();
            if (!Advance(local)) return false;
            SaveFile mine = local.ToFile();
            SaveFile all = SaveMerge.Merge(mine, _account);
            DeviceCounts shown = local.Counts;
            string looks = SaveLooks.Write(local.Looks);

            local.Take(all);
            bool changed = !shown.Same(local.Counts) || looks != SaveLooks.Write(local.Looks)
                || !Same(mine, all);
            if (changed) _shelf.Keep(local);
            _toApply = false;
            return changed;
        }

        // The link up to date with the game, and saved if that changed it. False when there is none, and none is wanted
        private bool Advance(LocalSave local)
        {
            bool made = false;
            if (local.Link != null)
            {
                if (!_linkSeen && !string.IsNullOrEmpty(_shelf.FirstId)) _shelf.FirstId = string.Empty;
            }
            else
            {
                // Without an account there is nothing to be linked to
                if (!_heard || _newer) return false;
                if (string.IsNullOrEmpty(local.DeviceId)) local.Link = SaveLink.First(MakeId(local.Counts));
                else local.Link = SaveLink.Recover(local.DeviceId, _account, local.Counts);
                made = true;
            }
            _linkSeen = true;
            local.DeviceId = local.Link.Id;

            bool changed = local.Link.Advance(local.Counts, SaveLooks.Write(local.Looks), _utcTicks());
            if (made || changed) _shelf.KeepLink(local);
            return true;
        }

        // Another for every device. But totals that were given one just before the page closed are that device's
        // still, and have been merged with nobody's, or the link would have been saved with them
        private string MakeId(DeviceCounts now)
        {
            string id = now.IsNothing ? string.Empty : _shelf.FirstId;
            if (!string.IsNullOrEmpty(id)) return id;

            do id = _newId();
            while (_account != null && _account.Devices.Exists(device => device.Id == id));
            _shelf.FirstId = id;
            return id;
        }

        private bool Same(SaveFile a, SaveFile b) => string.Equals(_shelf.ToJson(a), _shelf.ToJson(b), StringComparison.Ordinal);
    }
}
