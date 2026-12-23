using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>What the frozen lake's models share: merging one into another, and flat ragged discs and rings on the ice. No UnityEngine.</summary>
    internal static class LakeArtKit
    {
        /// <summary>Adds from to into, turned by yaw (radians about +Y, +Z toward +X) and moved to at. Parts of the same name become one.</summary>
        public static void Merge(ArtModel into, ArtModel from, Vec3 at, float yaw)
        {
            float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw);
            for (int p = 0; p < from.Parts.Count; p++)
            {
                ArtPart part = from.Parts[p];
                ArtPart to = PartOf(into, part);
                to.CarryUvs(part, 0, part.Vertices.Count);
                for (int i = 0; i < part.Vertices.Count; i++)
                {
                    Vec3 v = part.Vertices[i], n = part.Normals[i];
                    to.Vertices.Add(new Vec3(at.X + cos * v.X + sin * v.Z, at.Y + v.Y, at.Z + cos * v.Z - sin * v.X));
                    to.Normals.Add(new Vec3(cos * n.X + sin * n.Z, n.Y, cos * n.Z - sin * n.X));
                }
            }
        }

        private static ArtPart PartOf(ArtModel model, ArtPart like)
        {
            List<ArtPart> parts = model.Parts;
            for (int i = 0; i < parts.Count; i++) if (parts[i].Name == like.Name) return parts[i];
            ArtPart part = like.CopyFinish();
            parts.Add(part);
            return part;
        }

        /// <summary>A flat disc facing up at y, its rim ragged by up to that share of the radius.</summary>
        public static void Disc(ModelBuilder b, float radius, int sides, float y, float ragged, int seed)
        {
            var middle = new Vec3(0f, y, 0f);
            for (int i = 0; i < sides; i++) b.Triangle(middle, OnRim(radius, i, sides, y, ragged, seed), OnRim(radius, i + 1, sides, y, ragged, seed), Vec3.Up);
        }

        /// <summary>A flat ring facing up, from inner at height y to outer at height outerY, ragged alike.</summary>
        public static void Ring(ModelBuilder b, float inner, float outer, int sides, float y, float outerY, int seed, float ragged = 0.2f)
        {
            for (int i = 0; i < sides; i++)
            {
                Vec3 a = OnRim(inner, i, sides, y, ragged, seed), c = OnRim(inner, i + 1, sides, y, ragged, seed);
                Vec3 d = OnRim(outer, i, sides, outerY, ragged, seed + 11), e = OnRim(outer, i + 1, sides, outerY, ragged, seed + 11);
                b.Triangle(a, d, e, Vec3.Up);
                b.Triangle(a, e, c, Vec3.Up);
            }
        }

        /// <summary>Corner i of a ragged rim: the same for the same seed.</summary>
        public static Vec3 OnRim(float radius, int i, int sides, float y, float ragged, int seed)
        {
            i %= sides;
            var random = new ArtRandom(seed * 97 + i * 31 + 7);
            random.Next();
            float a = MathF.PI * 2f * (i + 0.3f * (random.Next() - 0.5f)) / sides, r = radius * (1f - ragged * random.Next());
            return new Vec3(MathF.Sin(a) * r, y, MathF.Cos(a) * r);
        }
    }
}
