using System.Collections.Generic;
using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(GridMovement), typeof(SpriteRenderer))]
    public sealed class IceSlideTrail : MonoBehaviour
    {
        [SerializeField] private Sprite skidMark;
        [Tooltip("Distance behind the cell center, as a fraction of the skid mark length.")]
        [SerializeField, Range(0f, 1f)] private float rearOffset = 0.45f;
        [SerializeField, Min(0.01f)] private float lifetime = 0.85f;

        private sealed class Mark
        {
            public SpriteRenderer Renderer;
            public Vector3 Position;
            public float BornAt;
        }

        private readonly List<Mark> marks = new List<Mark>();
        private GridMovement movement;
        private SpriteRenderer character;

        private void Awake()
        {
            movement = GetComponent<GridMovement>();
            character = GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => movement.SlideCellStarted += LeaveMark;

        private void OnDisable()
        {
            movement.SlideCellStarted -= LeaveMark;
            foreach (var mark in marks)
                mark.Renderer.enabled = false;
        }

        private void LeaveMark(Vector3 center, Vector3Int direction)
        {
            if (!skidMark)
                return;

            var mark = GetFreeMark();
            mark.Position = center - (Vector3)direction * (skidMark.bounds.size.y * rearOffset);
            mark.BornAt = Time.time;
            // Rotate in the board plane, including a 180-degree turn for upward slides.
            float angle = Vector2.SignedAngle(Vector2.down, (Vector3)direction);
            mark.Renderer.transform.SetPositionAndRotation(mark.Position, Quaternion.Euler(0f, 0f, angle));
            mark.Renderer.sprite = skidMark;
            mark.Renderer.color = Color.white;
            mark.Renderer.enabled = true;
        }

        private Mark GetFreeMark()
        {
            foreach (var mark in marks)
                if (!mark.Renderer.enabled)
                    return mark;

            var obj = new GameObject("Ice Skid");
            obj.transform.SetParent(transform, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sortingLayerID = character.sortingLayerID;
            renderer.sortingOrder = character.sortingOrder - 1;
            var created = new Mark { Renderer = renderer };
            marks.Add(created);
            return created;
        }

        private void LateUpdate()
        {
            foreach (var mark in marks)
            {
                if (!mark.Renderer.enabled)
                    continue;

                float age = (Time.time - mark.BornAt) / lifetime;
                if (age >= 1f)
                {
                    mark.Renderer.enabled = false;
                    continue;
                }

                mark.Renderer.transform.position = mark.Position;
                mark.Renderer.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, age));
            }
        }
    }
}
