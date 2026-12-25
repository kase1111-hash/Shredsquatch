using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The shuffleboard as it is drawn: the table, eight pucks, the dotted way, and Granny. Its root is the
    /// near end of the table on the floor, facing along it. The table is solid as part of the lodge (LodgeSolidKind.GameTable); nothing here is.
    /// </summary>
    public sealed class ShuffleSet : IMiniGameSet
    {
        private static readonly Func<ArtModel> BuildTable = ShuffleArt.Table, BuildDot = ShuffleArt.WayDot;
        private static readonly Func<ArtModel> BuildGold = () => ShuffleArt.Puck(true), BuildRed = () => ShuffleArt.Puck(false);

        private GameObject _root;
        private readonly Transform[] _pucks = new Transform[ShuffleSim.All], _dots = new Transform[ShuffleLook.Dots];
        private ShuffleRivalBody _rival;

        private void Build()
        {
            Material template = MiniGameModels.Template;
            _root = new GameObject("Shuffleboard");
            Transform root = _root.transform;
            MiniGameModels.Attach("ShuffleTable", BuildTable, root, template);
            for (int i = 0; i < _pucks.Length; i++)
            {
                bool mine = ShuffleSim.IsMine(i);
                _pucks[i] = MiniGameModels.Attach(mine ? "PuckGold" : "PuckRed", mine ? BuildGold : BuildRed, root, template);
            }
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i] = MiniGameModels.Attach("ShuffleWay", BuildDot, root, template);
                var renderer = _dots[i].GetComponent<MeshRenderer>();
                if (renderer == null) continue;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            _rival = new GameObject("Rival").AddComponent<ShuffleRivalBody>();
            _rival.transform.SetParent(root, false);
            _rival.Build(template);
        }

        public Transform Root => _root != null ? _root.transform : null;

        /// <summary>The one to beat: null before the first Place.</summary>
        public ShuffleRivalBody Rival => _rival;

        public void Place(Vector3 at, Quaternion facing, int side)
        {
            if (_root == null) Build();
            _root.transform.SetPositionAndRotation(at, facing);
            // The wall is on this side: she stands on the other
            _rival.Rival.Reset(-side);
            _root.SetActive(true);
            Show(null, 0f);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void Destroy()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _rival = null;
        }

        public void Show(IMiniGame game, float seconds)
        {
            if (_root == null) return;
            var shuffle = game as ShuffleGame;
            _rival.Pose(shuffle, seconds);

            for (int i = 0; i < _pucks.Length; i++)
            {
                // Nobody plays: they lie piled up, all but the two that somebody left at the far end
                Vec3 at = shuffle != null ? ShuffleLook.Puck(shuffle, i, out float turned, out float size) : ShuffleLook.Resting(i, out turned, out size);
                On(_pucks[i], size > 0.01f);
                _pucks[i].localPosition = new Vector3(at.X, at.Y, at.Z);
                _pucks[i].localRotation = Quaternion.Euler(0f, turned * Mathf.Rad2Deg, 0f);
                _pucks[i].localScale = new Vector3(size, size, size);
            }

            Quaternion along = shuffle != null ? Quaternion.Euler(0f, ShuffleLook.WayTurn(shuffle) * Mathf.Rad2Deg, 0f) : Quaternion.identity;
            for (int i = 0; i < _dots.Length; i++)
            {
                float x = 0f, z = 0f;
                bool shown = shuffle != null && ShuffleLook.Dot(shuffle, i, out x, out z);
                On(_dots[i], shown);
                if (!shown) continue;
                _dots[i].localPosition = new Vector3(x, 0f, z);
                _dots[i].localRotation = along;
            }
        }

        private static void On(Transform thing, bool on)
        {
            if (thing.gameObject.activeSelf != on) thing.gameObject.SetActive(on);
        }
    }
}
