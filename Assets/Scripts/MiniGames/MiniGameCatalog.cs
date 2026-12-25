namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The mini games there are, by their kind: a new game, and a new set to show it with. Null for one there is none of,
    /// which the places and the card then leave out.
    /// </summary>
    public static class MiniGameCatalog
    {
        public static IMiniGame Game(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.Darts: return new DartsGame();
                // case MiniGameKind.IceFishing: return new FishingGame();
                // case MiniGameKind.Marshmallow: return new ToastGame();
                // case MiniGameKind.Shuffleboard: return new ShuffleGame();
                default: return null;
            }
        }

        public static IMiniGameSet Set(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.Darts: return new DartsSet();
                // case MiniGameKind.IceFishing: return new FishingSet();
                // case MiniGameKind.Marshmallow: return new ToastSet();
                // case MiniGameKind.Shuffleboard: return new ShuffleSet();
                default: return null;
            }
        }
    }
}
