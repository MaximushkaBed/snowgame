using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SnowGame
{
    internal sealed class GridMoveInput
    {
        private Vector2Int previousAxes;

        public Vector3Int Direction { get; private set; }
        public Vector3Int OtherDirection => previousAxes.x != 0 && previousAxes.y != 0
            ? new Vector3Int(previousAxes.x - Direction.x, previousAxes.y - Direction.y, 0)
            : Vector3Int.zero;

        // A new press requests an immediate step. Releases only update the held direction.
        public bool ReadPress(InputAction.CallbackContext context)
        {
            if (context.started || context.action.name != "Move" || context.action.actionMap.name != "Player")
                return false;

            var axes = Vector2Int.RoundToInt(context.ReadValue<Vector2>());
            if (axes == previousAxes)
                return false;

            // With two keys held, the most recently pressed axis wins.
            bool horizontal = axes.x != 0 && (axes.y == 0 || axes.x != previousAxes.x);
            Direction = horizontal ? new Vector3Int(axes.x, 0, 0) : new Vector3Int(0, axes.y, 0);
            previousAxes = axes;
            return Direction != Vector3Int.zero && context.performed &&
                !(context.control is ButtonControl button && !button.isPressed);
        }

        public void Reset()
        {
            previousAxes = Vector2Int.zero;
            Direction = Vector3Int.zero;
        }
    }
}
