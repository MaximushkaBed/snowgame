using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(PlayerInput), typeof(SpriteRenderer), typeof(AudioSource))]
    public sealed class GridMovement : MonoBehaviour
    {
        [Header("Board")]
        [SerializeField] private Tilemap floor;
        [SerializeField] private Tilemap snowBlocks;
        [SerializeField] private Tilemap surface;
        [SerializeField] private TileBase iceTile;
        [SerializeField] private TileBase alternateIceTile;
        [Header("Movement")]
        [SerializeField] private AudioClip slideSound;
        [Tooltip("Seconds between walking steps while a direction is held.")]
        [SerializeField, Min(0.01f)] private float secondsPerStep = 0.16f;
        [Tooltip("Time to slide across one cell, in seconds.")]
        [SerializeField, Min(0.01f)] private float secondsPerSlideCell = 0.14f;
        [Header("Facing")]
        [SerializeField] private Sprite upSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private Sprite leftSprite;
        [SerializeField] private Sprite rightSprite;

        public event System.Action<Vector3Int> EnteredCell;

        private PlayerInput input;
        private SpriteRenderer character;
        private AudioSource audioSource;
        private readonly GridMoveInput moveInput = new GridMoveInput();
        public Vector3Int HeldDirection => moveInput.Direction;
        public bool IsSliding => isSliding;
        private float nextStepTime;
        private bool isSliding;
        private Vector3 lastCellPosition;

        private void Awake()
        {
            input = GetComponent<PlayerInput>();
            character = GetComponent<SpriteRenderer>();
            audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            input.onActionTriggered += OnInput;
        }

        private void OnDisable()
        {
            input.onActionTriggered -= OnInput;
            moveInput.Reset();
            if (isSliding)
            {
                StopAllCoroutines();
                transform.position = lastCellPosition;
                isSliding = false;
            }
        }

        private void OnInput(InputAction.CallbackContext context)
        {
            if (moveInput.ReadPress(context) && !isSliding && Time.timeScale > 0f)
                Step(HeldDirection);
        }

        private void Update()
        {
            if (!isSliding && HeldDirection != Vector3Int.zero && Time.time >= nextStepTime && Time.timeScale > 0f)
                Step(HeldDirection);
        }

        private void Step(Vector3Int direction)
        {
            nextStepTime = Time.time + secondsPerStep;
            if (direction.x != 0)
                character.sprite = direction.x > 0 ? rightSprite : leftSprite;
            else
                character.sprite = direction.y > 0 ? upSprite : downSprite;
            Vector3Int current = floor.WorldToCell(transform.position);
            Vector3Int next = current + direction;
            if (!CanEnter(next))
                return;

            // Keep the feet at their original offset inside the cell.
            transform.position += floor.GetCellCenterWorld(next) - floor.GetCellCenterWorld(current);
            EnteredCell?.Invoke(next);
            if (IsIce(next) && CanEnter(next + direction))
                StartCoroutine(Slide(next, direction));
        }

        private bool CanEnter(Vector3Int cell)
        {
            return floor.HasTile(cell) && !snowBlocks.HasTile(cell);
        }

        private bool IsIce(Vector3Int cell)
        {
            TileBase tile = surface.GetTile(cell);
            return tile && (tile == iceTile || tile == alternateIceTile);
        }

        private IEnumerator Slide(Vector3Int cell, Vector3Int direction)
        {
            isSliding = true;
            if (slideSound)
                audioSource.PlayOneShot(slideSound);

            do
            {
                Vector3Int next = cell + direction;
                lastCellPosition = transform.position;
                Vector3 destination = lastCellPosition + (floor.GetCellCenterWorld(next) - floor.GetCellCenterWorld(cell));
                float elapsed = 0f;
                while (elapsed < secondsPerSlideCell)
                {
                    yield return null;
                    elapsed += Time.deltaTime;
                    transform.position = Vector3.Lerp(lastCellPosition, destination, elapsed / secondsPerSlideCell);
                }
                transform.position = destination;
                cell = next;
                EnteredCell?.Invoke(cell);
            } while (IsIce(cell) && CanEnter(cell + direction));

            nextStepTime = Time.time + secondsPerStep;
            isSliding = false;
        }
    }
}
