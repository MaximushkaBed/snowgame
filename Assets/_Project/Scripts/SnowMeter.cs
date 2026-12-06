using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnowGame
{
    public sealed class SnowMeter : MonoBehaviour
    {
        [SerializeField] private SnowCollector supply;
        [SerializeField] private TMP_Text counter;
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image track;
        [SerializeField] private TMP_Text throwHint;

        [SerializeField, Min(0)] private int lowThreshold = 2;

        private float warningUntil;

        private void Start()
        {
            track.gameObject.SetActive(false);
            fill.gameObject.SetActive(false);
            Refresh();
        }

        private void OnEnable()
        {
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
