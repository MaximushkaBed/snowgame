using System.Collections.Generic;
using UnityEngine;

namespace SnowGame
{
    // Interface and round sounds by file name from Resources/SFX: Sfx.Play("whistle").
    // They also play while the game is paused or the result screen is open.
    public sealed class Sfx : MonoBehaviour
    {
        private static Sfx instance;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RestoreSound() => AudioListener.volume = PlayerPrefs.GetInt("ui.sound", 1);

        internal static void ToggleSound()
        {
            int volume = AudioListener.volume > 0 ? 0 : 1;
            AudioListener.volume = volume;
            PlayerPrefs.SetInt("ui.sound", volume);
            PlayerPrefs.Save();
        }

        public static void Play(string name, float volume = 1f)
        {
            if (!instance)
            {
                var host = new GameObject("Sfx");
                DontDestroyOnLoad(host);
                instance = host.AddComponent<Sfx>();
                instance.source = host.AddComponent<AudioSource>();
                instance.source.playOnAwake = false;
                instance.source.ignoreListenerPause = true;
            }
            if (!instance.clips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("SFX/" + name);
                if (!clip) Debug.LogWarning($"Sound {name} is missing in Resources/SFX.");
                instance.clips[name] = clip;
            }
            if (clip) instance.source.PlayOneShot(clip, volume);
        }

        // A menu button that clicks when pressed. Call only from OnGUI.
        public static bool Button(Rect rect, string text, GUIStyle style)
        {
            if (!GUI.Button(rect, text, style)) return false;
            Play("ui_click", 0.7f);
            return true;
        }
    }
}
