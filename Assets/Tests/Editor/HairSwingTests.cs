using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using UnityEngine;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The hair's strands as they are really moved: hung on a head as HairStrand says, on a body that rides about.</summary>
    [TestFixture]
    public class HairSwingTests
    {
        private GameObject _torso;
        private Transform _head;
        private readonly List<Transform> _strands = new List<Transform>();
        private IReadOnlyList<HairStrand> _of;
        private HairSwing _swing;

        [SetUp]
        public void SetUp()
        {
            _torso = new GameObject("Torso");
            _head = new GameObject("Head").transform;
            _head.SetParent(_torso.transform, false);
            _head.localPosition = new Vector3(0f, 0.68f, 0.02f);
            _of = HairArt.Strands(HairStyle.Ponytail);
            _strands.Clear();
            foreach (HairStrand strand in _of)
            {
                Transform t = new GameObject(strand.Name).transform;
                t.SetParent(strand.Parent < 0 ? _head : _strands[strand.Parent], false);
                t.localPosition = new Vector3(strand.Anchor.X, strand.Anchor.Y, strand.Anchor.Z);
                _strands.Add(t);
            }
            _swing = new HairSwing(_strands, _of);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_torso);
        }

        private void Ride(int frames, Vector3 velocity)
        {
            for (int i = 0; i < frames; i++)
            {
                _torso.transform.position += velocity / 60f;
                _swing.Step(_head, _torso.transform, 1f / 60f);
            }
        }

        private Vector3 Tip() => _head.InverseTransformPoint(_strands[2].TransformPoint(Vector3.down * _of[2].Length));

        [Test]
        public void TheTail_StreamsBackWithSpeed_InOnePiece()
        {
            Ride(120, Vector3.zero);
            Vector3 still = Tip();
            Ride(120, new Vector3(0f, 0f, 20f));
            Assert.Less(Tip().z, still.z - 0.08f);
            Assert.Greater(Tip().y, still.y + 0.04f);
            for (int i = 0; i < _of.Count; i++)
            {
                Vec3 anchor = _of[i].Anchor;
                Assert.Less((_strands[i].localPosition - new Vector3(anchor.X, anchor.Y, anchor.Z)).magnitude, 1e-5f, "it turns, and never comes off");
            }
        }

        [Test]
        public void TheTransforms_AreWhereTheSpringHasThem()
        {
            var spring = new HairSpring(_of);
            _head.localRotation = Quaternion.Euler(10f, 40f, 0f);
            for (int i = 0; i < 90; i++)
            {
                Ride(1, new Vector3(2f, -1f, 14f));
                spring.Step(Frame(_head), Frame(_torso.transform), 1f / 60f);
            }
            Vec3 end = spring.End(2);
            Assert.Less((Tip() - new Vector3(end.X, end.Y, end.Z)).magnitude, 0.003f);
        }

        private static HairFrame Frame(Transform t)
        {
            return new HairFrame(ToVec3(t.position), ToVec3(t.right), ToVec3(t.up), ToVec3(t.forward));
        }

        private static Vec3 ToVec3(Vector3 v) => new Vec3(v.x, v.y, v.z);

        [Test]
        public void NoTime_MovesNothing_AndResetPutsAllBack()
        {
            Ride(5, Vector3.zero);
            _swing.Kick(1.5f);
            Ride(5, Vector3.zero);
            Quaternion turned = _strands[1].localRotation;
            Assert.Greater(Quaternion.Angle(Quaternion.identity, turned), 1f);
            _swing.Step(_head, _torso.transform, 0f);
            Assert.AreEqual(turned, _strands[1].localRotation);

            _swing.Reset();
            foreach (Transform strand in _strands) Assert.AreEqual(Quaternion.identity, strand.localRotation);
        }

        [Test]
        public void AStyleWithNothingLoose_IsLeftAlone()
        {
            var still = new HairSwing(new List<Transform>(), HairArt.Strands(HairStyle.OutfitsOwn));
            Assert.IsFalse(still.Any);
            still.Kick(2f);
            still.Step(_head, _torso.transform, 1f / 60f);
            still.Step(null, null, 1f / 60f);
            still.Reset();
            Assert.IsTrue(_swing.Any);
        }
    }
}
