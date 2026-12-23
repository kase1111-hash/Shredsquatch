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

    // 1 while the page fills the screen through the Fullscreen API (the page's fullscreen
    // button), 0 otherwise. Leaving it with Esc may also cost the game that Esc.
    IsFullscreen: function() {
        return (document.fullscreenElement || document.webkitFullscreenElement) ? 1 : 0;
    },

    // While keep is 1, Esc key presses are marked as used (preventDefault), and the repeats of a
    // held Esc are stopped before any later listener sees them, the game's or the page's. A page
    // that shows the game in a frame, such as an artifact viewer, can take an Esc that nobody used
    // as the player leaving the game, and move the focus away from it.
    // Chrome and Edge keep for themselves the first Esc that frees a locked pointer or leaves
    // fullscreen, and pass its repeats on, so the game would take the first repeat for a new press
    // and resume the run it had just paused. (Firefox keeps every Esc until the key comes up;
    // Safari frees the pointer and passes the Esc on.) The engine's keydown listeners, on the
    // window and on the canvas, are bubble listeners, so stopping a repeat here, in the capture
    // phase on the window, comes before all of them. While keep is 0 (the title), Esc and its
    // repeats are left to the page.
    $EscapeKeeper: { keep: false, listening: false },
    KeepEscapeKey__deps: ['$EscapeKeeper'],
    KeepEscapeKey: function(keep) {
        if (!EscapeKeeper.listening) {
            EscapeKeeper.listening = true;
            window.addEventListener('keydown', function(e) {
                if (e.key !== 'Escape' || !EscapeKeeper.keep) return;
                e.preventDefault();
                if (e.repeat) e.stopImmediatePropagation();
            }, true);
        }
        EscapeKeeper.keep = keep !== 0;
    },

    // 1 when the browser's main pointer is a finger (a phone or a tablet): the game then starts
    // with its touch controls and touch prompts. A laptop with a touch screen has a fine main
    // pointer, so it starts with the keyboard and mouse and switches at its first touch.
    IsTouchFirst: function() {
        try {
            return (window.matchMedia && window.matchMedia('(pointer: coarse)').matches) ? 1 : 0;
        } catch (e) {
            return 0;
        }
    },

    // How many of the canvas's drawing pixels make one CSS px: 1 on a page that draws at a
    // devicePixelRatio of 1 (the play page), 2 or 3 on a phone whose page draws at the phone's
    // own ratio (Unity's default page). The game measures sizes for a fingertip in CSS px.
    CanvasPixelRatio: function() {
        try {
            var canvas = Module['canvas'];
            if (canvas) {
                var width = canvas.getBoundingClientRect().width;
                if (width > 0 && canvas.width > 0) return canvas.width / width;
            }
            return window.devicePixelRatio || 1;
        } catch (e) {
            return 1;
        }
    },

    // How many of the screen's own pixels make one CSS px, whatever the page draws at.
    PageDeviceRatio: function() {
        return window.devicePixelRatio || 1;
    },

    // The canvas's size on the page, in CSS px. 0 where it cannot be told.
    CanvasCssWidth: function() {
        try {
            return Module['canvas'].getBoundingClientRect().width || 0;
        } catch (e) {
            return 0;
        }
    },
    CanvasCssHeight: function() {
        try {
            return Module['canvas'].getBoundingClientRect().height || 0;
        } catch (e) {
            return 0;
        }
    },

    // Draws this many pixels for one CSS px from the next frame on. The engine reads the page's
    // devicePixelRatio setting on every frame and sizes the canvas by it, so writing it is enough,
    // on the play page and on Unity's own.
    SetDrawingRatio: function(ratio) {
        if (ratio > 0) Module['devicePixelRatio'] = ratio;
    },

    // 1 once after the page was hidden (another tab or app, a locked phone), then 0 until it is
    // hidden again. A hidden page stops drawing, so the game cannot see it while it happens, and
    // a phone does not always blur the window first. The listeners start with the first call.
    $PageHider: { hidden: false, listening: false },
    TakePageHidden__deps: ['$PageHider'],
    TakePageHidden: function() {
        if (!PageHider.listening) {
            PageHider.listening = true;
            document.addEventListener('visibilitychange', function() {
                if (document.hidden) PageHider.hidden = true;
            });
            window.addEventListener('pagehide', function() {
                PageHider.hidden = true;
            });
        }
        var was = PageHider.hidden;
        PageHider.hidden = false;
        return was ? 1 : 0;
    },

    // Leaves a line on the page saying what the game is doing, for a page that keeps a crash log: a
    // tab the browser closes for want of memory says nothing itself, so the page needs the last
    // word from before. Only this page sees it.
    NoteState: function(linePtr) {
        window.shredsquatchState = UTF8ToString(linePtr);
    },

    // Draws at most limit frames a second, 0 for as many as the screen shows. The engine draws once
    // for each frame of the screen whatever rate the game asks for, so on a faster screen some of
    // them are passed over here: when the main loop asks for its next frame, it is only called at
    // the first one that is due, and the time over is carried, so 144 a second comes down to 60 on
    // average. The due time may be 1 ms early, since a screen's frames are not quite even.
    // A screen no more than 2 % faster than the limit (60.1 for 60) is let be, or it would drop a
    // frame every few seconds; its rate is measured from the frames themselves, over half a second.
    // The main loop asks through Browser.requestAnimationFrame, which is wrapped once, and passes
    // Browser.mainLoop.runner, a new one after each pause; what else asks is not held up.
    $FrameLimiter: {
        limit: 0,
        wrapped: false,
        next: 0,        // ms: the next frame is due
        since: -1,      // ms: the measurement began (below 0 when none is under way)
        last: 0,        // ms: the frame before
        frames: 0,
        rate: 0,        // the screen's frames a second, 0 until measured
        due: function(now) {
            var f = FrameLimiter;
            if (f.since < 0 || now < f.last || now - f.last > 250) {
                f.since = now;
                f.frames = 0;
            } else {
                f.frames++;
                if (now - f.since >= 500) {
                    f.rate = f.frames * 1000 / (now - f.since);
                    f.since = now;
                    f.frames = 0;
                }
            }
            f.last = now;

            if (!f.limit || (f.rate > 0 && f.rate <= f.limit * 1.02)) {
                f.next = now;
                return true;
            }
            if (now + 1 < f.next) return false;
            f.next += 1000 / f.limit;
            if (f.next < now) f.next = now;
            return true;
        }
    },
    SetFrameLimit__deps: ['$FrameLimiter', '$Browser'],
    SetFrameLimit: function(limit) {
        if (limit === FrameLimiter.limit) return;
        FrameLimiter.limit = limit > 0 ? limit : 0;
        FrameLimiter.next = 0;
        if (FrameLimiter.wrapped || typeof requestAnimationFrame !== 'function') return;
        FrameLimiter.wrapped = true;

        var ask = Browser.requestAnimationFrame;
        Browser.requestAnimationFrame = function(func) {
            if (!FrameLimiter.limit || func !== Browser.mainLoop.runner) return ask(func);
            var frame = function(now) {
                if (FrameLimiter.due(now)) func(now);
                else requestAnimationFrame(frame);
            };
            requestAnimationFrame(frame);
        };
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
