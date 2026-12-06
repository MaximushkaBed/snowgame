namespace SnowGame
{
    public sealed class RoundResult
    {
        public int TotalGifts { get; }
        public int SavedGifts { get; }
        public bool PlayerWon => SavedGifts > 0;
        public int Stars { get; }

        public RoundResult(int totalGifts, int stolenGifts)
        {
            TotalGifts = totalGifts;
            SavedGifts = totalGifts - stolenGifts;
            if (!PlayerWon) return;
            Stars = SavedGifts == totalGifts ? 3 : SavedGifts >= stolenGifts ? 2 : 1;
        }
    }
}
