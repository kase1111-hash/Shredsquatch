using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Progression;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Editor
{
    /// <summary>
    /// Takes the pictures of the MOUNTAIN GUIDE in the game itself (Shredsquatch > Take Guide Pictures), one for each
    /// word of GlossaryText, and puts them where the game loads them. Run it again after a change to a place it shows,
    /// for all of them or for the words named, and look at what it took: it cannot tell a good picture from a bad one.
    /// From the command line, without -quit (it ends by itself, with 0 when every picture was taken and none needs a look):
    ///   Unity -batchmode -projectPath . -executeMethod Shredsquatch.Editor.GlossaryShots.RunFromCommandLine [-only Serac,Talus]
    /// It needs a graphics device: no -nographics. Editor only, so nothing of it is in a build.
    /// </summary>
    [InitializeOnLoad]
    public static class GlossaryShots
    {
        private const string Folder = "Assets/Resources/" + GlossaryText.PictureFolder;
        private const string ActiveKey = "GlossaryShots.Active", OnlyKey = "GlossaryShots.Only", ExitKey = "GlossaryShots.Exit";
        private const int Quality = 80;
        private const int SettleFrames = 45, LongestWait = 900;      // of 1/30 s each

        // The falling rocks a picture of them has to have: at least so many, this far up the slope from the eye (m), and no longer growing (s)
        private const int LeastRocks = 3;
        private const float RocksNear = 6f, RocksFar = 60f, RocksGrown = 0.8f;

        // Rocks break loose some 80 to 100 m down the slope from the rider and roll away from them (RockfallSim): the rider waits this far up from where they are looked at (m)
        private const float RiderAboveRocks = 140f;

        /// <summary>
        /// One picture. The eye and the look are metres from the spot: right, up from the snow at the spot, downhill. So
        /// the slope is in the look's height.
        /// </summary>
        private sealed class Shot
        {
            public readonly MountainTerm Term;
            public readonly double Z;               // course metres
            public readonly float X;
            public readonly Vector3 Eye, Look;
            public readonly float Fov;
            public readonly float Hour;             // the light, as km of a run (DayCycle): 0.5 dawn, 4 midday, 7 dusk
            public readonly Func<Shot, bool> When;  // waited for once the place stands, or null

            public Shot(MountainTerm term, double z, float x, Vector3 eye, Vector3 look, float fov, float hour, Func<Shot, bool> when = null)
            {
                Term = term;
                Z = z;
                X = x;
                Eye = eye;
                Look = look;
                Fov = fov;
                Hour = hour;
                When = when;
            }
        }

        // Each word's own thing, big in the middle of the picture, all on the first lap. GlossarySpotsTests reads these lines
        private static readonly Shot[] Shots =
        {
            new Shot(MountainTerm.Arete, 3224, -30f, new Vector3(0f, 86f, 0f), new Vector3(34f, 54f, 62f), 45f, 4f),
            new Shot(MountainTerm.Bergschrund, 10264, 42f, new Vector3(-12f, 3.5f, 9f), new Vector3(6f, -0.5f, -1f), 60f, 4f),
            new Shot(MountainTerm.Chimney, 2016, 322.8f, new Vector3(0f, 2f, 0f), new Vector3(11f, 5.4f, 10.4f), 60f, 4f),
            new Shot(MountainTerm.Col, 3311, -146f, new Vector3(0f, 14f, 0f), new Vector3(150f, 47f, 3f), 40f, 4f),
            new Shot(MountainTerm.Cornice, 17660, -36f, new Vector3(0f, 2f, 0f), new Vector3(-7f, 25f, -40f), 50f, 4f),
            new Shot(MountainTerm.Couloir, 17480, -38f, new Vector3(0f, 3f, 0f), new Vector3(28f, -46f, 120f), 60f, 4f),
            new Shot(MountainTerm.Crevasse, 10545, 50f, new Vector3(0f, 4f, 0f), new Vector3(0f, -7f, 15f), 60f, 4f),
            new Shot(MountainTerm.Dihedral, 2034, 322f, new Vector3(0f, 2f, 0f), new Vector3(12f, 4f, 11f), 60f, 4f),
            new Shot(MountainTerm.Hoarfrost, 16054, -139.5f, new Vector3(0.6f, 1.3f, -3.2f), new Vector3(-0.1f, 0.9f, 0.4f), 40f, 4f),
            new Shot(MountainTerm.Massif, 3136, -166f, new Vector3(0f, 12f, 0f), new Vector3(170f, 3f, 160f), 42f, 4f),
            new Shot(MountainTerm.Moat, 2071, 327f, new Vector3(0f, 2.2f, 0f), new Vector3(6f, -3.4f, 11f), 55f, 4f),
            new Shot(MountainTerm.Moraine, 11538.8, -140f, new Vector3(-9f, 3.4f, -6f), new Vector3(3f, 0f, 1f), 50f, 4f),
            new Shot(MountainTerm.ObjectiveHazard, 17660, -36f, new Vector3(0f, 2f, 0f), new Vector3(20f, 20f, -40f), 60f, 4f, RocksInView),
            new Shot(MountainTerm.OffWidth, 2055, 323f, new Vector3(0f, 2f, 0f), new Vector3(11f, 1.6f, 8.5f), 55f, 4f),
            new Shot(MountainTerm.Scree, 17598, 14.9f, new Vector3(-11f, 6.6f, -7f), new Vector3(-2f, 0.6f, 1f), 50f, 4f),
            new Shot(MountainTerm.Serac, 10712, -51f, new Vector3(0f, 2.5f, 0f), new Vector3(0f, 2f, 20f), 60f, 4f),
            new Shot(MountainTerm.Spur, 3321, -116f, new Vector3(0f, 20f, 0f), new Vector3(100f, 40f, -25f), 50f, 4f),
            new Shot(MountainTerm.Talus, 13029, 34.2f, new Vector3(-12f, 6.2f, -11f), new Vector3(3f, -0.6f, 5f), 55f, 4f),
            new Shot(MountainTerm.Verglas, 1482, -74.6f, new Vector3(0f, 6f, 0f), new Vector3(0f, -2f, 16f), 55f, 4f),
            new Shot(MountainTerm.WindSlab, 3468, 46f, new Vector3(0f, 6f, 0f), new Vector3(-6f, 14f, -47f), 50f, 4f)
        };

        private static IEnumerator<int> s_script;
        private static int s_wait, s_missed;
        private static double s_until;
        private static bool s_hold;
        private static Vector3 s_holdAt;
        private static int s_sees;

        static GlossaryShots()
        {
            // Play Mode reloads the scripts, and with them this class
            if (!SessionState.GetBool(ActiveKey, false)) return;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += HandlePlayMode;
        }

        [MenuItem("Shredsquatch/Take Guide Pictures")]
        private static void RunFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Begin(string.Empty, false);
        }

        /// <summary>Entry point for -executeMethod.</summary>
        public static void RunFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-only");
            Begin(at >= 0 && at + 1 < args.Length ? args[at + 1] : string.Empty, true);
        }

        private static void Begin(string only, bool exit)
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(OnlyKey, only);
            SessionState.SetBool(ExitKey, exit);
            s_missed = 0;
            s_script = null;
            s_hold = false;
            s_wait = 0;
            s_until = 0;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= HandlePlayMode;
            EditorApplication.playModeStateChanged += HandlePlayMode;
            EditorApplication.update += Tick;       // for an Editor that does not reload the scripts on the way into Play Mode
            EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (s_until <= 0) s_until = EditorApplication.timeSinceStartup + 60 * 60;
            if (EditorApplication.timeSinceStartup > s_until)
            {
                Debug.LogError("[GlossaryShots] the pictures took over an hour");
                Finish(1);
                return;
            }
            if (!EditorApplication.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            if (s_script == null) s_script = Script();
            if (s_hold) Hold();
            Blind();
            if (Time.frameCount < s_wait) return;
            try
            {
                if (s_script.MoveNext()) s_wait = Time.frameCount + Mathf.Max(1, s_script.Current);
                else Finish(s_missed == 0 ? 0 : 1);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Finish(1);
            }
        }

        // Stopped by hand before the last picture: the next time Play is pressed the game is the developer's again
        private static void HandlePlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode) End();
        }

        private static void End()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= HandlePlayMode;
            SessionState.SetBool(ActiveKey, false);
            s_hold = false;
            s_script = null;
            Time.captureFramerate = 0;
        }

        private static void Finish(int code)
        {
            End();
            AssetDatabase.Refresh();        // the new files get their .meta files
            if (SessionState.GetBool(ExitKey, false))
            {
                EditorApplication.Exit(code);
                return;
            }
            EditorApplication.ExitPlaymode();
        }

        // Yields the frames to wait
        private static IEnumerator<int> Script()
        {
            Time.captureFramerate = 30;
            // Nothing of this is the developer's own: no run to ride on is kept, and nothing is achieved
            KeptRunStore.Enabled = false;
            while (GameManager.Instance == null || Camera.main == null || CourseOriginShifter.Instance == null) yield return 1;
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "Medium"), true);
            yield return 30;
            if (AchievementManager.Instance != null) UnityEngine.Object.Destroy(AchievementManager.Instance);

            GameManager game = GameManager.Instance;
            game.StartRun(GameMode.Standard, Difficulty.Hard);      // Hard has the most rocks in the couloir
            yield return 5;

            Camera main = Camera.main;
            var eye = new GameObject("Glossary Shots").AddComponent<Camera>();
            eye.enabled = false;
            var terrain = UnityEngine.Object.FindFirstObjectByType<TerrainGenerator>();
            var sky = UnityEngine.Object.FindFirstObjectByType<EnvironmentController>();
            string[] only = SessionState.GetString(OnlyKey, string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            Directory.CreateDirectory(Folder);
            foreach (Shot shot in Shots)
            {
                if (only.Length > 0 && !only.Contains(shot.Term.ToString())) continue;
                Quiet();
                s_hold = false;
                double riderZ = shot.When == null ? shot.Z : shot.Z - RiderAboveRocks;
                float riderX = shot.When == null ? shot.X : (float)CourseMap.AlongGully(terrain.Seed, shot.X, shot.Z, riderZ);
                CourseOriginShifter.Instance.MoveCourseTo(riderZ, riderX);
                yield return 2;

                float z = CourseOrigin.WorldZ(riderZ);
                s_holdAt = new Vector3(riderX, terrain.GroundHeightAt(riderX, z) + 0.3f, z);
                s_hold = true;
                Hold();
                sky.DayKm = shot.Hour;

                // Until no more of the mountain is being put up
                int still = 0, last = -1;
                for (int i = 0; i < LongestWait && still < SettleFrames; i++)
                {
                    int now = Standing();
                    still = now == last ? still + 1 : 0;
                    last = now;
                    yield return 1;
                }
                Quiet();
                sky.SnapSky();
                yield return 2;
                bool ready = shot.When == null || shot.When(shot);
                for (int i = 0; !ready && i < 2 * LongestWait; i++)
                {
                    yield return 1;
                    ready = shot.When(shot);
                }
                if (!ready) Missed(shot.Term, "what it waits for never came");

                if (game.CurrentState != GameState.Playing) throw new InvalidOperationException("the run ended at " + shot.Term);
                eye.CopyFrom(main);
                eye.cullingMask = s_sees;
                eye.enabled = false;
                eye.fieldOfView = shot.Fov;
                eye.transform.position = At(terrain, shot, shot.Eye);
                eye.transform.LookAt(At(terrain, shot, shot.Look));
                if (Physics.CheckSphere(eye.transform.position, 0.3f, LayerMask.GetMask("Ground", "Obstacles"), QueryTriggerInteraction.Ignore)) Missed(shot.Term, "the eye touches something");
                Write(shot.Term, Render(eye));
            }
        }

        // How many things stand on the mountain. Its chunks are not the generator's children
        private static int Standing()
        {
            int all = 0;
            foreach (TerrainChunk chunk in UnityEngine.Object.FindObjectsByType<TerrainChunk>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (chunk.gameObject.activeInHierarchy) all += 1 + chunk.GetComponentsInChildren<Transform>(true).Length;
            }
            return all;
        }

        /// <summary>Falling rocks in front of the eye, for a picture that looks up a gully of the couloir.</summary>
        private static bool RocksInView(Shot shot)
        {
            CouloirRockfall rockfall = UnityEngine.Object.FindFirstObjectByType<CouloirRockfall>();
            if (rockfall == null || rockfall.Sim == null) return false;
            int rocks = 0;
            foreach (RockfallBoulder rock in rockfall.Sim.Boulders)
            {
                double up = shot.Z - CourseOrigin.CourseZ(rock.Z);
                if (rock.Age >= RocksGrown && up >= RocksNear && up <= RocksFar) rocks++;
            }
            return rocks >= LeastRocks;
        }

        // A picture that has to be looked at and taken again
        private static void Missed(MountainTerm term, string why)
        {
            s_missed++;
            Debug.LogWarning($"[GlossaryShots] {term}: {why}");
        }

        private static PlayerController Rider() => UnityEngine.Object.FindFirstObjectByType<PlayerController>();

        private static void Hold()
        {
            PlayerController rider = Rider();
            if (rider != null) rider.TeleportTo(s_holdAt, Quaternion.identity);
        }

        // The game's own camera draws nothing while nobody looks: without a graphics card each frame would take seconds
        private static void Blind()
        {
            Camera main = Camera.main;
            if (main == null || main.cullingMask == 0) return;
            s_sees = main.cullingMask;
            main.cullingMask = 0;
        }

        // No animal walks into the picture, nobody comes for the rider, and the rider is not in it
        private static void Quiet()
        {
            if (WildlifeDirector.Instance != null)
            {
                WildlifeDirector.Instance.Spawning = false;
                WildlifeDirector.Instance.ClearAll();
            }
            // The eye is where the rider stands
            PlayerController rider = Rider();
            if (rider != null)
            {
                foreach (Renderer part in rider.GetComponentsInChildren<Renderer>(true)) part.enabled = false;
            }
            foreach (SasquatchAI beast in UnityEngine.Object.FindObjectsByType<SasquatchAI>(FindObjectsSortMode.None)) beast.gameObject.SetActive(false);
        }

        private static Vector3 At(TerrainGenerator terrain, Shot shot, Vector3 from)
        {
            float snow = terrain.GroundHeightAt(shot.X, CourseOrigin.WorldZ(shot.Z));
            return new Vector3(shot.X + from.x, snow + from.y, CourseOrigin.WorldZ(shot.Z + from.z));
        }

        /// <summary>Drawn twice as wide and as high with smooth edges, and halved.</summary>
        private static byte[] Render(Camera eye)
        {
            const int Width = GlossaryText.PictureWidth, Height = GlossaryText.PictureHeight;
            var big = new RenderTexture(2 * Width, 2 * Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var small = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture before = RenderTexture.active;
            try
            {
                eye.targetTexture = big;
                eye.Render();
                Graphics.Blit(big, small);
                RenderTexture.active = small;
                picture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
                picture.Apply();
                return picture.EncodeToJPG(Quality);
            }
            finally
            {
                RenderTexture.active = before;
                eye.targetTexture = null;
                big.Release();
                small.Release();
                UnityEngine.Object.DestroyImmediate(big);
                UnityEngine.Object.DestroyImmediate(small);
                UnityEngine.Object.DestroyImmediate(picture);
            }
        }

        private static void Write(MountainTerm term, byte[] file)
        {
            File.WriteAllBytes(Path.Combine(Folder, term + GlossaryText.PictureEnding), file);
            Debug.Log($"[GlossaryShots] {term}: {file.Length / 1000} KB");
            if (file.Length > GlossaryText.MaxPictureBytes) Missed(term, "its file is too big");
        }
    }
}
