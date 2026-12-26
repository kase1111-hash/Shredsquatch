using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The toasting as it is drawn: the little table with the plate and the bowl, flames that move before the hearth's
    /// own, the stick with the hand on it, and three marshmallows, each with a small picture of its own that is painted as it browns.
    /// Its root is the middle of the hearth's edge on the floor. Nothing solid.
    /// </summary>
    public sealed class ToastSet : IMiniGameSet
    {
        private static readonly Func<ArtModel> BuildTable = ToastArt.Table, BuildStick = ToastArt.Stick, BuildHand = ToastArt.Hand, BuildFlame = ToastArt.Flame,
            BuildSparks = ToastArt.Sparks, BuildSmoke = ToastArt.Smoke;

        /// <summary>A marshmallow in the heat is painted anew this often (s): it browns slowly.</summary>
        private const float PaintSeconds = 0.08f;

        private const float SmokeSeconds = 1.6f, FireLight = 0.3f;

        /// <summary>The flames rise and sink as the fire breathes, this much more than its heat does, for the eye to see it.</summary>
        private const float Swell = 1.6f;

        private GameObject _root;
        private Transform _stick, _hand, _burn, _smoke;
        private readonly Transform[] _flames = new Transform[ToastLook.Flames], _sparks = new Transform[2], _mallows = new Transform[ToastGame.Each];
        private readonly Texture2D[] _pictures = new Texture2D[ToastGame.Each];
        private readonly Material[] _materials = new Material[ToastGame.Each];
        private readonly Color32[] _dots = new Color32[ToastLook.Across * ToastLook.Along];
        private Mesh _mesh;
        private float _clock, _painted;
        private int _paints;

        private void Build()
        {
            Material template = MiniGameModels.Template;
            _root = new GameObject("Toasting");
            Transform root = _root.transform;
            MiniGameModels.Attach("ToastTable", BuildTable, root, template);
            _stick = MiniGameModels.Attach("ToastStick", BuildStick, root, template);
            _hand = MiniGameModels.Attach("ToastHand", BuildHand, root, template);
            for (int i = 0; i < _flames.Length; i++)
            {
                _flames[i] = MiniGameModels.Attach("ToastFlame", BuildFlame, root, template);
                NoShadow(_flames[i]);
            }
            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i] = MiniGameModels.Attach("ToastSparks", BuildSparks, root, template);
                NoShadow(_sparks[i]);
            }
            _burn = MiniGameModels.Attach("ToastFlame", BuildFlame, root, template);
            _smoke = MiniGameModels.Attach("ToastSmoke", BuildSmoke, root, template);
            NoShadow(_burn);
            NoShadow(_smoke);
            NoShadow(_stick);
            NoShadow(_hand);

            ArtPart part = ToastArt.Marshmallow();
            _mesh = ArtMeshFactory.BuildMesh("Marshmallow", part);
            for (int i = 0; i < ToastGame.Each; i++)
            {
                _pictures[i] = new Texture2D(ToastLook.Across, ToastLook.Along, TextureFormat.RGBA32, false)
                {
                    name = "Marshmallow" + i, wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                _materials[i] = ProceduralRig.CreateMaterial(template, Color.white);
                _materials[i].name = "Marshmallow" + i;
                ArtMeshFactory.SetTexture(_materials[i], _pictures[i]);
                // The fire shines on it, day and night: its colour is what the game is about
                ProceduralRig.SetEmission(_materials[i], new Color(FireLight, FireLight, FireLight));
                if (_materials[i].HasProperty("_EmissionMap")) _materials[i].SetTexture("_EmissionMap", _pictures[i]);
                if (_materials[i].HasProperty("_Smoothness")) _materials[i].SetFloat("_Smoothness", part.Smoothness);

                var thing = new GameObject("Marshmallow" + i);
                thing.transform.SetParent(root, false);
                thing.AddComponent<MeshFilter>().sharedMesh = _mesh;
                var renderer = thing.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _materials[i];
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                _mallows[i] = thing.transform;
            }
        }

        public Transform Root => _root != null ? _root.transform : null;

        public void Place(Vector3 at, Quaternion facing, int side)
        {
            if (_root == null) Build();
            _root.transform.SetPositionAndRotation(at, facing);
            _root.SetActive(true);
            Show(null, 0f);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void Destroy()
        {
            for (int i = 0; i < ToastGame.Each; i++)
            {
                if (_pictures[i] != null) UnityEngine.Object.Destroy(_pictures[i]);
                if (_materials[i] != null) UnityEngine.Object.Destroy(_materials[i]);
            }
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
        }

        public void Show(IMiniGame game, float seconds)
        {
            if (_root == null) return;
            var toast = game as ToastGame;
            _clock += seconds;
            ShowFire(toast);
            ShowStick(toast);
            ShowMarshmallows(toast, seconds);
        }

        private void ShowFire(ToastGame game)
        {
            float crackle = game != null ? game.Crackle : 0f, flare = game != null ? game.Flare + Swell * game.Breath : 0f;
            for (int i = 0; i < _flames.Length; i++)
            {
                ToastLook.Flame(_clock, i, crackle, flare, out float high, out float wide, out float lean);
                Vec3 foot = ToastLook.FlameAt(i, out float size);
                _flames[i].localPosition = At(foot);
                _flames[i].localRotation = Quaternion.Euler(0f, 0f, -lean);
                _flames[i].localScale = new Vector3(size * wide, size * high, size * wide);
            }
            for (int i = 0; i < _sparks.Length; i++)
            {
                // One lot half a way behind the other: up, thinning out, and from below again
                float up = Mathf.Repeat(_clock * 0.42f + i * 0.5f, 1f), size = Mathf.Sin(Mathf.PI * up);
                _sparks[i].localPosition = new Vector3(0.05f * Mathf.Sin(_clock * 1.9f + i), 0.10f + 1.0f * up, 0.12f);
                _sparks[i].localScale = new Vector3(0.9f + 0.4f * up, 0.75f * (0.4f + 0.6f * size) * (1f + flare), 1f);
                On(_sparks[i], size > 0.12f);
            }
        }

        private void ShowStick(ToastGame game)
        {
            bool shown = game != null && !game.Over;
            On(_stick, shown);
            On(_hand, shown);
            bool burns = shown && game.Burning && ToastLook.OnStick(game);
            On(_burn, burns);
            float smoke = game != null ? game.SinceBlown / SmokeSeconds : 1f;
            On(_smoke, shown && smoke < 1f);
            if (!shown) return;

            Vec3 at = ToastLook.Held(game, out Vec3 along);
            _stick.localPosition = _hand.localPosition = At(at);
            _hand.localRotation = Quaternion.LookRotation(At(along), Vector3.up);
            // The stick rolls in the hand
            ToastLook.Frame(along, out Vec3 toFire, out _);
            _stick.localRotation = Quaternion.LookRotation(At(along), At(toFire)) * Quaternion.Euler(0f, 0f, ToastLook.Turned(game) * Mathf.Rad2Deg);

            if (burns)
            {
                ToastLook.Flame(_clock * 1.6f, 2, 0f, 0f, out float high, out float wide, out float lean);
                _burn.localPosition = At(at) + new Vector3(-0.01f, -0.05f, 0.07f);
                _burn.localRotation = Quaternion.Euler(0f, 0f, -lean);
                _burn.localScale = new Vector3(0.52f * wide, 0.56f * high, 0.40f);
            }
            if (smoke >= 1f) return;
            float puff = 0.10f + 0.22f * Mathf.Sqrt(smoke), thin = 1f - smoke * smoke;
            _smoke.localPosition = At(at) + new Vector3(0.05f * smoke, 0.08f + 0.55f * smoke, 0f);
            _smoke.localRotation = Quaternion.Euler(0f, 60f * smoke, 0f);
            _smoke.localScale = new Vector3(puff * thin, puff * thin, puff * thin);
        }

        private void ShowMarshmallows(ToastGame game, float seconds)
        {
            if (game == null)
            {
                for (int i = 0; i < _mallows.Length; i++) On(_mallows[i], false);
                _paints = -1;
                return;
            }

            for (int i = 0; i < _mallows.Length; i++)
            {
                bool sticks = i == game.Now && ToastLook.OnStick(game), lies = !sticks && i < game.Done;
                On(_mallows[i], sticks || lies);
                if (sticks)
                {
                    Vec3 at = ToastLook.Held(game, out Vec3 along);
                    ToastLook.Frame(along, out Vec3 toFire, out _);
                    _mallows[i].localPosition = At(at);
                    _mallows[i].localRotation = Quaternion.LookRotation(At(along), At(toFire)) * Quaternion.Euler(0f, 0f, ToastLook.Turned(game) * Mathf.Rad2Deg);
                    _mallows[i].localScale = Vector3.one;
                }
                else if (lies)
                {
                    ToastLook.Rests(game, i, out Vec3 at, out Vec3 along, out Vec3 up, out float squash);
                    _mallows[i].localPosition = At(at);
                    _mallows[i].localRotation = Quaternion.LookRotation(At(along), At(up));
                    _mallows[i].localScale = new Vector3(2f - squash, squash, 1f + 0.5f * (1f - squash));
                }
            }

            // A fresh one at once; the one in the heat now and then; a done one once more, as it came out
            _painted += seconds;
            int now = game.Now * 8 + (int)game.Phase;
            if (now == _paints && (game.Phase != ToastPhase.Toast || _painted < PaintSeconds)) return;
            _paints = now;
            _painted = 0f;
            Paint(game, game.Now);
        }

        private void Paint(ToastGame game, int i)
        {
            int k = 0;
            for (int y = 0; y < ToastLook.Along; y++)
            {
                for (int x = 0; x < ToastLook.Across; x++)
                {
                    ArtColor colour = ToastLook.Dot(game, i, x, y);
                    _dots[k++] = new Color32((byte)(colour.R * 255f), (byte)(colour.G * 255f), (byte)(colour.B * 255f), 255);
                }
            }
            _pictures[i].SetPixels32(_dots);
            _pictures[i].Apply(false);
        }

        private static Vector3 At(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        private static void On(Transform thing, bool on)
        {
            if (thing.gameObject.activeSelf != on) thing.gameObject.SetActive(on);
        }

        private static void NoShadow(Transform thing)
        {
            var renderer = thing.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
