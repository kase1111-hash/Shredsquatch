using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Procedural;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The meshes of dog teams, dogsleds, their mushers and the wands along their way, each made the first time it is asked for and
    /// shared by all that look the same. Whoever owns the teams owns one of these, asks for what it needs a piece a frame (Warm), and
    /// clears it when it goes.
    /// </summary>
    public sealed class DogTeamBodies
    {
        public sealed class SledBody
        {
            public LightShowModel Model;
            public Mesh Mesh;
        }

        // They stand in their own lantern's light: a little of their colours is left at night, or a red coat is a black one
        private const float LampLit = 0.14f;

        private readonly Dictionary<DogTeamLook, Mesh> _teams = new Dictionary<DogTeamLook, Mesh>();
        private readonly Dictionary<int, SledBody> _sleds = new Dictionary<int, SledBody>();
        private readonly PersonBodyCache _mushers = new PersonBodyCache("Musher", PersonLooks.ShapeCount, MusherLooks.Count, look => (int)MusherLooks.Get(look).Shape,
            (look, tone) => MusherLooks.Get(look).Tone(tone), shape => NpcArt.BuildPerson((PersonShape)shape), look => LampLit);

        /// <summary>The whole team in one skin.</summary>
        public Mesh Team(in DogTeamLook look)
        {
            if (_teams.TryGetValue(look, out Mesh mesh) && mesh != null) return mesh;
            mesh = SleighBodies.Skin("DogTeam", HuskyArt.Team(look), TeamBounds(look));
            _teams[look] = mesh;
            return mesh;
        }

        public SledBody Sled(ShowPaint colour, bool light)
        {
            int key = (int)colour * 2 + (light ? 1 : 0);
            if (_sleds.TryGetValue(key, out SledBody body) && body.Mesh != null) return body;
            LightShowModel model = DogSledArt.Sled(colour, light);
            body = new SledBody { Model = model, Mesh = ArtMeshFactory.BuildMesh("DogSled", LightShowArt.AsArt("DogSled", model).Parts[0]) };
            _sleds[key] = body;
            return body;
        }

        /// <summary>One piece of a sled and its team a call: true once both are there, so that neither holds up a frame of the ride.</summary>
        public bool Warm(in DogTeamLook look)
        {
            if (!_teams.TryGetValue(look, out Mesh team) || team == null)
            {
                Team(look);
                return false;
            }
            if (look.Loose || (_sleds.TryGetValue((int)look.Colour * 2 + (look.Light ? 1 : 0), out SledBody sled) && sled.Mesh != null)) return true;
            Sled(look.Colour, look.Light);
            return false;
        }

        /// <summary>A musher's body (MusherLooks); template: any lit material to copy.</summary>
        public bool TryGetMusher(int look, Material template, out Mesh mesh, out Material material) => _mushers.TryGet(look, template, out mesh, out material);

        /// <summary>The room a team takes from where it is measured, whichever way it goes.</summary>
        public static Bounds TeamBounds(in DogTeamLook look)
        {
            float reach = SleighShape.Of(SleighKind.Dogs).Front(look.Rows) + 0.6f;
            return new Bounds(Vector3.zero, new Vector3(2f * reach, 2f * reach, 2f * reach));
        }

        public void Clear()
        {
            foreach (Mesh mesh in _teams.Values) SleighBodies.Drop(mesh);
            foreach (SledBody sled in _sleds.Values) SleighBodies.Drop(sled.Mesh);
            _teams.Clear();
            _sleds.Clear();
            _mushers.Clear();
        }
    }
}
