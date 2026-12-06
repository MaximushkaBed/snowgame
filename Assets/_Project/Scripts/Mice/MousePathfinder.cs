using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnowGame
{
    internal sealed class MousePathfinder
    {
        private static readonly Vector3Int[] Directions =
            { Vector3Int.down, Vector3Int.left, Vector3Int.right, Vector3Int.up };

        private readonly Func<Vector3Int, bool> isOpen;
        private readonly Func<Vector3Int, Vector3Int, bool> mustSlide;
        private readonly Queue<(Vector3Int cell, Vector3Int slide, Vector3Int first)> frontier = new();
        private readonly HashSet<(Vector3Int cell, Vector3Int slide)> visited = new();

        internal MousePathfinder(Func<Vector3Int, bool> isOpen, Func<Vector3Int, Vector3Int, bool> mustSlide)
        {
            this.isOpen = isOpen;
            this.mustSlide = mustSlide;
        }

        internal Vector3Int NextStep(Vector3Int start, Vector3Int heading, Vector3Int goal, int route, bool onPass = false)
        {

            frontier.Clear();
            visited.Clear();
            Enqueue(start, heading, Vector3Int.zero);

            while (frontier.Count > 0)
            {
                var node = frontier.Dequeue();
                if (node.cell == goal && (onPass || node.slide == Vector3Int.zero)) return node.first;

                for (int i = 0; i < Directions.Length; i++)
                {
                    int index = (route + (route < 4 ? i : -i) + 4) % 4;
                    var direction = Directions[index];
                    if (node.slide != Vector3Int.zero && direction != node.slide) continue;
                    var next = node.cell + direction;
                    if (isOpen(next))
                        Enqueue(next, direction, node.first == Vector3Int.zero ? direction : node.first);
                }
            }
            return Vector3Int.zero;
        }

        private void Enqueue(Vector3Int cell, Vector3Int heading, Vector3Int first)
        {
            // On ice the same cell can have different exits depending on the arrival direction.
            var slide = mustSlide(cell, heading) ? heading : Vector3Int.zero;
            if (visited.Add((cell, slide)))
                frontier.Enqueue((cell, slide, first));
        }
    }
}
