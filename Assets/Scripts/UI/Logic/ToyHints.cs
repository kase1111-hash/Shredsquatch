using Shredsquatch.Tricks;
using Shredsquatch.Wildlife;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The one-time hints for the throwing toys, the bear chase, the snow belts and smooth tricks, shown on the HUD's prompt
    /// panel (two lines of 28 px at most, each under the panel's 840 px). Every rider sees them
    /// once, new or not: the first-runs tutorial only reaches riders with fewer than three runs.
    /// A rider on the on-screen touch controls is told about those instead (TouchText): the
    /// caller says which, as this class knows nothing of the engine.
    /// </summary>
    public static class ToyHints
    {
        /// <summary>PlayerPrefs keys that remember a hint was shown.</summary>
        public const string ThrowSeenKey = "HintThrowSeen";
        public const string StunSeenKey = "HintStunSeen";
        public const string BearSeenKey = "HintBearSeen";
        public const string BeltSeenKey = "HintBeltSeen";
        public const string SmoothSeenKey = "HintSmoothSeen";

        /// <summary>The throw hint comes on the first run that gets this far (km).</summary>
        public const float ThrowHintKm = 0.2f;

        /// <summary>The stun hint waits this long after the Sasquatch shows up, for its announcement to clear.</summary>
        public const float StunHintDelay = 4f;

        /// <summary>The snow belt's hint comes when one lies this far ahead at the most, and this far to a side (m); never for the one at the start.</summary>
        public const float BeltHintAhead = 70f, BeltHintAside = 30f, BeltHintFromZ = 600f;

        /// <summary>The bear hint waits this long after the bear being chased breaks into a run, for "BEAR!" to clear.</summary>
        public const float BearHintDelay = WildlifeText.BearSeconds;

        /// <summary>The smooth hint waits this long after the landing it is about, for the trick's popup to clear.</summary>
        public const float SmoothHintDelay = 2.2f;

        public const string ThrowAndAim = "F/left click/RT: tap short, hold far - right click/(Y) aims";
        public const string CrosshairAndView = "C or R3 shows the crosshair - V or SELECT for the chase view";
        public const string Stun = "Look back and hold a throw: hit the Sasquatch to daze it";
        public const string Belt = "HOP ON! A snow belt gives you a push back up to speed";
        public const string Smooth = "Keep turning all the way through a jump for SMOOTH points";
        public const string Bear = "Catch the bear: ride into it - a throw makes it stumble";

        /// <summary>
        /// The throw hint for what this rider has not found yet: both lines, one of them, or null
        /// when they have already thrown, aimed, switched the crosshair and changed the view.
        /// </summary>
        public static string ThrowHint(bool thrown, bool aimed, bool crosshairToggled, bool viewToggled)
        {
            return ThrowHint(thrown, aimed, crosshairToggled, viewToggled, false);
        }

        /// <summary>
        /// The throw hint in the words of the controls in use. The on-screen controls have no
        /// crosshair button, so on touch the second line is about the view alone, and a rider who
        /// has thrown, aimed and changed the view has nothing left to find.
        /// </summary>
        public static string ThrowHint(bool thrown, bool aimed, bool crosshairToggled, bool viewToggled, bool touch)
        {
            bool throwing = !(thrown && aimed);
            bool looking = touch ? !viewToggled : !(crosshairToggled && viewToggled);
            string throwLine = touch ? TouchText.ToyThrow : ThrowAndAim;
            string lookLine = touch ? TouchText.ToyView : CrosshairAndView;

            if (throwing && looking) return throwLine + "\n" + lookLine;
            if (throwing) return throwLine;
            if (looking) return lookLine;
            return null;
        }

        /// <summary>How to daze the Sasquatch, in the words of the controls in use.</summary>
        public static string StunHint(bool touch)
        {
            return touch ? TouchText.ToyStun : Stun;
        }

        /// <summary>
        /// Whether the bear hint is due now: never seen (a rider who has tagged a bear has seen it
        /// done), and the bear being chased broke into a run (at <paramref name="appearedAt"/>, run
        /// seconds, or below 0 for no chase on: <see cref="BearAppearedAt"/>) at least
        /// <see cref="BearHintDelay"/> ago.
        /// </summary>
        public static bool BearHintDue(bool seen, float appearedAt, float now)
        {
            return !seen && appearedAt >= 0f && now >= appearedAt + BearHintDelay;
        }

        /// <summary>
        /// The smooth hint's clock after a trick at <paramref name="now"/>: one that turned, in an air long enough for the
        /// bonus, and did not get it starts the clock (below 0: not started). Any other trick leaves it as it was.
        /// </summary>
        public static float SmoothMissedAt(in LastTrick trick, float missedAt, float now)
        {
            bool missed = trick.Kind == LastTrickKind.Air && trick.Turned && !trick.Smooth && trick.AirTime >= StyleMeter.LeastAir;
            return missed ? now : missedAt;
        }

        /// <summary>Whether the smooth hint is due now: never seen (nor a smooth trick landed), and one missed the bonus a moment ago.</summary>
        public static bool SmoothHintDue(bool seen, float missedAt, float now)
        {
            return !seen && missedAt >= 0f && now >= missedAt + SmoothHintDelay;
        }

        /// <summary>True for the bear news that ends the chase the bear hint teaches: tagged, or it got away (BearChase.EndedBy).</summary>
        public static bool EndsBearChase(WildlifeMoment moment)
        {
            return BearChase.EndedBy(moment);
        }

        /// <summary>
        /// The bear hint's clock after a piece of wildlife news at <paramref name="now"/>: a bear
        /// breaking into a run (re)starts it, as its chase is the one on now, and the chase's end
        /// stops it (below 0), so a hint not shown by then waits for the next bear rather than
        /// teach a chase that is over. Any other news leaves it as it was. A chase can also end
        /// with no news (a scripted bear put in the chased one's place); TutorialPrompts stops the
        /// clock for that by watching WildlifeDirector.Bear.Active.
        /// </summary>
        public static float BearAppearedAt(WildlifeMoment moment, float appearedAt, float now)
        {
            if (moment == WildlifeMoment.BearAppeared) return now;
            return EndsBearChase(moment) ? -1f : appearedAt;
        }
    }
}
