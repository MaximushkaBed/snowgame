using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(GridMovement), typeof(SpriteRenderer))]
    public sealed class GridWalkAnimation : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float stepPoseSeconds = 0.08f;
        [SerializeField] private Sprite upStep;
        [SerializeField] private Sprite downStep;
        [SerializeField] private Sprite leftStep;
        [SerializeField] private Sprite rightStep;

        private GridMovement movement;
        private SpriteRenderer character;
        private Sprite restPose;
        private Sprite stepPose;
        private float restTime;

        private void Awake()
        {
            movement = GetComponent<GridMovement>();
            character = GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => movement.Walked += ShowStep;

        private void OnDisable()
        {
            movement.Walked -= ShowStep;
            RestorePose();
        }

        private void ShowStep(Vector3Int direction)
        {
            restPose = character.sprite;
            if (direction.x != 0)
                stepPose = direction.x > 0 ? rightStep : leftStep;
            else
                stepPose = direction.y > 0 ? upStep : downStep;

            if (stepPose)
            {
                character.sprite = stepPose;
                restTime = Time.time + stepPoseSeconds;
            }
        }

        private void LateUpdate()
        {
            if (stepPose && Time.time >= restTime)
                RestorePose();
        }

        private void RestorePose()
        {
            // A turn or a slide may already have changed the facing sprite.
            if (stepPose && character.sprite == stepPose)
                character.sprite = restPose;
            stepPose = null;
        }
    }
}
