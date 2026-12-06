using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    // Shares the room's obstacle layer with walking, ice, projectiles and mouse pathfinding.
    public sealed class SnowDefences : MonoBehaviour
    {
        private const int BlockCost = 2;
        private const float BlockSeconds = 10f;
        private readonly Dictionary<Vector3Int, float> expiry = new();
        private readonly List<Vector3Int> cells = new();
        private Tilemap floor, blocks;
        private MouseRoom room;
        private SnowCollector supply;
        private GridMovement movement;
        private DefenceArt art;
        internal void Configure(Tilemap ground, Tilemap obstacles, DefenceArt sprites)
        {
            floor = ground;
            blocks = obstacles;
            art = sprites;
            room = floor.GetComponent<MouseRoom>();
            supply = GetComponent<SnowCollector>();
            movement = GetComponent<GridMovement>();
            var snowfall = ground.gameObject.AddComponent<RoomSnowfall>();
            snowfall.Configure(room, ground, supply, GetComponent<SnowPickupFeedback>().Flake);
        }

        private void Update()
        {
            if (!RoundSession.Flow.RunsGameplay) return;
            UpdateBlocks();
            var keys = Keyboard.current;
            if (keys == null) return;
            if (RoundProgress.Current > 0 && keys.qKey.wasPressedThisFrame)
                Place(floor.WorldToCell(transform.position) + movement.FacingDirection);
        }

        internal bool Place(Vector3Int target)
        {
            if (!room.IsOpen(target) || movement.IsEntering(target) || room.IsReserved(target))
                return false;
            if (!supply.TrySpend(BlockCost))
            {
                Sfx.Play("no_snow");
                return false;
            }
            blocks.SetTile(target, art.barriers[0]);
            expiry.Add(target, Time.time + BlockSeconds);
            Sfx.Play("block_place");
            return true;
        }

        internal void Heat(Vector3Int source)
        {
            foreach (Vector3Int direction in MouseRoom.Directions)
            {
                var cell = source + direction;
                if (expiry.TryGetValue(cell, out float until) && until > Time.time + 1f)
                {
                    expiry[cell] = Time.time + 1f;
                    Sfx.Play("fire_hiss", 0.7f);
                }
            }
        }

        private void UpdateBlocks()
        {
            cells.Clear();
            cells.AddRange(expiry.Keys);
            foreach (var cell in cells)
            {
                float remaining = expiry[cell] - Time.time;
                if (remaining <= 0f)
                {
                    expiry.Remove(cell);
                    blocks.SetTile(cell, null);
                    Sfx.Play("block_melt", 0.6f);
                    continue;
                }
                var tile = art.barriers[remaining < 1.5f ? 2 : remaining < 3f ? 1 : 0];
                if (blocks.GetTile(cell) != tile) blocks.SetTile(cell, tile);
            }
        }
    }
}
