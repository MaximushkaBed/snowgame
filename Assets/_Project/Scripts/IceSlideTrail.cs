using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(GridMovement), typeof(SpriteRenderer))]
    public sealed class IceSlideTrail : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float lifetime = 0.12f;
        [SerializeField, Min(1)] private int widthInPixels = 3;
        [SerializeField] private Vector2 footOffset = new Vector2(0f, 0.125f);
        [SerializeField] private Color color = new Color32(208, 247, 255, 220);

        private GridMovement movement;
        private TrailRenderer trail;
        private float fadeEnd;

        private void Awake()
        {
            movement = GetComponent<GridMovement>();
            var character = GetComponent<SpriteRenderer>();
            var glint = new GameObject("Ice Glint");
            glint.transform.SetParent(transform, false);
            trail = glint.AddComponent<TrailRenderer>();
            trail.emitting = false;
            trail.enabled = false;
            trail.sharedMaterial = character.sharedMaterial;
            trail.sortingLayerID = character.sortingLayerID;
            trail.sortingOrder = character.sortingOrder - 1;
            trail.minVertexDistance = 1f / character.sprite.pixelsPerUnit;
        }

        private void LateUpdate()
        {
            bool sliding = movement.IsSliding;
            if (sliding && !trail.emitting)
            {
                trail.enabled = true;
                trail.Clear();
                trail.transform.localPosition = footOffset;
                trail.time = lifetime;
                trail.startWidth = widthInPixels * trail.minVertexDistance;
                trail.endWidth = 0f;
                trail.startColor = color;
                trail.endColor = new Color(color.r, color.g, color.b, 0f);
                trail.emitting = true;
            }
            else if (!sliding && trail.emitting)
            {
                trail.emitting = false;
                fadeEnd = Time.time + trail.time;
            }
            else if (!sliding && trail.enabled && Time.time >= fadeEnd)
            {
                ClearTrail();
            }
        }

        private void OnDisable() => ClearTrail();

        private void ClearTrail()
        {
            trail.emitting = false;
            trail.Clear();
            trail.enabled = false;
        }
    }
}
