// The controller's rumble in a browser. Unity's own web build knows the pad's sticks and buttons but not its
// motors, so the game asks the page's gamepad for them. Chrome, Edge and Safari on a Mac have them; without
// them every call here does nothing.
// Called by Assets/Scripts/Core/WebPage.cs.
mergeInto(LibraryManager.library, {
  $PadRumble: {
    // The motor an effect was last played on, and its pad's number
    playing: null,
    index: -1,

    // Old versions of Firefox have a motor of another kind, which knows one strength only
    motor: function (pad) {
      if (pad.vibrationActuator && typeof pad.vibrationActuator.playEffect === 'function') return pad.vibrationActuator;
      var old = pad.hapticActuators && pad.hapticActuators[0];
      return old && typeof old.pulse === 'function' ? old : null;
    },

    // The pad used last, as the game takes it, one laid out as the game knows it before any other. Asked anew
    // each time: the browser hands out a fresh picture of the pads at every call. (Unity takes
    // getGamepads away for good if it has ever thrown.)
    find: function () {
      if (typeof navigator.getGamepads !== 'function') return null;
      var pads = navigator.getGamepads() || [];
      var best = null;
      for (var i = 0; i < pads.length; i++) {
        var pad = pads[i];
        if (!pad || !pad.connected || !PadRumble.motor(pad)) continue;
        if (best) {
          var known = pad.mapping === 'standard';
          var bestKnown = best.mapping === 'standard';
          if (known !== bestKnown ? !known : pad.timestamp <= best.timestamp) continue;
        }
        best = pad;
      }
      return best;
    },

    // A pad that will not says so in a rejected promise. Nobody needs to hear of it, a page's crash report least of all
    quiet: function (promise) {
      if (promise && typeof promise.catch === 'function') promise.catch(function () { });
    },

    stop: function () {
      var motor = PadRumble.playing;
      PadRumble.playing = null;
      PadRumble.index = -1;
      if (!motor) return;
      try {
        if (typeof motor.reset === 'function') PadRumble.quiet(motor.reset());
        else if (typeof motor.playEffect === 'function') PadRumble.quiet(motor.playEffect('dual-rumble', { startDelay: 0, duration: 1, strongMagnitude: 0, weakMagnitude: 0 }));
        else PadRumble.quiet(motor.pulse(0, 1));
      } catch (e) {
        // The pad is gone
      }
    },

    // 0 for anything that is no number
    level: function (value) {
      return value > 0 ? Math.min(1, value) : 0;
    }
  },

  // strong is the slow heavy motor (left), weak the quick light one (right), both 0 to 1. A new effect
  // takes the place of the last. 1 if a pad was given it
  PadRumblePlay__deps: ['$PadRumble'],
  PadRumblePlay: function (strong, weak, seconds) {
    try {
      var pad = PadRumble.find();
      if (!pad) return 0;
      if (PadRumble.playing && PadRumble.index !== pad.index) PadRumble.stop();

      strong = PadRumble.level(strong);
      weak = PadRumble.level(weak);
      // No effect may outlive the game's idea of it by much
      var milliseconds = Math.round(1000 * Math.min(2, Math.max(0.001, seconds || 0)));
      var motor = PadRumble.motor(pad);
      PadRumble.playing = motor;
      PadRumble.index = pad.index;
      if (typeof motor.playEffect === 'function') {
        PadRumble.quiet(motor.playEffect('dual-rumble', {
          startDelay: 0, duration: milliseconds, strongMagnitude: strong, weakMagnitude: weak
        }));
      } else {
        PadRumble.quiet(motor.pulse(Math.max(strong, 0.6 * weak), milliseconds));
      }
      return 1;
    } catch (e) {
      return 0;
    }
  },

  PadRumbleStop__deps: ['$PadRumble'],
  PadRumbleStop: function () {
    PadRumble.stop();
  }
});
