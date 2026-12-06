using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowGame
{
    [ExecuteAlways]
    public sealed class SnowMeter : MonoBehaviour
    {
        [SerializeField] private SnowCollector supply;
        [SerializeField] private TMP_Text counter;
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image track;
        [SerializeField] private TMP_Text throwHint;

        [SerializeField, Min(0)] private int lowThreshold = 2;

        private float warningUntil;
        private RoundClock clock;

        private void Start()
        {
            if (!Application.IsPlaying(gameObject)) return;
            track.gameObject.SetActive(false);
            fill.gameObject.SetActive(false);
            Refresh();
        }

        private void OnEnable()
        {
            if (!Application.IsPlaying(gameObject)) return;
            supply.AmountChanged += Refresh;
            supply.SpendRejected += ShowWarning;
            if (didStart) Refresh();
        }

        private void OnDisable()
        {
            if (!supply) return;
            supply.AmountChanged -= Refresh;
            supply.SpendRejected -= ShowWarning;
        }

        private void ShowWarning()
        {
            warningUntil = Time.time + 0.7f;
            if (throwHint) throwHint.SetText(Localization.Get("ammo_low", "Мало снежков"));
            counter.color = new Color(1f, 0.52f, 0.45f);
        }

        private void Update()
        {
            if (!clock)
            {
                clock = GetComponentInChildren<RoundClock>(true);
                if (!clock)
                {
                    var prefab = Resources.Load<GameObject>("UI/RoundClock");
                    if (!prefab) return;
                    clock = Instantiate(prefab, transform, false).GetComponent<RoundClock>();
                    clock.name = "Round Clock";
                    clock.gameObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
                }
            }
            if (!Application.IsPlaying(gameObject))
            {
                int index = System.Array.IndexOf(RoundSession.Rooms, gameObject.scene.name);
                clock.gameObject.SetActive(true);
                int full = RoundBalance.Load().ForRound(Mathf.Max(0, index)).DurationSeconds;
                clock.Display(full, full, false);
                return;
            }
            bool visible = RoundReferee.ReadClock(out int seconds, out int duration, out bool urgent);
            if (clock.gameObject.activeSelf != visible) clock.gameObject.SetActive(visible);
            if (visible) clock.Display(seconds, duration, urgent);
            if (warningUntil > 0f && Time.time >= warningUntil)
                Refresh();
        }

        private void Refresh()
        {
            warningUntil = 0f;
            if (throwHint)
                throwHint.SetText(Localization.Get("ammo_name", "Снежки"));
            counter.SetText("× {0}", supply.Amount);
            counter.color = supply.Amount < lowThreshold ? new Color(1f, 0.65f, 0.5f) : Color.white;
        }
    }
}
