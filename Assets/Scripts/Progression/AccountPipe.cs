namespace Shredsquatch.Progression
{
    /// <summary>The way out to the page that has the player's account. What comes back is AccountSave.Take.</summary>
    public interface IAccountPipe
    {
        /// <summary>The game can be told now what the account holds.</summary>
        void Ready();

        /// <summary>The account should hold this.</summary>
        void Send(string text);

        /// <summary>The account holds all there is.</summary>
        void Agree();

        /// <summary>A device id kept at once in this browser, beside the save (IAccountShelf.FirstId). Empty for none.</summary>
        string Note { get; set; }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>Assets/Plugins/WebGL/AccountSave.jslib.</summary>
    public sealed class PagePipe : IAccountPipe
    {
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void AccountSaveReady();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void AccountSaveSend(string text);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void AccountSaveAgree();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void AccountSaveNote(string text);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern string AccountSaveNoted();

        public void Ready() => AccountSaveReady();

        public void Send(string text) => AccountSaveSend(text);

        public void Agree() => AccountSaveAgree();

        public string Note
        {
            get => AccountSaveNoted();
            set => AccountSaveNote(value);
        }
    }
#endif
}
