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
        [SerializeField, Min(0.01f)] private float secondsPerSlideCell = 0.14f;
        [SerializeField] private Sprite upSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private Sprite leftSprite;
        [SerializeField] private Sprite rightSprite;

        private PlayerInput input;
        private SpriteRenderer character;
        private AudioSource audioSource;
        private Vector2Int previousAxes;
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
            Vector2Int previous = previousAxes;
            previousAxes = axes;
            if (isSliding || !context.performed || context.control is ButtonControl button && !button.isPressed)
                return;

            if (axes.x != 0 && axes.x != previous.x)
                Step(new Vector3Int(axes.x, 0, 0), axes.x > 0 ? rightSprite : leftSprite);
            else if (axes.y != 0 && axes.y != previous.y)
                Step(new Vector3Int(0, axes.y, 0), axes.y > 0 ? upSprite : downSprite);
        }

        private void Step(Vector3Int direction, Sprite facing)
        {
            character.sprite = facing;
            Vector3Int current = floor.WorldToCell(transform.position);
            Vector3Int next = current + direction;
            if (!CanEnter(next))
                return;

            // Keep the feet at their original offset inside the cell.
            transform.position += floor.GetCellCenterWorld(next) - floor.GetCellCenterWorld(current);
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
            } while (IsIce(cell) && CanEnter(cell + direction));

            isSliding = false;
        }
    }
}
