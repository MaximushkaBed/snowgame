using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SnowGame
{
    // Start screen and round map. Shown once when the game launches and again from the pause menu.
    // Title: picture, game name, Play and Quit. Play opens the map: four rounds on a path,
    // stars for the won ones, a lock on the closed ones, the Nutcracker above the chosen round.
    // The room stays frozen behind (time scale 0) until a round starts.
    public sealed class TitleScreen : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;

        private enum Page { Title, Map }

        private static bool shown;
        private static TitleScreen instance;

        private Page page;
        private int selected;
        private Texture2D picture, shade, panel, panelLocked, frame, star, nutcracker, king, gift, pathOn, pathOff;
        private GUIStyle titleStyle, hintStyle, buttonStyle, nameStyle, smallStyle;

        public static bool IsOpen => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (shown) return; // restarting a round reloads the scene, the title is not shown again
            shown = true;
            Open(Page.Title);
        }

        // Called from the pause menu.
        public static void OpenMap() => Open(Page.Map);

        private static void Open(Page start)
        {
            if (instance) return;
            instance = new GameObject("TitleScreen").AddComponent<TitleScreen>();
            instance.page = start;
        }

        private void Awake()
        {
            picture = Load("title_screen");
            star = Load("map_star");
            nutcracker = Load("map_nutcracker");
            king = Load("map_king");
            gift = Load("map_gift");
            shade = Solid(new Color(0.05f, 0.07f, 0.14f, 0.72f));
            panel = Solid(new Color(0.11f, 0.16f, 0.29f, 0.95f));
            panelLocked = Solid(new Color(0.12f, 0.13f, 0.17f, 0.9f));
            frame = Solid(new Color(0.88f, 0.31f, 0.35f));
            pathOn = Solid(new Color(0.94f, 0.75f, 0.24f));
            pathOff = Solid(new Color(0.4f, 0.43f, 0.52f));
            // From the pause menu stand on the round being played, at launch on the newest open one.
            selected = PauseMenu.CameFromPause ? RoundProgress.Current : RoundProgress.Opened - 1;
            Time.timeScale = 0f;
            MusicPlayer.Play(MusicPlayer.Menu);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            bool confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame;

            if (page == Page.Title)
            {
                if (confirm) page = Page.Map;
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame) page = Page.Title;
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) Select(selected - 1);
            if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) Select(selected + 1);
            if (confirm) StartRound(selected);
        }

        private void Select(int round)
        {
            if (round >= 0 && round < RoundProgress.Count && RoundProgress.IsOpen(round))
                selected = round;
        }

        private void StartRound(int round)
        {
            RoundProgress.Current = round;
            Time.timeScale = 1f;
            MusicPlayer.Play(round == RoundProgress.Count - 1 ? MusicPlayer.Final
                : round == 0 ? MusicPlayer.Round1 : MusicPlayer.Rounds2And3);
            instance = null;
            Destroy(gameObject);
            // Every round uses the current room for now; when rooms get their own scenes, load them here.
            if (PauseMenu.CameFromPause)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            PauseMenu.CameFromPause = false;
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

            if (page == Page.Title) DrawTitle(width);
            else DrawMap(width);
        }

        private void DrawTitle(float width)
        {
            GUI.DrawTexture(new Rect(0, ReferenceHeight - 200, width, 200), shade);
            GUI.Label(new Rect(0, ReferenceHeight - 190, width, 50),
                Localization.Get("game_title", "Щелкунчик: Снежная оборона"), titleStyle);

            float x = (width - 420) / 2;
            if (GUI.Button(new Rect(x, ReferenceHeight - 120, 200, 44), Localization.Get("menu_play", "Играть"), buttonStyle))
                page = Page.Map;
            if (GUI.Button(new Rect(x + 220, ReferenceHeight - 120, 200, 44), Localization.Get("btn_quit", "Выйти из игры"), buttonStyle))
                PauseMenu.QuitGame();
            GUI.Label(new Rect(0, ReferenceHeight - 60, width, 30), "Enter — играть   ·   WASD — ходить   ·   Esc — пауза", hintStyle);
        }

        private void DrawMap(float width)
        {
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
            GUI.Label(new Rect(0, 40, width, 50), Localization.Get("map_title", "Карта раундов"), titleStyle);

            const float node = 120f, gap = 30f, top = 210f;
            float left = (width - (RoundProgress.Count * node + (RoundProgress.Count - 1) * gap)) / 2;

            // The path between rounds: gold up to the newest open round, grey after it.
            for (int i = 0; i < RoundProgress.Count - 1; i++)
            {
                var texture = RoundProgress.IsOpen(i + 1) ? pathOn : pathOff;
                float x0 = left + i * (node + gap) + node;
                for (float x = x0 + 3; x < x0 + gap - 3; x += 8)
                    GUI.DrawTexture(new Rect(x, top + node / 2 - 2, 4, 4), texture);
            }

            for (int i = 0; i < RoundProgress.Count; i++)
                DrawRound(i, new Rect(left + i * (node + gap), top, node, node));

            float bx = (width - 420) / 2;
            if (GUI.Button(new Rect(bx, 420, 200, 44), Localization.Get("map_start", "В бой!"), buttonStyle))
                StartRound(selected);
            if (GUI.Button(new Rect(bx + 220, 420, 200, 44), Localization.Get("btn_back", "Назад"), buttonStyle))
                page = Page.Title;
            GUI.Label(new Rect(0, 480, width, 30), "← → — выбрать раунд   ·   Enter — начать   ·   Esc — назад", hintStyle);
        }

        private void DrawRound(int round, Rect box)
        {
            bool open = RoundProgress.IsOpen(round);
            bool final = round == RoundProgress.Count - 1;

            if (round == selected)
                GUI.DrawTexture(new Rect(box.x - 3, box.y - 3, box.width + 6, box.height + 6), frame);
            GUI.DrawTexture(box, open ? panel : panelLocked);
            if (open && GUI.Button(box, GUIContent.none, GUIStyle.none))
                selected = round;

            // Who waits in the room: a gift in the rooms, the Mouse King in the final.
            var icon = final ? king : gift;
            var old = GUI.color;
            GUI.color = open ? Color.white : new Color(1, 1, 1, 0.35f);
            if (icon) GUI.DrawTexture(new Rect(box.center.x - 20, box.y + 10, 40, 40), icon, ScaleMode.ScaleToFit);
            GUI.color = old;

            string label = final ? Localization.Get("map_final", "Финал")
                : string.Format(Localization.Get("map_round", "Раунд {0}"), round + 1);
            GUI.Label(new Rect(box.x, box.y + 52, box.width, 20), label, smallStyle);
            GUI.Label(new Rect(box.x, box.y + 70, box.width, 22),
                Localization.Get("room_" + (round + 1), "Комната " + (round + 1)), nameStyle);

            if (!open)
            {
                GUI.Label(new Rect(box.x, box.y + 94, box.width, 20), Localization.Get("map_locked", "Закрыто"), smallStyle);
            }
            else if (star)
            {
                int got = RoundProgress.Stars(round);
                for (int s = 0; s < 3; s++)
                {
                    GUI.color = s < got ? Color.white : new Color(0.25f, 0.27f, 0.35f, 1f);
                    GUI.DrawTexture(new Rect(box.center.x - 33 + s * 22, box.y + 94, 20, 20), star);
                }
                GUI.color = old;
            }

            // The Nutcracker stands above the round that will start.
            if (round == selected && nutcracker)
                GUI.DrawTexture(new Rect(box.center.x - 24, box.y - 56, 48, 48), nutcracker);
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
            nameStyle = new GUIStyle(titleStyle) { fontSize = 15 };
            smallStyle = new GUIStyle(hintStyle) { fontSize = 12 };
            buttonStyle = PauseMenu.RedButton();
        }

        private static Texture2D Load(string name)
        {
            var texture = Resources.Load<Texture2D>("UI/" + name);
            if (texture) texture.filterMode = FilterMode.Point;
            return texture;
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
