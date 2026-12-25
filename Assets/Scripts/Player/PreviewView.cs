namespace Shredsquatch.Player
{
    /// <summary>What RiderPreview's picture is of.</summary>
    public enum PreviewView
    {
        Rider,      // the whole figure, turning
        Board,      // the board by itself, the side being chosen towards the camera
        Feet,       // boots, bindings and straps
        Head,       // the hat, and the goggles
        Clothes,    // the jacket and the pants, from the chin to the board
        Face,       // the board's face flat to the camera, for laying a picture on it
        Bike,       // the whole figure, turning, on the snow bike
        Hair,       // the head from far enough off to see all of long hair
        Hands,      // both gloves held up, from in front
        Skin        // his face, from in front
    }
}
