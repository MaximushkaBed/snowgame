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
        [SerializeField, Min(1)] private int cost = 1;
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
        private MouseRoom room;
        private Camera boardCamera;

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

        private void Start()
        {
            boardCamera = Camera.main;
            room = floor.GetComponent<MouseRoom>();
            if (!room) return;
            var defences = gameObject.AddComponent<SnowDefences>();
            defences.Configure(floor, blocks, room.Art);
            room.Defences = defences;
        }

        private void Update()
        {
            if (!room || !RoundSession.Flow.RunsGameplay) return;
            var keys = Keyboard.current;
            bool toolsOpen = RoundProgress.Current > 0;
            var mouse = Mouse.current;
            if (mouse != null && boardCamera &&
                (mouse.leftButton.wasPressedThisFrame || (toolsOpen && mouse.rightButton.wasPressedThisFrame)))
            {
                Vector2 pointer = mouse.position.ReadValue();
                float depth = Vector3.Dot(transform.position - boardCamera.transform.position, boardCamera.transform.forward);
                Vector3Int target = floor.WorldToCell(boardCamera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, depth)));
                if (!floor.HasTile(target)) return;
                Vector3Int delta = target - floor.WorldToCell(transform.position);
                if (delta.x != 0 || delta.y != 0)
                    movement.Face(Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                        ? Vector3Int.right * System.Math.Sign(delta.x) : Vector3Int.up * System.Math.Sign(delta.y));
                Throw(toolsOpen && mouse.rightButton.wasPressedThisFrame);
            }
            else if (toolsOpen && keys != null &&
                (keys.leftShiftKey.wasPressedThisFrame || keys.rightShiftKey.wasPressedThisFrame))
                Throw(true);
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

            Throw(false);
        }

        private void Throw(bool rolling)
        {
            if (!supply.TrySpend(rolling ? 3 : cost))
            {
                if (emptySound) sound.PlayOneShot(emptySound);
                return;
            }

            Vector3Int direction = movement.FacingDirection;
            var projectile = new GameObject(rolling ? "Rolling Snowball" : "Snowball").AddComponent<SnowballFlight>();
            projectile.Launch(floor, blocks, floor.WorldToCell(transform.position), direction,
                rolling ? cellsPerSecond * 0.65f : cellsPerSecond, rolling ? room.Art.rollingBall : ball,
                character.sortingLayerID, character.sortingOrder + 1, splatSound, rolling);

            if (rolling) Sfx.Play("ball_roll");
            else if (throwSound) sound.PlayOneShot(throwSound);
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
