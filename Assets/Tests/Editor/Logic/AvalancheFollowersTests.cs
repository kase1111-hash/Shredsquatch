using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The smaller rocks behind an avalanche boulder (AvalancheFollowers): one to three, inside the width it sweeps
    /// and behind it, apart from one another, and the same every time they are asked for.
    /// </summary>
    [TestFixture]
    public class AvalancheFollowersTests
    {
        [Test]
        public void TheyKeepInTheirBouldersTrack()
        {
            var counts = new HashSet<int>();
            for (int id = 1; id <= 600; id++)
            {
                var boulder = new Boulder { Id = id, Radius = AvalancheSim.MinRadius + (AvalancheSim.MaxRadius - AvalancheSim.MinRadius) * (id % 7) / 6f };
                int count = AvalancheFollowers.Count(id);
                Assert.That(count, Is.InRange(1, AvalancheFollowers.Most));
                counts.Add(count);
                for (int k = 1; k <= count; k++)
                {
                    AvalancheFollower f = AvalancheFollowers.Of(boulder, k);
                    string at = $"boulder {id} rock {k}";
                    Assert.That(f.Radius, Is.InRange(AvalancheFollowers.MinRadius, AvalancheFollowers.MaxRadius), at);
                    Assert.LessOrEqual(Math.Abs(f.X) + f.Radius, boulder.Radius + 1e-4f, at + " reaches out of the boulder's track");
                    Assert.That(f.Z, Is.InRange(-7.5f, -3f), at);
                    Assert.Greater(-f.Z, boulder.Radius + f.Radius, at + " is in the boulder");
                    AvalancheFollower again = AvalancheFollowers.Of(boulder, k);
                    Assert.AreEqual(f.X, again.X);
                    Assert.AreEqual(f.Variant, again.Variant);

                    for (int j = 1; j < k; j++)
                    {
                        AvalancheFollower o = AvalancheFollowers.Of(boulder, j);
                        Assert.Greater(Math.Sqrt((f.X - o.X) * (f.X - o.X) + (f.Z - o.Z) * (f.Z - o.Z)), 0.75f * (f.Radius + o.Radius), at + $" is in rock {j}");
                        Assert.AreNotEqual(f.Variant % 8, o.Variant % 8, at + " has the same shape");
                    }
                }
            }
            Assert.AreEqual(AvalancheFollowers.Most, counts.Count, "one, two and three all come up");
        }
    }
}
