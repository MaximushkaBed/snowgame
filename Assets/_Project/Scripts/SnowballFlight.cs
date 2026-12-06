using UnityEngine;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(SpriteRenderer), typeof(AudioSource))]
    public sealed class SnowballFlight : MonoBehaviour
    {
        private const float BurstSeconds = 0.16f;
        private static readonly Vector2[] Spray =
        {
            new Vector2(-0.36f, 0.24f), new Vector2(0.32f, 0.3f),
            new Vector2(-0.19f, -0.18f), new Vector2(0.21f, -0.14f)
        };

        internal static event System.Action<int, bool> ShotResolved;
        private bool rolling;
        private int hits;
        private Tilemap floor;
        private Tilemap blocks;
        private MouseRoom mice;
        private Vector3Int cell;
        private Vector3Int direction;
        private Vector3 origin;
        private Vector3 cellStep;
        private float speed;
        private float travelled;
        private float nextBoundary = 0.5f;
        private SpriteRenderer ball;
        private AudioClip splat;
        private SpriteRenderer[] flakes;
        private float burstAge;

        internal void Launch(Tilemap ground, Tilemap obstacles, Vector3Int start, Vector3Int facing,
            float cellsPerSecond, Sprite sprite, int layer, int order, AudioClip impactSound, bool roll = false)
        {
            rolling = roll;
            floor = ground;
            ground.TryGetComponent(out mice);
            blocks = obstacles;
            cell = start;
            direction = facing;
            speed = cellsPerSecond;
            splat = impactSound;
            origin = floor.GetCellCenterWorld(start);
            cellStep = floor.GetCellCenterWorld(start + direction) - origin;
            transform.position = origin;
            ball = GetComponent<SpriteRenderer>();
            ball.sprite = sprite;
            ball.sortingLayerID = layer;
            ball.sortingOrder = order;
            transform.localScale = Vector3.one * (rolling ? 0.85f : 0.65f);
        }

        private void Update()
        {
            if (flakes != null)
            {
                UpdateBurst();
                return;
            }

            if (Time.deltaTime <= 0f) return;
            if (HitCell())
            {
                Burst(null);
                return;
            }

            if (rolling) ball.transform.Rotate(0f, 0f, -360f * Time.deltaTime);
            travelled += speed * Time.deltaTime;
            // Visit each crossed cell even if a slow frame spans several tiles.
            while (travelled >= nextBoundary)
            {
                Vector3Int next = cell + direction;
                if (mice ? !mice.IsOpen(next) : !floor.HasTile(next) || blocks.HasTile(next))
                {
                    transform.position = origin + cellStep * nextBoundary;
                    Burst(splat);
                    return;
                }
                cell = next;
                if (rolling && mice && mice.HasLooseSnow(cell))
                    transform.localScale = Vector3.one * Mathf.Min(1.35f, transform.localScale.x + 0.12f);
                if (HitCell())
                {
                    transform.position = floor.GetCellCenterWorld(cell);
                    Burst(null);
                    return;
                }
                nextBoundary += 1f;
            }
            transform.position = origin + cellStep * travelled;
        }

        private bool HitCell()
        {
            if (!mice) return false;
            int count = mice.HitCell(cell, rolling);
            hits += count;
            return count > 0 && !rolling;
        }

        private void Burst(AudioClip sound)
        {
            ShotResolved?.Invoke(hits, rolling);
            ball.enabled = false;
            transform.localScale = Vector3.one;
            if (sound) GetComponent<AudioSource>().PlayOneShot(sound);
            flakes = new SpriteRenderer[Spray.Length];
            for (int i = 0; i < flakes.Length; i++)
            {
                var flake = new GameObject("Snow Spray").AddComponent<SpriteRenderer>();
                flake.transform.SetParent(transform, false);
                flake.transform.localScale = Vector3.one * 0.2f;
                flake.sprite = ball.sprite;
                flake.sortingLayerID = ball.sortingLayerID;
                flake.sortingOrder = ball.sortingOrder;
                flakes[i] = flake;
            }
            Destroy(gameObject, Mathf.Max(BurstSeconds, sound ? sound.length : 0f));
        }

        private void UpdateBurst()
        {
            burstAge += Time.deltaTime;
            float t = Mathf.Clamp01(burstAge / BurstSeconds);
            for (int i = 0; i < flakes.Length; i++)
            {
                flakes[i].transform.localPosition = Spray[i] * t;
                flakes[i].color = new Color(1f, 1f, 1f, 1f - t);
            }
        }
    }
}
