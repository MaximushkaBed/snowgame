using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(Tilemap))]
    public sealed class MouseRoom : MonoBehaviour
    {
        [SerializeField] private Tilemap blocks;
        [SerializeField] private Tilemap surface;
        [SerializeField] private TileBase ice;
        [SerializeField] private TileBase alternateIce;

        private readonly List<MouseRaider> mice = new List<MouseRaider>();
        private Tilemap floor;
        [SerializeField] private Transform treeBase;
        [SerializeField] private MouseBurrow[] burrows;
        [SerializeField] private GridMovement player;
        private int lastBurrow = -1;
        private Vector3Int trunkCell;
        internal GridMovement Player => player;
        internal Vector3Int CellAt(Vector3 point) => GetComponent<Tilemap>().WorldToCell(point);

        internal MouseBurrow ChooseBurrow(GiftPile pile, int route, out RoomGift target)
        {
            target = null;
            int count = burrows.Length;
            if (count == 0) return null;
            int first = lastBurrow < 0 ? Random.Range(0, count) : (lastBurrow + Random.Range(1, Mathf.Max(2, count))) % count;
            for (int i = 0; i < count; i++)
            {
                int index = (first + i) % count;
                var hole = burrows[index];
                if (!hole || !hole.isActiveAndEnabled || !IsOpen(hole.Entrance(this))) continue;
                target = pile.ChooseTarget(hole.Entrance(this), route, true);
                if (!target) continue;
                lastBurrow = index;
                return hole;
            }
            return null;
        }
        internal MousePathfinder Routes { get; private set; }

        private void Awake()
        {
            floor = GetComponent<Tilemap>();
            if (treeBase) trunkCell = floor.WorldToCell(treeBase.position);
            Routes = new MousePathfinder(IsOpen, MustSlide);
        }

        internal bool IsOpen(Vector3Int cell) => floor.HasTile(cell) && !blocks.HasTile(cell) && (!treeBase || cell != trunkCell);
        internal Vector3 Center(Vector3Int cell) => floor.GetCellCenterWorld(cell);

        internal Vector3 Feet(Vector3Int cell)
        {
            Vector3 center = Center(cell);
            return center - (Center(cell + Vector3Int.up) - center) * 0.5f;
        }

        internal bool MustSlide(Vector3Int cell, Vector3Int heading)
        {
            if (heading == Vector3Int.zero) return false;
            var tile = surface.GetTile(cell);
            return tile && (tile == ice || tile == alternateIce) && IsOpen(cell + heading);
        }

        internal void Register(MouseRaider mouse) => mice.Add(mouse);
        internal void Unregister(MouseRaider mouse) => mice.Remove(mouse);

        internal bool TryHit(Vector3Int cell)
        {
            foreach (var mouse in mice)
                if (mouse.TryHit(cell))
                    return true;
            return false;
        }
    }
}
