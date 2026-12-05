using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SnowGame
{
    // Start screen and round map. Shown once when the game launches and again from the pause menu.
    // Title: picture, game name, Play and Quit. Play opens the map: ten rounds on a snake path,
    // the total score against the Mouse King, stars and the score of each played round,
    // a lock on the closed ones, the Nutcracker above the chosen round.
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
        private GUIStyle titleStyle, hintStyle, buttonStyle, nameStyle, smallStyle, wonStyle, scoreStyle;

        public static bool IsOpen => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (shown) return; // restarting a round reloads the scene, the title is not shown again
            shown = true;
            Open(Page.Title);
        }

        // Called from the pause menu and from the end of a round.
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
            // In the snake the round straight above or below round i is round 9 - i.
            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame
                || keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
                Select(RoundProgress.Count - 1 - selected);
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
            Sfx.Play("ui_start");
            Time.timeScale = 1f;
            MusicPlayer.Play(MusicPlayer.ForRound(round));
            instance = null;
            Destroy(gameObject);
            // The room is loaded fresh so the round starts from zero with the chosen round's rules.
            // Every round uses the current room for now; when rooms get their own scenes, load them here.
            PauseMenu.CameFromPause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
            if (Sfx.Button(new Rect(x, ReferenceHeight - 120, 200, 44), Localization.Get("menu_play", "Играть"), buttonStyle))
                page = Page.Map;
            if (Sfx.Button(new Rect(x + 220, ReferenceHeight - 120, 200, 44), Localization.Get("btn_quit", "Выйти из игры"), buttonStyle))
                PauseMenu.QuitGame();
            GUI.Label(new Rect(0, ReferenceHeight - 60, width, 30), "Enter — играть   ·   WASD — ходить   ·   Esc — пауза", hintStyle);
        }

        // Ten rounds as a snake: 1–5 left to right on top, 6–10 right to left below.
        private const int PerRow = 5;
        private const float Node = 96f, NodeHeight = 112f, Gap = 24f, RowTop = 150f, RowStep = 160f;

        private static Rect RoundBox(int round, float width)
        {
            int row = round / PerRow;
            int column = row % 2 == 0 ? round % PerRow : PerRow - 1 - round % PerRow;
            float left = (width - (PerRow * Node + (PerRow - 1) * Gap)) / 2;
            return new Rect(left + column * (Node + Gap), RowTop + row * RowStep, Node, NodeHeight);
        }

        private void DrawMap(float width)
        {
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
            DrawScore(width);

            // The path between rounds: gold up to the newest open round, grey after it.
            for (int i = 0; i < RoundProgress.Count - 1; i++)
                DrawPath(RoundBox(i, width), RoundBox(i + 1, width), RoundProgress.IsOpen(i + 1) ? pathOn : pathOff);

            for (int i = 0; i < RoundProgress.Count; i++)
                DrawRound(i, RoundBox(i, width));

            float bx = (width - 420) / 2;
            if (Sfx.Button(new Rect(bx, 446, 200, 40), Localization.Get("map_start", "В бой!"), buttonStyle))
                StartRound(selected);
            if (Sfx.Button(new Rect(bx + 220, 446, 200, 40), Localization.Get("btn_back", "Назад"), buttonStyle))
                page = Page.Title;
            GUI.Label(new Rect(0, 496, width, 30), "← → ↑ ↓ — выбрать раунд   ·   Enter — начать   ·   Esc — назад", hintStyle);
        }

        // Total score over all played rounds: Nutcracker on the left, Mouse King on the right.
        private void DrawScore(float width)
        {
            int player = RoundProgress.TotalPlayer, kingTotal = RoundProgress.TotalKing;
            float cx = width / 2;
            GUI.Label(new Rect(0, 14, width, 24), Localization.Get("map_score_title", "Общий счёт с Мышиным королём"), nameStyle);
            if (nutcracker) GUI.DrawTexture(new Rect(cx - 190, 40, 48, 48), nutcracker);
            if (king) GUI.DrawTexture(new Rect(cx + 142, 40, 48, 48), king);

            var lead = new Color(0.94f, 0.75f, 0.24f);
            var behind = new Color(0.8f, 0.85f, 0.95f);
            scoreStyle.normal.textColor = player >= kingTotal ? lead : behind;
            GUI.Label(new Rect(cx - 140, 42, 110, 44), player.ToString(), scoreStyle);
            GUI.Label(new Rect(cx - 30, 42, 60, 44), ":", titleStyle);
            scoreStyle.normal.textColor = kingTotal > player ? lead : behind;
            GUI.Label(new Rect(cx + 30, 42, 110, 44), kingTotal.ToString(), scoreStyle);
            GUI.Label(new Rect(0, 90, width, 20),
                player > kingTotal ? Localization.Get("map_score_ahead", "Щелкунчик впереди")
                : player < kingTotal ? Localization.Get("map_score_behind", "Король впереди — обгони его!")
                : Localization.Get("map_score_even", "Пока ничья"), smallStyle);
        }

        private static void DrawPath(Rect from, Rect to, Texture2D dot)
        {
            Vector2 a = from.center, b = to.center;
            bool sameRow = Mathf.Approximately(a.y, b.y);
            // Dots only in the gap between the boxes.
            Vector2 start = sameRow ? new Vector2(a.x + Mathf.Sign(b.x - a.x) * Node / 2, a.y) : new Vector2(a.x, from.yMax);
            Vector2 end = sameRow ? new Vector2(b.x - Mathf.Sign(b.x - a.x) * Node / 2, b.y) : new Vector2(b.x, to.y);
            float length = Vector2.Distance(start, end);
            for (float d = 4; d < length - 3; d += 8)
            {
                var p = Vector2.Lerp(start, end, d / length);
                GUI.DrawTexture(new Rect(p.x - 2, p.y - 2, 4, 4), dot);
            }
        }

        private void DrawRound(int round, Rect box)
        {
            bool open = RoundProgress.IsOpen(round);
            bool final = RoundProgress.IsFinal(round);

            if (round == selected)
                GUI.DrawTexture(new Rect(box.x - 3, box.y - 3, box.width + 6, box.height + 6), frame);
            GUI.DrawTexture(box, open ? panel : panelLocked);
            if (open && GUI.Button(box, GUIContent.none, GUIStyle.none))
                selected = round;

            // Who waits in the room: a gift in the rooms, the Mouse King in the final.
            var icon = final ? king : gift;
            var old = GUI.color;
            GUI.color = open ? Color.white : new Color(1, 1, 1, 0.35f);
            if (icon) GUI.DrawTexture(new Rect(box.center.x - 16, box.y + 6, 32, 32), icon, ScaleMode.ScaleToFit);
            GUI.color = old;

            string label = final ? Localization.Get("map_final", "Финал")
                : string.Format(Localization.Get("map_round", "Раунд {0}"), round + 1);
            GUI.Label(new Rect(box.x, box.y + 38, box.width, 18), label, smallStyle);
            GUI.Label(new Rect(box.x, box.y + 54, box.width, 20), RoomName(round), nameStyle);

            if (!open)
            {
                GUI.Label(new Rect(box.x, box.y + 78, box.width, 18), Localization.Get("map_locked", "Закрыто"), smallStyle);
            }
            else
            {
                if (star)
                {
                    int got = RoundProgress.Stars(round);
                    for (int s = 0; s < 3; s++)
                    {
                        GUI.color = s < got ? Color.white : new Color(0.25f, 0.27f, 0.35f, 1f);
                        GUI.DrawTexture(new Rect(box.center.x - 26 + s * 18, box.y + 76, 16, 16), star);
                    }
                    GUI.color = old;
                }
                // Round result: Nutcracker : King, gold when the Nutcracker won.
                if (RoundProgress.WasPlayed(round))
                {
                    var style = RoundProgress.Won(round) ? wonStyle : smallStyle;
                    GUI.Label(new Rect(box.x, box.y + 92, box.width, 18),
                        RoundProgress.PlayerScore(round) + " : " + RoundProgress.KingScore(round), style);
                }
            }

            // The Nutcracker stands above the round that will start.
            if (round == selected && nutcracker)
                GUI.DrawTexture(new Rect(box.center.x - 20, box.y - 42, 40, 40), nutcracker);
        }

        // Rounds 1–9 go through the three rooms in turn, the final is under the tree.
        internal static string RoomName(int round)
        {
            int room = RoundProgress.IsFinal(round) ? 4 : round % 3 + 1;
            return Localization.Get("room_" + room, "Комната " + room);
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
            wonStyle = new GUIStyle(smallStyle) { fontStyle = FontStyle.Bold };
            wonStyle.normal.textColor = new Color(0.94f, 0.75f, 0.24f);
            scoreStyle = new GUIStyle(titleStyle) { fontSize = 36 };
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
