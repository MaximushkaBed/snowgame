using UnityEngine;

namespace SnowGame
{
    public enum GiftLocation { Waiting, WithMouse, WithPlayer, Dropped, Stolen }

    public sealed class GiftState
    {
        public GiftLocation Location { get; private set; }
        public Vector3Int Cell { get; private set; }
        public bool OnFloor => Location == GiftLocation.Waiting || Location == GiftLocation.Dropped;
        public object Carrier { get; private set; }

        public GiftState(Vector3Int cell) => Cell = cell;

        public bool TryLift(object who, Vector3Int cell, bool isPlayer)
        {
            if (who == null || !OnFloor || Cell != cell) return false;
            if (isPlayer && Location != GiftLocation.Dropped) return false;
            Carrier = who;
            Location = isPlayer ? GiftLocation.WithPlayer : GiftLocation.WithMouse;
            return true;
        }

        public bool TryDrop(object who, Vector3Int cell) => Place(who, cell, GiftLocation.Dropped);

        public bool TryReturn(object who, Vector3Int cell) =>
            Location == GiftLocation.WithPlayer && Place(who, cell, GiftLocation.Waiting);

        public bool TrySteal(object who, Vector3Int cell) =>
            Location == GiftLocation.WithMouse && Place(who, cell, GiftLocation.Stolen);

        private bool Place(object who, Vector3Int cell, GiftLocation next)
        {
            if (Carrier == null || !ReferenceEquals(Carrier, who)) return false;
            Carrier = null;
            Cell = cell;
            Location = next;
            return true;
        }
    }
}
