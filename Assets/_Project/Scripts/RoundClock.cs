using TMPro;
using UnityEngine;

namespace SnowGame
{
    [ExecuteAlways]
    public sealed class RoundClock : MonoBehaviour
    {
        [SerializeField] private TMP_Text digits;
        [SerializeField] private RectTransform remaining;
        [SerializeField] private UnityEngine.UI.Image barColor;
        [SerializeField] private Color normal = new Color(1f, 0.91f, 0.68f);
        [SerializeField] private Color warning = new Color(1f, 0.52f, 0.45f);
        private int shown = -1;

        private Canvas panel;

        private void Update()
        {
            if (!panel) panel = GetComponent<Canvas>();
            if (Application.IsPlaying(gameObject))
            {
                bool visible = RoundReferee.ReadClock(out int seconds, out int duration, out bool urgent);
                panel.enabled = visible;
                if (visible) Display(seconds, duration, urgent);
                return;
            }
            int index = System.Array.IndexOf(RoundSession.Rooms, gameObject.scene.name);
            if (index < 0) return;
            panel.enabled = true;
            int full = RoundBalance.Load().ForRound(index).DurationSeconds;
            Display(full, full, false);
        }

        private void Display(int seconds, int duration, bool urgent)
        {
            digits.color = barColor.color = urgent ? warning : normal;
            remaining.anchorMax = new Vector2(Mathf.Clamp01((float)seconds / duration), 0.5f);
            if (shown == seconds) return;
            digits.text = $"{seconds / 60}:{seconds % 60:00}";
            shown = seconds;
        }
    }
}
