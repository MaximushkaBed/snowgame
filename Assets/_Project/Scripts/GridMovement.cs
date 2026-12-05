using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(PlayerInput), typeof(SpriteRenderer))]
    public sealed class GridMovement : MonoBehaviour
    {
        [SerializeField] private Tilemap floor;
        [SerializeField] private Tilemap snowBlocks;
        [SerializeField] private Sprite upSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private Sprite leftSprite;
        [SerializeField] private Sprite rightSprite;

        private PlayerInput input;
        private SpriteRenderer character;
        private Vector2Int previousAxes;

        private void Awake()
        {
            input = GetComponent<PlayerInput>();
            character = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            input.onActionTriggered += OnInput;
        }

        private void OnDisable()
        {
            input.onActionTriggered -= OnInput;
            previousAxes = Vector2Int.zero;
        }

        private void OnInput(InputAction.CallbackContext context)
        {
            if (context.action.name != "Move" || context.action.actionMap.name != "Player" || context.started)
                return;

            Vector2Int axes = Vector2Int.RoundToInt(context.ReadValue<Vector2>());
            Vector2Int previous = previousAxes;
            previousAxes = axes;
            if (!context.performed || context.control is ButtonControl button && !button.isPressed)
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
            if (!floor.HasTile(next) || snowBlocks.HasTile(next))
                return;

            // Keep the feet at their original offset inside the cell.
            transform.position += floor.GetCellCenterWorld(next) - floor.GetCellCenterWorld(current);
        }
    }
}
