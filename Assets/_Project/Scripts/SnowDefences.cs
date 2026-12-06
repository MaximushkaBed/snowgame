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
        private const int ScoopAmount = 2;
        private const float BlockSeconds = 10f;
        private readonly Dictionary<Vector3Int, float> expiry = new();
        private readonly List<Vector3Int> cells = new();
        private static readonly Vector3Int[] Piles =
        {
            new Vector3Int(7, 9, 0), new Vector3Int(3, 7, 0), new Vector3Int(8, 3, 0)
        };
        private Vector3Int pileCell;
        private Tilemap floor, blocks;
        private MouseRoom room;
        private SnowCollector supply;
        private GridMovement movement;
        private DefenceArt art;
        private float nextScoop;

        internal bool CanReachPile => floor && (floor.WorldToCell(transform.position) - pileCell).sqrMagnitude <= 2;

        internal void Configure(Tilemap ground, Tilemap obstacles, DefenceArt sprites)
        {
            floor = ground;
            blocks = obstacles;
            art = sprites;
            pileCell = Piles[RoundProgress.Current];
            room = floor.GetComponent<MouseRoom>();
            supply = GetComponent<SnowCollector>();
            movement = GetComponent<GridMovement>();
            var mound = new GameObject("Террикон").AddComponent<SpriteRenderer>();
            mound.transform.SetParent(floor.transform, false);
            mound.transform.position = floor.GetCellCenterWorld(pileCell);
            mound.sortingOrder = 3;
            mound.sprite = art.snowPile;
        }

        private void Update()
        {
            if (!RoundSession.Flow.RunsGameplay) return;
            UpdateBlocks();
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.eKey.isPressed && Time.time >= nextScoop && CanReachPile)
                Scoop();
            if (RoundProgress.Current > 0 && keys.qKey.wasPressedThisFrame)
                Place(floor.WorldToCell(transform.position) + movement.FacingDirection);
        }

        private void Scoop()
        {
            if (!supply.AddSnow(ScoopAmount)) return;
            nextScoop = Time.time + 0.55f;
            Sfx.Play("terricon_scoop", 0.75f);
        }

        internal bool Place(Vector3Int target)
        {
            if (!room.IsOpen(target) || target == pileCell || movement.IsEntering(target) || room.IsReserved(target))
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
