using System;
using UnityEngine;

namespace SnowGame
{
    public sealed class GiftPile : MonoBehaviour
    {
        public enum Location { AtTree, Carried, Stolen }

        [SerializeField] private Sprite[] gifts;
        private Location[] locations;
        public int Count => gifts.Length;
        public int Delivered { get; private set; }
        public event Action Changed;

        private void Awake() => locations = new Location[Count];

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
    }
}
