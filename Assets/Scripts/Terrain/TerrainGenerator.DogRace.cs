using Shredsquatch.Core;
using Shredsquatch.Modes;

namespace Shredsquatch.Terrain
{
    /// <summary>A dogsled race has its way through the snow kept free of the scattered trees and rocks that no layout knows of.</summary>
    public partial class TerrainGenerator
    {
        // Only once the way is known there: DogRaceDirector works it out laps ahead, and building snow must never wait for it
        private bool DogRaceClearsTrees(double wx, double wz)
        {
            GameManager game = GameManager.Instance;
            return game != null && game.CurrentMode == GameMode.DogSled && _features != null
                && DogRaceLine.IsReady(_seed, _features, IceRiverLayout.LaneOf(wx), wz) && DogRaceLine.KeepsClear(_seed, _features, wx, wz);
        }
    }
}
