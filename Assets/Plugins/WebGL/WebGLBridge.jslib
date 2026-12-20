mergeInto(LibraryManager.library, {

    GetBrowserInfo: function() {
        var userAgent = navigator.userAgent;
        var bufferSize = lengthBytesUTF8(userAgent) + 1;
        var buffer = _malloc(bufferSize);
        stringToUTF8(userAgent, buffer, bufferSize);
        return buffer;
    },

    CheckWebGL2Support: function() {
        try {
            var canvas = document.createElement('canvas');
            return !!(canvas.getContext('webgl2'));
        } catch (e) {
            return false;
        }
    },

    IsMobileDevice: function() {
        return /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini/i.test(navigator.userAgent);
    },

    // 1 while the browser holds the pointer locked, 0 once it lets go (Esc, another window,
    // a tab switch). Cursor.lockState stays Locked then, so that a click can lock it again.
    IsPointerLocked: function() {
        return document.pointerLockElement ? 1 : 0;
    },

    // While keep is 1, Esc key presses are marked as used (preventDefault). A page that shows
    // the game in a frame, such as an artifact viewer, can take an Esc that nobody used as the
    // player leaving the game, and move the focus away from it.
    // The repeats of a held Esc never reach the game. A browser keeps for itself the first Esc
    // that frees a locked pointer, so the game would take the first repeat for a new press and
    // resume the run it had just paused. The game's own key listeners are not capture listeners,
    // so stopping the repeats here, in the capture phase, is early enough.
    $EscapeKeeper: { keep: false, listening: false },
    KeepEscapeKey__deps: ['$EscapeKeeper'],
    KeepEscapeKey: function(keep) {
        if (!EscapeKeeper.listening) {
            EscapeKeeper.listening = true;
            window.addEventListener('keydown', function(e) {
                if (e.key !== 'Escape') return;
                if (EscapeKeeper.keep) e.preventDefault();
                if (e.repeat) e.stopImmediatePropagation();
            }, true);
        }
        EscapeKeeper.keep = keep !== 0;
    },

    SetFullscreen: function(fullscreen) {
        var canvas = document.querySelector('canvas');
        if (fullscreen) {
            if (canvas.requestFullscreen) {
                canvas.requestFullscreen();
            } else if (canvas.webkitRequestFullscreen) {
                canvas.webkitRequestFullscreen();
            } else if (canvas.mozRequestFullScreen) {
                canvas.mozRequestFullScreen();
            }
        } else {
            if (document.exitFullscreen) {
                document.exitFullscreen();
            } else if (document.webkitExitFullscreen) {
                document.webkitExitFullscreen();
            } else if (document.mozCancelFullScreen) {
                document.mozCancelFullScreen();
            }
        }
    },

    GetPerformanceMemory: function() {
        if (performance && performance.memory) {
            return performance.memory.usedJSHeapSize / (1024 * 1024);
        }
        return -1;
    },

    ShowBrowserAlert: function(messagePtr) {
        var message = UTF8ToString(messagePtr);
        alert(message);
    },

    CopyToClipboard: function(textPtr) {
        var text = UTF8ToString(textPtr);
        navigator.clipboard.writeText(text).catch(function(err) {
            console.error('Failed to copy: ', err);
        });
    },

    OpenExternalLink: function(urlPtr) {
        var url = UTF8ToString(urlPtr);
        window.open(url, '_blank');
    }

});
