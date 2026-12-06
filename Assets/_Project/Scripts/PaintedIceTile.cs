using UnityEngine;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    public sealed class PaintedIceTile : Tile
    {
        [Tooltip("North, east, south and west contribute 1, 2, 4 and 8 to the sprite index.")]
        [SerializeField] private Sprite[] edges;

        private static readonly Vector3Int[] Neighbors =
            { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };

        public override void GetTileData(Vector3Int position, ITilemap map, ref TileData data)
        {
            base.GetTileData(position, map, ref data);
            int mask = 0;
            for (int i = 0; i < Neighbors.Length; i++)
                if (map.GetTile(position + Neighbors[i]) is PaintedIceTile) mask |= 1 << i;
            if (edges != null && mask < edges.Length && edges[mask]) data.sprite = edges[mask];
        }

        public override void RefreshTile(Vector3Int position, ITilemap map)
        {
            base.RefreshTile(position, map);
            foreach (var offset in Neighbors)
                map.RefreshTile(position + offset);
        }
    }
}
