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

        [SerializeField, Min(0)] private int lowThreshold = 10;
        [SerializeField] private Color lowColor = new Color32(146, 50, 60, 255);
        [SerializeField] private Color normalColor = new Color32(53, 77, 104, 255);

        private void Start() => Refresh();

        private void OnEnable()
        {
            supply.Collected += Refresh;
            if (didStart) Refresh();
        }

        private void OnDisable() => supply.Collected -= Refresh;

        private void Refresh()
        {
            counter.SetText("{0}/{1}", supply.Amount, supply.Capacity);
            fill.anchorMax = new Vector2((float)supply.Amount / supply.Capacity, 1);
            track.color = supply.Amount < lowThreshold ? lowColor : normalColor;
        }
    }
}
