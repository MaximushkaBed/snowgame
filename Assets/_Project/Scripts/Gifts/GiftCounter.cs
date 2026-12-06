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
            for (int i = 0; i < icons.Length; i++)
            {
                var icon = new GameObject("Gift Icon").AddComponent<SpriteRenderer>();
                icon.transform.SetParent(transform, false);
                icon.transform.localPosition = Vector3.right * (i * 0.56f);
                icon.transform.localScale = Vector3.one * 0.55f;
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
                icons[i].enabled = state != GiftPile.Location.Stolen;
                icons[i].color = state == GiftPile.Location.Carried || state == GiftPile.Location.Dropped ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }
        }
    }
}
