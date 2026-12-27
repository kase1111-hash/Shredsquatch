using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Props;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow tunnels' share of building a chunk (SnowTunnelLayout, SnowTunnelArt). A tunnel is longer than a chunk, so every chunk makes
    /// the stretches of it whose middle is in it. Its own frame only lays the coins and puts up the board; frames that built
    /// no chunk make the rest a step at a time, and first what is ridden and run into. A chunk the rider is already at gets
    /// that at once: they may be riding on inside (CONTINUE). A fault switches the tunnels off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>How far off the tunnels are drawn (m), and on light settings: the arch is a mark to steer for.</summary>
        private const float SnowTunnelShowDistance = 420f, SnowTunnelShowDistanceLight = 300f;

        // With its middle nearer than this the rider is at it, or nearly (m)
        private const float SnowTunnelAtOnce = 190f;

        /// <summary>One step makes no more of a tunnel than this (m).</summary>
        private const double SnowTunnelStep = 48;

        private const string SnowTunnelsName = "SnowTunnels", SnowTunnelText = "SNOW TUNNEL", NextGullyText = "NEXT GULLY";

        private readonly List<SnowTunnel> _snowTunnels = new List<SnowTunnel>();
        private readonly List<SnowTunnelCoin> _snowTunnelCoins = new List<SnowTunnelCoin>();
        private readonly List<(double From, double To)> _snowTunnelPieces = new List<(double From, double To)>();
        private readonly List<SnowTunnelWork> _snowTunnelWork = new List<SnowTunnelWork>();
        private bool _snowTunnelsFailed;

        // One chunk's stretches of tunnel on their way: Solid of them stand, Drawn of them are in the model
        private sealed class SnowTunnelWork
        {
            public TerrainChunk Chunk;
            public Func<double, double, double> Snow;
            public readonly List<(SnowTunnel Tunnel, double From, double To)> Pieces = new List<(SnowTunnel Tunnel, double From, double To)>();
            public ArtModel Look;
            public int Solid, Drawn;
        }

        private void SnowTunnels_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_snowTunnelsFailed || chunk == null || !SnowTunnelLayout.On(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                _snowTunnels.Clear();

                // The line of coins and the board begin above the tunnel
                SnowTunnelLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half + 24, _snowTunnels);
                if (_snowTunnels.Count == 0) return;

                var work = new SnowTunnelWork { Chunk = chunk, Snow = RockFaces_Snow(chunk) };
                foreach (SnowTunnel tunnel in _snowTunnels)
                {
                    _snowTunnelPieces.Clear();
                    SnowTunnelLayout.Pieces(in tunnel, originX - half, originZ - half, originX + half, originZ + half, SnowTunnelStep, _snowTunnelPieces);
                    foreach ((double from, double to) in _snowTunnelPieces) work.Pieces.Add((tunnel, from, to));

                    SnowTunnels_LayCoins(chunk, in tunnel, work.Snow, originX, originZ, half);
                    SnowTunnels_PutBoard(chunk, in tunnel, originX, originZ, half);
                    SnowTunnels_PutDot(chunk, in tunnel, work.Snow, originX, originZ, half);
                }
                if (work.Pieces.Count == 0) return;
                _snowTunnelWork.Add(work);
                if (_player == null || HorizontalDistanceToChunk(coord) >= SnowTunnelAtOnce) return;
                while (work.Solid < work.Pieces.Count) SnowTunnels_Step(work);
            }
            catch (Exception ex)
            {
                SnowTunnels_Fail(ex);
            }
        }

        private void SnowTunnels_LayCoins(TerrainChunk chunk, in SnowTunnel tunnel, Func<double, double, double> snow, double originX, double originZ, double half)
        {
            if (_coinPrefab == null) return;
            _snowTunnelCoins.Clear();
            SnowTunnelLayout.Coins(in tunnel, originX - half, originZ - half, originX + half, originZ + half, _snowTunnelCoins);
            foreach (SnowTunnelCoin coin in _snowTunnelCoins)
            {
                var at = new Vector3((float)(coin.X - originX), (float)(snow(coin.X, coin.Z) + coin.Up), (float)(coin.Z - originZ));
                chunk.SpawnObject(_coinPrefab, at, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, at);
            }
        }

        private void SnowTunnels_PutBoard(TerrainChunk chunk, in SnowTunnel tunnel, double originX, double originZ, double half)
        {
            SnowTunnelLayout.Board(in tunnel, out double courseX, out double courseZ, out bool right);
            if (Math.Abs(courseX - originX) > half || courseZ < originZ - half || courseZ >= originZ + half) return;

            // Turned a little toward the way in. In the couloir it says where that leads
            string text = tunnel.Place != SnowTunnelPlace.Ridge ? SnowTunnelText : right ? NextGullyText + PropArt.ArrowRight : PropArt.ArrowLeft + NextGullyText;
            var plan = new PropPlan { Kind = PropKind.InfoSign, X = courseX, Z = courseZ, Yaw = right ? 12f : -12f, Variant = 3, Count = 1, Text = text };
            GameObject board = PropFactory.Build(plan, PlainMaterial);
            if (board == null) return;
            float x = (float)(courseX - originX), z = (float)(courseZ - originZ);
            chunk.AdoptObject(board, new Vector3(x, PropFactory.BaseHeight(plan, chunk, x, z), z), Quaternion.Euler(0f, plan.Yaw, 0f));
        }

        // On the wall, for whoever finds it (SnowTunnelDot)
        private void SnowTunnels_PutDot(TerrainChunk chunk, in SnowTunnel tunnel, Func<double, double, double> snow, double originX, double originZ, double half)
        {
            if (!SnowTunnelDot.TryGet(in tunnel, SnowTunnelArt.LampFirst, SnowTunnelArt.LampEvery, out SnowTunnelDot dot)) return;
            // Half open both ways: a tunnel can run down the border of two chunks
            double middle = tunnel.CentreX(dot.Z);
            if (dot.Z < originZ - half || dot.Z >= originZ + half || middle < originX - half || middle >= originX + half) return;

            Vec3 on = SnowTunnelArt.OnWall(in tunnel, dot.Z, dot.Side, SnowTunnelDot.Along, 0.02, originX, originZ, snow);
            var at = new Vector3(on.X, on.Y, on.Z);
            double x = tunnel.CentreX(dot.NameZ);
            var name = new Vector3((float)(x - originX), (float)snow(x, dot.NameZ), (float)(dot.NameZ - originZ));
            SnowTunnelDotSpot spot = SnowTunnelDotSpot.Build(name - at, () => _player, PlainMaterial);
            chunk.AdoptObject(spot.gameObject, at, Quaternion.identity);
        }

        // One step of the tunnels still on their way whose turn it is, on a frame that built no chunk
        private void SnowTunnels_Continue()
        {
            if (_snowTunnelsFailed || _snowTunnelWork.Count == 0) return;

            try
            {
                SnowTunnelWork work = null;
                float first = float.PositiveInfinity;
                foreach (SnowTunnelWork other in _snowTunnelWork)
                {
                    float turn = SnowTunnels_Turn(other);
                    if (turn >= first) continue;
                    first = turn;
                    work = other;
                }
                if (work == null) return;
                if (work.Chunk == null || SnowTunnels_Step(work)) _snowTunnelWork.Remove(work);
            }
            catch (Exception ex)
            {
                SnowTunnels_Fail(ex);
            }
        }

        // The lowest is next: a chunk the rider is at, for its walls must be seen; then the solids of all the others, for a tunnel is
        // ridden before it is admired; then their looks. The nearest first each time, and with no rider yet first come first served
        private float SnowTunnels_Turn(SnowTunnelWork work)
        {
            if (work.Chunk == null) return -1f;
            const float Later = 100000f;
            float away = _player != null ? HorizontalDistanceToChunk(work.Chunk.ChunkCoord) : SnowTunnelAtOnce;
            if (away < SnowTunnelAtOnce) return away;
            return work.Solid < work.Pieces.Count ? Later + away : 2f * Later + away;
        }

        // True when nothing is left to do for it
        private bool SnowTunnels_Step(SnowTunnelWork work)
        {
            TerrainChunk chunk = work.Chunk;
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            if (work.Solid < work.Pieces.Count)
            {
                (SnowTunnel tunnel, double from, double to) = work.Pieces[work.Solid++];
                SnowTunnelBodies.Build(in tunnel, from, to, chunk, originX, originZ, work.Snow);
                return false;
            }
            if (work.Drawn < work.Pieces.Count)
            {
                if (work.Look == null) work.Look = SnowTunnelArt.NewModel();
                (SnowTunnel tunnel, double from, double to) = work.Pieces[work.Drawn++];
                SnowTunnelArt.AppendLook(work.Look, in tunnel, from, to, originX, originZ, work.Snow, LightTreeLine);
                return false;
            }

            GroundDetail look = GroundDetail.Build(work.Look, SnowMaterial, PlainMaterial, chunk.gameObject.layer,
                LightTreeLine ? SnowTunnelShowDistanceLight : SnowTunnelShowDistance, !LightTreeLine);
            if (look != null)
            {
                look.gameObject.name = SnowTunnelsName;
                SnowTunnelBodies.Dress(look, PlainMaterial);
                chunk.AdoptObject(look.gameObject, Vector3.zero, Quaternion.identity);
            }
            return true;
        }

        // Drops what was still to do for a chunk that is going away (its finished tunnels are its own)
        private void SnowTunnels_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _snowTunnelWork.Count - 1; i >= 0; i--)
            {
                if (_snowTunnelWork[i].Chunk == chunk || _snowTunnelWork[i].Chunk == null) _snowTunnelWork.RemoveAt(i);
            }
        }

        private void SnowTunnels_Fail(Exception ex)
        {
            _snowTunnelsFailed = true;
            _snowTunnelWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Snow tunnels switched off: " + ex.Message);
        }
    }
}
