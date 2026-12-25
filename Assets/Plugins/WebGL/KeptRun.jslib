// The page's own copy of the run being ridden, and word to the game that the page is going away.
// Called by Assets/Scripts/Core/KeptRunStore.cs.
//
// What the game saves goes into the browser's database, which is written a moment later and not at all
// when the page closes first. localStorage is written before the call returns, so the last few seconds
// of a run are safe there even as the page closes. A browser may refuse it (a private window, a page in
// a frame): the game then has its own save alone.
mergeInto(LibraryManager.library, {
    $KeptRunPage: { key: 'shred.run', target: '', listening: false },

    // 1 when it is written. An older copy that could not be replaced goes: it would only take up room.
    KeptRunWrite__deps: ['$KeptRunPage'],
    KeptRunWrite: function(textPtr) {
        try {
            window.localStorage.setItem(KeptRunPage.key, UTF8ToString(textPtr));
            return 1;
        } catch (e) {
            try { window.localStorage.removeItem(KeptRunPage.key); } catch (e2) { }
            return 0;
        }
    },

    KeptRunRead__deps: ['$KeptRunPage'],
    KeptRunRead: function() {
        var text = '';
        try {
            text = window.localStorage.getItem(KeptRunPage.key) || '';
        } catch (e) { }
        var bufferSize = lengthBytesUTF8(text) + 1;
        var buffer = _malloc(bufferSize);
        stringToUTF8(text, buffer, bufferSize);
        return buffer;
    },

    KeptRunDrop__deps: ['$KeptRunPage'],
    KeptRunDrop: function() {
        try { window.localStorage.removeItem(KeptRunPage.key); } catch (e) { }
    },

    // Calls PageHidden() on this object, there and then, each time the page is hidden (another tab or
    // app, a locked phone) or closed. A phone may close a hidden page without another word, and a page
    // closed in full view does not always say it was hidden first, so it takes both.
    KeptRunWatch__deps: ['$KeptRunPage'],
    KeptRunWatch: function(objectNamePtr) {
        KeptRunPage.target = UTF8ToString(objectNamePtr);
        if (KeptRunPage.listening) return;
        KeptRunPage.listening = true;

        var tell = function() {
            // After a crash the game answers no more
            try { SendMessage(KeptRunPage.target, 'PageHidden'); } catch (e) { }
        };
        document.addEventListener('visibilitychange', function() {
            if (document.hidden) tell();
        });
        window.addEventListener('pagehide', tell);
    }
});
