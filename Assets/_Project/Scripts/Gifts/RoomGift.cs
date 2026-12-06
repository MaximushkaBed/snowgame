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
        private Transform roomParent;
        private Vector3 floorScale;

        internal void Initialize(MouseRoom room)
        {
            box = GetComponent<SpriteRenderer>();
            floorOrder = box.sortingOrder;
            roomParent = transform.parent;
            floorScale = transform.localScale;
            State = new GiftState(room.CellAt(transform.position) + approachOffset);
        }

        internal bool Lift(Transform who, Vector3Int cell, bool player)
        {
            if (!State.TryLift(who, cell, player)) return false;
            transform.SetParent(who, false);
            transform.localPosition = Vector3.up * 1.05f;
            transform.localScale = floorScale * 0.72f;
            box.sortingOrder = who.GetComponent<SpriteRenderer>().sortingOrder + 1;
            return true;
        }

        internal void PutOnFloor(MouseRoom room)
        {
            transform.SetParent(roomParent, false);
            transform.position = room.Center(State.Cell);
            transform.localScale = floorScale;
            box.sortingOrder = floorOrder;
            box.enabled = State.OnFloor;
        }
    }
}
