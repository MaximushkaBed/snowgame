using UnityEngine;

namespace SnowGame
{
    internal sealed class GridIceSlide
    {
        private Vector3 destination;
        private float elapsed;

        public bool IsActive { get; private set; }
        public Vector3Int Direction { get; private set; }
        public Vector3Int TargetCell { get; private set; }
        public Vector3 LastReachedPosition { get; private set; }

        public void BeginCell(Vector3Int direction, Vector3Int targetCell, Vector3 start, Vector3 end)
        {
            Direction = direction;
            TargetCell = targetCell;
            LastReachedPosition = start;
            destination = end;
            elapsed = 0f;
            IsActive = true;
        }

        public bool Advance(float deltaTime, float secondsPerCell, out Vector3 position)
        {
            elapsed += deltaTime;
            if (elapsed < secondsPerCell)
            {
                position = Vector3.Lerp(LastReachedPosition, destination, elapsed / secondsPerCell);
                return false;
            }

            position = destination;
            LastReachedPosition = destination;
            return true;
        }

        public void Stop() => IsActive = false;
    }
}
