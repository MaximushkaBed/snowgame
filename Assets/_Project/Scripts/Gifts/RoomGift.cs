using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RoomGift : MonoBehaviour
    {
        // Wall decorations are reached from the adjacent floor cell.
        [SerializeField] private Vector3Int approachOffset;
        public GiftState State { get; private set; }
        public Sprite Icon => box.sprite;
        private SpriteRenderer box;
        private int floorOrder;
        private Vector3 dropPosition;
        private Vector3 floorScale;
        private Vector3 carryOffset;

        internal void Initialize(MouseRoom room)
        {
            box = GetComponent<SpriteRenderer>();
            floorOrder = box.sortingOrder;
            floorScale = transform.localScale;
            State = new GiftState(room.CellAt(transform.position) + approachOffset);
        }

        private void LateUpdate()
        {
            if (State?.Carrier is Transform holder && holder)
                transform.position = holder.TransformPoint(carryOffset);
            else if (State?.Location == GiftLocation.Dropped)
                transform.position = dropPosition + Vector3.up * (0.08f * Mathf.Abs(Mathf.Sin(Time.time * 4f)));
        }

        internal bool Lift(Transform who, Vector3Int cell, bool player, Vector3? offset)
        {
            if (!State.TryLift(who, cell, player)) return false;
            carryOffset = offset ?? Vector3.up * 1.05f;
            transform.position = who.TransformPoint(carryOffset);
            transform.localScale = floorScale * 0.72f;
            box.sortingOrder = who.GetComponent<SpriteRenderer>().sortingOrder + 1;
            return true;
        }

        internal void PutOnFloor(MouseRoom room)
        {
            transform.position = room.Center(State.Cell);
            transform.localScale = floorScale;
            dropPosition = transform.position;
            box.sortingOrder = State.Location == GiftLocation.Dropped ? 8 : floorOrder;
            box.enabled = State.OnFloor;
        }
    }
}
