using UnityEngine;
using UnityEngine.InputSystem;

namespace SnowGame
{
    // Start screen and round map. Shown once when the game launches and again from the pause menu.
    // The map shows the three rooms, their stars and the next unlocked room.
    // The room stays frozen behind (time scale 0) until a round starts.
    public sealed class TitleScreen : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;

        private enum Page { Title, Map }

        private static TitleScreen instance;

        private Page page;
        private int selected;
        private Texture2D picture, cover, dim, gold, strip, shade, panel, panelLocked, frame, star, nutcracker, king, gift, pathOn, pathOff;
        private GUIStyle titleStyle, hintStyle, quitStyle, buttonStyle, nameStyle, smallStyle;

        public static bool IsOpen => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => Open(Page.Title);

        // Called from the pause menu and from the end of a round.
        public static void OpenMap() => Open(Page.Map);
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
            picture = Load("title_screen");
            cover = Resources.Load<Texture2D>("UI/title_cover");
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
            if (page == Page.Map && picture)
                GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), picture, ScaleMode.ScaleAndCrop);

            if (page == Page.Title) DrawTitle(width);
            else DrawMap(width);
        }

        // Buttons drawn in the title picture, in its own pixels (the picture is 1672×941).
        private static readonly Rect PlayArea = new Rect(600, 682, 475, 146);
        private static readonly string[] Languages = { "kk", "ru", "en" };
        private static readonly Rect[] LanguageAreas =
        {
            new Rect(1336, 33, 92, 57), new Rect(1440, 33, 92, 57), new Rect(1543, 33, 93, 57)
        };
        private const int DrawnLanguage = 1; // РУС is lit in the picture itself

        // The title, PLAY and the language buttons are part of the picture; clicks land on them.
        private void DrawTitle(float width)
        {
            if (!cover)
            {
                // Without the picture the screen still works with plain buttons.
                GUI.Label(new Rect(0, 150, width, 50), Localization.Get("game_title", "Щелкунчик: Снежная оборона"), titleStyle);
                if (Sfx.Button(new Rect((width - 200) / 2, 300, 200, 44), Localization.Get("menu_play", "Играть"), buttonStyle))
                    page = Page.Map;
            }
            else
            {
                GUI.DrawTexture(PictureToScreen(new Rect(0, 0, 1672, 941), width), cover);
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
            if (Sfx.Button(new Rect(width - 148, ReferenceHeight - 29, 140, 26),
                Localization.Get(AudioListener.volume > 0 ? "menu_sound_on" : "menu_sound_off", "Звук"), quitStyle))
                Sfx.ToggleSound();
            GUI.Label(new Rect(150, ReferenceHeight - 32, Mathf.Max(0, width - 300), 32),
                Localization.Get("title_controls", "Enter — играть"), hintStyle);
        }

        private void DrawLanguages(float width)
        {
            for (int i = 0; i < Languages.Length; i++)
            {
                bool chosen = Localization.Language == Languages[i];
                Rect rect = PictureToScreen(LanguageAreas[i], width);
                if (i == DrawnLanguage && !chosen) GUI.DrawTexture(rect, dim);
                bool clicked = PictureButton(LanguageAreas[i], rect);
                if (chosen) Outline(rect, gold, 2);
                if (clicked && !chosen)
                {
                    Sfx.Play("ui_click", 0.7f);
                    Localization.SetLanguage(Languages[i]);
                }
            }
        }

        // Where a spot of the picture lands on screen; the complete painting fits inside the window.
        private Rect PictureToScreen(Rect area, float width)
        {
            float scale = Mathf.Min(width / 1672f, ReferenceHeight / 941f);
            float left = (width - 1672f * scale) / 2, top = (ReferenceHeight - 941f * scale) / 2;
            return new Rect(left + area.x * scale, top + area.y * scale, area.width * scale, area.height * scale);
        }

        // An invisible button over a part of the picture: under the mouse that part grows a little.
        private bool PictureButton(Rect area, Rect rect)
        {
            if (rect.Contains(Event.current.mousePosition))
            {
                var grown = new Rect(rect.x - rect.width * 0.03f, rect.y - rect.height * 0.03f, rect.width * 1.06f, rect.height * 1.06f);
                var uv = new Rect(area.x / 1672f, 1f - area.yMax / 941f,
                    area.width / 1672f, area.height / 941f);
                GUI.DrawTextureWithTexCoords(grown, cover, uv);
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

        private const float Node = 120f, NodeHeight = 112f, Gap = 32f;

        private static Rect RoundBox(int round, float width)
        {
            float left = (width - RoundProgress.Count * Node - (RoundProgress.Count - 1) * Gap) / 2;
            return new Rect(left + round * (Node + Gap), 218f, Node, NodeHeight);
        }

        private void DrawMap(float width)
        {
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
            GUI.Label(new Rect(0, 110, width, 44), Localization.Get("choose_room", "Выбери комнату"), titleStyle);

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
            GUI.Label(new Rect(0, 496, width, 30), Localization.Get("map_controls", "← → — выбор   ·   Enter — начать   ·   Esc — назад"), hintStyle);
        }

        private static void DrawPath(Rect from, Rect to, Texture2D dot)
        {
            Vector2 start = new Vector2(from.xMax, from.center.y);
            Vector2 end = new Vector2(to.x, to.center.y);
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

            }

            // The Nutcracker stands above the round that will start.
            if (round == selected && nutcracker)
                GUI.DrawTexture(new Rect(box.center.x - 20, box.y - 42, 40, 40), nutcracker);
        }

        internal static string RoomName(int round)
        {
            int room = RoundProgress.IsFinal(round) ? 4 : round + 1;
            return Localization.Get("room_" + room, "Комната " + room);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = DefenceArt.InterfaceFont,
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
