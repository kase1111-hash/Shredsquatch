using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Procedural;

namespace Shredsquatch.Modes
{
    /// <summary>A patroller come to dig (AvalancheBurial): on skis with a shovel on the back, then on foot with it in both hands.</summary>
    public sealed partial class RescueFigure
    {
        private Transform _shovel, _shovelful;
        private bool _shovelOnBack;

        /// <summary>Give them a shovel; it is on their back until they dig with it.</summary>
        public void TakeShovel(Material template)
        {
            if (_shovel != null) return;
            _shovel = new GameObject("Shovel").transform;
            _shovel.SetParent(_rig, false);
            ArtMeshFactory.AttachModel("Avalanche/Shovel", BurialArt.Shovel, _shovel, template);
            _shovelful = new GameObject("Shovelful").transform;
            _shovelful.SetParent(_shovel, false);
            ArtMeshFactory.AttachModel("Avalanche/Shovelful", BurialArt.Shovelful, _shovelful, template);
            _shovelful.gameObject.SetActive(false);
            _shovelOnBack = true;
        }

        /// <summary>Riding down on skis: how far over, how low, and how much at rest (0 to 1).</summary>
        public void Ride(float lean, float crouch, float stand)
        {
            _input.Lean = lean;
            _input.Crouch = crouch;
            _input.Stand = stand;
            _shovelOnBack = true;
        }

        /// <summary>Digging: so many shovelfuls done, thrown to one side (-1 left, +1 right).</summary>
        public void Dig(float shovelfuls, float side)
        {
            _input.Dig = Mathf.Max(0f, shovelfuls);
            _input.Crouch = 0.35f;
            _shovelOnBack = false;
            Gesture(NpcGesture.Dig, 1f, side);
        }

        /// <summary>Where the shovel's blade is, in the world.</summary>
        public Vector3 Blade => _shovel != null ? _shovel.TransformPoint(0f, -BurialArt.ShovelLength + 0.15f, 0.05f) : Root.position;

        private void PlaceShovel()
        {
            if (_shovel == null) return;
            Vec3 grip, up, front;
            bool loaded = false;
            if (_shovelOnBack)
            {
                // Aslant across the back, the blade up over a shoulder
                int torso = (int)NpcBone.Torso;
                Vec3 axis = _pose.Axis[torso], ahead = _pose.Front[torso], right = Vec3.Cross(axis, ahead);
                up = NpcMath.Normalize(axis * -0.9f + right * -0.42f, axis);
                grip = _pose.Position[torso] - axis * 0.06f - ahead * 0.21f - right * 0.18f;
                front = ahead;
            }
            else
            {
                bool right = _input.GestureSide > 0f;
                grip = _pose.Position[(int)(right ? NpcBone.PoleL : NpcBone.PoleR)];
                Vec3 low = _pose.Position[(int)(right ? NpcBone.PoleR : NpcBone.PoleL)];
                up = NpcMath.Normalize(grip - low, NpcMath.Up);
                front = NpcMath.Square(NpcMath.Up, up, NpcMath.Forward * -1f);
                loaded = _input.GestureWeight > 0.9f && NpcPose.DigLoaded(_input.Dig);
            }
            _shovel.localPosition = new Vector3(grip.X, grip.Y, grip.Z);
            _shovel.localRotation = Quaternion.LookRotation(new Vector3(front.X, front.Y, front.Z), new Vector3(up.X, up.Y, up.Z));
            if (_shovelful.gameObject.activeSelf != loaded) _shovelful.gameObject.SetActive(loaded);
        }
    }
}
