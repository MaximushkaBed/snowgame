using TMPro;
using UnityEngine;

namespace SnowGame
{
    [ExecuteAlways]
    public sealed class RoundClock : MonoBehaviour
    {
        [SerializeField] private TMP_Text digits;
        [SerializeField] private Color normal = new Color(1f, 0.91f, 0.68f);
        [SerializeField] private Color warning = new Color(1f, 0.52f, 0.45f);
        private int shown = -1;

        internal void Display(int seconds, bool urgent)
        {
            digits.color = urgent ? warning : normal;
            if (shown == seconds) return;
            digits.text = $"{seconds / 60}:{seconds % 60:00}";
            shown = seconds;
        }
    }
}
