using UnityEngine;
using UnityEngine.InputSystem;

namespace SnowGame
{
    // Start screen shown once when the game launches: picture, title, Play and Quit.
    // The room stays frozen behind it (time scale 0) until the player presses Play.
    public sealed class TitleScreen : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;

        private static bool shown;
        private static TitleScreen instance;

        private Texture2D picture;
        private Texture2D shade;
        private GUIStyle titleStyle;
        private GUIStyle hintStyle;
        private GUIStyle buttonStyle;

        public static bool IsOpen => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (shown) return; // restarting a round reloads the scene, the title is not shown again
            shown = true;
            instance = new GameObject("TitleScreen").AddComponent<TitleScreen>();
        }

        private void Awake()
        {
            picture = Resources.Load<Texture2D>("UI/title_screen");
            if (picture) picture.filterMode = FilterMode.Point;
            shade = new Texture2D(1, 1);
            shade.SetPixel(0, 0, new Color(0.05f, 0.07f, 0.14f, 0.72f));
            shade.Apply();
            Time.timeScale = 0f;
            MusicPlayer.Play(MusicPlayer.Menu);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                StartGame();
        }

        private void StartGame()
        {
            Time.timeScale = 1f;
            MusicPlayer.Play(MusicPlayer.Round1);
            instance = null;
            Destroy(gameObject);
        }

        private void OnGUI()
        {
            EnsureStyles();
            float scale = Screen.height / ReferenceHeight;
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            // Picture covers the whole window, cut evenly at the edges if the shape differs.
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), Texture2D.blackTexture);
            if (picture)
                GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), picture, ScaleMode.ScaleAndCrop);

            GUI.DrawTexture(new Rect(0, ReferenceHeight - 200, width, 200), shade);
            GUI.Label(new Rect(0, ReferenceHeight - 190, width, 50),
                Localization.Get("game_title", "Щелкунчик: Снежная оборона"), titleStyle);

            float x = (width - 420) / 2;
            if (GUI.Button(new Rect(x, ReferenceHeight - 120, 200, 44), Localization.Get("menu_play", "Играть"), buttonStyle))
                StartGame();
            if (GUI.Button(new Rect(x + 220, ReferenceHeight - 120, 200, 44), Localization.Get("btn_quit", "Выйти из игры"), buttonStyle))
                PauseMenu.QuitGame();
            GUI.Label(new Rect(0, ReferenceHeight - 60, width, 30), "Enter — играть   ·   WASD — ходить   ·   Esc — пауза", hintStyle);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 34,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            hintStyle = new GUIStyle(titleStyle) { fontSize = 14, fontStyle = FontStyle.Normal };
            hintStyle.normal.textColor = new Color(0.8f, 0.85f, 0.95f);
            buttonStyle = PauseMenu.RedButton();
        }
    }
}
