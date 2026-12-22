using System;
using System.IO;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>The way to a picture this build of the game has, and the browser's promise to keep the files.</summary>
    public static class PicturePicker
    {
        private static IPictureSource _source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _source = null;
        }

        /// <summary>Tests put their own here; null puts the build's own back.</summary>
        public static IPictureSource Source
        {
            get => _source ??= Make();
            set => _source = value;
        }

        private static IPictureSource Make()
        {
#if UNITY_EDITOR
            return new WindowPictures();
#elif UNITY_WEBGL
            return new BrowserPictures();
#else
            return new FolderPictures();
#endif
        }

        /// <summary>
        /// On the web, have the browser put written files into its storage, or they are gone with the page.
        /// Nothing anywhere else.
        /// </summary>
        public static void KeepFiles()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PictureKeepFiles();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void PictureKeepFiles();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void PictureArm(float left, float top, float width, float height, int byKey);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int PictureStateNow();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int PictureLength();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int PictureTake(byte[] into, int length);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void PictureForget();

        /// <summary>The browser's file window, opened by Assets/Plugins/WebGL/PicturePicker.jslib.</summary>
        private sealed class BrowserPictures : IPictureSource
        {
            private Rect _box;
            private bool _byKey;
            private bool _armed;

            public bool HasFolder => false;
            public bool OpensItself => true;
            public bool Clean => true;
            public string Name => null;
            public bool HasMore => false;

            public PictureState State
            {
                get
                {
                    int state = PictureStateNow();
                    return state >= 0 && state <= (int)PictureState.CannotOpen ? (PictureState)state : PictureState.Failed;
                }
            }

            public void Arm(Rect box, bool byKey)
            {
                if (_armed && _byKey == byKey && _box == box) return;
                _armed = true;
                _byKey = byKey;
                _box = box;
                // The page measures from the top
                PictureArm(box.x, 1f - box.yMax, box.width, box.height, byKey ? 1 : 0);
            }

            public void Disarm()
            {
                _armed = false;
                PictureForget();
            }

            public void Open()
            {
            }

            public void Step(int direction)
            {
            }

            public void Refresh()
            {
            }

            public void OpenFolder()
            {
            }

            public bool TryTake(out byte[] file)
            {
                file = null;
                int length = PictureLength();
                if (length <= 0) return false;
                file = new byte[length];
                return PictureTake(file, length) == length;
            }
        }
#endif

#if UNITY_EDITOR
        /// <summary>The Editor's own file window.</summary>
        private sealed class WindowPictures : IPictureSource
        {
            private byte[] _file;

            public bool HasFolder => false;
            public bool OpensItself => false;
            public bool Clean => false;
            public string Name => null;
            public bool HasMore => false;
            public PictureState State { get; private set; }

            public void Arm(Rect box, bool byKey)
            {
            }

            public void Disarm()
            {
                _file = null;
                State = PictureState.Idle;
            }

            public void Open()
            {
                string path = UnityEditor.EditorUtility.OpenFilePanel("Choose a picture", "", "jpg,jpeg,png");
                if (string.IsNullOrEmpty(path)) return;
                _file = GearFiles.Read(path);
                State = _file != null ? PictureState.Ready : PictureState.TooBig;
            }

            public void Step(int direction)
            {
            }

            public void Refresh()
            {
            }

            public void OpenFolder()
            {
            }

            public bool TryTake(out byte[] file)
            {
                file = _file;
                _file = null;
                State = PictureState.Idle;
                return file != null;
            }
        }
#endif

        /// <summary>A desktop game's folder of pictures (GearFiles.Root), one of them chosen at a time.</summary>
        public sealed class FolderPictures : IPictureSource
        {
            private const int Most = 50;

            private string[] _files = Array.Empty<string>();
            private int _at = -1;
            private byte[] _file;

            public bool HasFolder => true;
            public bool OpensItself => false;
            public bool Clean => false;
            public string Name => _at >= 0 && _at < _files.Length ? Path.GetFileNameWithoutExtension(_files[_at]) : null;
            public bool HasMore => _files.Length > 1 || (_files.Length == 1 && _at < 0);
            public PictureState State { get; private set; }

            public void Arm(Rect box, bool byKey)
            {
            }

            public void Disarm()
            {
                _at = -1;
                _file = null;
                State = PictureState.Idle;
            }

            public void Open() => Step(1);

            public void Step(int direction)
            {
                Refresh();
                if (_files.Length == 0) return;
                _at = _at < 0 ? (direction < 0 ? _files.Length - 1 : 0) : (_at + direction + _files.Length) % _files.Length;
                _file = GearFiles.Read(_files[_at]);
                State = _file != null ? PictureState.Ready : PictureState.TooBig;
            }

            public void Refresh()
            {
                string now = _at >= 0 && _at < _files.Length ? _files[_at] : null;
                _files = GearFiles.InFolder(Most);
                _at = now != null ? Array.IndexOf(_files, now) : -1;
            }

            public void OpenFolder()
            {
                Refresh();      // which makes the folder if it is not there
                Application.OpenURL(new Uri(GearFiles.Root + Path.DirectorySeparatorChar).AbsoluteUri);
            }

            public bool TryTake(out byte[] file)
            {
                file = _file;
                _file = null;
                State = PictureState.Idle;
                return file != null;
            }
        }
    }
}
