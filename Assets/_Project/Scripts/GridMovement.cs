using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(PlayerInput), typeof(SpriteRenderer), typeof(AudioSource))]
    public sealed class GridMovement : MonoBehaviour
    {
        [SerializeField] private Tilemap floor;
        [SerializeField] private Tilemap snowBlocks;
        [SerializeField] private Tilemap surface;
        [SerializeField] private TileBase iceTile;
        [SerializeField] private TileBase alternateIceTile;
        [SerializeField] private AudioClip slideSound;
        [SerializeField, Min(0.01f)] private float secondsPerStep = 0.16f;
        [SerializeField, Min(0.01f)] private float secondsPerSlideCell = 0.14f;
        [SerializeField] private Sprite upSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private Sprite leftSprite;
        [SerializeField] private Sprite rightSprite;

        public event System.Action<Vector3Int> EnteredCell;

        private PlayerInput input;
        private SpriteRenderer character;
        private AudioSource audioSource;
        private Vector2Int previousAxes;
        private Vector3Int heldDirection;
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
            previousAxes = Vector2Int.zero;
            heldDirection = Vector3Int.zero;
            if (isSliding)
            {
                StopAllCoroutines();
                transform.position = lastCellPosition;
                isSliding = false;
            }
        }

        private void OnInput(InputAction.CallbackContext context)
        {
            if (context.action.name != "Move" || context.action.actionMap.name != "Player" || context.started)
                return;

            Vector2Int axes = Vector2Int.RoundToInt(context.ReadValue<Vector2>());
            if (axes == previousAxes)
                return;

            // The most recently pressed axis takes priority when two directions are held.
            bool horizontal = axes.x != 0 && (axes.y == 0 || axes.x != previousAxes.x);
            heldDirection = horizontal ? new Vector3Int(axes.x, 0, 0) : new Vector3Int(0, axes.y, 0);
            previousAxes = axes;
            if (!isSliding && Time.timeScale > 0f && heldDirection != Vector3Int.zero && context.performed &&
                !(context.control is ButtonControl button && !button.isPressed))
                Step(heldDirection);
        }

        private void Update()
        {
            if (!isSliding && heldDirection != Vector3Int.zero && Time.time >= nextStepTime && Time.timeScale > 0f)
                Step(heldDirection);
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
