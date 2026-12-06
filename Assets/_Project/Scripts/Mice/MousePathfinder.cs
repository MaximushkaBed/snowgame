using System.Collections.Generic;
using UnityEngine;

namespace SnowGame
{
    internal sealed class MousePathfinder
    {
        private static readonly Vector3Int[] Directions =
            { Vector3Int.down, Vector3Int.left, Vector3Int.right, Vector3Int.up };

        private readonly MouseRoom room;
        private readonly Queue<(Vector3Int cell, Vector3Int slide, Vector3Int first)> frontier = new();
        private readonly HashSet<(Vector3Int cell, Vector3Int slide)> visited = new();

        internal MousePathfinder(MouseRoom room) => this.room = room;

        internal Vector3Int NextStep(Vector3Int start, Vector3Int heading, Vector3Int goal)
        {
            if (room.MustSlide(start, heading)) return heading;
            frontier.Clear();
            visited.Clear();
            Enqueue(start, heading, Vector3Int.zero);

            while (frontier.Count > 0)
            {
                var node = frontier.Dequeue();
                if (node.cell == goal && node.slide == Vector3Int.zero) return node.first;

                foreach (var direction in Directions)
                {
                    if (node.slide != Vector3Int.zero && direction != node.slide) continue;
                    var next = node.cell + direction;
                    if (room.IsOpen(next))
                        Enqueue(next, direction, node.first == Vector3Int.zero ? direction : node.first);
                }
            }
            return Vector3Int.zero;
        }

        private void Enqueue(Vector3Int cell, Vector3Int heading, Vector3Int first)
        {
            // On ice the same cell can have different exits depending on the arrival direction.
            var slide = room.MustSlide(cell, heading) ? heading : Vector3Int.zero;
            if (visited.Add((cell, slide)))
                frontier.Enqueue((cell, slide, first));
        }
    }
}
