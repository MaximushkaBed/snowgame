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
        internal MousePathfinder Routes { get; private set; }

        private void Awake()
        {
            floor = GetComponent<Tilemap>();
            Routes = new MousePathfinder(this);
        }

        internal bool IsOpen(Vector3Int cell) => floor.HasTile(cell) && !blocks.HasTile(cell);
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
