using UnityEngine;
using UnityEngine.InputSystem;

namespace SnowGame
{
    // Start screen and round map. Shown once when the game launches and again from the pause menu.
    // Title: picture, game name, Play and Quit. Play opens the map: three rounds in a row,
    // the score of wins against the Mouse King, stars and the score of each played round,
    // a lock on the closed ones, the Nutcracker above the chosen round.
    // The room stays frozen behind (time scale 0) until a round starts.
    public sealed class TitleScreen : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;

        private enum Page { Title, Map }

        private static TitleScreen instance;

        private Page page;
        private int selected;
        private Texture2D picture, dim, gold, strip, shade, panel, panelLocked, frame, star, nutcracker, king, gift, pathOn, pathOff;
        private GUIStyle titleStyle, hintStyle, quitStyle, buttonStyle, nameStyle, smallStyle, wonStyle, scoreStyle;

        public static bool IsOpen => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => Open(Page.Title);

        // Called from the pause menu and from the end of a round.
        public static void OpenMap() => Open(Page.Map);

        // Called from the end screen after the final.
        public static void OpenTitle() => Open(Page.Title);

        private static void Open(Page start)
        {
            if (instance) return;
            instance = new GameObject("TitleScreen").AddComponent<TitleScreen>();
            instance.page = start;
            instance.selected = start == Page.Map ? RoundProgress.Current : RoundProgress.Opened - 1;
        }

        private void Awake()
        {
            picture = Resources.Load<Texture2D>("UI/title_screen"); // a painting: smooth, not pixel
            dim = Solid(new Color(0.06f, 0.07f, 0.16f, 0.6f));
            gold = Solid(new Color(0.96f, 0.78f, 0.3f));
            strip = Solid(new Color(0.03f, 0.04f, 0.1f, 0.65f));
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
            RoundSession.Flow.ShowMenu();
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
            Sfx.Play("ui_start");
            MusicPlayer.Play(MusicPlayer.ForRound(round));
            instance = null;
            Destroy(gameObject);
            // The room is loaded fresh so the round starts from zero with the chosen round's rules.
            // Every round uses the current room for now; when rooms get their own scenes, load them here.
            RoundSession.ReloadRoom();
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

        // Buttons drawn in the title picture, in its own pixels (the picture is 1672×941).
        private static readonly Rect PlayArea = new Rect(600, 682, 475, 146);
        private static readonly string[] Languages = { "kk", "ru", "en" };
        private static readonly string[] LanguageLabels = { "ҚАЗ", "РУС", "ENG" };
        private static readonly Rect[] LanguageAreas =
        {
            new Rect(1336, 33, 92, 57), new Rect(1440, 33, 92, 57), new Rect(1543, 33, 93, 57)
        };
        private const int DrawnLanguage = 1; // РУС is lit in the picture itself

        // The title, PLAY and the language buttons are part of the picture; clicks land on them.
        private void DrawTitle(float width)
        {
            if (!picture)
            {
                // Without the picture the screen still works with plain buttons.
                GUI.Label(new Rect(0, 150, width, 50), Localization.Get("game_title", "Щелкунчик: Снежная оборона"), titleStyle);
                if (Sfx.Button(new Rect((width - 200) / 2, 300, 200, 44), Localization.Get("menu_play", "Играть"), buttonStyle))
                    page = Page.Map;
            }
            else
            {
                var playRect = PictureToScreen(PlayArea, width);
                if (PictureButton(PlayArea, playRect))
                {
                    Sfx.Play("ui_start");
                    page = Page.Map;
                }
                DrawLanguages(width);
            }

            GUI.DrawTexture(new Rect(0, ReferenceHeight - 32, width, 32), strip);
            if (Sfx.Button(new Rect(8, ReferenceHeight - 29, 140, 26), Localization.Get("btn_quit", "Выйти из игры"), quitStyle))
                PauseMenu.QuitGame();
            GUI.Label(new Rect(0, ReferenceHeight - 32, width, 32),
                Localization.Get("hint_title_keys", "Enter — играть   ·   WASD — ходить   ·   Esc — пауза"), hintStyle);
        }

        private void DrawLanguages(float width)
        {
            // In a narrow window the corner of the picture is cut off: then plain buttons stand in its place.
            bool drawnVisible = PictureToScreen(LanguageAreas[2], width).xMax <= width;
            if (!drawnVisible)
            {
                // Cover what is left of the drawn buttons so the two sets do not overlap.
                var first = PictureToScreen(LanguageAreas[0], width);
                float coverLeft = Mathf.Min(first.x - 6, width - 3 * 58 - 14);
                GUI.DrawTexture(new Rect(coverLeft, 0, width - coverLeft, first.yMax + 8), panel);
            }
            for (int i = 0; i < Languages.Length; i++)
            {
                bool chosen = Localization.Language == Languages[i];
                Rect rect = drawnVisible ? PictureToScreen(LanguageAreas[i], width)
                    : new Rect(width - 3 * 58 - 8 + i * 58, 8, 52, 30);
                bool clicked;
                if (drawnVisible)
                {
                    // The picture lights РУС; when another language is chosen, it is dimmed and the chosen one framed.
                    if (i == DrawnLanguage && !chosen) GUI.DrawTexture(rect, dim);
                    clicked = PictureButton(LanguageAreas[i], rect);
                }
                else
                {
                    clicked = GUI.Button(rect, LanguageLabels[i], chosen ? buttonStyle : quitStyle);
                }
                if (chosen) Outline(rect, gold, 2);
                if (clicked && !chosen)
                {
                    Sfx.Play("ui_click", 0.7f);
                    Localization.Language = Languages[i];
                }
            }
        }

        // Where a spot of the picture lands on screen; the picture covers the window and is cut evenly at the edges.
        private Rect PictureToScreen(Rect area, float width)
        {
            float scale = Mathf.Max(width / picture.width, ReferenceHeight / picture.height);
            float left = (width - picture.width * scale) / 2, top = (ReferenceHeight - picture.height * scale) / 2;
            return new Rect(left + area.x * scale, top + area.y * scale, area.width * scale, area.height * scale);
        }

        // An invisible button over a part of the picture: under the mouse that part grows a little.
        private bool PictureButton(Rect area, Rect rect)
        {
            if (rect.Contains(Event.current.mousePosition))
            {
                var grown = new Rect(rect.x - rect.width * 0.03f, rect.y - rect.height * 0.03f, rect.width * 1.06f, rect.height * 1.06f);
                var uv = new Rect(area.x / picture.width, 1f - area.yMax / picture.height,
                    area.width / picture.width, area.height / picture.height);
                GUI.DrawTextureWithTexCoords(grown, picture, uv);
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static void Outline(Rect r, Texture2D color, float t)
        {
            GUI.DrawTexture(new Rect(r.x - t, r.y - t, r.width + 2 * t, t), color);
            GUI.DrawTexture(new Rect(r.x - t, r.yMax, r.width + 2 * t, t), color);
            GUI.DrawTexture(new Rect(r.x - t, r.y, t, r.height), color);
            GUI.DrawTexture(new Rect(r.xMax, r.y, t, r.height), color);
        }

        // The rounds stand in one row, left to right, joined by a dotted path.
        private const float Node = 96f, NodeHeight = 112f, Gap = 72f, RowTop = 236f;

        private static Rect RoundBox(int round, float width)
        {
            float left = (width - (RoundProgress.Count * Node + (RoundProgress.Count - 1) * Gap)) / 2;
            return new Rect(left + round * (Node + Gap), RowTop, Node, NodeHeight);
        }

        private void DrawMap(float width)
        {
            // The title art shows its own lettering and PLAY; a deep shade keeps them from fighting the map.
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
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
            GUI.Label(new Rect(0, 496, width, 30), Localization.Get("hint_map_keys", "← → — выбрать раунд   ·   Enter — начать   ·   Esc — назад"), hintStyle);
        }

        // Score of wins against the Mouse King: rounds won by each side, the total points under it.
        private void DrawScore(float width)
        {
            int wins = RoundProgress.PlayerWins, kingWins = RoundProgress.KingWins;
            int points = RoundProgress.TotalPlayer, kingPoints = RoundProgress.TotalKing;
            float cx = width / 2;
            GUI.Label(new Rect(0, 24, width, 24), Localization.Get("map_wins_title", "Счёт побед"), nameStyle);
            if (nutcracker) GUI.DrawTexture(new Rect(cx - 200, 52, 64, 64), nutcracker);
            if (king) GUI.DrawTexture(new Rect(cx + 136, 52, 64, 64), king);

            var lead = new Color(0.94f, 0.75f, 0.24f);
            var behind = new Color(0.8f, 0.85f, 0.95f);
            scoreStyle.normal.textColor = wins >= kingWins ? lead : behind;
            GUI.Label(new Rect(cx - 140, 54, 110, 60), wins.ToString(), scoreStyle);
            GUI.Label(new Rect(cx - 30, 54, 60, 60), ":", titleStyle);
            scoreStyle.normal.textColor = kingWins > wins ? lead : behind;
            GUI.Label(new Rect(cx + 30, 54, 110, 60), kingWins.ToString(), scoreStyle);

            GUI.Label(new Rect(0, 118, width, 20),
                string.Format(Localization.Get("map_points", "Очки: {0} : {1}"), points, kingPoints), smallStyle);
            // Who leads: by wins first, by points when the wins are equal.
            int leader = wins != kingWins ? wins - kingWins : points - kingPoints;
            GUI.Label(new Rect(0, 140, width, 20),
                leader > 0 ? Localization.Get("map_score_ahead", "Щелкунчик впереди")
                : leader < 0 ? Localization.Get("map_score_behind", "Король впереди — обгони его!")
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
            scoreStyle = new GUIStyle(titleStyle) { fontSize = 52 };
            buttonStyle = PauseMenu.RedButton();
            quitStyle = new GUIStyle(buttonStyle) { fontSize = 12 };
            quitStyle.normal.background = Solid(new Color(0.1f, 0.12f, 0.24f, 0.9f));
            quitStyle.hover.background = Solid(new Color(0.2f, 0.23f, 0.4f, 0.95f));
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
