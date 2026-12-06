using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SnowGame
{
    // Rules of one round and its score against the Mouse King.
    // Nutcracker: +10 for a hit, +25 if the mouse was carrying a gift, +20 for each gift left at the end.
    // Mouse King: +50 for every gift carried into a hole.
    // Final: the King comes out himself; a hit stuns him for +15 (+25 with a gift), 30 s before the end he rages.
    // The round ends when time runs out or all gifts are stolen. It is won if the Nutcracker has more points.
    // Stars: all gifts saved — 3, at least half — 2, at least one — 1.
    // Order on screen: card with the goal and hints → 3-2-1 «Вперёд!» → play → result.
    // Creates itself and restarts with every scene load, so nothing has to be placed in the scene.
    public sealed class RoundReferee : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;
        private const float CountdownStep = 0.8f;
        private const float GoSeconds = 0.7f;
        private const int HitPoints = 10, RescuePoints = 25, StolenGiftPoints = 50;
        // Final: the Mouse King himself. A hit stuns him: +15, or +25 if he drops a gift.
        private const int KingHitPoints = 15, KingRescuePoints = 25;
        private const float RageSeconds = 30f, RageSpeed = 1.3f, RageBannerSeconds = 2f;
        private const int RoundsWithHints = 1; // the first round explains the controls, later cards say what changed

        private static RoundReferee instance;

        private GiftPile pile;
        private int round, player, king, delivered;
        private RoundBalance balance;
        private RoundPacing pacing;
        private RoundResult result;
        private int beeps, lastTick, starsSounded;
        private float timeLeft, phaseStarted, goUntil;
        private bool allStolen, resultSounded;
        private MouseRaider mouseKing;
        private bool enraged;
        private float rageBannerUntil;
        private GUIStyle hudStyle, titleStyle, textStyle, hintStyle, footStyle, bigStyle, buttonStyle, finalTitleStyle, storyStyle;
        private Texture2D shade, panel, strip, star, fadeUp, victoryPicture, defeatPicture;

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
            victoryPicture = Resources.Load<Texture2D>("UI/final_victory"); // paintings: smooth, not pixel
            defeatPicture = Resources.Load<Texture2D>("UI/final_defeat");
        }

        private void OnEnable()
        {
            MouseRaider.Hit += OnMouseHit;
            MouseRaider.KingHit += OnKingHit;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (pile) pile.Changed += OnGiftsChanged;
        }

        private void OnDisable()
        {
            MouseRaider.Hit -= OnMouseHit;
            MouseRaider.KingHit -= OnKingHit;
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
            round = RoundProgress.Current;
            player = king = delivered = 0;
            result = null;
            pacing = balance.ForRound(round);
            timeLeft = pacing.DurationSeconds;
            allStolen = false;
            MouseRaider.SpeedScale = pacing.MouseSpeedMultiplier;
            MusicPlayer.SetTempo(1f);
            // In the final the Mouse King comes out of the hole himself. The room is fresh, so he is spawned anew.
            enraged = false;
            rageBannerUntil = 0f;
            mouseKing = pile && RoundProgress.IsFinal(round) ? MouseKing.Spawn() : null;
            RoundSession.Flow.RoomLoaded(pile, TitleScreen.IsOpen);
        }

        private float InPhase => Time.unscaledTime - phaseStarted;

        private void OnMouseHit(bool hadGift)
        {
            if (RoundSession.Flow.RunsGameplay) player += hadGift ? RescuePoints : HitPoints;
        }

        private void OnKingHit(bool hadGift)
        {
            if (RoundSession.Flow.RunsGameplay) player += hadGift ? KingRescuePoints : KingHitPoints;
        }

        private void OnGiftsChanged()
        {
            if (!RoundSession.Flow.RunsGameplay || !pile) return;
            king += (pile.Delivered - delivered) * StolenGiftPoints;
            delivered = pile.Delivered;
            if (delivered >= pile.Count)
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
                    if (!enter) break;
                    // After the final: a victory starts a new game, a defeat replays the final.
                    if (RoundProgress.IsFinal(round) && result.PlayerWon) NewGame();
                    else Play(result.PlayerWon ? round + 1 : round);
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
            lastTick = int.MaxValue;
            RoundSession.Flow.FinishCountdown();
        }

        private void UpdatePlaying()
        {
            if (Time.timeScale <= 0f) return; // paused
            timeLeft -= Time.deltaTime;
            if (mouseKing && !enraged && timeLeft <= RageSeconds)
            {
                enraged = true;
                mouseKing.Enrage(RageSpeed); // he laughs and turns red
                rageBannerUntil = Time.unscaledTime + RageBannerSeconds;
            }
            if (pacing.IsWarningActive(timeLeft))
            {
                MusicPlayer.SetTempo(1.1f);
                int second = Mathf.CeilToInt(timeLeft);
                if (second < lastTick && second > 0)
                {
                    Sfx.Play("timer_tick", 0.8f);
                    lastTick = second;
                }
            }
            if (timeLeft <= 0f)
            {
                Sfx.Play("whistle");
                Finish();
            }
        }

        private void Finish()
        {
            timeLeft = Mathf.Max(0f, timeLeft);
            result = new RoundResult(player, king, pile.Count, pile.Delivered);
            RoundProgress.Finish(round, result.PlayerScore, result.KingScore, result.Stars);
            RoundSession.Flow.FinishRound();
            phaseStarted = Time.unscaledTime;
            starsSounded = 0;
            resultSounded = false;

            MusicPlayer.SetTempo(1f);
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
                Sfx.Play("star_get");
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

        // Before the round: where we are, what to do, how points are given, and the controls.
        private void DrawCard(float width)
        {
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
            var box = new Rect((width - 460) / 2, 70, 460, 400);
            GUI.DrawTexture(box, panel);

            bool final = RoundProgress.IsFinal(round);
            string name = final ? Localization.Get("map_final", "Финал")
                : string.Format(Localization.Get("map_round", "Раунд {0}"), round + 1);
            GUI.Label(new Rect(box.x, box.y + 14, box.width, 40), name + " · " + TitleScreen.RoomName(round), titleStyle);

            float x = box.x + 24, w = box.width - 48, y = box.y + 62;
            y = Line(x, y, w, Localization.Get("hint_goal_king",
                "Не дай мышам унести подарки из-под ёлки и набери больше очков, чем Мышиный король."), textStyle, 44);
            y = Line(x, y, w, Localization.Get("hint_points",
                "Попадание +10 · мышь с подарком +25 · подарок под ёлкой в конце +20 · украденный подарок — королю +50"), hintStyle, 40);
            y += 6;

            if (round < RoundsWithHints)
            {
                y = Line(x, y, w, "• " + Localization.Get("hint_move", "Стрелки или WASD — ходить по клеткам"), hintStyle, 22);
                y = Line(x, y, w, "• " + Localization.Get("hint_collect", "Пройди по снегу, чтобы собрать его"), hintStyle, 22);
                y = Line(x, y, w, "• " + Localization.Get("hint_throw", "Пробел — бросить снежок в мышь"), hintStyle, 22);
                y = Line(x, y, w, "• " + Localization.Get("hint_drop", "Сбитая мышь роняет подарок — наступи на него, чтобы вернуть под ёлку"), hintStyle, 22);
                y = Line(x, y, w, "• " + Localization.Get("hint_ice", "Лёд скользкий: всё скользит до препятствия"), hintStyle, 22);
                Line(x, y, w, "• " + Localization.Get("hint_pause", "Esc — пауза"), hintStyle, 22);
            }
            else if (final)
            {
                y = Line(x, y, w, Localization.Get("hint_final", "Последний бой! Обгони Мышиного короля."), textStyle, 24);
                y = Line(x, y, w, "• " + Localization.Get("hint_king",
                    "Король сам выходит за подарками. Снежок оглушает его, и он роняет подарок: +15, с подарком +25."), hintStyle, 40);
                Line(x, y, w, "• " + Localization.Get("hint_king_rage",
                    "За 30 секунд до конца король приходит в ярость и бегает быстрее."), hintStyle, 22);
            }
            else if (pacing.FasterThanFirstRound)
            {
                Line(x, y, w, Localization.Get("hint_faster", "Мыши стали быстрее!"), textStyle, 24);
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

        // Top right: time left and the score of this round. Bottom: controls in the first rounds.
        private void DrawHud(float width)
        {
            var box = new Rect(width - 250, 8, 242, 28);
            GUI.DrawTexture(box, strip);
            int seconds = Mathf.CeilToInt(timeLeft);
            bool hurry = pacing.IsWarningActive(timeLeft);
            // In the last seconds the timer is red and pulses.
            hudStyle.normal.textColor = hurry ? new Color(1f, 0.45f, 0.45f) : Color.white;
            hudStyle.fontSize = hurry ? 15 + Mathf.RoundToInt(3f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI))) : 15;
            GUI.Label(new Rect(box.x + 8, box.y, 60, box.height), $"{seconds / 60}:{seconds % 60:00}", hudStyle);
            hudStyle.normal.textColor = Color.white;
            hudStyle.fontSize = 15;
            GUI.Label(new Rect(box.x + 66, box.y, 170, box.height),
                $"{Localization.Get("hud_you", "Ты")} {player} : {king} {Localization.Get("hud_king", "Король")}", hudStyle);
            // Under it: the score of wins over the rounds played before this one.
            var wins = new Rect(box.x, box.yMax + 2, box.width, 20);
            GUI.DrawTexture(wins, strip);
            GUI.Label(wins, WinsText(), footStyle);

            if (round < RoundsWithHints)
            {
                var bottom = new Rect(0, ReferenceHeight - 22, width, 22);
                GUI.DrawTexture(bottom, strip);
                GUI.Label(bottom, Localization.Get("hint_controls", "WASD — ходить · Пробел — снежок · Esc — пауза"), footStyle);
            }

            if (Time.unscaledTime < goUntil)
                DrawBigText(width, Localization.Get("countdown_go", "Вперёд!"), (goUntil - Time.unscaledTime) / GoSeconds, 1f);
            if (Time.unscaledTime < rageBannerUntil)
                DrawBigText(width, Localization.Get("king_rage", "Король в ярости!"),
                    Mathf.Clamp01((rageBannerUntil - Time.unscaledTime) / 0.5f), 0.6f);
        }

        private static string WinsText() => string.Format(Localization.Get("hud_wins", "Победы: {0} : {1}"),
            RoundProgress.PlayerWins, RoundProgress.KingWins);

        // The end of the whole game after the final: a full-screen picture of the victory or the defeat,
        // the story told over it, the score of the game and the way back.
        private void DrawFinal(float width)
        {
            bool won = result.PlayerWon;
            var picture = won ? victoryPicture : defeatPicture;
            if (picture) GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), picture, ScaleMode.ScaleAndCrop);
            else GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);

            // The picture fades in, then a dark band rises from the bottom to carry the text.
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

            float x = (width - 660) / 2;
            Shadowed(new Rect(x, 336, 660, 50), title, finalTitleStyle);
            Shadowed(new Rect(x, 386, 660, 48), story, storyStyle);
            Shadowed(new Rect(x, 434, 660, 22), string.Format(Localization.Get("final_score", "Победы {0} : {1}   ·   Очки {2} : {3}"),
                RoundProgress.PlayerWins, RoundProgress.KingWins, RoundProgress.TotalPlayer, RoundProgress.TotalKing), footStyle);
            GUI.color = old;
            if (shown < 1f) return;

            float bx = width / 2 - 210, y = 468;
            if (won)
            {
                if (Sfx.Button(new Rect(bx, y, 200, 42), Localization.Get("btn_new_game", "Новая игра"), buttonStyle))
                    NewGame();
            }
            else if (Sfx.Button(new Rect(bx, y, 200, 42), Localization.Get("btn_retry", "Ещё раз"), buttonStyle))
                Play(round);
            if (Sfx.Button(new Rect(bx + 220, y, 200, 42), Localization.Get("btn_menu", "В меню"), buttonStyle))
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

        // After the King is beaten the game starts over from the first room with a clean score.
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
                : RoundProgress.IsFinal(round) ? Localization.Get("result_final", "Мышиный король повержен!")
                : Localization.Get("round_won", "Комната отбита!");
            GUI.Label(new Rect(box.x, box.y + 16, box.width, 40), title, titleStyle);
            GUI.Label(new Rect(box.x, box.y + 64, box.width, 30),
                $"{Localization.Get("nut_name", "Щелкунчик")}  {result.PlayerScore} : {result.KingScore}  {Localization.Get("king_name", "Мышиный король")}", textStyle);
            GUI.Label(new Rect(box.x, box.y + 94, box.width, 24),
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
                    Localization.Get("result_tip", "Сбивай мышей, пока они несут подарок, — это +25."), footStyle);
            }

            // The score of wins already counts this round.
            GUI.Label(new Rect(box.x, box.y + 150, box.width, 22), WinsText(), footStyle);

            float bx = box.center.x - 120, y = box.y + 176;
            if (result.PlayerWon && !RoundProgress.IsFinal(round))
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
            if (hudStyle != null) return;
            hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(0.94f, 0.75f, 0.24f);
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            textStyle.normal.textColor = Color.white;
            hintStyle = new GUIStyle(textStyle) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
            hintStyle.normal.textColor = new Color(0.8f, 0.85f, 0.95f);
            footStyle = new GUIStyle(hintStyle) { alignment = TextAnchor.MiddleCenter };
            bigStyle = new GUIStyle(GUI.skin.label) { fontSize = 72, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            bigStyle.normal.textColor = Color.white;
            buttonStyle = PauseMenu.RedButton();
            finalTitleStyle = new GUIStyle(titleStyle) { fontSize = 38 };
            storyStyle = new GUIStyle(textStyle) { fontSize = 16 };
        }

        // Transparent at the top, dark at the bottom: the band under the text of the final screen.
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
