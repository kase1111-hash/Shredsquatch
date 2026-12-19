using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Toys;

namespace Shredsquatch.Props
{
    /// <summary>
    /// One balloon of a bunch tied to a stake. Each pops on its own, shot or ridden through: it
    /// vanishes in a burst of confetti bits in its colour. While the rider is near it bobs in
    /// the breeze.
    /// </summary>
    public class BalloonProp : PropBehaviour
    {
        private Transform _sway;
        private Quaternion _rest;
        private Collider _trigger;
        private Material _latex;
        private float _centre;
        private float _phase;
        private bool _popped;

        protected override bool WantsIdle => !_popped;

        /// <summary>
        /// look holds the balloon (hidden when far), sway leans it from the stake (centre metres
        /// up), extra is the stake, which one balloon of the bunch hides and shows with itself.
        /// </summary>
        internal void Init(Transform look, Transform sway, Transform extra, Collider trigger, float centre, float phase)
        {
            _sway = sway;
            _rest = sway != null ? sway.localRotation : Quaternion.identity;
            _trigger = trigger;
            _centre = centre;
            _phase = phase;

            MeshRenderer latex = PartRenderer(sway != null ? sway.Find("Art") : null, PropArt.LatexPart);
            _latex = latex != null ? latex.sharedMaterial : null;
            SetLook(look, extra);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_popped || !CanReact || !IsRider(other, out _)) return;
            Pop();
        }

        public override bool OnShot(ShotInfo shot)
        {
            if (_popped || !CanReact) return false;
            Pop();
            return true;
        }

        private void Pop()
        {
            _popped = true;
            if (_trigger != null) _trigger.enabled = false;

            Vector3 centre = _sway != null ? _sway.TransformPoint(0f, _centre, 0f) : transform.position;
            if (_sway != null) _sway.gameObject.SetActive(false);
            RefreshEnabled();

            ToyAudio.PlayAt(ToyCue.BalloonPop, centre);
            PropDirector.Burst(centre, Vector3.zero, _latex, 14, 3.2f, 0.07f, GroundY(centre), 2.5f);
            PayOnce(ScoreTargetKind.Balloon, Constants.Targets.Balloon,
                centre + Vector3.up * (PropArt.BalloonRadius * PropArt.BalloonStretch + 0.3f), "POP!");
        }

        private void Update()
        {
            if (_popped || _sway == null)
            {
                RefreshEnabled();
                return;
            }

            // Bob in the breeze: two slow swings that never quite repeat
            float t = Time.time + _phase;
            _sway.localRotation = _rest * Quaternion.Euler(4f * Mathf.Sin(t * 1.3f), 0f, 3f * Mathf.Sin(t * 0.9f + 1.7f));
        }
    }
}
