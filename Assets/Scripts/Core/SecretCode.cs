using System;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The old button sequence. While it is on, throws are bananas, a crash is over sooner and the board
    /// leaves glitter. Until the page or the game is closed: nothing saves it, and entering the sequence
    /// again turns it off. Nothing a player reads may give it away (SecretsSecrecyTests).
    /// </summary>
    public static class SecretCode
    {
        /// <summary>Whether it is on.</summary>
        public static bool On { get; private set; }

        /// <summary>It was turned on or off.</summary>
        public static event Action Changed;

        /// <summary>Turn it on, or off again. Raises Changed only when that changes something.</summary>
        public static void Set(bool on)
        {
            if (On == on) return;
            On = on;
            SafeExecution.TryInvoke(Changed, "SecretCode.Changed");
        }

#if UNITY_5_3_OR_NEWER
        // With domain reload off in the editor, statics outlive the play they belong to
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            On = false;
            Changed = null;
        }
#endif
    }
}
