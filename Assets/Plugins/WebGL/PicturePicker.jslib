// Lets the player put a picture of his own on the board, in the browser: the file window, the
// reading of what he picks, and keeping the game's files in the browser's storage. The picture never
// leaves the page. Called by Assets/Scripts/Core/PicturePicker.cs.
//
// A browser opens its file window only from inside the tap, click or key press itself, and the game
// reads its input a frame later. So the game says beforehand where its button is, and the page opens
// the window when the press lands there.
mergeInto(LibraryManager.library, {
  $PicturePicker: {
    // The states of PictureState (Assets/Scripts/Core/Logic/PictureState.cs), by the same numbers
    IDLE: 0, CHOOSING: 1, READING: 2, READY: 3, NOT_A_PICTURE: 4, TOO_BIG: 5, FAILED: 6, CANNOT_OPEN: 7,

    MAX_BYTES: 25 * 1024 * 1024,
    MAX_PIXELS: 64e6,     // a small file can claim a picture too big for the page's memory
    MAX_SIDE: 1536,       // BoardPicture.Longest
    QUALITY: 0.9,
    BLOCK_MS: 700,        // one press can come as a touch and as a click
    SLOP_PX: 12,          // a finger that moved further was dragging

    state: 0,
    box: null,            // where the button is, in shares of the canvas from its top left
    byKey: false,
    listening: false,
    input: null,
    request: 0,           // each press's own number: what an earlier one still brings is dropped
    openedAt: -1e9,
    touch: null,
    pressed: false,       // the mouse's button went down on the game's button
    bytes: null,

    listen: function () {
      if (PicturePicker.listening) return;
      PicturePicker.listening = true;

      // In the capture phase, on the window: the game stops these events at its canvas
      window.addEventListener('touchstart', function (e) {
        var t = e.changedTouches[0];
        PicturePicker.touch = e.touches.length === 1 && t && PicturePicker.hits(e, t) ? { id: t.identifier, x: t.clientX, y: t.clientY } : null;
      }, { capture: true, passive: true });
      window.addEventListener('touchend', function (e) {
        var began = PicturePicker.touch, t = e.changedTouches[0];
        PicturePicker.touch = null;
        if (!began || !t || t.identifier !== began.id || !PicturePicker.hits(e, t)) return;
        if (Math.abs(t.clientX - began.x) + Math.abs(t.clientY - began.y) > PicturePicker.SLOP_PX) return;
        PicturePicker.open();
      }, { capture: true, passive: true });
      window.addEventListener('touchcancel', function () { PicturePicker.touch = null; }, { capture: true, passive: true });
      // The whole game is one canvas, so a drag that ends on the button is a click there too. How far
      // the mouse moved in between does not matter: the game counts that as a click as well
      window.addEventListener('mousedown', function (e) {
        if (e.button === 0) PicturePicker.pressed = PicturePicker.hits(e, e);
      }, true);
      window.addEventListener('click', function (e) {
        var pressed = PicturePicker.pressed;
        PicturePicker.pressed = false;
        if (pressed && e.button === 0 && PicturePicker.hits(e, e)) PicturePicker.open();
      }, true);
      window.addEventListener('keydown', function (e) {
        if (!PicturePicker.byKey || !PicturePicker.box || e.repeat) return;
        if (e.key === 'Enter' || e.key === ' ') PicturePicker.open();
      }, true);
    },

    hits: function (e, point) {
      var box = PicturePicker.box, canvas = Module['canvas'];
      if (!box || !canvas || e.target !== canvas) return false;
      var r = canvas.getBoundingClientRect();
      if (r.width <= 0 || r.height <= 0) return false;
      var x = (point.clientX - r.left) / r.width, y = (point.clientY - r.top) / r.height;
      return x >= box.x && x <= box.x + box.w && y >= box.y && y <= box.y + box.h;
    },

    discardInput: function () {
      if (PicturePicker.input && PicturePicker.input.parentNode) PicturePicker.input.parentNode.removeChild(PicturePicker.input);
      PicturePicker.input = null;
    },

    // Runs inside the press itself, so nothing in here may wait for anything
    open: function () {
      var now = performance.now();
      if (now - PicturePicker.openedAt < PicturePicker.BLOCK_MS) return;
      PicturePicker.openedAt = now;

      var request = ++PicturePicker.request;
      PicturePicker.bytes = null;
      PicturePicker.discardInput();
      try {
        var input = document.createElement('input');
        input.type = 'file';
        input.accept = 'image/jpeg,image/png,image/webp';
        input.tabIndex = -1;
        input.setAttribute('aria-hidden', 'true');
        input.style.cssText = 'position:fixed;left:-99px;top:0;width:1px;height:1px;opacity:0';
        input.addEventListener('change', function () {
          var file = input.files && input.files[0];
          PicturePicker.after(request);
          if (request !== PicturePicker.request) return;
          if (file) PicturePicker.read(file, request);
          else PicturePicker.state = PicturePicker.IDLE;
        });
        input.addEventListener('cancel', function () {
          PicturePicker.after(request);
          if (request === PicturePicker.request) PicturePicker.state = PicturePicker.IDLE;
        });
        // In the page, or some browsers forget it while the window is open
        document.body.appendChild(input);
        PicturePicker.input = input;
        PicturePicker.state = PicturePicker.CHOOSING;
        input.click();
      } catch (e) {
        PicturePicker.discardInput();
        PicturePicker.state = PicturePicker.CANNOT_OPEN;
      }
    },

    // The window is gone: the keys belong to the game again
    after: function (request) {
      if (request === PicturePicker.request) PicturePicker.discardInput();
      try {
        var canvas = Module['canvas'];
        if (canvas) canvas.focus({ preventScroll: true });
      } catch (e) { }
    },

    finish: function (request, state, bytes) {
      if (request !== PicturePicker.request) return;
      PicturePicker.bytes = bytes || null;
      PicturePicker.state = state;
    },

    read: function (file, request) {
      if (file.size > PicturePicker.MAX_BYTES) {
        PicturePicker.finish(request, PicturePicker.TOO_BIG);
        return;
      }
      PicturePicker.state = PicturePicker.READING;

      var head = new FileReader();
      head.onerror = function () { PicturePicker.finish(request, PicturePicker.FAILED); };
      head.onload = function () {
        if (request !== PicturePicker.request) return;
        var size = PicturePicker.sizeOf(new Uint8Array(head.result));
        if (!size) {
          PicturePicker.finish(request, PicturePicker.NOT_A_PICTURE);
        } else if (size.w * size.h > PicturePicker.MAX_PIXELS) {
          PicturePicker.finish(request, PicturePicker.TOO_BIG);
        } else {
          PicturePicker.decode(file, function (source, w, h, done) {
            if (request === PicturePicker.request) PicturePicker.press(source, w, h, request);
            done();
          }, function () { PicturePicker.finish(request, PicturePicker.NOT_A_PICTURE); });
        }
      };
      head.readAsArrayBuffer(file.slice(0, 1 << 18));
    },

    // The picture's size from the start of its file, 0 x 0 when it does not say so early on, or null for a file of another kind
    sizeOf: function (b) {
      if (b.length > 24 && b[0] === 0x89 && b[1] === 0x50 && b[2] === 0x4E && b[3] === 0x47) {
        return { w: (b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19]) >>> 0, h: (b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23]) >>> 0 };
      }
      if (b.length > 30 && b[0] === 0x52 && b[1] === 0x49 && b[2] === 0x46 && b[3] === 0x46 && b[8] === 0x57 && b[9] === 0x45 && b[10] === 0x42 && b[11] === 0x50) {
        if (b[15] === 0x58) return { w: 1 + (b[24] | b[25] << 8 | b[26] << 16), h: 1 + (b[27] | b[28] << 8 | b[29] << 16) };
        return { w: 0, h: 0 };    // the plain kinds go to 16383 a side; the decoder says no to what it cannot hold
      }
      if (b.length < 4 || b[0] !== 0xFF || b[1] !== 0xD8 || b[2] !== 0xFF) return null;
      for (var i = 2; i + 9 < b.length && b[i] === 0xFF;) {
        var m = b[i + 1];
        if (m === 0xFF) { i++; continue; }
        if (m >= 0xC0 && m <= 0xCF && m !== 0xC4 && m !== 0xC8 && m !== 0xCC) {
          return { w: b[i + 7] << 8 | b[i + 8], h: b[i + 5] << 8 | b[i + 6] };
        }
        i += 2 + Math.max(2, b[i + 2] << 8 | b[i + 3]);
      }
      return { w: 0, h: 0 };
    },

    // The picture the right way up, as the camera's note in the file says it was held
    decode: function (file, got, failed) {
      var byImage = function () {
        var url = URL.createObjectURL(file), image = new Image();
        image.onload = function () { got(image, image.naturalWidth, image.naturalHeight, function () { URL.revokeObjectURL(url); }); };
        image.onerror = function () { URL.revokeObjectURL(url); failed(); };
        image.src = url;
      };
      if (typeof createImageBitmap !== 'function') { byImage(); return; }
      try {
        createImageBitmap(file, { imageOrientation: 'from-image' }).then(
          function (bitmap) { got(bitmap, bitmap.width, bitmap.height, function () { bitmap.close(); }); },
          // An older browser does not know the option; anything else is a file with no sound picture in it
          function (e) { if (e instanceof TypeError) byImage(); else failed(); });
      } catch (e) {
        byImage();
      }
    },

    // Made small and pressed into a JPG of nothing but the picture
    press: function (source, w, h, request) {
      try {
        if (!(w > 0) || !(h > 0)) throw new Error('empty');
        var scale = Math.min(1, PicturePicker.MAX_SIDE / Math.max(w, h));
        var toW = Math.max(1, Math.round(w * scale)), toH = Math.max(1, Math.round(h * scale));
        var canvas = null;
        // Halved until it is near: one big step leaves out most of the pixels in some browsers
        do {
          var nextW = Math.max(toW, Math.ceil(w / 2)), nextH = Math.max(toH, Math.ceil(h / 2));
          if (w <= toW * 2 && h <= toH * 2) { nextW = toW; nextH = toH; }
          var next = document.createElement('canvas');
          next.width = nextW;
          next.height = nextH;
          var g = next.getContext('2d');
          g.fillStyle = '#fff';       // behind a picture with see-through parts
          g.fillRect(0, 0, nextW, nextH);
          g.imageSmoothingEnabled = true;
          g.imageSmoothingQuality = 'high';
          g.drawImage(source, 0, 0, w, h, 0, 0, nextW, nextH);
          if (canvas) canvas.width = canvas.height = 0;     // gives a phone its memory back at once
          canvas = source = next;
          w = nextW;
          h = nextH;
        } while (w !== toW || h !== toH);

        canvas.toBlob(function (blob) {
          canvas.width = canvas.height = 0;
          if (!blob) { PicturePicker.finish(request, PicturePicker.FAILED); return; }
          var reader = new FileReader();
          reader.onerror = function () { PicturePicker.finish(request, PicturePicker.FAILED); };
          reader.onload = function () { PicturePicker.finish(request, PicturePicker.READY, new Uint8Array(reader.result)); };
          reader.readAsArrayBuffer(blob);
        }, 'image/jpeg', PicturePicker.QUALITY);
      } catch (e) {
        PicturePicker.finish(request, PicturePicker.FAILED);
      }
    }
  },

  // The button's box, in shares of the canvas from its top left, and whether Enter and Space press it too
  PictureArm__deps: ['$PicturePicker'],
  PictureArm: function (left, top, width, height, byKey) {
    PicturePicker.listen();
    PicturePicker.box = width > 0 && height > 0 ? { x: left, y: top, w: width, h: height } : null;
    PicturePicker.byKey = byKey !== 0;
  },

  PictureStateNow__deps: ['$PicturePicker'],
  PictureStateNow: function () {
    return PicturePicker.state;
  },

  PictureLength__deps: ['$PicturePicker'],
  PictureLength: function () {
    return PicturePicker.bytes ? PicturePicker.bytes.length : 0;
  },

  // The picture's JPG, once. HEAPU8 is asked for here: it is another one after the memory has grown
  PictureTake__deps: ['$PicturePicker'],
  PictureTake: function (into, length) {
    var bytes = PicturePicker.bytes;
    if (!bytes || bytes.length !== length) return 0;
    HEAPU8.set(bytes, into);
    PicturePicker.bytes = null;
    PicturePicker.state = PicturePicker.IDLE;
    return length;
  },

  // No button any more, and nothing wanted that is still on its way
  PictureForget__deps: ['$PicturePicker'],
  PictureForget: function () {
    PicturePicker.request++;
    PicturePicker.box = null;
    PicturePicker.byKey = false;
    PicturePicker.touch = null;
    PicturePicker.pressed = false;
    PicturePicker.bytes = null;
    PicturePicker.state = PicturePicker.IDLE;
    PicturePicker.discardInput();
  },

  // Files are written to memory; this puts them into the browser's storage. Where a page has none (a
  // private window, a sandbox) the picture lasts as long as the page
  PictureKeepFiles__deps: ['$FS'],
  PictureKeepFiles: function () {
    try {
      FS.syncfs(false, function () { });
    } catch (e) { }
  }
});
