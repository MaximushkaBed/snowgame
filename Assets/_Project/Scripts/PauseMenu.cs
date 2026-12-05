using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SnowGame
{
    // Esc pauses the game: time stops, sound pauses, a menu offers continue / restart / quit.
    // Creates itself after the first scene loads, so nothing has to be placed in the scene.
    public sealed class PauseMenu : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;
        private const string Language = "ru";

        private static PauseMenu instance;

        private readonly Dictionary<string, string> texts = new();
        private bool paused;
        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;
        private Texture2D shade;
        private Texture2D panel;

        public static bool IsPaused => instance && instance.paused;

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
            LoadTexts();
            shade = Solid(new Color(0.05f, 0.07f, 0.14f, 0.7f));
            panel = Solid(new Color(0.11f, 0.16f, 0.29f, 1f));
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetPaused(!paused);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = value ? 0f : 1f;
            AudioListener.pause = value;
        }

        private void Restart()
        {
            SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void Quit()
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
            var box = new Rect((width - 260) / 2, 150, 260, 250);
            GUI.DrawTexture(box, panel);
            GUI.Label(new Rect(box.x, box.y + 18, box.width, 40), Text("pause_title", "Пауза"), titleStyle);

            float y = box.y + 80;
            if (GUI.Button(new Rect(box.x + 30, y, 200, 40), Text("btn_continue", "Продолжить"), buttonStyle))
                SetPaused(false);
            if (GUI.Button(new Rect(box.x + 30, y + 52, 200, 40), Text("btn_restart_round", "Начать раунд заново"), buttonStyle))
                Restart();
            if (GUI.Button(new Rect(box.x + 30, y + 104, 200, 40), Text("btn_quit", "Выйти из игры"), buttonStyle))
                Quit();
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
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            buttonStyle.normal.background = Solid(new Color(0.78f, 0.2f, 0.24f));
            buttonStyle.hover.background = Solid(new Color(0.88f, 0.31f, 0.35f));
            buttonStyle.active.background = Solid(new Color(0.6f, 0.12f, 0.16f));
            buttonStyle.normal.textColor = buttonStyle.hover.textColor = buttonStyle.active.textColor = Color.white;
        }

        private string Text(string key, string fallback) =>
            texts.TryGetValue(key, out var value) && value.Length > 0 ? value : fallback;

        // Localization.csv: key;ru;en;kk
        private void LoadTexts()
        {
            var file = Resources.Load<TextAsset>("Localization");
            if (!file) return;
            var lines = file.text.Split('\n');
            int column = System.Array.IndexOf(lines[0].Trim().Split(';'), Language);
            if (column < 0) return;
            for (int i = 1; i < lines.Length; i++)
            {
                var cells = lines[i].Trim().Split(';');
                if (cells.Length > column)
                    texts[cells[0]] = cells[column];
            }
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
