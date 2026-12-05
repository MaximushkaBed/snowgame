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
    // Creates itself and restarts with every scene load, so nothing has to be placed in the scene.
    public sealed class RoundReferee : MonoBehaviour
    {
        private const float ReferenceHeight = 552f;
        private const float RoundSeconds = 90f;
        private const float HurrySeconds = 10f;
        private const int HitPoints = 10, RescuePoints = 25, SavedGiftPoints = 20, StolenGiftPoints = 50;

        private static RoundReferee instance;

        private GiftPile pile;
        private int round, player, king, delivered, stars;
        private float timeLeft;
        private bool over, won;
        private GUIStyle hudStyle, titleStyle, textStyle, buttonStyle;
        private Texture2D shade, panel, strip, star;

        // True while the result panel is on screen: the pause menu stays closed then.
        public static bool IsOver => instance && instance.over;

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

        // A new room was loaded: the round chosen on the map starts from zero.
        private void Begin()
        {
            if (pile) pile.Changed -= OnGiftsChanged;
            pile = FindFirstObjectByType<GiftPile>();
            if (pile) pile.Changed += OnGiftsChanged;
            round = RoundProgress.Current;
            player = king = delivered = stars = 0;
            timeLeft = RoundSeconds;
            over = won = false;
            MouseRaider.SpeedScale = 1f + 0.1f * round; // round 10 mice run almost twice as fast
            MusicPlayer.SetTempo(1f);
        }

        private bool Running => pile && !over && !TitleScreen.IsOpen && Time.timeScale > 0f;

        private void OnMouseHit(bool hadGift)
        {
            if (!over) player += hadGift ? RescuePoints : HitPoints;
        }

        private void OnGiftsChanged()
        {
            if (over || !pile) return;
            king += (pile.Delivered - delivered) * StolenGiftPoints;
            delivered = pile.Delivered;
            if (delivered >= pile.Count) Finish();
        }

        private void Update()
        {
            if (over)
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && keyboard.enterKey.wasPressedThisFrame)
                {
                    if (won && !RoundProgress.IsFinal(round)) Play(round + 1);
                    else Play(round);
                }
                return;
            }
            if (!Running) return;

            timeLeft -= Time.deltaTime;
            if (timeLeft <= HurrySeconds) MusicPlayer.SetTempo(1.1f);
            if (timeLeft <= 0f) Finish();
        }

        private void Finish()
        {
            timeLeft = Mathf.Max(0f, timeLeft);
            int saved = pile.Count - pile.Delivered;
            player += saved * SavedGiftPoints;
            stars = saved == pile.Count ? 3 : saved * 2 >= pile.Count ? 2 : saved > 0 ? 1 : 0;
            won = player > king;
            over = true;
            RoundProgress.Finish(round, player, king, won ? stars : 0);

            Time.timeScale = 0f;
            AudioListener.pause = true;
            MusicPlayer.SetTempo(1f);
            MusicPlayer.SetPaused(true);
        }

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
            over = false;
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

            if (!over) DrawHud(width);
            else DrawResult(width);
        }

        // Top right: time left and the score of this round.
        private void DrawHud(float width)
        {
            var box = new Rect(width - 250, 8, 242, 28);
            GUI.DrawTexture(box, strip);
            int seconds = Mathf.CeilToInt(timeLeft);
            hudStyle.normal.textColor = timeLeft <= HurrySeconds ? new Color(1f, 0.45f, 0.45f) : Color.white;
            GUI.Label(new Rect(box.x + 8, box.y, 60, box.height), $"{seconds / 60}:{seconds % 60:00}", hudStyle);
            hudStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(box.x + 66, box.y, 170, box.height),
                $"{Localization.Get("hud_you", "Ты")} {player} : {king} {Localization.Get("hud_king", "Король")}", hudStyle);
        }

        private void DrawResult(float width)
        {
            GUI.DrawTexture(new Rect(0, 0, width, ReferenceHeight), shade);
            var box = new Rect((width - 340) / 2, 110, 340, 320);
            GUI.DrawTexture(box, panel);

            string title = !won ? Localization.Get("result_lost", "Король победил")
                : RoundProgress.IsFinal(round) ? Localization.Get("result_final", "Мышиный король повержен!")
                : Localization.Get("result_won", "Раунд выигран!");
            GUI.Label(new Rect(box.x, box.y + 16, box.width, 40), title, titleStyle);
            GUI.Label(new Rect(box.x, box.y + 64, box.width, 30),
                $"{Localization.Get("nut_name", "Щелкунчик")}  {player} : {king}  {Localization.Get("king_name", "Мышиный король")}", textStyle);
            GUI.Label(new Rect(box.x, box.y + 94, box.width, 24),
                string.Format(Localization.Get("result_gifts", "Спасено подарков: {0} из {1}"), pile.Count - pile.Delivered, pile.Count), textStyle);
            if (star)
            {
                var old = GUI.color;
                for (int s = 0; s < 3; s++)
                {
                    GUI.color = won && s < stars ? Color.white : new Color(0.25f, 0.27f, 0.35f, 1f);
                    GUI.DrawTexture(new Rect(box.center.x - 40 + s * 28, box.y + 122, 24, 24), star);
                }
                GUI.color = old;
            }

            float bx = box.x + 50, y = box.y + 160;
            if (won && !RoundProgress.IsFinal(round))
            {
                if (GUI.Button(new Rect(bx, y, 240, 40), Localization.Get("btn_next_round", "Следующий раунд"), buttonStyle))
                    Play(round + 1);
                y += 50;
            }
            if (GUI.Button(new Rect(bx, y, 240, 40), Localization.Get("btn_retry", "Ещё раз"), buttonStyle))
                Play(round);
            if (GUI.Button(new Rect(bx, y + 50, 240, 40), Localization.Get("btn_map", "Карта раундов"), buttonStyle))
                OpenMap();
        }

        private void EnsureStyles()
        {
            if (hudStyle != null) return;
            hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(0.94f, 0.75f, 0.24f);
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            textStyle.normal.textColor = Color.white;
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
