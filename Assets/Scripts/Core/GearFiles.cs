using System;
using System.IO;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// The player's own pictures on this device: one JPG for the board's top and one for its base, in
    /// the game's own folder, and beside them the folder a desktop player drops pictures into. Nothing
    /// here ever throws, and nothing leaves the device. On the web the folder lives in the browser's
    /// storage, which has to be told to keep what was written (PicturePicker.KeepFiles).
    /// </summary>
    public static class GearFiles
    {
        private const string FolderName = "Boards";
        private const string OwnFolderName = "Mine";

        private static string _root;
        private static bool _warned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _root = null;
            _warned = false;
        }

        /// <summary>
        /// The folder a desktop player puts pictures into. Tests point it somewhere of their own; null
        /// puts it back.
        /// </summary>
        public static string Root
        {
            get => _root ?? Path.Combine(Application.persistentDataPath, FolderName);
            set => _root = value;
        }

        public static bool Exists(bool top)
        {
            try
            {
                return File.Exists(PathOf(top));
            }
            catch (Exception e)
            {
                Warn("looked for", e);
                return false;
            }
        }

        /// <summary>The kept picture, or null.</summary>
        public static byte[] Read(bool top) => Read(PathOf(top));

        /// <summary>A file, or null when it is not there, cannot be read, or is too big to be a picture for a board.</summary>
        public static byte[] Read(string path)
        {
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length > PictureFile.MaxBytes) return null;
                return File.ReadAllBytes(path);
            }
            catch (Exception e)
            {
                Warn("read", e);
                return null;
            }
        }

        /// <summary>Keep a picture for a face in place of the one there. False when it could not be.</summary>
        public static bool Write(bool top, byte[] jpg)
        {
            if (jpg == null || jpg.Length == 0) return false;
            string path = PathOf(top), fresh = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // Whole under another name first, so that a full disk does not cost the old one
                File.WriteAllBytes(fresh, jpg);
                if (File.Exists(path)) File.Delete(path);
                File.Move(fresh, path);
                PicturePicker.KeepFiles();
                return true;
            }
            catch (Exception e)
            {
                Warn("kept", e);
                return false;
            }
        }

        public static void Delete(bool top)
        {
            try
            {
                string path = PathOf(top);
                if (!File.Exists(path)) return;
                File.Delete(path);
                PicturePicker.KeepFiles();
            }
            catch (Exception e)
            {
                Warn("deleted", e);
            }
        }

        /// <summary>The pictures the player put in the folder, by name, at most this many. Makes the folder if it is not there.</summary>
        public static string[] InFolder(int most)
        {
            try
            {
                Directory.CreateDirectory(Root);
                string[] all = Directory.GetFiles(Root);
                string[] pictures = Array.FindAll(all, IsPicture);
                Array.Sort(pictures, StringComparer.OrdinalIgnoreCase);
                if (pictures.Length > most) Array.Resize(ref pictures, most);
                return pictures;
            }
            catch (Exception e)
            {
                Warn("looked for", e);
                return Array.Empty<string>();
            }
        }

        private static bool IsPicture(string path)
        {
            string kind = Path.GetExtension(path).ToLowerInvariant();
            return kind == ".jpg" || kind == ".jpeg" || kind == ".png";
        }

        private static string PathOf(bool top)
        {
            return Path.Combine(Path.Combine(Root, OwnFolderName), top ? "top.jpg" : "base.jpg");
        }

        private static void Warn(string what, Exception e)
        {
            if (_warned) return;
            _warned = true;
            Debug.LogWarning("[GearFiles] A board picture could not be " + what + ": " + e.Message);
        }
    }
}
