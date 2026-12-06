using UnityEngine;

namespace SnowGame
{
    public sealed class GiftCounter : MonoBehaviour
    {
        [SerializeField] private GiftPile pile;
        private SpriteRenderer[] icons;

        private void Start()
        {
            icons = new SpriteRenderer[pile.Count];
            float spacing = Mathf.Min(0.56f, 4.3f / Mathf.Max(1, icons.Length - 1));
            for (int i = 0; i < icons.Length; i++)
            {
                var icon = new GameObject("Gift Icon").AddComponent<SpriteRenderer>();
                icon.transform.SetParent(transform, false);
                icon.transform.localPosition = Vector3.right * (i * spacing);
                icon.transform.localScale = Vector3.one * Mathf.Min(0.55f, spacing);
                icon.sprite = pile.Icon(i);
                icon.sortingOrder = 12;
                icons[i] = icon;
            }
            Refresh();
        }

        private void OnEnable()
        {
            pile.Changed += Refresh;
            if (icons != null) Refresh();
        }

        private void OnDisable() => pile.Changed -= Refresh;

        private void Refresh()
        {
            if (icons == null) return;
            for (int i = 0; i < icons.Length; i++)
            {
                var state = pile.Status(i);
                icons[i].enabled = state != GiftLocation.Stolen;
                icons[i].color = (state == GiftLocation.WithMouse || state == GiftLocation.WithPlayer) ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }
        }
    }
}
