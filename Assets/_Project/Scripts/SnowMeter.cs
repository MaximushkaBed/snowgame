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
        [SerializeField] private SnowballThrower thrower;
        [SerializeField] private TMP_Text throwHint;

        [SerializeField, Min(0)] private int lowThreshold = 10;
        [SerializeField] private Color lowColor = new Color32(146, 50, 60, 255);
        [SerializeField] private Color normalColor = new Color32(53, 77, 104, 255);

        private float warningUntil;

        private void Start() => Refresh();

        private void OnEnable()
        {
            supply.AmountChanged += Refresh;
            supply.SpendRejected += ShowWarning;
            if (didStart) Refresh();
        }

        private void OnDisable()
        {
            supply.AmountChanged -= Refresh;
            supply.SpendRejected -= ShowWarning;
        }

        private void ShowWarning()
        {
            warningUntil = Time.time + 0.7f;
            counter.SetText("<size=75%>Нужен снег!</size>");
            track.color = Color.red;
        }

        private void Update()
        {
            if (warningUntil > 0f && Time.time >= warningUntil)
                Refresh();
        }

        private void Refresh()
        {
            warningUntil = 0f;
            if (thrower && throwHint)
                throwHint.SetText("Пробел — снежок ({0})", thrower.Cost);
            counter.SetText("{0}/{1}", supply.Amount, supply.Capacity);
            fill.anchorMax = new Vector2((float)supply.Amount / supply.Capacity, 1);
            track.color = supply.Amount < lowThreshold ? lowColor : normalColor;
        }
    }
}
