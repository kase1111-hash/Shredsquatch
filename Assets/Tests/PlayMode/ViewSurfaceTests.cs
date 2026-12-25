using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>Smooth edges: the picture off the screen a browser needs (ViewSurface), and the snow's pattern on the real ground.</summary>
    [TestFixture]
    public class ViewSurfaceTests
    {
        private GameObject _cameraObj;
        private GameObject _surfaceObj;
        private Camera _camera;
        private ViewSurface _surface;
        private bool _edges;

        [SetUp]
        public void SetUp()
        {
            _edges = GameSettings.SmoothEdges;
            GameSettings.SmoothEdges = true;
            _cameraObj = new GameObject("Camera");
            _camera = _cameraObj.AddComponent<Camera>();
            _camera.allowMSAA = false;
            _surfaceObj = new GameObject("Display");
            _surface = _surfaceObj.AddComponent<ViewSurface>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_surfaceObj != null) Object.DestroyImmediate(_surfaceObj);
            if (_cameraObj != null) Object.DestroyImmediate(_cameraObj);
            GameSettings.SmoothEdges = _edges;
        }

        [UnityTest]
        public IEnumerator OffTheWeb_TheCamerasOwnSamplesDoIt()
        {
            _surface.SetCamera(_camera);
            yield return null;
            Assert.IsFalse(_surface.IsOn);
            Assert.IsNull(_camera.targetTexture);
            Assert.IsTrue(_camera.allowMSAA);

            GameSettings.SmoothEdges = false;
            Assert.IsFalse(_camera.allowMSAA);
            GameSettings.SmoothEdges = true;
            Assert.IsTrue(_camera.allowMSAA);

            Object.DestroyImmediate(_surfaceObj);
            Assert.IsFalse(_camera.allowMSAA, "as it was found");
        }

        [UnityTest]
        public IEnumerator InABrowser_ThePictureHasTheScreensSizeAndFourSamples_AndLiesBehindEverything()
        {
            _surface.OffScreen = true;
            _surface.SetCamera(_camera);
            yield return null;
            Assert.IsTrue(_surface.IsOn);
            RenderTexture picture = _surface.Texture;
            Assert.AreSame(picture, _camera.targetTexture);
            Assert.AreEqual(Screen.width, picture.width);
            Assert.AreEqual(Screen.height, picture.height);
            Assert.AreEqual(ViewPlan.Samples, picture.antiAliasing);

            var image = _surfaceObj.GetComponentInChildren<RawImage>();
            Assert.AreSame(picture, image.texture);
            Assert.AreEqual(ViewSurface.ShaderName, image.material.shader.name);
            Assert.IsFalse(image.raycastTarget);
            Assert.IsNull(_surfaceObj.GetComponentInChildren<GraphicRaycaster>());
            var canvas = _surfaceObj.GetComponentInChildren<Canvas>();
            Assert.Less(canvas.sortingOrder, 0);

            // Kept from frame to frame
            yield return null;
            yield return null;
            Assert.AreSame(picture, _surface.Texture);

            // Off: back to the screen, and the picture gone
            GameSettings.SmoothEdges = false;
            Assert.IsNull(_camera.targetTexture);
            Assert.IsFalse(canvas.enabled);
            yield return null;
            Assert.IsTrue(picture == null, "its memory is given back");
            Assert.IsFalse(_surface.IsOn);

            // On again, then the device turns out too slow for it
            GameSettings.SmoothEdges = true;
            Assert.IsTrue(_surface.IsOn);
            _surface.SamplesAllowed = false;
            Assert.IsNull(_camera.targetTexture);
            yield return null;
            Assert.IsFalse(_surface.IsOn);
        }

        [UnityTest]
        public IEnumerator ALostPicture_IsMadeAnew()
        {
            _surface.OffScreen = true;
            _surface.SetCamera(_camera);
            yield return null;
            RenderTexture first = _surface.Texture;
            first.Release();
            yield return null;
            Assert.IsTrue(_surface.IsOn);
            Assert.IsTrue(_surface.Texture.IsCreated());
        }

        [UnityTest]
        public IEnumerator SomeoneElsesPicture_IsLeftAlone()
        {
            var theirs = new RenderTexture(64, 64, 16);
            _camera.targetTexture = theirs;
            _surface.OffScreen = true;
            _surface.SetCamera(_camera);
            yield return null;
            Assert.AreSame(theirs, _camera.targetTexture);
            Assert.IsFalse(_surface.IsOn);

            // Handed back: ours again. Taken again: theirs, and ours is not shown over nothing
            _camera.targetTexture = null;
            yield return null;
            Assert.IsTrue(_surface.IsOn);
            _camera.targetTexture = theirs;
            yield return null;
            Assert.AreSame(theirs, _camera.targetTexture);
            Assert.IsFalse(_surfaceObj.GetComponentInChildren<Canvas>(true).enabled);

            Object.DestroyImmediate(_surfaceObj);
            Assert.AreSame(theirs, _camera.targetTexture);
            _camera.targetTexture = null;
            theirs.Release();
            Object.DestroyImmediate(theirs);
        }

        [UnityTest]
        public IEnumerator TheGround_WearsThePattern_AndNothingElseDoesUnasked()
        {
            var player = new GameObject("Player");
            var holder = new GameObject("TerrainGenerator");
            holder.SetActive(false);
            var terrain = holder.AddComponent<TerrainGenerator>();
            var given = new Material(Shader.Find("Shredsquatch/Snow Ground"));
            typeof(TerrainGenerator).GetField("_snowGroundMaterial", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(terrain, given);
            holder.SetActive(true);
            terrain.SetPlayerReference(player.transform);
            terrain.GenerateInitialChunks();
            yield return null;

            Material snow = terrain.SnowMaterial, plain = terrain.PlainMaterial;
            Assert.AreEqual(given.shader, snow.shader);
            Assert.AreNotEqual(given.shader, plain.shader);
            Assert.AreSame(snow, terrain.SnowMaterial, "one for all");
            Assert.AreEqual(plain.GetColor("_BaseColor"), snow.GetColor("_BaseColor"));
            Assert.AreEqual(SnowTile.GrainSize, snow.GetTexture("_SnowGrain").width);
            Assert.AreEqual(SnowTile.WindSize, snow.GetTexture("_SnowWind").width);
            Assert.AreEqual(OldTracks.Width, snow.GetTexture("_SnowTracks").width);
            Assert.Greater(Shader.GetGlobalVector("_SnowPattern").x, 0f);
            Assert.Greater(Shader.GetGlobalVector("_SnowTracksPattern").x, 0f, "and the tracks of those who came before show");

            int ground = 0;
            Material shared = null;
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
            {
                Material worn = chunk.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.AreEqual(given.shader, worn.shader);
                if (shared == null) shared = worn;
                Assert.AreSame(shared, worn, "one material for all the ground");
                Assert.IsNotNull(worn.GetTexture("_BaseMap"), "with the tint's palette");
                ground++;
            }
            Assert.Greater(ground, 0);

            foreach (Renderer other in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                foreach (Material worn in other.sharedMaterials)
                {
                    if (worn == null || worn.shader != given.shader) continue;
                    Assert.IsTrue(worn == shared || worn == snow, other.name + " wears a copy of the snow of its own");
                }
            }

            Object.Destroy(holder);
            Object.Destroy(player);
            yield return null;
            Assert.IsTrue(given != null, "the scene's own material outlives the generator");
            Object.Destroy(given);
        }

        [UnityTest]
        public IEnumerator WithoutTheSnowsMaterial_TheSnowIsPlain()
        {
            var holder = new GameObject("TerrainGenerator");
            var terrain = holder.AddComponent<TerrainGenerator>();
            yield return null;
            Assert.IsNotNull(terrain.PlainMaterial);
            Assert.AreSame(terrain.PlainMaterial, terrain.SnowMaterial);
            Object.Destroy(holder);
            yield return null;
        }
    }
}
