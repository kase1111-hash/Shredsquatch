using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The ghost's body: everything a rider in this outfit, hat, goggles, gloves, hair and clothes is made of (body, gear, board,
    /// bindings, boots, hat), as one list of triangles with no colours. Each vertex hangs on one bone,
    /// which is the rider's socket of that number (RiderSocket), or the pom-pom's, the braids' or that of a
    /// strand of hair, which swing by themselves. It is made from the same models the rider wears, so it changes with them.
    /// Engine-free.
    /// </summary>
    public sealed class GhostFigure
    {
        /// <summary>
        /// The bones past the sockets: on the head, at HatArt's anchors, and from HairBone on one for each
        /// strand a head of hair may have, in the order of HairArt.Strands.
        /// </summary>
        public const int PomBone = RiderGearArt.SocketCount, TiesBone = PomBone + 1, HairBone = TiesBone + 1, BoneCount = HairBone + HairArt.MostStrands;

        public readonly List<Vec3> Positions = new List<Vec3>();
        public readonly List<Vec3> Normals = new List<Vec3>();
        public readonly List<int> Bones = new List<int>();
        public readonly List<int> Triangles = new List<int>();

        /// <summary>Where the pom-pom and the braids hang, in the head's space.</summary>
        public Vec3 PomAnchor, TiesAnchor;

        /// <summary>Whether there is a pom-pom, and whether there are braids.</summary>
        public bool HasPom, HasTies;

        /// <summary>The strands of its hair, each on a bone of its own; empty for hair with nothing loose.</summary>
        public IReadOnlyList<HairStrand> Strands = Array.Empty<HairStrand>();

        /// <summary>What it is a figure of, for the hair to lie over what is on his back.</summary>
        public RiderOutfitArt Outfit { get; private set; }

        /// <summary>Whether the hat has to be held on at speed (RiderOutfitArt.HoldsHat).</summary>
        public bool HoldsHat;

        // Vertices that are the same in every way are one: most of a smooth part's are
        private readonly Dictionary<Corner, int> _corners = new Dictionary<Corner, int>();

        /// <summary>The hat of HatArt's a look really wears when this one is chosen; OutfitsOwn when its own is none of them.</summary>
        public static HatStyle HatOf(RiderLook look, HatStyle chosen)
        {
            return RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black).HatWorn(chosen);
        }

        /// <summary>The jacket and pants a look really wears when these are chosen: the default for a costume.</summary>
        public static RiderClothes ClothesOf(RiderLook look, RiderClothes chosen)
        {
            return RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black, chosen).Clothes;
        }

        /// <summary>The goggles, gloves and hair a look really wears when these are chosen: the default for a costume.</summary>
        public static RiderExtras ExtrasOf(RiderLook look, RiderExtras chosen)
        {
            return RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black).ExtrasWorn(chosen);
        }

        public static GhostFigure Build(RiderLook look, HatStyle chosen, RiderClothes clothes = default, RiderExtras chosenExtras = default)
        {
            RiderOutfitArt outfit = RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black, clothes);
            HatStyle hat = outfit.HatWorn(chosen);
            RiderExtras extras = outfit.ExtrasWorn(chosenExtras);
            var figure = new GhostFigure { HoldsHat = outfit.HoldsHat };

            // The toy soldier is moulded in one with his own boots and base; everyone else wears what is modelled
            bool moulded = look == RiderLook.ToySoldier;
            figure.AddBody(outfit, extras.Gloves != GloveStyle.OutfitsOwn);
            for (int i = 0; i < outfit.Gear.Count; i++)
            {
                RiderGear gear = outfit.Gear[i];
                if (gear.Show == RiderGearShow.Drawn || gear.Show == RiderGearShow.Snowball || gear.Show == RiderGearShow.Slung) continue;
                if (gear.Layer == RiderLayer.Hat && hat != HatStyle.OutfitsOwn) continue;
                if (extras.Replaces(gear.Layer)) continue;
                if (gear.Socket == RiderSocket.Board && !moulded) continue;
                if ((gear.Socket == RiderSocket.FootLeft || gear.Socket == RiderSocket.FootRight) && !moulded) continue;

                ArtModel model = gear.Build();
                bool cuff = !moulded && !gear.Fitted && (gear.Socket == RiderSocket.ShinLeft || gear.Socket == RiderSocket.ShinRight);
                figure.Add(cuff ? BootArt.OverTheBoot(model) : model, (int)gear.Socket);
            }

            // Seen through as he is, a cape that streams out behind and never moves will do
            if (outfit.HasCape) figure.Add(CapeArt.Still(), (int)RiderSocket.Torso);

            if (!moulded)
            {
                figure.Add(BoardArt.Build(), (int)RiderSocket.Board);
                figure.Add(BindingArt.Build(), (int)RiderSocket.Board);

                // As RiderOutfit wears them: the shells stand in the bindings, the shafts lean with the shins
                figure.Add(BootArt.BuildPair(), (int)RiderSocket.Board);
                ArtModel shaft = BootArt.BuildShaft(outfit.Girth(RiderSlot.Shin));
                figure.Add(shaft, (int)RiderSocket.ShinLeft);
                figure.Add(shaft, (int)RiderSocket.ShinRight);
            }
            if (hat != HatStyle.OutfitsOwn)
            {
                figure.Add(HatArt.Build(hat), (int)RiderSocket.Head);
                figure.HasPom = figure.Add(HatArt.Pom(hat), PomBone);
                figure.HasTies = figure.Add(HatArt.Ties(hat), TiesBone);
                figure.PomAnchor = HatArt.PomAnchor(hat);
                figure.TiesAnchor = HatArt.TiesAnchor(hat);
            }
            figure.Outfit = outfit;
            figure.AddExtras(extras, hat);

            figure._corners.Clear();
            return figure;
        }

        private void AddExtras(RiderExtras extras, HatStyle hat)
        {
            Add(GoggleArt.Build(extras.Goggles), (int)RiderSocket.Head);
            if (extras.Gloves != GloveStyle.OutfitsOwn)
            {
                Add(GloveArt.Build(extras.Gloves, true), (int)RiderSocket.HandLeft);
                Add(GloveArt.Build(extras.Gloves, false), (int)RiderSocket.HandRight);
            }
            if (extras.Hair == HairStyle.OutfitsOwn) return;

            Add(HairArt.Build(extras.Hair), (int)RiderSocket.Head);
            Strands = HairArt.Strands(extras.Hair, hat);
            for (int i = 0; i < Strands.Count; i++) Add(Strands[i].Model, HairBone + i);
        }

        private void AddBody(RiderOutfitArt outfit, bool gloved)
        {
            for (int i = 0; i < RiderGearArt.SocketCount; i++)
            {
                var socket = (RiderSocket)i;
                if (!TryPieceOf(socket, out RiderBodyPiece piece)) continue;
                if (piece == RiderBodyPiece.Foot) continue;       // in boots, his own or the toy's
                if (piece == RiderBodyPiece.Hand && gloved) continue;   // the gloves have the hands in them

                // Thicker clothes, as RiderBody.SetGirth has them: limbs across, mittens all over
                RiderSlot slot = RiderBodyArt.SlotOf(socket);
                float girth = piece == RiderBodyPiece.Head || piece == RiderBodyPiece.Foot ? 1f : outfit.Girth(slot);
                float length = piece == RiderBodyPiece.Hand ? girth : 1f;

                // Or the jacket and pants that are worn in place of it
                RiderGarment garment = outfit.Garment(socket);
                BodyMesh mesh = garment != null ? garment.Build() : RiderBodyArt.Build(piece);
                for (int t = 0; t < mesh.Triangles.Count; t++)
                {
                    int v = mesh.Triangles[t];
                    Vec3 p = mesh.Vertices[v], n = mesh.Normals[v];
                    Triangles.Add(CornerAt(new Vec3(p.X * girth, p.Y * length, p.Z * girth),
                        new Vec3(n.X / girth, n.Y / length, n.Z / girth).Normalized(), i));
                }
            }
        }

        // False when the model has nothing in it
        private bool Add(ArtModel model, int bone)
        {
            if (model == null || model.TriangleCount == 0) return false;
            for (int p = 0; p < model.Parts.Count; p++)
            {
                ArtPart part = model.Parts[p];
                for (int v = 0; v < part.TriangleCount * 3; v++) Triangles.Add(CornerAt(part.Vertices[v], part.Normals[v], bone));
            }
            return true;
        }

        private int CornerAt(Vec3 position, Vec3 normal, int bone)
        {
            var corner = new Corner(position, normal, bone);
            if (_corners.TryGetValue(corner, out int at)) return at;

            at = Positions.Count;
            _corners.Add(corner, at);
            Positions.Add(position);
            Normals.Add(normal);
            Bones.Add(bone);
            return at;
        }

        private static bool TryPieceOf(RiderSocket socket, out RiderBodyPiece piece)
        {
            switch (socket)
            {
                case RiderSocket.Torso: piece = RiderBodyPiece.Torso; return true;
                case RiderSocket.Head: piece = RiderBodyPiece.Head; return true;
                case RiderSocket.UpperArmLeft:
                case RiderSocket.UpperArmRight: piece = RiderBodyPiece.UpperArm; return true;
                case RiderSocket.ForearmLeft:
                case RiderSocket.ForearmRight: piece = RiderBodyPiece.Forearm; return true;
                case RiderSocket.HandLeft:
                case RiderSocket.HandRight: piece = RiderBodyPiece.Hand; return true;
                case RiderSocket.ThighLeft:
                case RiderSocket.ThighRight: piece = RiderBodyPiece.Thigh; return true;
                case RiderSocket.ShinLeft:
                case RiderSocket.ShinRight: piece = RiderBodyPiece.Shin; return true;
                case RiderSocket.FootLeft:
                case RiderSocket.FootRight: piece = RiderBodyPiece.Foot; return true;
                default: piece = default; return false;
            }
        }

        // A corner to a tenth of a millimetre, its normal to about a degree, and its bone
        private readonly struct Corner : IEquatable<Corner>
        {
            private readonly int _x, _y, _z, _normal, _bone;

            public Corner(Vec3 position, Vec3 normal, int bone)
            {
                _x = (int)MathF.Round(position.X * 10000f);
                _y = (int)MathF.Round(position.Y * 10000f);
                _z = (int)MathF.Round(position.Z * 10000f);
                _normal = Seventh(normal.X) | Seventh(normal.Y) << 8 | Seventh(normal.Z) << 16;
                _bone = bone;
            }

            private static int Seventh(float unit) => (int)MathF.Round(unit * 64f) + 64;

            public bool Equals(Corner other)
            {
                return _x == other._x && _y == other._y && _z == other._z && _normal == other._normal && _bone == other._bone;
            }

            public override bool Equals(object obj) => obj is Corner other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((((_x * 397) ^ _y) * 397 ^ _z) * 397 ^ _normal) * 397 ^ _bone;
                }
            }
        }
    }
}
