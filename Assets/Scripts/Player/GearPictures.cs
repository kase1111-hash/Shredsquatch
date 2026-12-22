using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The player's own pictures on the board: read from where they are kept, laid as he fitted them,
    /// and handed to GearLook. One is read when the board needs it, not before.
    /// </summary>
    public static class GearPictures
    {
        // A file that turned out to be none is not read again and again
        private static bool _badTop, _badBase;

        // A picture that could not be kept, and how it was fitted: ridden until the game ends. The file
        // may still hold the one before it, whose fit the settings go on naming
        private static BoardPicture _unkeptTop, _unkeptBase;
        private static BoardFit _unkeptTopFit, _unkeptBaseFit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _badTop = false;
            _badBase = false;
            _unkeptTop = null;
            _unkeptBase = null;
        }

        /// <summary>Whether there is a picture for the top (or the base) to choose.</summary>
        public static bool Has(bool top)
        {
            return GearLook.HasPicture(top) || (!(top ? _badTop : _badBase) && GearFiles.Exists(top));
        }

        /// <summary>Put the kept picture in GearLook's hands if it is not there yet. False when there is none.</summary>
        public static bool Load(bool top)
        {
            if (GearLook.HasPicture(top)) return true;
            BoardPicture picture = Open(top);
            if (picture == null) return false;

            Lay(top, picture, Fit(top, picture));
            return true;
        }

        /// <summary>The picture as it is, to fit it again: the one that could not be kept, or the kept one; null when there is none.</summary>
        public static BoardPicture Open(bool top)
        {
            BoardPicture unkept = top ? _unkeptTop : _unkeptBase;
            if (unkept != null) return unkept;

            if (!Has(top)) return null;
            byte[] file = GearFiles.Read(top);
            BoardPicture picture = BoardPicture.Read(file, true, out _);
            if (picture == null && file != null) Mark(top, true);
            return picture;
        }

        /// <summary>How the picture that Open gave was fitted.</summary>
        public static BoardFit Fit(bool top, BoardPicture picture)
        {
            if (picture == (top ? _unkeptTop : _unkeptBase)) return top ? _unkeptTopFit : _unkeptBaseFit;
            return BoardFit.Load(top ? GearSettings.TopFit : GearSettings.BaseFit, picture.Width, picture.Height);
        }

        /// <summary>
        /// Ride this picture, fitted like this, from now on. False when it could not be kept: then it is on
        /// the board until the game ends.
        /// </summary>
        public static bool Use(bool top, BoardPicture picture, BoardFit fit)
        {
            bool kept = GearFiles.Write(top, picture.File);
            Mark(top, false);
            SetUnkept(top, kept ? null : picture, fit);
            if (kept)
            {
                string line = fit.Save();
                if (top) GearSettings.TopFit = line;
                else GearSettings.BaseFit = line;
            }

            // The picture first and the choice after it, so that the face is drawn once
            Lay(top, picture, fit);
            if (top) GearSettings.Top = BoardTop.Picture;
            else GearSettings.Base = BoardBase.Picture;
            GearSettings.Save();
            return kept;
        }

        private static void Lay(bool top, BoardPicture picture, BoardFit fit)
        {
            var face = new byte[GearLook.FaceWidth * GearLook.FaceHeight * 4];
            fit.Render(picture.Pixels, picture.Width, picture.Height, face, GearLook.FaceWidth, GearLook.FaceHeight);
            GearLook.SetPicture(top, face);
        }

        private static void SetUnkept(bool top, BoardPicture picture, BoardFit fit)
        {
            if (top)
            {
                _unkeptTop = picture;
                _unkeptTopFit = fit;
            }
            else
            {
                _unkeptBase = picture;
                _unkeptBaseFit = fit;
            }
        }

        private static void Mark(bool top, bool bad)
        {
            if (top) _badTop = bad;
            else _badBase = bad;
        }
    }
}
