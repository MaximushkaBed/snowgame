using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(GridMovement))]
    public sealed class SnowCollector : MonoBehaviour
    {
        public enum PickupResult { None, NoSnow, Full, Collected }

        [Header("Board")]
        [SerializeField] private Tilemap surface;
        [SerializeField] private TileBase[] collectibleTiles;
        [Header("Supply")]
        [SerializeField, Min(1)] private int capacity = 20;
        [SerializeField, Min(0)] private int startingAmount = 5;
        [SerializeField, Min(1)] private int amountPerTile = 2;

        public int Amount { get; private set; }
        public int Capacity => capacity;
        public Vector3Int LastCell { get; private set; }
        public PickupResult LastResult { get; private set; }
        public event Action Collected;
        public event Action AmountChanged;
        public event Action SpendRejected;

        private GridMovement movement;

        private void OnValidate()
        {
            capacity = Mathf.Max(1, capacity);
            startingAmount = Mathf.Clamp(startingAmount, 0, capacity);
            amountPerTile = Mathf.Max(1, amountPerTile);
        }

        private void Awake()
        {
            movement = GetComponent<GridMovement>();
            Amount = startingAmount;
            if (!surface || collectibleTiles == null || collectibleTiles.Length == 0)
            {
                Debug.LogError("SnowCollector requires a surface Tilemap and collectible snow tiles.", this);
                enabled = false;
            }
        }

        private void OnEnable() => movement.EnteredCell += OnCellEntered;
        private void OnDisable() => movement.EnteredCell -= OnCellEntered;

        public bool TrySpend(int cost)
        {
            if (cost <= 0)
                throw new ArgumentOutOfRangeException(nameof(cost));
            if (Amount < cost)
            {
                SpendRejected?.Invoke();
                return false;
            }

            Amount -= cost;
            AmountChanged?.Invoke();
            return true;
        }

        private void OnCellEntered(Vector3Int cell)
        {
            LastCell = cell;
            TileBase tile = surface.GetTile(cell);
            if (!tile || Array.IndexOf(collectibleTiles, tile) < 0)
            {
                LastResult = PickupResult.NoSnow;
                return;
            }
            if (Amount >= capacity)
            {
                LastResult = PickupResult.Full;
                return;
            }

            surface.SetTile(cell, null);
            LastResult = PickupResult.Collected;
            AddSnow(amountPerTile);
        }

        internal bool IsBare(Vector3Int cell) => !surface.HasTile(cell);

        internal void LandSnow(Vector3Int cell)
        {
            if (IsBare(cell)) surface.SetTile(cell, collectibleTiles[0]);
        }

        private bool AddSnow(int amount)
        {
            if (Amount >= capacity) return false;
            Amount += Mathf.Min(amount, capacity - Amount);
            AmountChanged?.Invoke();
            Collected?.Invoke();
            return true;
        }
    }
}
