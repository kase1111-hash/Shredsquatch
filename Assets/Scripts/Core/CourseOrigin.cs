using System;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Where Unity's world sits on the course. A long run rides so far down the mountain that a
    /// float can no longer place things finely, so now and then the whole world is moved back
    /// toward Unity's origin and these offsets say by how much.
    ///
    /// World space is what transforms, physics and rendering use. Course space is what the layouts,
    /// the hashes, the chunk coordinates and the distance ridden use: course = world + offset, for z
    /// and y (x is the same in both). Convert where the two meet. Anything that remembers a world
    /// position from one frame to the next must add the delta from Shifted to it, unless it is a
    /// child of something that is moved already (a terrain chunk) or it remembers course space.
    /// </summary>
    public static class CourseOrigin
    {
        /// <summary>Course z minus world z (m).</summary>
        public static double OffsetZ { get; private set; }

        /// <summary>Course height minus world height (m): 0 or less, as the mountain falls away.</summary>
        public static double OffsetY { get; private set; }

        /// <summary>The world has moved: add this delta to every world position you remember.</summary>
        public static event Action<Vector3> Shifted;

        /// <summary>The course z of a world z.</summary>
        public static double CourseZ(float worldZ) => worldZ + OffsetZ;

        /// <summary>The world z of a course z.</summary>
        public static float WorldZ(double courseZ) => (float)(courseZ - OffsetZ);

        /// <summary>The course height of a world height.</summary>
        public static double CourseY(float worldY) => worldY + OffsetY;

        /// <summary>The world height of a course height.</summary>
        public static float WorldY(double courseY) => (float)(courseY - OffsetY);

        /// <summary>
        /// Move the world: the offsets grow by dz and dy, so everything in the world moves by their
        /// opposites. The offsets have their new values before anyone hears of it.
        /// </summary>
        public static void Shift(double dz, double dy)
        {
            if (dz == 0.0 && dy == 0.0) return;

            OffsetZ += dz;
            OffsetY += dy;
            SafeExecution.TryInvoke(Shifted, new Vector3(0f, (float)-dy, (float)-dz), "CourseOrigin.Shifted");
        }

        /// <summary>Move the world back to where it began: the offsets are 0 again and everything moves with them.</summary>
        public static void Reset()
        {
            if (OffsetZ == 0.0 && OffsetY == 0.0) return;

            var delta = new Vector3(0f, (float)OffsetY, (float)OffsetZ);
            OffsetZ = 0.0;
            OffsetY = 0.0;
            SafeExecution.TryInvoke(Shifted, delta, "CourseOrigin.Shifted");
        }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OffsetZ = 0.0;
            OffsetY = 0.0;
            Shifted = null;
        }
    }
}
