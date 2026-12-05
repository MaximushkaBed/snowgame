using UnityEngine;

namespace SnowGame
{
    // One looping music track for the whole game. Tracks live in Resources/Music.
    // MusicPlayer.Play("music_round_1") switches the track; playing the current one again does nothing.
    public sealed class MusicPlayer : MonoBehaviour
    {
        public const string Menu = "music_menu";
        public const string Round1 = "music_round_1";
        public const string Rounds2And3 = "music_round_2_3";
        public const string Final = "music_final";

        // Track for a round: its own for the first round and the final, a shared one between them.
        public static string ForRound(int round) =>
            RoundProgress.IsFinal(round) ? Final : round == 0 ? Round1 : Rounds2And3;

        private const float Volume = 0.6f;
        private const float PausedVolume = 0.3f;

        private static MusicPlayer instance;
        private AudioSource source;

        private static MusicPlayer Instance
        {
            get
            {
                if (instance) return instance;
                var host = new GameObject("MusicPlayer");
                DontDestroyOnLoad(host);
                instance = host.AddComponent<MusicPlayer>();
                instance.source = host.AddComponent<AudioSource>();
                instance.source.loop = true;
                instance.source.playOnAwake = false;
                instance.source.volume = Volume;
                // Pause stops game sounds through AudioListener.pause, music keeps playing quieter.
                instance.source.ignoreListenerPause = true;
                return instance;
            }
        }

        public static void Play(string track)
        {
            var player = Instance;
            if (player.source.clip && player.source.clip.name == track && player.source.isPlaying) return;
            var clip = Resources.Load<AudioClip>("Music/" + track);
            if (!clip)
            {
                Debug.LogWarning($"Music track {track} is missing in Resources/Music.");
                return;
            }
            player.source.clip = clip;
            player.source.Play();
        }

        public static void SetPaused(bool paused) => Instance.source.volume = paused ? PausedVolume : Volume;

        // For the last 10 seconds of a round: 1.1 speeds the track up by 10 %.
        public static void SetTempo(float pitch) => Instance.source.pitch = pitch;
    }
}
