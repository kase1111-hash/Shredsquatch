using Shredsquatch.Player;

namespace Shredsquatch.Modes
{
    /// <summary>The rider's own team in a dogsled race: built before the start, wild to be off at the gate, startled by a bump and cheering a lap.</summary>
    public partial class DogRaceDirector
    {
        private const float Calm = 0.35f;

        partial void OwnTeamPrepare()
        {
            if (PlayerDogSled.Local != null) PlayerDogSled.Local.Prepare();
        }

        partial void OwnTeamReady(ref bool ready) => ready = PlayerDogSled.Local == null || PlayerDogSled.Local.Warm;

        partial void OwnTeamWaits(bool atTheGate)
        {
            if (PlayerDogSled.Local != null) PlayerDogSled.Local.Eager = atTheGate ? 1f : Calm;
        }

        partial void OwnTeamStartle()
        {
            if (PlayerDogSled.Local != null) PlayerDogSled.Local.Startle();
        }

        partial void OwnTeamCheer()
        {
            if (PlayerDogSled.Local != null) PlayerDogSled.Local.Cheer();
        }
    }
}
