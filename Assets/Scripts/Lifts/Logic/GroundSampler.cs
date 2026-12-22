namespace Shredsquatch.Lifts
{
    /// <summary>
    /// The height of the snow on the course (CourseOrigin.CourseY) at x and course z: false while
    /// that snow is not there yet (its chunk is not built). The lifts and the slalom courses seat
    /// themselves through one of these.
    /// </summary>
    public delegate bool GroundSampler(double x, double z, out double y);
}
