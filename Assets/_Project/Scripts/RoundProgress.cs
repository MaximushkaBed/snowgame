using UnityEngine;

namespace SnowGame
{
    public static class RoundProgress
    {
        public static int Count => RoundSession.Rooms.Length; // the last one is the final with the Mouse King himself

        private const string OpenedKey = "rounds.opened";
        private const string StarsKey = "rounds.stars.";
        private const string PlayerKey = "rounds.player.";
        private const string KingKey = "rounds.king.";
        private const string PlayedKey = "rounds.played.";

        // Round chosen on the map, 0-based. Round logic reads it to pick waves.
        public static int Current { get; set; }

        public static bool IsFinal(int round) => round == Count - 1;

        // How many rounds can be played: round 0 is always open.
        public static int Opened => Mathf.Clamp(PlayerPrefs.GetInt(OpenedKey, 1), 1, Count);

        public static bool IsOpen(int round) => round >= 0 && round < Opened;
        // Earlier releases saved the final in slot 9. Keep that record and the first two rooms.
        private static int Slot(int round) => IsFinal(round) ? 9 : round;
        public static bool WasPlayed(int round) => PlayerPrefs.GetInt(PlayedKey + Slot(round), 0) == 1;
        public static int Stars(int round) => PlayerPrefs.GetInt(StarsKey + Slot(round), 0);
        public static bool Won(int round) => WasPlayed(round) && Stars(round) > 0;

        public static void Finish(int round, int stars)
        {
            PlayerPrefs.SetInt(PlayedKey + Slot(round), 1);
            if (stars > Stars(round))
                PlayerPrefs.SetInt(StarsKey + Slot(round), Mathf.Clamp(stars, 0, 3));
            if (stars > 0 && round + 1 == Opened)
                PlayerPrefs.SetInt(OpenedKey, Mathf.Min(round + 2, Count));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(OpenedKey);
            for (int i = 0; i < 10; i++) // Includes legacy save slots.
            {
                PlayerPrefs.DeleteKey(StarsKey + i);
                PlayerPrefs.DeleteKey(PlayerKey + i);
                PlayerPrefs.DeleteKey(KingKey + i);
                PlayerPrefs.DeleteKey(PlayedKey + i);
            }
            PlayerPrefs.Save();
        }

    }
}
