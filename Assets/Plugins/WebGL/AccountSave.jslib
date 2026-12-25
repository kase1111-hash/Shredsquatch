// The game's side of the player's account: the text of the save goes to the page, which keeps it in the
// account and hands the account's text back with SendMessage('AccountSave', 'Take', text). A page without
// these functions has no account, and the game keeps its save in the browser alone.
// Called by Assets/Scripts/Progression/AccountSave.cs.
mergeInto(LibraryManager.library, {
  // The game is there to be told. The page answers when it knows what the account holds
  AccountSaveReady: function () {
    // A hidden page draws no more frames, and may never come back: what waits to be sent goes now
    document.addEventListener('visibilitychange', function () {
      if (!document.hidden) return;
      try {
        SendMessage('AccountSave', 'Hidden');
      } catch (e) {
        // The game has stopped
      }
    });
    try {
      if (window.shredsquatchSaveReady) window.shredsquatchSaveReady();
    } catch (e) {
      console.warn('AccountSave: the page is not ready for the save', e);
    }
  },

  AccountSaveSend: function (textPtr) {
    var text = UTF8ToString(textPtr);
    try {
      if (window.shredsquatchSave) window.shredsquatchSave(text);
    } catch (e) {
      console.warn('AccountSave: the page did not take the save', e);
    }
  },

  // The account has all of it: the page may say so
  AccountSaveAgree: function () {
    try {
      if (window.shredsquatchSaveAgreed) window.shredsquatchSaveAgreed();
    } catch (e) {
      // The page has nothing to say then
    }
  },

  // This device's id, which has to be kept at once, where the save itself is written a moment later. Empty for none
  AccountSaveNote: function (textPtr) {
    var text = UTF8ToString(textPtr);
    try {
      if (text) window.localStorage.setItem('shred.link', text);
      else window.localStorage.removeItem('shred.link');
    } catch (e) {
      // A page that may not keep anything
    }
  },

  AccountSaveNoted: function () {
    var text = '';
    try {
      text = window.localStorage.getItem('shred.link') || '';
    } catch (e) {
      // As above
    }
    var size = lengthBytesUTF8(text) + 1;
    var ptr = _malloc(size);
    stringToUTF8(text, ptr, size);
    return ptr;
  }
});
