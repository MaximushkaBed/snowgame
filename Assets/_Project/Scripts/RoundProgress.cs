using UnityEngine;

namespace SnowGame
{
    // Which rounds are open and how many stars each one got. Saved between launches (PlayerPrefs).
    // Round logic calls Complete(round, stars) when a round is won; the round map reads the rest.
    public static class RoundProgress
    {
        public const int Count = 4; // three rooms and the final with the Mouse King

        private const string OpenedKey = "rounds.opened";
        private const string StarsKey = "rounds.stars.";

        // Round chosen on the map, 0-based. Scenes for rounds read it to pick their waves.
        public static int Current { get; set; }

        // How many rounds can be played: round 0 is always open.
        public static int Opened => Mathf.Clamp(PlayerPrefs.GetInt(OpenedKey, 1), 1, Count);

        public static int Stars(int round) => PlayerPrefs.GetInt(StarsKey + round, 0);

        public static bool IsOpen(int round) => round < Opened;

        public static void Complete(int round, int stars)
        {
            if (stars > Stars(round))
                PlayerPrefs.SetInt(StarsKey + round, Mathf.Clamp(stars, 0, 3));
            if (round + 1 >= Opened)
                PlayerPrefs.SetInt(OpenedKey, Mathf.Min(round + 2, Count));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(OpenedKey);
            for (int i = 0; i < Count; i++)
                PlayerPrefs.DeleteKey(StarsKey + i);
            PlayerPrefs.Save();
        }
    }
}
