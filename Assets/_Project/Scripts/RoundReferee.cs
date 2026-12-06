using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SnowGame
{
    public sealed class RoundReferee : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;
        private const float CountdownStep = 0.8f;
        private const float GoSeconds = 0.7f;
        private static RoundReferee instance;

        private GiftPile pile;
        private int round;
        private RoundBalance balance;
        private RoundPacing pacing;
        private RoundResult result;
        private int beeps, starsSounded;
        private float timeLeft, phaseStarted, goUntil;
        private bool allStolen, resultSounded;
        private GUIStyle titleStyle, textStyle, hintStyle, footStyle, bigStyle, buttonStyle;
        private Texture2D shade, panel, strip, star, fadeUp, victoryPicture, defeatPicture;
        private GUIStyle finalTitleStyle, storyStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance) return;
            var host = new GameObject("RoundReferee");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<RoundReferee>();
            instance.Begin();
        }

        private void Awake()
        {
            balance = RoundBalance.Load();
            shade = Solid(new Color(0.05f, 0.07f, 0.14f, 0.72f));
            panel = Solid(new Color(0.11f, 0.16f, 0.29f, 1f));
            strip = Solid(new Color(0.05f, 0.07f, 0.14f, 0.6f));
            star = Resources.Load<Texture2D>("UI/map_star");
            if (star) star.filterMode = FilterMode.Point;
            fadeUp = FadeUp();
            victoryPicture = Resources.Load<Texture2D>("UI/final_victory");
            defeatPicture = Resources.Load<Texture2D>("UI/final_defeat");
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (pile) pile.Changed += OnGiftsChanged;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (pile) pile.Changed -= OnGiftsChanged;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Begin();

        // A new room was loaded: the round chosen on the map starts from zero with its card.
        private void Begin()
        {
            if (pile) pile.Changed -= OnGiftsChanged;
            pile = FindFirstObjectByType<GiftPile>();
            if (pile) pile.Changed += OnGiftsChanged;
            int sceneIndex = System.Array.IndexOf(RoundSession.Rooms, SceneManager.GetActiveScene().name);
            round = sceneIndex >= 0 ? sceneIndex : RoundProgress.Current;
            RoundProgress.Current = round;
            result = null;
            pacing = balance.ForRound(round);
            timeLeft = pacing.DurationSeconds;
            allStolen = false;
            MouseRaider.SpeedScale = pacing.MouseSpeedMultiplier;
            RoundSession.Flow.RoomLoaded(pile, TitleScreen.IsOpen);
        }

        private float InPhase => Time.unscaledTime - phaseStarted;

        internal static bool ReadClock(out int seconds, out int duration, out bool urgent)
        {
            duration = instance ? Mathf.Max(1, instance.pacing.DurationSeconds) : 1;
            seconds = instance ? Mathf.CeilToInt(instance.timeLeft) : 0;
            urgent = instance && instance.pacing.IsWarningActive(instance.timeLeft);
            var phase = RoundSession.Flow.Phase;
            return instance && instance.pile && (phase == RoundPhase.Playing || phase == RoundPhase.Paused || phase == RoundPhase.Countdown);
        }

        private void OnGiftsChanged()
        {
            if (!RoundSession.Flow.RunsGameplay || !pile) return;
            if (pile.Delivered >= pile.Count)
            {
                allStolen = true;
                Sfx.Play("king_laugh");
                Finish();
            }
        }

        private void Update()
        {
            if (!pile) return;
            var keyboard = Keyboard.current;
            bool enter = keyboard != null && keyboard.enterKey.wasPressedThisFrame;

            switch (RoundSession.Flow.Phase)
            {
                case RoundPhase.Card:
                    if (enter) StartCountdown();
                    break;
                case RoundPhase.Countdown:
                    UpdateCountdown();
                    break;
                case RoundPhase.Playing:
                    UpdatePlaying();
                    break;
                case RoundPhase.Result:
                    UpdateResultSounds();
                    if (enter)
                    {
                        if (result.PlayerWon && RoundProgress.IsFinal(round)) NewGame();
                        else Play(result.PlayerWon ? round + 1 : round);
                    }
                    break;
            }
        }

        private void StartCountdown()
        {
            RoundSession.Flow.StartCountdown();
            phaseStarted = Time.unscaledTime;
            beeps = 0;
        }

        // 3, 2, 1 with a beep each, then «Вперёд!» and the room comes alive.
        private void UpdateCountdown()
        {
            int step = (int)(InPhase / CountdownStep);
            if (step < 3)
            {
                if (beeps <= step)
                {
                    Sfx.Play("countdown_beep");
                    beeps = step + 1;
                }
                return;
            }
            Sfx.Play("countdown_go");
            goUntil = Time.unscaledTime + GoSeconds;
            RoundSession.Flow.FinishCountdown();
        }

        private void UpdatePlaying()
        {
            if (Time.timeScale <= 0f) return; // paused
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                Sfx.Play("whistle");
                Finish();
            }
        }

        private void Finish()
        {
            timeLeft = Mathf.Max(0f, timeLeft);
            result = new RoundResult(pile.Count, pile.Delivered);
            RoundProgress.Finish(round, result);
            RoundSession.Flow.FinishRound();
            phaseStarted = Time.unscaledTime;
            starsSounded = 0;
            resultSounded = false;
        }

        // After the whistle: the win or loss jingle, then the stars ring one by one.
        private void UpdateResultSounds()
        {
            if (!resultSounded && InPhase >= 0.6f)
            {
                resultSounded = true;
                bool final = RoundProgress.IsFinal(round);
                Sfx.Play(final ? (result.PlayerWon ? "victory" : "defeat") : (result.PlayerWon ? "round_win" : "round_lose"));
            }
            if (!RoundProgress.IsFinal(round) && starsSounded < result.Stars && InPhase >= StarTime(starsSounded))
            {
                if (starsSounded + 1 == result.Stars) Sfx.Play("star_get", 0.45f);
                starsSounded++;
            }
        }

        private static float StarTime(int index) => 1.4f + 0.4f * index;

        // Starts a round in a freshly loaded room; Begin() runs again after the load.
        private void Play(int next)
        {
            RoundProgress.Current = next;
            MusicPlayer.Play(MusicPlayer.ForRound(next));
            RoundSession.ReloadRoom();
        }

        private void OpenMap()
        {
            // Nothing to count until a round is picked and the room reloads.
            if (pile) pile.Changed -= OnGiftsChanged;
            pile = null;
            TitleScreen.OpenMap();
        }

        private void OnGUI()
        {
            if (!pile || RoundSession.Flow.Phase == RoundPhase.Menu || RoundSession.Flow.Phase == RoundPhase.Loading) return;
            EnsureStyles();
            float scale = Screen.height / ReferenceHeight;
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            switch (RoundSession.Flow.Phase)
            {
                case RoundPhase.Card: DrawCard(width); break;
                case RoundPhase.Countdown: DrawCountdown(width); break;
                case RoundPhase.Paused:
                case RoundPhase.Playing: DrawHud(width); break;
                case RoundPhase.Result: DrawResult(width); break;
            }
        }

        // Before the round: the room, the rescue objective and its controls.
        private void DrawCard(float width)
        {
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
            var box = new Rect((width - 460) / 2, 70, 460, 400);
            GUI.DrawTexture(box, panel);

            bool final = RoundProgress.IsFinal(round);
            string name = final ? Localization.Get("map_final", "Финал")
                : string.Format(Localization.Get("map_round", "Раунд {0}"), round + 1);
            GUI.Label(new Rect(box.x, box.y + 8, box.width, 40), name + " · " + TitleScreen.RoomName(round), titleStyle);
            GUI.Label(new Rect(box.x, box.y + 43, box.width, 22),
                string.Format(Localization.Get("hold_out", "Продержись {0} секунд"), pacing.DurationSeconds), footStyle);

            float x = box.x + 24, w = box.width - 48, y = box.y + 70;
            y = Line(x, y, w, Localization.Get("protect_gifts", "Сохрани хотя бы один подарок до звонка."), textStyle, 44);
            y = Line(x, y, w, Localization.Get("hint_rescue", "Подбери упавшую коробку и отнеси к ёлке."), hintStyle, 24);
            y += 2;

            y = Line(x, y, w, Localization.Get("hint_snowfall", "Собирай свежий снег там, где оседают снежинки."), hintStyle, 28);
            if (round == 0)
            {
                y = Line(x, y, w, Localization.Get("hint_move", "WASD или стрелки — движение"), hintStyle, 24);
                y = Line(x, y, w, Localization.Get("hint_throw", "Пробел — снежок"), hintStyle, 24);
                y = Line(x, y, w, Localization.Get("hint_collect", "Пройди по снегу, чтобы собрать его"), hintStyle, 24);
                Line(x, y, w, Localization.Get("hint_aim", "Щёлкни по клетке, чтобы бросить в её сторону."), hintStyle, 24);
            }
            else
            {
                y = Line(x, y, w, Localization.Get("hint_block_cost", "Q — преграда за 2 снежка"), hintStyle, 26);
                y = Line(x, y, w, Localization.Get("hint_roll_cost", "Shift — большой ком за 3 снежка"), hintStyle, 26);
                if (final) Line(x, y, w, Localization.Get("hint_boss", "Факельщики топят блоки. Ком оглушает короля на 3 секунды."), hintStyle, 40);
            }

            if (Sfx.Button(new Rect(box.center.x - 110, box.yMax - 66, 220, 44), Localization.Get("map_start", "В бой!"), buttonStyle))
                StartCountdown();
            GUI.Label(new Rect(box.x, box.yMax - 20, box.width, 18), Localization.Get("hint_enter", "Enter — начать"), footStyle);
        }

        private static float Line(float x, float y, float width, string text, GUIStyle style, float height)
        {
            GUI.Label(new Rect(x, y, width, height), text, style);
            return y + height;
        }

        // Each number grows and fades during its step.
        private void DrawCountdown(float width)
        {
            float steps = InPhase / CountdownStep;
            int step = Mathf.Min(2, (int)steps);
            float t = Mathf.Clamp01(steps - step);
            DrawBigText(width, (3 - step).ToString(), 1f - 0.7f * t, 1f + 0.5f * t);
        }

        private void DrawBigText(float width, string text, float alpha, float size)
        {
            var oldColor = GUI.color;
            var oldMatrix = GUI.matrix;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            // The pivot is in window pixels, so it is scaled like the rest of the screen.
            var center = new Vector2(width / 2, ReferenceHeight / 2);
            GUIUtility.ScaleAroundPivot(Vector2.one * size, center * (Screen.height / ReferenceHeight));
            GUI.Label(new Rect(0, center.y - 50, width, 100), text, bigStyle);
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private void DrawHud(float width)
        {
            var bottom = new Rect(0, ReferenceHeight - 22, width, 22);
            GUI.DrawTexture(bottom, strip);
            string hint = round == 0 ? "controls_first" : "controls_tools";
            GUI.Label(bottom, Localization.Get(hint, ""), footStyle);

            if (Time.unscaledTime < goUntil)
                DrawBigText(width, Localization.Get("countdown_go", "Вперёд!"), (goUntil - Time.unscaledTime) / GoSeconds, 1f);
        }

        private void DrawFinal(float width)
        {
            bool won = result.PlayerWon;
            var picture = won ? victoryPicture : defeatPicture;
            if (picture) GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), picture, ScaleMode.ScaleAndCrop);
            else GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);

            // Fade in the caption over the full-screen painting.
            float shown = Mathf.Clamp01(InPhase / 0.8f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, shown);
            GUI.DrawTexture(new Rect(0, 230, width, ReferenceHeight - 230), fadeUp);

            string title = won ? Localization.Get("final_win_title", "Победа!")
                : Localization.Get("final_lose_title", "Мышиный король победил");
            string story = won
                ? Localization.Get("final_win_text", "Мышиный король бежал, подарки спасены. Вера Мари разрушила злые чары — ты снова прекрасный принц!")
                : Localization.Get("final_lose_text", "Подарки унесены в норы, а злые чары остались — ты так и остался деревянным Щелкунчиком. Но Мари всё ещё верит в тебя!");
            finalTitleStyle.normal.textColor = won ? new Color(0.98f, 0.8f, 0.3f) : new Color(0.75f, 0.82f, 1f);

            float textWidth = Mathf.Min(660, width - 24);
            float x = (width - textWidth) * 0.5f;
            bool complete = RoundProgress.TryCampaignGifts(out int saved, out int total);
            string summary = complete
                ? string.Format(Localization.Get("final_gifts", "За три комнаты спасено подарков: {0} из {1}"), saved, total)
                : string.Format(Localization.Get("final_room_gifts", "В финале спасено подарков: {0} из {1}"), result.SavedGifts, result.TotalGifts);
            Shadowed(new Rect(x, 320, textWidth, 54), title, finalTitleStyle);
            Shadowed(new Rect(x, 376, textWidth, 58), story, storyStyle);
            Shadowed(new Rect(x, 435, textWidth, 24), summary, footStyle);
            GUI.color = old;
            if (shown < 1f) return;

            float buttonWidth = Mathf.Min(200, (width - 36) * 0.5f);
            float bx = width * 0.5f - buttonWidth - 6, y = 468;
            if (won)
            {
                if (Sfx.Button(new Rect(bx, y, buttonWidth, 42), Localization.Get("btn_new_game", "Новая игра"), buttonStyle))
                    NewGame();
            }
            else if (Sfx.Button(new Rect(bx, y, buttonWidth, 42), Localization.Get("btn_retry", "Ещё раз"), buttonStyle))
                Play(round);
            if (Sfx.Button(new Rect(width * 0.5f + 6, y, buttonWidth, 42), Localization.Get("btn_menu", "В меню"), buttonStyle))
                OpenTitle();
        }

        private static void Shadowed(Rect rect, string text, GUIStyle style)
        {
            var color = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.8f * GUI.color.a);
            GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, style);
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        private void NewGame()
        {
            RoundProgress.ResetAll();
            Play(0);
        }

        private void OpenTitle()
        {
            if (pile) pile.Changed -= OnGiftsChanged;
            pile = null;
            TitleScreen.OpenTitle();
        }

        private void DrawResult(float width)
        {
            if (RoundProgress.IsFinal(round))
            {
                DrawFinal(width);
                return;
            }
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
            var box = new Rect((width - 360) / 2, 100, 360, 340);
            GUI.DrawTexture(box, panel);

            string title = !result.PlayerWon
                ? (allStolen ? Localization.Get("round_lost_gifts", "Мыши унесли все подарки")
                             : Localization.Get("round_lost", "Комната досталась королю"))
                : Localization.Get("round_won", "Комната отбита!");
            GUI.Label(new Rect(box.x, box.y + 16, box.width, 40), title, titleStyle);
            GUI.Label(new Rect(box.x, box.y + 72, box.width, 30),
                string.Format(Localization.Get("result_gifts", "Спасено подарков: {0} из {1}"), result.SavedGifts, result.TotalGifts), textStyle);

            if (result.PlayerWon && star)
            {
                var old = GUI.color;
                for (int s = 0; s < 3; s++)
                {
                    // Earned stars appear one by one, together with their sound.
                    bool lit = s < result.Stars && InPhase >= StarTime(s);
                    GUI.color = lit ? Color.white : new Color(0.25f, 0.27f, 0.35f, 1f);
                    GUI.DrawTexture(new Rect(box.center.x - 40 + s * 28, box.y + 124, 24, 24), star);
                }
                GUI.color = old;
            }
            else if (!result.PlayerWon)
            {
                // A loss tells what to do better next time.
                GUI.Label(new Rect(box.x + 20, box.y + 122, box.width - 40, 30),
                    Localization.Get("hint_rescue", "Подбери упавшую коробку и отнеси к ёлке."), footStyle);
            }

            float bx = box.center.x - 120, y = box.y + 176;
            if (result.PlayerWon)
            {
                if (Sfx.Button(new Rect(bx, y, 240, 40), Localization.Get("btn_next_round", "Следующий раунд"), buttonStyle))
                    Play(round + 1);
                y += 50;
            }
            if (Sfx.Button(new Rect(bx, y, 240, 40), Localization.Get("btn_retry", "Ещё раз"), buttonStyle))
                Play(round);
            if (Sfx.Button(new Rect(bx, y + 50, 240, 40), Localization.Get("btn_map", "Карта раундов"), buttonStyle))
                OpenMap();
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { font = DefenceArt.InterfaceFont, fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(0.94f, 0.75f, 0.24f);
            textStyle = new GUIStyle(GUI.skin.label) { font = DefenceArt.InterfaceFont, fontSize = 15, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            textStyle.normal.textColor = Color.white;
            hintStyle = new GUIStyle(textStyle) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
            hintStyle.normal.textColor = new Color(0.8f, 0.85f, 0.95f);
            footStyle = new GUIStyle(hintStyle) { alignment = TextAnchor.MiddleCenter };
            bigStyle = new GUIStyle(GUI.skin.label) { font = DefenceArt.InterfaceFont, fontSize = 72, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            bigStyle.normal.textColor = Color.white;
            buttonStyle = PauseMenu.RedButton();
            finalTitleStyle = new GUIStyle(titleStyle) { fontSize = 38 };
            storyStyle = new GUIStyle(textStyle) { fontSize = 16 };
        }

        private static Texture2D FadeUp()
        {
            var texture = new Texture2D(1, 64) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f; // row 0 is the bottom
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, t)); // solid below, fades out in the top part
                texture.SetPixel(0, y, new Color(0.03f, 0.04f, 0.1f, Mathf.Lerp(0.88f, 0f, fade)));
            }
            texture.Apply();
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
