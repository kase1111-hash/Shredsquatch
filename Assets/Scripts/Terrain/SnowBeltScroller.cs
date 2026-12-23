using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The one material all snow belts wear, dark rubber with cream chevrons (SnowBeltArt.Chevrons), and what makes it run: the
    /// picture moves down the hill a little each frame, for every belt at once. It stands still while the game does.
    /// </summary>
    public class SnowBeltScroller : MonoBehaviour
    {
        /// <summary>How fast the chevrons run (m/s). Slower than the push: faster, they would seem to run backwards.</summary>
        public const float Speed = 5f;

        private const int PictureSize = 64;
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap"), MainTexId = Shader.PropertyToID("_MainTex");

        private Material _material;
        private Texture2D _picture;
        private int _slot;
        private float _offset;

        /// <summary>What a belt is drawn in.</summary>
        public Material Material => _material;

        /// <summary>Makes the scroller under a parent. template: the material the rubber is copied from.</summary>
        public static SnowBeltScroller Create(Transform parent, Material template)
        {
            var obj = new GameObject("SnowBeltScroller");
            obj.transform.SetParent(parent, false);
            var scroller = obj.AddComponent<SnowBeltScroller>();
            scroller.Make(template);
            return scroller;
        }

        private void Make(Material template)
        {
            ArtColor[] colors = SnowBeltArt.Chevrons(PictureSize);
            var pixels = new Color32[colors.Length];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(colors[i].R, colors[i].G, colors[i].B);
            _picture = new Texture2D(PictureSize, PictureSize, TextureFormat.RGBA32, true, false)
            {
                name = "Snow belt chevrons",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            _picture.SetPixels32(pixels);
            _picture.Apply(true, true);

            _material = ProceduralRig.CreateMaterial(template, Color.white);
            _material.name = "Snow belt";
            ArtMeshFactory.SetTexture(_material, _picture);
            if (_material.HasProperty("_Smoothness")) _material.SetFloat("_Smoothness", 0.25f);
            if (_material.HasProperty("_Metallic")) _material.SetFloat("_Metallic", 0f);
            _slot = _material.HasProperty(BaseMapId) ? BaseMapId : MainTexId;
        }

        private void Update()
        {
            if (_material == null || !(Time.deltaTime > 0f)) return;
            _offset = Mathf.Repeat(_offset - Speed / SnowBeltArt.ChevronLength * Time.deltaTime, 1f);
            _material.SetTextureOffset(_slot, new Vector2(0f, _offset));
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_picture != null) Destroy(_picture);
        }
    }
}
