using System;
using UnityEngine;

namespace SnowGame
{
    public sealed class GiftPile : MonoBehaviour
    {
        // Dropped: a hit mouse let go of the gift, and it lies on the floor where the mouse was hit.
        // The Nutcracker takes it back under the tree by stepping on that cell; a mouse can pick it up again.
        public enum Location { AtTree, Carried, Stolen, Dropped }

        [SerializeField] private Sprite[] gifts;
        private Location[] locations;
        private Vector3Int[] dropCells;
        private SpriteRenderer[] dropped;
        private GridMovement nutcracker;
        public int Count => gifts.Length;
        public int Delivered { get; private set; }
        public event Action Changed;

        private void Awake()
        {
            locations = new Location[Count];
            dropCells = new Vector3Int[Count];
            dropped = new SpriteRenderer[Count];
        }

        private void Start()
        {
            nutcracker = FindFirstObjectByType<GridMovement>();
            if (nutcracker) nutcracker.EnteredCell += ReturnDroppedAt;
        }

        private void OnDestroy()
        {
            if (nutcracker) nutcracker.EnteredCell -= ReturnDroppedAt;
        }

        internal bool HasGiftAtTree => Array.IndexOf(locations, Location.AtTree) >= 0;

        public Sprite Icon(int id) => gifts[id];
        public Location Status(int id) => locations[id];

        internal int TakeGift()
        {
            int id = Array.IndexOf(locations, Location.AtTree);
            if (id >= 0)
            {
                locations[id] = Location.Carried;
                Changed?.Invoke();
            }
            return id;
        }

        internal void FinishCarry(int id, bool delivered)
        {
            if (locations[id] != Location.Carried) return;
            locations[id] = delivered ? Location.Stolen : Location.AtTree;
            if (delivered) Delivered++;
            Changed?.Invoke();
        }

        // A mouse was hit while carrying the gift: it falls on the cell where the mouse stood,
        // drawn like the gift the mouse carried (same scale and sorting).
        internal void DropAt(int id, Vector3Int cell, Vector3 position, SpriteRenderer look)
        {
            if (locations[id] != Location.Carried) return;
            locations[id] = Location.Dropped;
            dropCells[id] = cell;
            if (!dropped[id])
            {
                dropped[id] = new GameObject("Dropped Gift").AddComponent<SpriteRenderer>();
                dropped[id].transform.SetParent(transform, true);
            }
            var gift = dropped[id];
            gift.sprite = gifts[id];
            gift.transform.position = position;
            gift.transform.localScale = Vector3.one;
            if (look)
            {
                var parentScale = transform.lossyScale;
                var scale = look.transform.lossyScale;
                gift.transform.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, 1f);
                gift.sortingLayerID = look.sortingLayerID;
                gift.sortingOrder = look.sortingOrder;
            }
            gift.enabled = true;
            Changed?.Invoke();
        }

        // The dropped gift nearest to a cell, among those a mouse can walk to; false when none lies on the floor.
        internal bool NearestDropped(Vector3Int from, Func<Vector3Int, bool> reachable, out Vector3Int cell)
        {
            cell = from;
            int best = int.MaxValue;
            for (int id = 0; id < Count; id++)
            {
                if (locations[id] != Location.Dropped || !reachable(dropCells[id])) continue;
                var offset = dropCells[id] - from;
                int distance = Mathf.Abs(offset.x) + Mathf.Abs(offset.y);
                if (distance >= best) continue;
                best = distance;
                cell = dropCells[id];
            }
            return best != int.MaxValue;
        }

        // A mouse picks up a gift lying on its cell; -1 when there is none there any more.
        internal int TakeDroppedAt(Vector3Int cell)
        {
            int id = DroppedAt(cell);
            if (id < 0) return -1;
            locations[id] = Location.Carried;
            dropped[id].enabled = false;
            Changed?.Invoke();
            return id;
        }

        // The Nutcracker steps on a dropped gift and it goes back under the tree.
        private void ReturnDroppedAt(Vector3Int cell)
        {
            bool returned = false;
            for (int id = DroppedAt(cell); id >= 0; id = DroppedAt(cell))
            {
                locations[id] = Location.AtTree;
                dropped[id].enabled = false;
                returned = true;
            }
            if (!returned) return;
            Sfx.Play("star_get", 0.7f);
            Changed?.Invoke();
        }

        private int DroppedAt(Vector3Int cell)
        {
            for (int id = 0; id < Count; id++)
                if (locations[id] == Location.Dropped && dropCells[id] == cell)
                    return id;
            return -1;
        }
    }
}
