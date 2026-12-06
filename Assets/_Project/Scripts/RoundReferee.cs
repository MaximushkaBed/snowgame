using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SnowGame
{
    // Rules of one round and its score against the Mouse King.
    // Nutcracker: +10 for a hit, +25 if the mouse was carrying a gift, +20 for each gift left at the end.
    // Mouse King: +50 for every gift carried into a hole.
    // The round ends when time runs out or all gifts are stolen. It is won if the Nutcracker has more points.
    // Stars: all gifts saved — 3, at least half — 2, at least one — 1.
    // Order on screen: card with the goal and hints → 3-2-1 «Вперёд!» → play → result.
    // Creates itself and restarts with every scene load, so nothing has to be placed in the scene.
    public sealed class RoundReferee : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;
        private const float RoundSeconds = 90f;
        private const float HurrySeconds = 10f;
        private const float CountdownStep = 0.8f;
        private const float GoSeconds = 0.7f;
        private const int HitPoints = 10, RescuePoints = 25, StolenGiftPoints = 50;
        private const int RoundsWithHints = 3; // the first three rounds remind the controls

        private enum Phase { Card, Countdown, Playing, Over }

        private static RoundReferee instance;

        private GiftPile pile;
        private Phase phase;
        private int round, player, king, delivered;
        private RoundResult result;
        private int beeps, lastTick, starsSounded;
        private float timeLeft, phaseStarted, goUntil;
        private bool allStolen, resultSounded;
        private GUIStyle hudStyle, titleStyle, textStyle, hintStyle, footStyle, bigStyle, buttonStyle;
        private Texture2D shade, panel, strip, star;

        // True while the round card, the countdown or the result is on screen: the pause menu stays closed then.
        public static bool HoldsScreen => instance && instance.pile && instance.phase != Phase.Playing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance) return;
            var host = new GameObject("RoundReferee");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<RoundReferee>();
            SceneManager.sceneLoaded += (_, _) => instance.Begin();
            instance.Begin();
        }

        private void Awake()
        {
            shade = Solid(new Color(0.05f, 0.07f, 0.14f, 0.72f));
            panel = Solid(new Color(0.11f, 0.16f, 0.29f, 1f));
            strip = Solid(new Color(0.05f, 0.07f, 0.14f, 0.6f));
            star = Resources.Load<Texture2D>("UI/map_star");
            if (star) star.filterMode = FilterMode.Point;
        }

        private void OnEnable() => MouseRaider.Hit += OnMouseHit;
        private void OnDisable() => MouseRaider.Hit -= OnMouseHit;

        // A new room was loaded: the round chosen on the map starts from zero with its card.
        private void Begin()
        {
            if (pile) pile.Changed -= OnGiftsChanged;
            pile = FindFirstObjectByType<GiftPile>();
            if (pile) pile.Changed += OnGiftsChanged;
            round = RoundProgress.Current;
            player = king = delivered = 0;
            result = null;
            timeLeft = RoundSeconds;
            allStolen = false;
            MouseRaider.SpeedScale = 1f + 0.1f * round; // round 10 mice run almost twice as fast
            MusicPlayer.SetTempo(1f);
            SetPhase(Phase.Card);
            // The room waits behind the card. While the start screen is open it keeps time frozen itself.
            if (pile && !TitleScreen.IsOpen) Time.timeScale = 0f;
        }

        private void SetPhase(Phase value)
        {
            phase = value;
            phaseStarted = Time.unscaledTime;
        }

        private float InPhase => Time.unscaledTime - phaseStarted;

        private void OnMouseHit(bool hadGift)
        {
            if (phase == Phase.Playing) player += hadGift ? RescuePoints : HitPoints;
        }

        private void OnGiftsChanged()
        {
            if (phase != Phase.Playing || !pile) return;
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
            if (!pile || TitleScreen.IsOpen) return;
            var keyboard = Keyboard.current;
            bool enter = keyboard != null && keyboard.enterKey.wasPressedThisFrame;

            switch (phase)
            {
                case Phase.Card:
                    if (enter) StartCountdown();
                    break;
                case Phase.Countdown:
                    UpdateCountdown();
                    break;
                case Phase.Playing:
                    UpdatePlaying();
                    break;
                case Phase.Over:
                    UpdateResultSounds();
                    if (enter) Play(result.PlayerWon && !RoundProgress.IsFinal(round) ? round + 1 : round);
                    break;
            }
        }

        private void StartCountdown()
        {
            SetPhase(Phase.Countdown);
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
            SetPhase(Phase.Playing);
            Time.timeScale = 1f;
        }

        private void UpdatePlaying()
        {
            if (Time.timeScale <= 0f) return; // paused
            timeLeft -= Time.deltaTime;
            if (timeLeft <= HurrySeconds)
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
            SetPhase(Phase.Over);
            starsSounded = 0;
            resultSounded = false;

            Time.timeScale = 0f;
            AudioListener.pause = true;
            MusicPlayer.SetTempo(1f);
            MusicPlayer.SetPaused(true);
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
            if (starsSounded < result.Stars && InPhase >= StarTime(starsSounded))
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
            Resume();
            MusicPlayer.Play(MusicPlayer.ForRound(next));
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OpenMap()
        {
            Resume();
            // Nothing to count until a round is picked and the room reloads.
            if (pile) pile.Changed -= OnGiftsChanged;
            pile = null;
            PauseMenu.CameFromPause = true; // the map then reloads the room for the chosen round
            TitleScreen.OpenMap();
        }

        private static void Resume()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            MusicPlayer.SetPaused(false);
        }

        private void OnGUI()
        {
            if (!pile || TitleScreen.IsOpen) return;
            EnsureStyles();
            float scale = Screen.height / ReferenceHeight;
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            switch (phase)
            {
                case Phase.Card: DrawCard(width); break;
                case Phase.Countdown: DrawCountdown(width); break;
                case Phase.Playing: DrawHud(width); break;
                case Phase.Over: DrawResult(width); break;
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
                y = Line(x, y, w, "• " + Localization.Get("hint_ice", "Лёд скользкий: всё скользит до препятствия"), hintStyle, 22);
                Line(x, y, w, "• " + Localization.Get("hint_pause", "Esc — пауза"), hintStyle, 22);
            }
            else if (final)
            {
                Line(x, y, w, Localization.Get("hint_final", "Последний бой! Обгони Мышиного короля."), textStyle, 24);
            }
            else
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
            bool hurry = timeLeft <= HurrySeconds;
            // In the last seconds the timer is red and pulses.
            hudStyle.normal.textColor = hurry ? new Color(1f, 0.45f, 0.45f) : Color.white;
            hudStyle.fontSize = hurry ? 15 + Mathf.RoundToInt(3f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI))) : 15;
            GUI.Label(new Rect(box.x + 8, box.y, 60, box.height), $"{seconds / 60}:{seconds % 60:00}", hudStyle);
            hudStyle.normal.textColor = Color.white;
            hudStyle.fontSize = 15;
            GUI.Label(new Rect(box.x + 66, box.y, 170, box.height),
                $"{Localization.Get("hud_you", "Ты")} {player} : {king} {Localization.Get("hud_king", "Король")}", hudStyle);

            if (round < RoundsWithHints)
            {
                var bottom = new Rect(0, ReferenceHeight - 22, width, 22);
                GUI.DrawTexture(bottom, strip);
                GUI.Label(bottom, Localization.Get("hint_controls", "WASD — ходить · Пробел — снежок · Esc — пауза"), footStyle);
            }

            if (Time.unscaledTime < goUntil)
                DrawBigText(width, Localization.Get("countdown_go", "Вперёд!"), (goUntil - Time.unscaledTime) / GoSeconds, 1f);
        }

        private void DrawResult(float width)
        {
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
