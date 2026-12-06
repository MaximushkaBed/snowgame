using UnityEngine;

namespace SnowGame
{
    // Ten rounds: which are open, stars, and the score against the Mouse King. Saved between launches.
    // When a round ends, round logic calls Finish(round, playerScore, kingScore, stars).
    // The next round opens only if the Nutcracker scored more than the King.
    public static class RoundProgress
    {
        public const int Count = 3; // the last one is the final with the Mouse King himself

        private const string OpenedKey = "rounds.opened";
        private const string StarsKey = "rounds.stars.";
        private const string PlayerKey = "rounds.player.";
        private const string KingKey = "rounds.king.";
        private const string PlayedKey = "rounds.played.";

        // Round chosen on the map, 0-based. Round logic reads it to pick waves and the score threshold.
        public static int Current { get; set; }

        public static bool IsFinal(int round) => round == Count - 1;

        // How many rounds can be played: round 0 is always open.
        public static int Opened => Mathf.Clamp(PlayerPrefs.GetInt(OpenedKey, 1), 1, Count);

        public static bool IsOpen(int round) => round < Opened;
        public static bool WasPlayed(int round) => PlayerPrefs.GetInt(PlayedKey + round, 0) == 1;
        public static int Stars(int round) => PlayerPrefs.GetInt(StarsKey + round, 0);
        public static int PlayerScore(int round) => PlayerPrefs.GetInt(PlayerKey + round, 0);
        public static int KingScore(int round) => PlayerPrefs.GetInt(KingKey + round, 0);
        public static bool Won(int round) => WasPlayed(round) && PlayerScore(round) > KingScore(round);

        // Score over all played rounds: the game is about overtaking the King in total.
        public static int TotalPlayer => Sum(PlayerScore);
        public static int TotalKing => Sum(KingScore);

        // Score of wins: rounds the Nutcracker won against rounds the King won (by the best attempt of each).
        public static int PlayerWins => CountRounds(Won);
        public static int KingWins => CountRounds(round => WasPlayed(round) && !Won(round));

        public static void Finish(int round, int playerScore, int kingScore, int stars)
        {
            // Keep the best attempt: the one where the Nutcracker is furthest ahead of the King.
            bool better = !WasPlayed(round) || playerScore - kingScore > PlayerScore(round) - KingScore(round);
            if (better)
            {
                PlayerPrefs.SetInt(PlayerKey + round, playerScore);
                PlayerPrefs.SetInt(KingKey + round, kingScore);
                PlayerPrefs.SetInt(PlayedKey + round, 1);
            }
            if (stars > Stars(round))
                PlayerPrefs.SetInt(StarsKey + round, Mathf.Clamp(stars, 0, 3));
            if (playerScore > kingScore && round + 1 >= Opened)
                PlayerPrefs.SetInt(OpenedKey, Mathf.Min(round + 2, Count));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(OpenedKey);
            for (int i = 0; i < Count; i++)
            {
                PlayerPrefs.DeleteKey(StarsKey + i);
                PlayerPrefs.DeleteKey(PlayerKey + i);
                PlayerPrefs.DeleteKey(KingKey + i);
                PlayerPrefs.DeleteKey(PlayedKey + i);
            }
            PlayerPrefs.Save();
        }

        private static int CountRounds(System.Func<int, bool> counts)
        {
            int total = 0;
            for (int i = 0; i < Count; i++)
                if (counts(i)) total++;
            return total;
        }

        private static int Sum(System.Func<int, int> score)
        {
            int total = 0;
            for (int i = 0; i < Count; i++)
                if (WasPlayed(i)) total += score(i);
            return total;
        }
    }
}
