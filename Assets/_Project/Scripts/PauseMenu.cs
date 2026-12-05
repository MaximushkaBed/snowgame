using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SnowGame
{
    // Esc pauses the game: time stops, game sounds pause, music gets quieter,
    // a menu offers continue / restart / quit.
    // Creates itself after the first scene loads, so nothing has to be placed in the scene.
    public sealed class PauseMenu : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;

        private static PauseMenu instance;

        private bool paused;
        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;
        private Texture2D shade;
        private Texture2D panel;

        public static bool IsPaused => instance && instance.paused;

        // True while the round map is open from the pause menu: starting a round then reloads the room.
        public static bool CameFromPause;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance) return;
            var host = new GameObject("PauseMenu");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<PauseMenu>();
        }

        private void Awake()
        {
            shade = Solid(new Color(0.05f, 0.07f, 0.14f, 0.7f));
            panel = Solid(new Color(0.11f, 0.16f, 0.29f, 1f));
        }

        private void Update()
        {
            if (TitleScreen.IsOpen || RoundReferee.HoldsScreen) return; // these screens have their own buttons
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetPaused(!paused);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = value ? 0f : 1f;
            AudioListener.pause = value;
            MusicPlayer.SetPaused(value);
        }

        private void Restart()
        {
            SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OpenMap()
        {
            SetPaused(false);
            CameFromPause = true;
            TitleScreen.OpenMap(); // freezes time again while the map is open
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnGUI()
        {
            if (!paused) return;
            EnsureStyles();

            // Draw in the game's own 640x552 units and scale to the window.
            float scale = Screen.height / ReferenceHeight;
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
            var box = new Rect((width - 260) / 2, 130, 260, 302);
            GUI.DrawTexture(box, panel);
            GUI.Label(new Rect(box.x, box.y + 18, box.width, 40), Localization.Get("pause_title", "Пауза"), titleStyle);

            float y = box.y + 80;
            if (Sfx.Button(new Rect(box.x + 30, y, 200, 40), Localization.Get("btn_continue", "Продолжить"), buttonStyle))
                SetPaused(false);
            if (Sfx.Button(new Rect(box.x + 30, y + 52, 200, 40), Localization.Get("btn_restart_round", "Начать раунд заново"), buttonStyle))
                Restart();
            if (Sfx.Button(new Rect(box.x + 30, y + 104, 200, 40), Localization.Get("btn_map", "Карта раундов"), buttonStyle))
                OpenMap();
            if (Sfx.Button(new Rect(box.x + 30, y + 156, 200, 40), Localization.Get("btn_quit", "Выйти из игры"), buttonStyle))
                QuitGame();
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            buttonStyle = RedButton();
        }

        // Red button in the Nutcracker's uniform colour. Call only from OnGUI (needs GUI.skin).
        public static GUIStyle RedButton()
        {
            var style = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            style.normal.background = Solid(new Color(0.78f, 0.2f, 0.24f));
            style.hover.background = Solid(new Color(0.88f, 0.31f, 0.35f));
            style.active.background = Solid(new Color(0.6f, 0.12f, 0.16f));
            style.normal.textColor = style.hover.textColor = style.active.textColor = Color.white;
            return style;
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
