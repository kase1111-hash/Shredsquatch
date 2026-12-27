using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The crags' share of building a chunk (CragLayout, CragArt). A chunk's own frame only asks which
    /// crags have their uphill point in it, and lays the coins that lead through and over them; frames that
    /// built no chunk then make them, a crag in two steps: its shape, the deck to ride on and the solid to
    /// ride into, then its look. A crag may run on over the
    /// next chunk down the slope: its heights come from the same snow whether that chunk is there yet or not,
    /// and it goes when the chunk it starts in does. A fault switches the crags off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Metres: crags are the mountain's landmarks and are drawn as far off as chunks are loaded, less far on light settings.</summary>
        private const float CragShowDistance = 560f, CragShowDistanceLight = 400f;

        private const string CragName = "Crag";

        /// <summary>Metres back from a slab's lip that count as its takeoff, the length of its lime band, and how far over the lip the band's straight line ends.</summary>
        private const float SlabTakeoffLength = 9f, SlabBandLength = 2.2f, SlabBandLift = 0.05f;

        private readonly List<Crag> _crags = new List<Crag>();
        private readonly List<TerrainFeatures.TrailCoin> _cragCoins = new List<TerrainFeatures.TrailCoin>();
        private readonly List<CragWork> _cragWork = new List<CragWork>();
        private bool _cragsFailed;

        // One for every world there ever is: a new one each would never be let go
        private static Material _cragIce;

        // One crag on its way and the chunk it belongs to
        private sealed class CragWork
        {
            public TerrainChunk Chunk;
            public Crag Crag;
            public RockFaceArt.Built Built;
            public RockFaceBuilder Face;
        }

        // The crags whose point is in this chunk, queued for the frames to come
        private void Crags_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_cragsFailed || chunk == null || !CragLayout.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                _crags.Clear();
                CragLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _crags);
                for (int i = 0; i < _crags.Count; i++) _cragWork.Add(new CragWork { Chunk = chunk, Crag = _crags[i] });

                // The coins that lead through the arches and over the ledges: each chunk lays its own
                _cragCoins.Clear();
                if (_coinPrefab != null) CragLayout.CoinsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _cragCoins);
                Crags_LayCoins(chunk);
            }
            catch (Exception ex)
            {
                Crags_Fail(ex);
            }
            finally
            {
                _crags.Clear();
            }
        }

        // Lays _cragCoins, on the snow or on the deck of the rock that a coin is on (CragLayout.TryDeck)
        private void Crags_LayCoins(TerrainChunk chunk)
        {
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            Func<double, double, double> snow = null;
            CragDeck deck = null;
            Crag rock = default;
            for (int i = 0; i < _cragCoins.Count; i++)
            {
                double courseX = _cragCoins[i].X, courseZ = _cragCoins[i].Z;
                float x = (float)(courseX - originX), z = (float)(courseZ - originZ), y = chunk.SampleSurfaceHeight(x, z);
                if (snow == null) snow = RockFaces_Snow(chunk);

                // The coins of one rock follow each other
                if (deck == null || !rock.Covers(courseX, courseZ, 0)) CragLayout.TryDeck(_seed, _features, courseX, courseZ, snow, out deck, out rock);
                if (deck != null) y = Mathf.Max(y, (float)deck.Ridden(courseX - rock.X, courseZ - rock.Z));
                var at = new Vector3(x, y + Constants.Powerup.CoinLift, z);
                chunk.SpawnObject(_coinPrefab, at, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, at);
            }
        }

        // The takeoff on a slab's lip, that of the boulder field's ramps: the lime band and the jump that pays
        private void Crags_AddTakeoff(CragWork work)
        {
            if (work.Crag.Style != CragStyle.Slab) return;

            CragDeck deck = CragDeck.For(in work.Crag, RockFaces_Snow(work.Chunk));
            double end = deck.End;
            ParkFeatureBuilder.AddTakeoffZone(work.Face.transform, new TakeoffSpec
            {
                Ramp = JumpController.RampType.MediumRamp,

                // The deck bends up under the straight band: a little higher, and it is not cut off
                Lip = new Vector3((float)(work.Crag.X - work.Chunk.ChunkCoord.x * (double)_chunkSize), (float)deck.At(0, 0, end) + SlabBandLift, (float)(work.Crag.Z + end - work.Chunk.ChunkCoord.y * (double)_chunkSize)),
                DeckAngle = Mathf.Atan((float)deck.Flights[0].Slope(end)) * Mathf.Rad2Deg,
                DeckLength = SlabTakeoffLength,
                Width = 2f * (float)(work.Crag.Stern),
                BandLength = SlabBandLength,
                NoStripe = true     // the bare stone of the lip is the mark
            }, GetParkMaterials());
        }

        // One step of the first crag still on its way, on a frame that built no chunk
        private void Crags_Continue()
        {
            if (_cragsFailed || _cragWork.Count == 0) return;

            try
            {
                CragWork work = _cragWork[0];
                if (work.Chunk == null || work.Built != null && work.Face == null)
                {
                    _cragWork.RemoveAt(0);
                }
                else if (work.Built == null)
                {
                    TerrainChunk chunk = work.Chunk;
                    work.Built = CragArt.Build("Crag_" + chunk.ChunkCoord.x + "_" + chunk.ChunkCoord.y, in work.Crag,
                        chunk.ChunkCoord.x * (double)_chunkSize, chunk.ChunkCoord.y * (double)_chunkSize, RockFaces_Snow(chunk), LightTreeLine);
                    work.Face = RockFaceBuilder.Begin(work.Built, chunk, true);
                    if (work.Face == null) return;

                    // Judged by the speed into it, as the couloir's walls: a rider who only brushes it slides along
                    work.Face.gameObject.name = CragName;
                    work.Face.gameObject.AddComponent<LodgeWall>();
                    work.Face.AddSolid(work.Built);
                    Crags_AddTakeoff(work);
                }
                else
                {
                    _cragWork.RemoveAt(0);
                    GroundDetail look = GroundDetail.Build(work.Built.Model, SnowMaterial, PlainMaterial, work.Face.gameObject.layer,
                        LightTreeLine ? CragShowDistanceLight : CragShowDistance, !LightTreeLine);
                    if (look == null) return;
                    look.transform.SetParent(work.Face.transform, false);

                    // The ice on a slab is seen through; on light settings it is the wet stone, as solid as the rest
                    Transform ice = LightTreeLine ? null : look.transform.Find(CragSlabArt.IcePart);
                    Renderer sheet = ice != null ? ice.GetComponent<Renderer>() : null;
                    if (sheet == null) return;
                    sheet.sharedMaterial = Crags_Ice();
                    sheet.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            catch (Exception ex)
            {
                Crags_Fail(ex);
            }
        }

        // The clear ice of the formations under the ice river's roof (ClearIceMaterial), but thinner and with no glow of its own
        private Material Crags_Ice()
        {
            if (_cragIce != null) return _cragIce;

            _cragIce = new Material(ClearIceMaterial.Glass(PlainMaterial)) { name = CragSlabArt.IcePart };
            ArtColor color = CragSlabArt.IceColor;
            var clear = new Color(color.R, color.G, color.B, CragSlabArt.IceAlpha);
            _cragIce.color = clear;
            if (_cragIce.HasProperty("_BaseColor")) _cragIce.SetColor("_BaseColor", clear);
            if (_cragIce.HasProperty("_Smoothness")) _cragIce.SetFloat("_Smoothness", 0.95f);
            ProceduralRig.SetEmission(_cragIce, Color.black);
            return _cragIce;
        }

        // Drops what was still to do for a chunk that is going away (its finished crags are its own)
        private void Crags_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _cragWork.Count - 1; i >= 0; i--)
            {
                if (_cragWork[i].Chunk == chunk || _cragWork[i].Chunk == null) _cragWork.RemoveAt(i);
            }
        }

        private void Crags_Fail(Exception ex)
        {
            _cragsFailed = true;
            _cragWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Crags switched off: " + ex.Message);
        }
    }
}
