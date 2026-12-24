using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Film
{
    /// <summary>
    /// The Sasquatch as it is seen on its day off: the body of the hunt (SasquatchAnimator) in whatever fur
    /// the player has picked for it, held in the pose of a rider (SasquatchBoardPose), on a board of its own,
    /// in goggles, a hat and a scarf that flies behind it. It has no colliders, and nothing of its mind.
    /// </summary>
    public sealed class SasquatchFilmSasquatch
    {
        // Where a tail of the scarf is tied on, from the pelvis in the body's turn
        private static readonly Vector3 Neck = new Vector3(0f, 1.17f, 0.07f);
        private static readonly Vector3 Knot = new Vector3(0.3f, -0.02f, -0.3f);
        private const int TailPieces = 4;

        private readonly GameObject _object;
        private readonly Transform _root;
        private readonly SasquatchAnimator _animator;
        private readonly SasquatchBoardPose _pose = new SasquatchBoardPose();
        private readonly Transform _board, _headwear, _scarf;
        private readonly Transform[] _tail = new Transform[TailPieces];
        private readonly List<Renderer> _worn = new List<Renderer>();      // on the head and the neck: behind the eyes they are in the way
        private float _wave;
        private float _stream = 1f;
        private bool _behindEyes;

        public SasquatchFilmSasquatch(Transform parent, Material template)
        {
            _object = new GameObject("BoardingSasquatch");
            _object.layer = parent.gameObject.layer;
            _object.SetActive(false);
            _root = _object.transform;
            _root.SetParent(parent, false);

            // Switched off, the animator only stands as it is told
            _animator = _object.AddComponent<SasquatchAnimator>();
            _animator.enabled = false;
            Transform model = _animator.Model;

            _board = ArtMeshFactory.AttachModel("Film/Board", SasquatchFilmArt.Board, model, template);
            _headwear = ArtMeshFactory.AttachModel("Film/Head", SasquatchFilmArt.Head, model, template);
            _scarf = ArtMeshFactory.AttachModel("Film/Scarf", SasquatchFilmArt.Scarf, model, template);
            for (int i = 0; i < TailPieces; i++)
            {
                bool last = i == TailPieces - 1;
                _tail[i] = ArtMeshFactory.AttachModel(last ? "Film/ScarfEnd" : "Film/ScarfTail", () => SasquatchFilmArt.ScarfTail(last), model, template);
                Gather(_tail[i]);
            }
            Gather(_headwear);
            Gather(_scarf);

            _object.SetActive(true);
            _object.AddComponent<SasquatchSkinManager>();
            _animator.Hold(_pose.Pose);
            _object.SetActive(false);
        }

        public Transform Root => _root;

        private void Gather(Transform worn)
        {
            worn.GetComponentsInChildren(true, Scratch);
            _worn.AddRange(Scratch);
            Scratch.Clear();
        }

        private static readonly List<Renderer> Scratch = new List<Renderer>();

        public void SetVisible(bool visible)
        {
            if (_object.activeSelf != visible) _object.SetActive(visible);
        }

        public void Reset()
        {
            _pose.Reset();
            _wave = 0f;
            _stream = 1f;
        }

        public void Land(float airTime) => _pose.Land(airTime);

        /// <summary>The camera is behind its eyes: the head and what is on it only cast their shadows.</summary>
        public void SetBehindEyes(bool behind)
        {
            if (behind == _behindEyes) return;
            _behindEyes = behind;
            _animator.SetHeadShadowOnly(behind);
            for (int i = 0; i < _worn.Count; i++) _worn[i].shadowCastingMode = behind ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        /// <summary>One frame: its feet here, turned like this (the slope, and any spin and flip), doing that.</summary>
        public void Step(Vector3 feet, Quaternion turn, in SasquatchBoardInput input, float dt)
        {
            _root.SetPositionAndRotation(feet, turn);
            SasquatchPose pose = _pose.Step(input, dt);
            _animator.Hold(pose);
            _board.localPosition = _pose.BoardPosition;
            _board.localRotation = _pose.BoardRotation;
            _headwear.localPosition = pose.Head;
            _headwear.localRotation = pose.HeadRotation;
            Vector3 neck = pose.Pelvis + pose.BodyRotation * Neck;
            _scarf.localPosition = neck;
            _scarf.localRotation = pose.BodyRotation * Quaternion.Euler(12f, 0f, 0f);
            Fly(neck + pose.BodyRotation * Knot, input.SpeedMs, dt);
        }

        // Straight out behind it at speed, down its back when it stands, and never still
        private void Fly(Vector3 at, float speed, float dt)
        {
            _stream = ProceduralAnimation.Damp(_stream, Mathf.Clamp01(speed / 9f), 3f, dt);
            _wave = Mathf.Repeat(_wave + (3f + 9f * _stream) * dt, Mathf.PI * 2f * 8f);
            for (int i = 0; i < TailPieces; i++)
            {
                float swing = 0.4f + 0.2f * i;
                float pitch = Mathf.Lerp(8f, 78f, _stream) + 13f * swing * Mathf.Sin(_wave - i * 1.15f);
                float yaw = 10f + 16f * swing * Mathf.Sin(_wave * 0.75f - i * 0.9f);
                Quaternion turn = Quaternion.Euler(pitch, yaw, 0f);
                _tail[i].localPosition = at;
                _tail[i].localRotation = turn;
                at += turn * (Vector3.down * SasquatchFilmArt.TailLength);
            }
        }

        /// <summary>In the world: the hand it throws with, its face, and between its eyes.</summary>
        public Vector3 ThrowingHand => _root.TransformPoint(_pose.ThrowingHand);
        public Vector3 Head => _root.TransformPoint(_pose.Pose.Head);

        /// <summary>Between its eyes, from its feet, in its own turn.</summary>
        public Vector3 Eyes => _pose.Eyes;

        public void Destroy()
        {
            if (_object != null) Object.Destroy(_object);
        }
    }
}
