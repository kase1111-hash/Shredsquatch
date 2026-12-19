using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Props
{
    /// <summary>
    /// A decorated Christmas tree: strings of red, blue and gold bulbs and a star. While the
    /// rider is near the red and blue strings twinkle by turns. A shot puts every light out
    /// (the bulbs swap to a dark material) with a fizz and a few sparks. It is a tree like any
    /// other: its trunk (on the root, tagged Tree) crashes a rider who hits it, and shots land on
    /// a separate trigger round the branches.
    /// </summary>
    public class ChristmasTreeProp : PropBehaviour
    {
        private const int Strings = 3;          // red, blue, gold (and the star)
        private const float TwinklePeriod = 0.55f;
        private const float ShiverTime = 0.6f;
        private const float ShiverDegrees = 3f;

        // Shared by every tree: the dimmed (twinkle) and dark (lights out) copies of each string's material
        private static readonly Material[] _low = new Material[Strings];
        private static readonly Material[] _dark = new Material[Strings];

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < Strings; i++)
            {
                _low[i] = null;
                _dark[i] = null;
            }
        }

        private readonly MeshRenderer[] _lights = new MeshRenderer[Strings];
        private readonly Material[] _lit = new Material[Strings];
        private Transform _art;
        private float _phase;
        private int _step = -1;
        private bool _out;
        private float _shiverStart = -1f;
        private Vector3 _shiverAxis = Vector3.right;

        protected override bool WantsIdle => !_out;

        internal void Init(Transform look, Transform art, float phase)
        {
            _art = art;
            _phase = phase;
            for (int i = 0; i < Strings; i++)
            {
                _lights[i] = PartRenderer(art, PropArt.TreeLightPart(i));
                _lit[i] = _lights[i] != null ? _lights[i].sharedMaterial : null;
            }
            SetLook(look);
        }

        public override bool OnShot(ShotInfo shot)
        {
            if (_out || !CanReact) return false;

            _out = true;
            for (int i = 0; i < Strings; i++) SetLight(i, Dark(i));

            Vector3 position = transform.position;
            Vector3 across = Vector3.Cross(Vector3.up, shot.Direction);
            _shiverAxis = across.sqrMagnitude > 0.0001f ? transform.InverseTransformDirection(across.normalized) : Vector3.right;
            _shiverStart = Time.time;
            SetBusy(true);

            ToyAudio.PlayAt(ToyCue.LightsOut, position);
            PropDirector.Burst(shot.Point, Vector3.up * 0.5f, _lit[2], 12, 2.4f, 0.05f, GroundY(position), 1.5f);
            PayOnce(ScoreTargetKind.ChristmasTree, Constants.Targets.ChristmasTree,
                position + Vector3.up * (PropArt.TreeHeight + 0.3f), "LIGHTS OUT!");
            return true;
        }

        private void Update()
        {
            if (_shiverStart >= 0f) Shiver();
            if (!_out) Twinkle();
        }

        // Red and blue take turns; the gold string and the star stay lit
        private void Twinkle()
        {
            int step = PropMotion.TwinkleStep(Time.time, TwinklePeriod, _phase);
            if (step == _step) return;

            _step = step;
            SetLight(0, step == 0 ? _lit[0] : Low(0));
            SetLight(1, step == 1 ? _lit[1] : Low(1));
        }

        // A quick shudder when the lights go out
        private void Shiver()
        {
            float t = Time.time - _shiverStart;
            if (t >= ShiverTime || _art == null)
            {
                if (_art != null) _art.localRotation = Quaternion.identity;
                _shiverStart = -1f;
                SetBusy(false);
                return;
            }

            float angle = ShiverDegrees * Mathf.Sin(t * 45f) * (1f - t / ShiverTime);
            _art.localRotation = Quaternion.AngleAxis(angle, _shiverAxis);
        }

        private void SetLight(int i, Material material)
        {
            if (_lights[i] != null && material != null && _lights[i].sharedMaterial != material) _lights[i].sharedMaterial = material;
        }

        private Material Low(int i)
        {
            if (_low[i] == null && _lit[i] != null)
            {
                Material low = new Material(_lit[i]) { name = _lit[i].name + " (dim)" };
                if (low.HasProperty("_EmissionColor")) ProceduralRig.SetEmission(low, low.GetColor("_EmissionColor") * 0.25f);
                _low[i] = low;
            }
            return _low[i];
        }

        private Material Dark(int i)
        {
            if (_dark[i] == null && _lit[i] != null)
            {
                Material dark = new Material(_lit[i]) { name = _lit[i].name + " (out)" };
                Color colour = _lit[i].color * 0.3f;
                colour.a = 1f;
                dark.color = colour;
                dark.DisableKeyword("_EMISSION");
                if (dark.HasProperty("_EmissionColor")) dark.SetColor("_EmissionColor", Color.black);
                _dark[i] = dark;
            }
            return _dark[i];
        }
    }
}
