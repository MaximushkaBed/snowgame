namespace SnowGame
{
    public sealed class RoundResult
    {
        private const int PointsPerSavedGift = 20;

        public int PlayerScore { get; }
        public int KingScore { get; }
        public int TotalGifts { get; }
        public int SavedGifts { get; }
        public bool PlayerWon => SavedGifts > 0 && PlayerScore > KingScore;
        public int Stars { get; }

        public RoundResult(int playerScore, int kingScore, int totalGifts, int stolenGifts, int snowballs = 0)
        {
            TotalGifts = totalGifts;
            SavedGifts = totalGifts - stolenGifts;
            PlayerScore = playerScore + SavedGifts * PointsPerSavedGift + snowballs;
            KingScore = kingScore;

            if (PlayerWon)
            {
                if (SavedGifts == totalGifts) Stars = 3;
                else if (SavedGifts >= stolenGifts) Stars = 2;
                else if (SavedGifts > 0) Stars = 1;
            }
        }
    }
}
