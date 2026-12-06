using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    // A short fall over a few reachable squares. Only the ordinary collectible snow tile is left behind.
    public sealed class RoomSnowfall : MonoBehaviour
    {
        private const int Patches = 3, FlakesPerPatch = 4;
        private const float FallSeconds = 1.35f;
        private readonly List<Vector3Int> choices = new();
        private readonly List<Vector3Int> falling = new();
        private readonly Dictionary<Vector3Int, int> reachable = new();
        private readonly SpriteRenderer[] flakes = new SpriteRenderer[Patches * FlakesPerPatch];
        private MouseRoom room;
        private SnowCollector supply;
        private GiftPile gifts;
        private Tilemap floor;
        private float wait = 6f, age;
        private int limit;

        internal void Configure(MouseRoom board, Tilemap ground, SnowCollector collector, Sprite sprite)
        {
            room = board;
            floor = ground;
            supply = collector;
            gifts = FindFirstObjectByType<GiftPile>();
            int initial = 0;
            foreach (var cell in ground.cellBounds.allPositionsWithin)
                if (board.HasLooseSnow(cell)) initial++;
            limit = Mathf.Max(8, initial + Patches);
            for (int i = 0; i < flakes.Length; i++)
            {
                var renderer = new GameObject("Falling snow").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(transform, false);
                renderer.sprite = sprite;
                renderer.sortingOrder = 8;
                renderer.transform.localScale = Vector3.one * (0.11f + 0.025f * (i % 3));
                renderer.enabled = false;
                flakes[i] = renderer;
            }
        }

        private bool CanSettle(Vector3Int cell) => room.IsOpen(cell) && supply.IsBare(cell) &&
            !room.IsReserved(cell) && (!gifts || (!gifts.HasGiftAt(cell) && cell != gifts.ReturnCell)) &&
            cell != room.CellAt(supply.transform.position);

        private void Update()
        {
            if (!room || !RoundSession.Flow.RunsGameplay) return;
            if (falling.Count == 0)
            {
                wait -= Time.deltaTime;
                if (wait > 0f) return;
                wait = Random.Range(6f, 9f);
                var player = room.CellAt(supply.transform.position);
                room.Routes.MeasureFrom(player, Vector3Int.zero, reachable);
                int onGround = 0;
                choices.Clear();
                foreach (var cell in floor.cellBounds.allPositionsWithin)
                {
                    if (room.HasLooseSnow(cell)) onGround++;
                    else if (reachable.ContainsKey(cell) && CanSettle(cell)) choices.Add(cell);
                }
                int count = Mathf.Min(Patches, limit - onGround);
                for (int i = 0; i < count && choices.Count > 0; i++)
                {
                    int index = Random.Range(0, choices.Count);
                    falling.Add(choices[index]);
                    choices.RemoveAt(index);
                }
                age = 0f;
            }

            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / FallSeconds);
            for (int p = 0; p < falling.Count; p++)
            {
                var center = room.Center(falling[p]);
                for (int j = 0; j < FlakesPerPatch; j++)
                {
                    var flake = flakes[p * FlakesPerPatch + j];
                    flake.enabled = t < 1f;
                    flake.transform.position = center + new Vector3(0.29f * Mathf.Sin(j * 2.4f + t * 4f),
                        (1f - t) * (1.15f + 0.15f * j) + (j % 2) * 0.11f, 0);
                }
                if (t >= 1f && CanSettle(falling[p])) supply.LandSnow(falling[p]);
            }
            if (t >= 1f) falling.Clear();
        }
    }
}
