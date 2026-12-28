using System;
using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tracks;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The end of a run under the avalanche (BurialScene has its times): a rush of white, the rider waist-deep in a mound
    /// of snow and waving, and after a while two of the ski patrol, who ski down to them and dig. It goes on
    /// behind the results until the next run or the title. AvalancheDirector makes it, on an object of its own,
    /// for the runs that have a wall. Looks only: the run is over.
    /// </summary>
    public sealed class AvalancheBurial : MonoBehaviour
    {
        // With the lake's white and the crevasse's dark: over the HUD, under the menus (20)
        private const int WhiteSortingOrder = 15;

        // What the view looks at (FirstPersonCamera.BeginCatch): the rider and the snow round them, up the hill from
        // them, so that the lens stands below and sees the patrol come down behind. This tall and wide to each side (m)
        private const float LookUphill = 1.2f;
        public const float SeenTall = 1.95f, SeenWide = 2.0f;

        // A digger stands clear of a tree: this much room, this far round the rider at most (degrees), in steps
        private const float StandRoom = 0.45f;
        private static readonly float[] Rounds = { 0f, 24f, -24f, 48f, -48f };

        // ...and comes down where nothing is in the way, tried from further and further aside (m)
        private static readonly float[] Asides = { 0f, 5f, -5f, 10f };

        private const float GroundReach = 40f;
        private const float SprayEvery = 0.05f, DigVolume = 0.45f, DigVolumeLater = 0.2f;

        private static readonly Color White = new Color(0.96f, 0.98f, 1f, 1f);

        private struct Patroller
        {
            public RescueFigure Figure;
            public Transform Skis;
            public Vector3 From, Stand;     // on the snow, from the rider
            public float Side;              // -1 to the left looking down the hill, +1 to the right: where their snow goes too
            public bool OnFoot;
            public int Thrown;              // shovelfuls that have been thrown
            public float SprayDue;
        }

        private readonly NpcBodyCache _bodies = new NpcBodyCache();
        private readonly Patroller[] _patrol = new Patroller[BurialScene.Patrollers];
        private readonly Collider[] _near = new Collider[8];
        private TerrainGenerator _terrain;
        private Transform _rider;
        private Transform _root, _mound, _anchor;
        private Canvas _whiteCanvas;
        private Image _white;
        private int _made;
        private int _groundMask;
        private bool _on, _laid, _failed;
        private float _t;
        private int _said;

        /// <summary>It is going on.</summary>
        public bool IsOn => _on;

        /// <summary>What the view of it looks at; null while there is none.</summary>
        public Transform Focus => _on && !_failed ? _anchor : null;

        /// <summary>Seconds since the snow came down (for tests).</summary>
        public float Age => _t;

        /// <summary>For tests: the mound, and somebody of the patrol.</summary>
        public bool MoundShown => _mound != null && _mound.gameObject.activeInHierarchy;
        public bool PatrollerShown(int i) => _patrol[i].Figure != null && _patrol[i].Figure.IsVisible;
        public bool PatrollerDigs(int i) => PatrollerShown(i) && _patrol[i].OnFoot;

        private void Awake()
        {
            _groundMask = LayerMask.GetMask("Ground");
            if (_groundMask == 0) _groundMask = ~0;
            CourseOrigin.Shifted += HandleShifted;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            _bodies.Clear();
            if (_whiteCanvas != null) Destroy(_whiteCanvas.gameObject);
        }

        public void Attach(TerrainGenerator terrain, Transform rider)
        {
            _terrain = terrain;
            _rider = rider;
        }

        private void HandleShifted(Vector3 delta)
        {
            if (_root != null) _root.position += delta;
        }

        #region Making it

        /// <summary>One part of it a frame, long before it is needed. True once all is there.</summary>
        public bool Prepare()
        {
            const int parts = 7;
            if (_failed || _made >= parts) return true;
            try
            {
                Make(_made);
                _made++;
            }
            catch (Exception e)
            {
                Fail(e);
            }
            return false;
        }

        private void Make(int part)
        {
            Material template = Template();
            switch (part)
            {
                case 0:
                    _root = new GameObject("Avalanche Burial Scene").transform;
                    _root.SetParent(transform, false);
                    _anchor = new GameObject("Look Here").transform;
                    _anchor.SetParent(_root, false);
                    _mound = new GameObject("Mound").transform;
                    _mound.SetParent(_root, false);
                    ArtMeshFactory.AttachModel("Avalanche/Mound", BurialArt.Mound, _mound, template);
                    _mound.gameObject.SetActive(false);
                    break;
                case 1:
                    MakeWhite();
                    break;
                case 2:
                case 3:
                    ref Patroller p = ref _patrol[part - 2];
                    p.Side = part == 2 ? -1f : 1f;
                    p.Figure = new RescueFigure("Digging Patroller " + (part - 1), _root);
                    p.Figure.TakeShovel(template);
                    p.Skis = new GameObject("Skis").transform;
                    p.Skis.SetParent(_root, false);
                    ArtMeshFactory.AttachModel("Rescue/Skis", RescueArt.CrossedSkis, p.Skis, template);
                    p.Skis.gameObject.SetActive(false);
                    break;
                case 4:
                    _bodies.TryGet(NpcArchetype.PatrolSkier, template, out _, out _);
                    break;
                case 5:
                    _bodies.TryGetOnFoot(NpcArchetype.PatrolSkier, template, out _, out _);
                    break;
                case 6:
                    if (AudioManager.Instance != null) AudioManager.Instance.EnsureClip(SoundId.AvalancheRush);
                    break;
            }
        }

        // Any lit material the mountain already shows: copying it keeps its shader in a web build
        private Material Template()
        {
            ParkMaterials park = _terrain != null ? _terrain.ParkMaterials : null;
            return park == null ? null : park.Kicker != null ? park.Kicker : park.Marker;
        }

        private void MakeWhite()
        {
            Canvas canvas = UiFactory.CreateCanvas("Avalanche White", WhiteSortingOrder);

            // Never in the way of a click meant for the menus over it
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = false;

            var white = new GameObject("White", typeof(RectTransform)) { layer = canvas.gameObject.layer };
            white.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)white.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = white.AddComponent<Image>();
            image.raycastTarget = false;
            _whiteCanvas = canvas;
            _white = image;
            canvas.gameObject.SetActive(false);
        }

        private void Fail(Exception e)
        {
            _failed = true;
            if (_root != null) _root.gameObject.SetActive(false);
            if (_whiteCanvas != null) _whiteCanvas.gameObject.SetActive(false);
            Debug.LogWarning("[AvalancheBurial] A buried rider is not dug out for the rest of the session: " + e.Message);
        }

        #endregion

        /// <summary>The snow comes down on the rider. Before the run is ended, so that whoever shows the end finds it (Focus).</summary>
        public void Begin()
        {
            if (_rider == null) return;
            while (!Prepare()) { }      // caught before all of it was there: at once, then, under the white
            if (_failed) return;

            _on = true;
            _laid = false;
            _t = 0f;
            _said = 0;
            _root.gameObject.SetActive(true);
            _mound.gameObject.SetActive(false);
            for (int i = 0; i < _patrol.Length; i++)
            {
                _patrol[i].Figure.SetVisible(false);
                _patrol[i].Skis.gameObject.SetActive(false);
                _patrol[i].OnFoot = false;
                _patrol[i].Thrown = 0;
                _patrol[i].SprayDue = 0f;
            }
            PlaceUnder(_rider.position);

            var body = _rider.GetComponent<RiderAnimator>();
            if (body != null) body.Bury();
        }

        /// <summary>All of it gone: a new run, or the title.</summary>
        public void Clear()
        {
            _on = false;
            _laid = false;
            if (_root != null) _root.gameObject.SetActive(false);
            if (_whiteCanvas != null && _whiteCanvas.gameObject.activeSelf) _whiteCanvas.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_on || _failed || _rider == null) return;
            try
            {
                _t += Mathf.Min(Time.deltaTime, 0.1f);
                ShowWhite();

                if (!_laid)
                {
                    // Caught in the air: they still come down
                    PlaceUnder(_rider.position);
                    if (_t < BurialScene.Laid) return;
                    _laid = true;
                    _mound.gameObject.SetActive(true);
                    PlanTheWayDown();
                }
                else if (_t < BurialScene.WhiteHolds + 0.6f)
                {
                    PlaceUnder(_rider.position);
                }

                // Lower as they dig
                _mound.localScale = new Vector3(1f, BurialScene.Mound(_t), 1f);
                for (int i = 0; i < _patrol.Length; i++) Move(ref _patrol[i], i, Time.deltaTime);
                Talk();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void ShowWhite()
        {
            float white = BurialScene.White(_t);
            bool on = white > 0.003f;
            if (_whiteCanvas.gameObject.activeSelf != on) _whiteCanvas.gameObject.SetActive(on);
            if (on) _white.color = new Color(White.r, White.g, White.b, white);
        }

        // The mound lies along the slope, under wherever the rider comes to rest
        private void PlaceUnder(Vector3 rider)
        {
            Vector3 normal = Vector3.up;
            float y = rider.y;
            if (Physics.Raycast(rider + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, GroundReach, _groundMask, QueryTriggerInteraction.Ignore))
            {
                y = hit.point.y;
                if (hit.normal.y > 0.6f) normal = hit.normal;
            }
            _root.position = new Vector3(rider.x, y, rider.z);
            _mound.localRotation = Quaternion.FromToRotation(Vector3.up, normal);
            _anchor.position = OnTheSnow(rider.x, rider.z - LookUphill);
        }

        private Vector3 OnTheSnow(float x, float z)
        {
            var from = new Vector3(x, _root.position.y + 12f, z);
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, GroundReach, _groundMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return new Vector3(x, _terrain != null ? _terrain.GroundHeightAt(x, z) : _root.position.y, z);
        }

        // Over the mound where that lies
        private Vector3 OnTheMound(Vector3 at)
        {
            Vector3 middle = _root.position;
            float mound = BurialArt.MoundAt(at.x - middle.x, at.z - middle.z) * BurialScene.Mound(_t);
            return at + Vector3.up * Mathf.Max(0f, mound * 0.85f);
        }

        // Where each of them will stand, and the line they come down to it, clear of trees and rocks if there is any such
        private void PlanTheWayDown()
        {
            Vector3 middle = _root.position;
            for (int i = 0; i < _patrol.Length; i++)
            {
                ref Patroller p = ref _patrol[i];
                Vector3 stand = Vector3.zero;
                for (int k = 0; k < Rounds.Length; k++)
                {
                    stand = Quaternion.Euler(0f, Rounds[k] * p.Side, 0f) * new Vector3(p.Side * BurialScene.StandAside, 0f, -BurialScene.StandUp);
                    if (IsClear(middle + stand)) break;
                    if (k == Rounds.Length - 1) stand = new Vector3(p.Side * BurialScene.StandAside, 0f, -BurialScene.StandUp);
                }

                Vector3 from = Vector3.zero;
                for (int k = 0; k < Asides.Length; k++)
                {
                    from = new Vector3(p.Side * (BurialScene.RideAside + Asides[k]), 0f, -BurialScene.RideLong);
                    Vector3 a = OnTheSnow(middle.x + from.x, middle.z + from.z) + Vector3.up, b = OnTheSnow(middle.x + stand.x, middle.z + stand.z) + Vector3.up;
                    if (!Physics.Linecast(a, b, ~_groundMask, QueryTriggerInteraction.Ignore)) break;
                }
                p.Stand = stand;
                p.From = from;
            }
        }

        private bool IsClear(Vector3 at)
        {
            int count = Physics.OverlapSphereNonAlloc(OnTheSnow(at.x, at.z) + Vector3.up, StandRoom, _near, ~_groundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_near[i] != null && !_near[i].transform.IsChildOf(_rider)) return false;
            }
            return true;
        }

        private void Move(ref Patroller p, int i, float dt)
        {
            if (_t < BurialScene.SeenAt(i)) return;
            Vector3 middle = _root.position;
            if (!BurialScene.OnFoot(i, _t))
            {
                RideDown(ref p, i, middle, dt);
                return;
            }

            if (!p.OnFoot)
            {
                p.OnFoot = true;
                p.Figure.DressOnFoot(_bodies, NpcArchetype.PatrolSkier, Template());
                p.Skis.position = OnTheSnow(middle.x + p.Stand.x + p.Side * 0.95f, middle.z + p.Stand.z - 1.15f);
                p.Skis.rotation = Quaternion.Euler(0f, p.Side * 25f, 0f);
                p.Skis.gameObject.SetActive(true);
                Powder(p.Figure.Root.position + Vector3.up * 0.3f, Vector3.up, 5, 0.7f, 1.1f);
            }

            // On the mound beside the rider, and turned to them
            Vector3 at = OnTheMound(OnTheSnow(middle.x + p.Stand.x, middle.z + p.Stand.z));
            p.Figure.Root.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(-p.Stand.x, 0f, -p.Stand.z)));

            float shovelfuls = BurialScene.Shovelfuls(i, _t);
            p.Figure.Dig(shovelfuls, ThrowSide(p));
            p.Figure.Tick(0f, dt);
            ThrowSnow(ref p, shovelfuls);
        }

        // Their snow goes up the hill, away from the lens: to the right of one who stands to the left and looks across
        private static float ThrowSide(in Patroller p) => -p.Side;

        private void RideDown(ref Patroller p, int i, Vector3 middle, float dt)
        {
            if (!p.Figure.IsVisible)
            {
                p.Figure.Dress(_bodies, NpcArchetype.PatrolSkier, false, Template());
                p.Figure.SetVisible(true);
            }

            float brakes = BurialScene.Brakes(i, _t), u = BurialScene.RideAt(i, _t);
            Vector3 way = p.Stand - p.From, spot = p.From + way * u;
            Vector3 at = OnTheMound(OnTheSnow(middle.x + spot.x, middle.z + spot.z));

            // To a stop across the slope, leaning back up it
            Quaternion facing = Quaternion.LookRotation(new Vector3(way.x, 0f, way.z)) * Quaternion.Euler(0f, -p.Side * 70f * brakes, 0f);
            p.Figure.Root.SetPositionAndRotation(at, facing);
            bool still = _t >= BurialScene.StopsAt(i);
            p.Figure.Ride(p.Side * 0.34f * brakes, 0.35f + 0.25f * brakes, still ? 1f : 0f);
            p.Figure.Tick(0f, dt);

            p.SprayDue -= dt;
            if (brakes <= 0.1f || still || p.SprayDue > 0f) return;
            p.SprayDue = SprayEvery;
            Powder(at + Vector3.up * 0.1f, way.normalized * 5f + Vector3.up * 1.5f, 1, 0.55f, 1.2f);
        }

        private void ThrowSnow(ref Patroller p, float shovelfuls)
        {
            int thrown = Mathf.FloorToInt(shovelfuls + 1f - NpcPose.DigThrows);
            if (thrown <= p.Thrown) return;
            p.Thrown = thrown;

            Transform root = p.Figure.Root;
            Vector3 push = root.right * (ThrowSide(p) * 3.2f) + root.up * 1.6f;
            Powder(p.Figure.Blade, push, 3, 0.42f, 0.7f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAt(SoundId.SnowballHit, p.Figure.Blade, _t < BurialScene.Seconds ? DigVolume : DigVolumeLater, UnityEngine.Random.Range(0.72f, 0.86f));
        }

        private static void Powder(Vector3 at, Vector3 push, int count, float size, float spread)
        {
            if (SnowDust.Instance != null) SnowDust.Instance.Puff(at, push, count, size, spread);
        }

        private void Talk()
        {
            if (_said == 0 && _t >= BurialScene.FirstLineAt)
            {
                _said = 1;
                _patrol[0].Figure.Say(BurialScene.FirstLine, ShoutMood.Cheer);
            }
            else if (_said == 1 && _t >= BurialScene.SecondLineAt)
            {
                _said = 2;
                _patrol[1].Figure.Say(BurialScene.SecondLine, ShoutMood.Cheer);
            }
        }
    }
}
