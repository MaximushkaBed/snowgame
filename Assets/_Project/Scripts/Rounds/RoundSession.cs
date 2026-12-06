using UnityEngine;
using UnityEngine.SceneManagement;

namespace SnowGame
{
    internal static class RoundSession
    {
        internal static readonly string[] Rooms = { "EntranceHall", "Nursery", "UnderTheTree" };
        internal static RoundFlow Flow { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Flow = new RoundFlow();
            Flow.Changed += ApplyClockAndAudio;
        }

        internal static void ReloadRoom()
        {
            Flow.BeginLoading();
            SceneManager.LoadScene(Rooms[RoundProgress.Current]);
        }

        private static void ApplyClockAndAudio()
        {
            Time.timeScale = Flow.RunsGameplay ? 1f : 0f;
            AudioListener.pause = Flow.PausesGameAudio;
            MusicPlayer.SetPaused(Flow.PausesGameAudio);
        }
    }
}
