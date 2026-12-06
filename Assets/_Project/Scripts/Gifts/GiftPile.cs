using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnowGame
{
    public sealed class GiftPile : MonoBehaviour
    {
        [SerializeField] private MouseRoom room;
        [SerializeField] private RoomGift[] stock;
        [SerializeField] private Vector3Int returnCell;
        [SerializeField] private Vector3Int[] rescuePlaces;
        public int Count => stock.Length;
        public int Delivered { get; private set; }
        public event Action Changed;
        internal event Action<RoomGift> Dropped;
        public Sprite Icon(int id) => stock[id].Icon;
        public GiftLocation Status(int id) => stock[id].State.Location;
        internal Vector3Int ReturnCell => returnCell;

        private void Awake()
        {
            foreach (var gift in stock) gift.Initialize(room);
        }

        private readonly Dictionary<Vector3Int, int> distances = new();
        internal int LayoutVersion { get; private set; }

        internal RoomGift ChooseTarget(Vector3Int start, Vector3Int heading, MouseRaider requester)
        {
            room.Routes.MeasureFrom(start, heading, distances);
            RoomGift best = null;
            int shortest = int.MaxValue;
            bool bestChased = false;
            int ties = 0;
            foreach (var gift in stock)
            {
                if (!gift.State.OnFloor || !distances.TryGetValue(gift.State.Cell, out int steps) || steps > shortest) continue;
                bool chased = room.IsBeingChased(gift, requester);
                if (steps == shortest)
                {
                    if (chased && !bestChased) continue;
                    if (chased == bestChased && UnityEngine.Random.Range(0, ++ties) != 0) continue;
                }
                if (steps < shortest || chased != bestChased) ties = 1;
                best = gift;
                shortest = steps;
                bestChased = chased;
            }
            return best;
        }

        internal RoomGift OtherGiftAt(Vector3Int cell) =>
            Array.Find(stock, gift => gift.State.OnFloor && gift.State.Cell == cell);
        internal bool HasGiftAt(Vector3Int cell) => OtherGiftAt(cell) != null;

        internal RoomGift DroppedAt(Vector3Int cell) =>
            Array.Find(stock, gift => gift.State.Location == GiftLocation.Dropped && gift.State.Cell == cell);

        internal RoomGift ClosestDrop(Vector3Int cell)
        {
            RoomGift nearest = null;
            int bestDistance = int.MaxValue;
            foreach (var gift in stock)
            {
                if (gift.State.Location != GiftLocation.Dropped) continue;
                int distance = (gift.State.Cell - cell).sqrMagnitude;
                if (distance >= bestDistance) continue;
                nearest = gift;
                bestDistance = distance;
            }
            return nearest;
        }

        internal bool TryLift(RoomGift gift, Transform who, Vector3Int cell, bool player, Vector3? carryOffset = null)
        {
            if (!gift || !gift.Lift(who, cell, player, carryOffset)) return false;
            LayoutVersion++;
            Changed?.Invoke();
            return true;
        }

        internal void Drop(RoomGift gift, Transform who, Vector3Int cell)
        {
            if (!gift || !gift.State.TryDrop(who, cell)) return;
            Placed(gift);
            Dropped?.Invoke(gift);
        }

        internal void Deliver(RoomGift gift, Transform who, Vector3Int exit)
        {
            if (!gift || !gift.State.TrySteal(who, exit)) return;
            Delivered++;
            Placed(gift);
        }

        internal void Rescue(RoomGift gift, Transform who)
        {
            if (!gift) return;
            foreach (var place in rescuePlaces)
            {
                if (!room.IsOpen(place) || Array.Exists(stock, box => box.State.OnFloor && box.State.Cell == place)) continue;
                if (gift.State.TryReturn(who, place)) Placed(gift);
                return;
            }
            // If all the marked spaces have loose boxes, keep the rescued box reachable at the drop-off.
            if (gift.State.TryReturn(who, returnCell)) Placed(gift);
        }

        private void Placed(RoomGift gift)
        {
            gift.PutOnFloor(room);
            LayoutVersion++;
            Changed?.Invoke();
        }
    }
}
