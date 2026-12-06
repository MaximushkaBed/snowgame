using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(GridMovement))]
    public sealed class GiftRescuer : MonoBehaviour
    {
        [SerializeField] private GiftPile pile;
        [SerializeField] private MouseRoom room;
        private GridMovement movement;
        private RoomGift carried;

        private void Awake() => movement = GetComponent<GridMovement>();
        private void OnEnable() => movement.EnteredCell += Visit;
        private void OnDisable()
        {
            movement.EnteredCell -= Visit;
            if (pile && carried && room) pile.Drop(carried, transform, room.CellAt(transform.position));
            carried = null;
        }

        private void Visit(Vector3Int cell)
        {
            if (carried)
            {
                if (cell != pile.ReturnCell) return;
                pile.Rescue(carried, transform);
                carried = null;
                return;
            }
            var gift = pile.DroppedAt(cell);
            if (pile.TryLift(gift, transform, cell, true)) carried = gift;
        }
    }
}
