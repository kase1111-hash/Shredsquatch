using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    public partial class GlossarySpotsTests
    {
        /// <summary>The four words shown in the red walls: each picture looks at one of the two from beside them, not from inside the rock.</summary>
        [Test]
        public void TheRedWallsWords_LookAtTheRedWalls()
        {
            foreach (MountainTerm term in new[] { MountainTerm.Chimney, MountainTerm.Dihedral, MountainTerm.Moat, MountainTerm.OffWidth })
            {
                Shot s = Of(term);
                var rocks = new List<GreatRock>();
                GreatRockLayout.InRect(Seed, On, s.LookX - 200, s.LookZ - 200, s.LookX + 200, s.LookZ + 200, rocks);
                Assert.IsTrue(rocks.Exists(r => r.Kind == GreatRockKind.Narrows && r.Shape.Covers(s.LookX, s.LookZ, Near) && !r.Shape.Covers(s.EyeX, s.EyeZ, 0)), s.ToString());
            }
        }

        [Test]
        public void Bergschrund_LooksAtTheCrackAlongTheTopOfTheIce()
        {
            Shot s = Of(MountainTerm.Bergschrund);
            var cracks = new List<Crevasse>();
            GlacierLayout.CrevassesInRect(Seed, On, s.LookX - Near, s.LookZ - Near, s.LookX + Near, s.LookZ + Near, cracks);
            Assert.IsNotEmpty(cracks, s.ToString());
            Assert.Less(s.LookZ, GlacierLayout.FieldStart(0) + GlacierLayout.SchrundInset + Near, s.ToString());
        }

        [Test]
        public void Scree_LooksAtAFan()
        {
            Shot s = Of(MountainTerm.Scree);
            var fans = new List<ScreeLayout.Fan>();
            ScreeLayout.InRect(Seed, On, s.LookX - Near, s.LookZ - Near, s.LookX + Near, s.LookZ + Near, fans);
            Assert.IsNotEmpty(fans, s.ToString());
        }
    }
}
