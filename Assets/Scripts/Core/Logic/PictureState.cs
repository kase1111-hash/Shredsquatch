namespace Shredsquatch.Core
{
    /// <summary>Where the choosing of a picture has got to.</summary>
    public enum PictureState
    {
        Idle,
        Choosing,       // the file window is open, as far as anyone can tell
        Reading,
        Ready,          // there is one to take
        NotAPicture,
        TooBig,
        Failed,
        CannotOpen      // this browser page gives no file window
    }
}
