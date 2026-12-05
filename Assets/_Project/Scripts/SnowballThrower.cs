using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(SnowCollector), typeof(GridMovement), typeof(PlayerInput))]
    public sealed class SnowballThrower : MonoBehaviour
    {
        [SerializeField] private Tilemap floor;
        [SerializeField] private Tilemap blocks;
        [SerializeField, Min(1)] private int cost = 5;
        [SerializeField, Min(0.1f)] private float cellsPerSecond = 9f;
        [SerializeField] private Sprite ball;
        [SerializeField] private Sprite throwLeft;
        [SerializeField] private Sprite throwRight;
        [SerializeField, Min(0.01f)] private float poseSeconds = 0.14f;
        [SerializeField] private AudioClip throwSound;
        [SerializeField] private AudioClip splatSound;
        [SerializeField] private AudioClip emptySound;

        public int Cost => cost;

        private PlayerInput input;
        private SnowCollector supply;
        private GridMovement movement;
        private SpriteRenderer character;
        private AudioSource sound;
        private Sprite activePose;
        private float poseUntil;

        private void Awake()
        {
            input = GetComponent<PlayerInput>();
            supply = GetComponent<SnowCollector>();
            movement = GetComponent<GridMovement>();
            character = GetComponent<SpriteRenderer>();
            sound = GetComponent<AudioSource>();
            if (!floor || !blocks || !ball)
            {
                Debug.LogError("Assign the floor, blocks and snowball sprite on SnowballThrower.", this);
                enabled = false;
            }
        }

        private void OnEnable() => input.onActionTriggered += OnAction;

        private void OnDisable()
        {
            input.onActionTriggered -= OnAction;
            RestorePose();
        }

        private void OnAction(InputAction.CallbackContext action)
        {
            if (!action.performed || action.action.name != "ThrowSnowball" ||
                action.action.actionMap.name != "Player" || Time.timeScale <= 0f)
                return;

            if (!supply.TrySpend(cost))
            {
                if (emptySound) sound.PlayOneShot(emptySound);
                return;
            }

            Vector3Int direction = movement.FacingDirection;
            var projectile = new GameObject("Snowball").AddComponent<SnowballFlight>();
            projectile.Launch(floor, blocks, floor.WorldToCell(transform.position), direction,
                cellsPerSecond, ball, character.sortingLayerID, character.sortingOrder + 1, splatSound);

            if (throwSound) sound.PlayOneShot(throwSound);
            if (direction.x == 0) return;
            activePose = direction.x > 0 ? throwRight : throwLeft;
            if (activePose)
            {
                character.sprite = activePose;
                poseUntil = Time.time + poseSeconds;
            }
        }

        private void LateUpdate()
        {
            if (activePose && Time.time >= poseUntil)
                RestorePose();
        }

        private void RestorePose()
        {
            if (activePose && character.sprite == activePose)
                character.sprite = movement.FacingSprite;
            activePose = null;
        }
    }
}
