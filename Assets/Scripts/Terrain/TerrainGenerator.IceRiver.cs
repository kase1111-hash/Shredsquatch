using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The ice river's share of building a chunk (CourseSection.IceRiver, IceRiverLayout, IceRiverArt): the ice that is ridden on, the
    /// vault and the frozen walls of the tunnel under it, the logs to grind, the tunnel's zones, and then what is only looked at. TerrainGenerator.Sections.cs
    /// calls these three and says when; the icicles and the clear ice in the tunnel, and the snow gauntlet on top, are others'.
    ///
    /// The chunk's own frame lays the coins and notes the work. It waits for frames that built no chunk, one piece a
    /// frame, the nearest chunk first, and what there is to ride on before anything else. A chunk the rider is
    /// already at gets that at once: they may be standing on the ice.
    ///
    /// A river lies within 64 m of its lane's middle, which is the middle of every second column of chunks: one chunk always has all of its width.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>A chunk's river waits until the chunk's middle is this near the rider, and is drawn from this far off its edge (m); then both on the light tree line.</summary>
        private const float RiverNear = 420f, RiverShow = 420f, RiverLightNear = 380f, RiverLightShow = 300f;

        // ...and its flags, drifts and logs from this far off (m)
        private const float RiverSmallShow = 260f, RiverLightSmallShow = 190f;

        // With its middle nearer than this the rider is on it, or nearly (m)
        private const float RiverAtOnce = 190f;

        // The tunnel's zones: each so long, overlapping by so much, from so far under the bed (m), and as wide as the bed between its walls
        private const double RiverZoneLong = 16;
        private const float RiverZoneOver = 0.5f, RiverZoneUnder = 1f, RiverZoneHalf = 31f;

        // The body of a log: half its width, and how far its top lies under the line that is ground (m)
        private const float RiverLogHalf = 0.34f, RiverLogUnder = 0.08f;

        /// <summary>What the HUD calls a log of the river.</summary>
        public const string RiverLogName = "River Log";

        private enum RiverStep { Paint, Sheet, Top, Vault, Foots, Rims, Logs, Walls, Bends, Falls, Dressing, Dress, Light, Done }

        // The last step of what is ridden on and met
        private const RiverStep RiverLastSolid = RiverStep.Falls;

        /// <summary>One chunk's river on its way.</summary>
        private sealed class RiverWork
        {
            public TerrainChunk Chunk;
            public RiverStretch Stretch;
            public RiverStep Step;
            public RiverIce Ice;
            public IceRiverPiece Piece;
            public ArtModel Dressing;
        }

        private readonly List<RiverWork> _riverWork = new List<RiverWork>();
        private readonly List<RiverCoin> _riverCoins = new List<RiverCoin>();
        private Material _riverIceMaterial, _ownRiverIce;
        private IceRiverRide _riverRide;

        // The clear ice of the top, in the snow's own shader as the glacier's
        private Material RiverIceMaterial
        {
            get
            {
                if (_riverIceMaterial == null) _riverIceMaterial = MakeIce("RiverIce", IceRiverArt.TopColor, IceRiverArt.TopGlow, IceRiverArt.TopSmoothness, out _ownRiverIce);
                return _riverIceMaterial;
            }
        }

        // SnowRelease calls it: the snow's copies go, and this is one
        private void IceRiver_Release()
        {
            TintDestroy(_ownRiverIce);
            _ownRiverIce = null;
            _riverIceMaterial = null;
        }

        partial void IceRiver_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || !IceRiverLayout.On(_features)) return;
            double half = _chunkSize * 0.5, minX = coord.x * (double)_chunkSize - half, minZ = coord.y * (double)_chunkSize - half;
            double maxX = minX + _chunkSize, maxZ = minZ + _chunkSize;
            if (!IceRiverLayout.Reaches(minZ, maxZ)) return;

            if (AudioManager.Instance != null) AudioManager.Instance.PrepareIceRiverClips();
            IceRiver_LayCoins(chunk, coord, minX, minZ, maxX, maxZ);

            int lane = IceRiverLayout.LaneOf(coord.x * (double)_chunkSize);
            if (Math.Abs(lane * IceRiverLayout.LanePitch - coord.x * (double)_chunkSize) > 1) return;

            // A chunk that is as long as this never has two rivers in it, but the end of one cycle and the head of the next may both come near
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                var stretch = new RiverStretch(_seed, cycle, lane, minZ, maxZ, LightTreeLine, SettledHeight);
                if (stretch.To <= stretch.From) continue;
                var work = new RiverWork { Chunk = chunk, Stretch = stretch };
                _riverWork.Add(work);
                if (_player != null && HorizontalDistanceToChunk(coord) < RiverAtOnce) IceRiver_Solids(work);
            }
        }

        private void IceRiver_LayCoins(TerrainChunk chunk, Vector2Int coord, double minX, double minZ, double maxX, double maxZ)
        {
            if (_coinPrefab == null) return;
            _riverCoins.Clear();
            IceRiverLayout.CoinsAbove(_seed, minX, minZ, maxX, maxZ, _riverCoins);
            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize;
            for (int i = 0; i < _riverCoins.Count; i++)
            {
                RiverCoin coin = _riverCoins[i];
                var at = new Vector3((float)(coin.X - originX), (float)(coin.Over + SettledHeight - CourseMap.Drop(coin.Z)) + Constants.Powerup.CoinLift, (float)(coin.Z - originZ));
                chunk.SpawnObject(_coinPrefab, at, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, at);
            }
        }

        partial void IceRiver_Continue()
        {
            IceRiver_Watch();

            RiverWork next = null;
            float nearest = LightTreeLine ? RiverLightNear : RiverNear;
            for (int i = _riverWork.Count - 1; i >= 0; i--)
            {
                RiverWork work = _riverWork[i];
                if (work.Chunk == null || work.Step == RiverStep.Done)
                {
                    _riverWork.RemoveAt(i);
                    continue;
                }
                // With no rider yet, first come first served
                float away = _player != null ? HorizontalDistanceToChunk(work.Chunk.ChunkCoord) : 0f;
                if (away > nearest) continue;
                nearest = away;
                next = work;
            }
            if (next == null) return;
            if (_player != null && nearest < RiverAtOnce && next.Step <= RiverLastSolid) IceRiver_Solids(next);
            else IceRiver_Step(next);
        }

        private void IceRiver_Solids(RiverWork work)
        {
            while (work.Step <= RiverLastSolid) IceRiver_Step(work);
        }

        // One piece of a chunk's river
        private void IceRiver_Step(RiverWork work)
        {
            RiverStretch s = work.Stretch;
            RiverStep step = work.Step;
            if (step == RiverStep.Paint)
            {
                if (!IceRiverLook.Paint()) work.Step++;
                return;
            }

            // On before it is done: what fails once is not tried for ever
            work.Step++;
            RiverIce ice = work.Ice;
            switch (step)
            {
                case RiverStep.Sheet:
                    work.Ice = IceRiverArt.NewIce();
                    IceRiverArt.Build(in s, work.Ice, 0);
                    var root = new GameObject(IceRiverPiece.Name) { layer = work.Chunk.gameObject.layer };
                    work.Piece = root.AddComponent<IceRiverPiece>();
                    work.Piece.Init(s.Light ? RiverLightShow : RiverShow, _chunkSize * 0.5f);
                    work.Chunk.AdoptObject(root, new Vector3(0f, (float)s.Base, 0f), Quaternion.identity);
                    break;
                case RiverStep.Top:
                    // The one part whose shadow is seen: it is the dark in the tunnel
                    work.Piece.Add(IceRiverPiece.TopName, ice.Ice, RiverIceMaterial, IceRiverPiece.Touch.Top, true, true);
                    work.Piece.Add(IceRiverPiece.PackedName, ice.Packed, SnowMaterial, IceRiverPiece.Touch.Top, false, true);
                    break;
                case RiverStep.Vault:
                    work.Piece.Add(IceRiverPiece.VaultName, ice.Under, IceRiverLook.Ice(false, PlainMaterial), IceRiverPiece.Touch.Soft, false, false);
                    IceRiver_AddZones(work);
                    break;
                case RiverStep.Foots:
                    IceRiverArt.Build(in s, ice, 1);
                    break;
                case RiverStep.Rims:
                    work.Piece.Add(IceRiverPiece.RimsName, ice.Rims, ArtMeshFactory.GetMaterial(ice.Rims, PlainMaterial), IceRiverPiece.Touch.Soft, false, false);
                    work.Piece.Add(IceRiverPiece.WedgesName, ice.Wedges, SnowMaterial, IceRiverPiece.Touch.Ridden, false, false);
                    break;
                case RiverStep.Logs:
                    IceRiver_AddLogs(work);
                    break;
                case RiverStep.Walls:
                    IceRiverArt.Build(in s, ice, 2);
                    break;
                case RiverStep.Bends:
                    work.Piece.Add(IceRiverPiece.BendsName, ice.Bends, IceRiverLook.Ice(true, PlainMaterial), IceRiverPiece.Touch.Ridden, false, false);
                    break;
                case RiverStep.Falls:
                    work.Piece.Add(IceRiverPiece.FallsName, ice.Falls, IceRiverLook.Ice(true, PlainMaterial), IceRiverPiece.Touch.Soft, false, false);
                    work.Ice = null;
                    break;
                case RiverStep.Dressing:
                    work.Dressing = IceRiverArt.Dressing(in s);
                    break;
                case RiverStep.Dress:
                    GroundDetail detail = GroundDetail.Build(work.Dressing, SnowMaterial, PlainMaterial, work.Chunk.gameObject.layer, s.Light ? RiverLightSmallShow : RiverSmallShow, false);
                    work.Dressing = null;
                    if (detail == null) break;
                    detail.gameObject.name = "IceRiverDressing";
                    work.Chunk.AdoptObject(detail.gameObject, new Vector3(0f, (float)s.Base, 0f), Quaternion.identity);
                    break;
                case RiverStep.Light:
                    IceRiver_AddLight(work);
                    break;
                case RiverStep.Paint:
                case RiverStep.Done:
                default:
                    break;
            }
        }

        private static void IceRiver_AddLight(RiverWork work)
        {
            Material material = IceRiverLook.Light;
            if (material == null) return;
            RiverStretch s = work.Stretch;
            var soft = new SoftMesh(IceRiverArt.GlowPoints, IceRiverArt.GlowCorners);
            IceRiverArt.Glow(in s, soft, SkyModel.Evaluate((float)(s.Middle / 1000.0), true).Night);
            work.Piece.AddLight(soft, material);
        }

        // The tunnel, box by box: the camera, the light, the snowfall and everybody who follows a rider ask them
        private static void IceRiver_AddZones(RiverWork work)
        {
            RiverStretch s = work.Stretch;
            double last = Math.Min(s.To, IceRiverLayout.SheetTo - IceRiverLayout.BreakCells * IceRiverLayout.Cell);
            GameObject tunnel = null;
            for (double v = Math.Max(s.From, IceRiverLayout.SheetFrom); v < last; v += RiverZoneLong)
            {
                double next = Math.Min(last, v + RiverZoneLong), middle = (v + next) * 0.5;
                if (tunnel == null)
                {
                    tunnel = new GameObject(IceRiverPiece.TunnelName) { layer = work.Chunk.gameObject.layer };
                    tunnel.transform.SetParent(work.Piece.transform, false);
                }

                // The bed goes on falling at the head and has begun to rise at the foot: from the deepest place in this piece
                double deep = Math.Max(IceRiverLayout.DepthAt(middle), Math.Max(IceRiverLayout.DepthAt(v), IceRiverLayout.DepthAt(next)));
                Vec3 roof = s.At(s.Mid(middle), -IceRiverArt.VaultLow, middle), floor = s.At(s.Mid(middle), -deep - RiverZoneUnder, middle);
                IndoorZone zone = tunnel.AddComponent<IndoorZone>();
                zone.Kind = IndoorKind.HighRoof;
                zone.Passage = true;
                zone.Under = UnderKind.IceTunnel;
                zone.CeilingY = roof.Y;
                zone.CeilingGrade = (float)CourseMap.Grade(IceRiverLayout.Start(s.Cycle) + middle);
                zone.Center = new Vector3(roof.X, (roof.Y + floor.Y) * 0.5f, roof.Z);
                zone.Size = new Vector3(2f * RiverZoneHalf, roof.Y - floor.Y, (float)(next - v) + RiverZoneOver);
                zone.Shade = IceRiverLayout.ShadeAt(s.Seed, s.Cycle, s.Lane, middle);
            }
        }

        // The logs: each a line to grind with a body under it that nobody is hurt on
        private void IceRiver_AddLogs(RiverWork work)
        {
            RiverStretch s = work.Stretch;
            for (int i = 0; i < IceRiverLayout.Logs(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverLog log = IceRiverLayout.Log(s.Seed, s.Cycle, s.Lane, i);
                if (log.FootV < s.From || log.FootV >= s.To) continue;
                float body = log.FootV + IceRiverArt.WedgePast, end = log.TipV - IceRiverLayout.LogPast - 0.5f;
                IceRiver_AddLog(work, log.X, log.FootV, log.FootHeight, log.TipV, log.TipHeight, body, log.HeightAt(body), end, log.HeightAt(end));
            }
            for (int i = 0; i < IceRiverLayout.Slides(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverSlide log = IceRiverLayout.Slide(s.Seed, s.Cycle, s.Lane, i);
                if (log.TopV < s.From || log.TopV >= s.To) continue;
                float body = log.TopV + IceRiverLayout.SlideBefore + 0.5f, end = log.FootV - 1f;
                IceRiver_AddLog(work, log.X, log.TopV, log.TopHeight, log.FootV, log.FootHeight, body, log.HeightAt(body), end, log.HeightAt(end));
            }
        }

        private void IceRiver_AddLog(RiverWork work, float courseX, float v, float height, float toV, float toHeight, float bodyV, float bodyHeight, float bodyToV, float bodyToHeight)
        {
            RiverStretch s = work.Stretch;
            float x = (float)(courseX - s.Lane * IceRiverLayout.LanePitch);
            Vector3 In(float at, float over)
            {
                Vec3 p = s.At(x, over, at);
                return new Vector3(p.X, p.Y + (float)s.Base, p.Z);
            }

            Vector3 from = In(v, height), to = In(toV, toHeight);
            float length = Vector3.Distance(from, to);
            GrindLineBuilder.Build(work.Chunk.transform, new GrindLineSpec
            {
                Kind = RailType.FallenPine,
                Points = new[] { from, to },
                Name = "RiverLogLine",
                DisplayName = RiverLogName,
                LineGroup = RailLineLooks.GroupOf(courseX, IceRiverLayout.Start(s.Cycle) + v),
                GroupLength = length,
                PointsCap = RailLineLooks.CapFor(length)
            });

            Vector3 a = In(bodyV, bodyHeight), b = In(bodyToV, bodyToHeight), along = b - a;
            Quaternion lies = Quaternion.LookRotation(along.normalized, Vector3.up);
            const float thick = 2f * IceRiverLayout.LogRadius - RiverLogUnder;
            var body = new GameObject("RiverLogBody") { layer = ParkFeatureBuilder.GroundLayer };
            RoofDeck.Mark(body, 0f);
            body.AddComponent<SoftWall>();
            body.AddComponent<BoxCollider>().size = new Vector3(2f * RiverLogHalf, thick, along.magnitude);
            work.Chunk.AdoptObject(body, (a + b) * 0.5f - lies * Vector3.up * (RiverLogUnder + thick * 0.5f), lies);
        }

        // Whoever rides the tunnel from end to end has done something (RideFeat.UnderTheIce)
        private void IceRiver_Watch()
        {
            if (_player == null || GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing) return;
            Vector3 at = _player.position;
            double z = CourseOrigin.CourseZ(at.z);
            RiverLevel level = RiverLevel.None;
            if (!IceRiverLayout.TryGetPlace(z, out _, out double v)) v = -1e6;
            else if (TryGetGroundHeight(at.x, at.z, out float ground)) level = IceRiverLayout.LevelAt(_seed, _features, at.x, at.y, z, ground);
            if (_riverRide.Step(v, level)) RideFeats.Raise(RideFeat.UnderTheIce);
        }

        partial void IceRiver_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _riverWork.Count - 1; i >= 0; i--)
            {
                if (_riverWork[i].Chunk == chunk || _riverWork[i].Chunk == null) _riverWork.RemoveAt(i);
            }
        }
    }
}
