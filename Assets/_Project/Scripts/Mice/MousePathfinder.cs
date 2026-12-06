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
        private readonly Queue<(Vector3Int cell, Vector3Int slide, Vector3Int first, int steps)> frontier = new();
        private readonly HashSet<(Vector3Int cell, Vector3Int slide)> visited = new();

        internal MousePathfinder(Func<Vector3Int, bool> isOpen, Func<Vector3Int, Vector3Int, bool> mustSlide)
        {
            this.isOpen = isOpen;
            this.mustSlide = mustSlide;
        }

        internal Vector3Int NextStep(Vector3Int start, Vector3Int heading, Vector3Int goal, int route, bool onPass = false) =>
            Search(start, heading, goal, route, onPass, null, int.MaxValue, null).first;

        internal Vector3Int StepAroundDanger(Vector3Int start, Vector3Int heading, Vector3Int goal, int route,
            bool onPass, HashSet<Vector3Int> danger)
        {
            var direct = Search(start, heading, goal, route, onPass, null, int.MaxValue, null);
            if (direct.steps <= 0 || danger.Count == 0) return direct.first;
            var safe = Search(start, heading, goal, route, onPass, danger, direct.steps + 3, null);
            return safe.steps >= 0 ? safe.first : direct.first;
        }

        // Pickup is possible on passing through an ice cell, even when the mouse cannot stop there.
        internal void MeasureFrom(Vector3Int start, Vector3Int heading, Dictionary<Vector3Int, int> distances)
        {
            distances.Clear();
            Search(start, heading, default, 0, true, null, int.MaxValue, distances);
        }

        private (Vector3Int first, int steps) Search(Vector3Int start, Vector3Int heading, Vector3Int goal,
            int route, bool onPass, HashSet<Vector3Int> danger, int limit, Dictionary<Vector3Int, int> distances)
        {
            frontier.Clear();
            visited.Clear();
            Enqueue(start, heading, Vector3Int.zero, 0);
            while (frontier.Count > 0)
            {
                var node = frontier.Dequeue();
                if (distances != null) distances.TryAdd(node.cell, node.steps);
                else if (node.cell == goal && (onPass || node.slide == Vector3Int.zero)) return (node.first, node.steps);
                if (node.steps >= limit) continue;
                for (int i = 0; i < Directions.Length; i++)
                {
                    int index = (route + (route < 4 ? i : -i) + 4) % 4;
                    var direction = Directions[index];
                    if (node.slide != Vector3Int.zero && direction != node.slide) continue;
                    var next = node.cell + direction;
                    if (!isOpen(next) || (danger != null && next != goal && danger.Contains(next))) continue;
                    Enqueue(next, direction, node.first == Vector3Int.zero ? direction : node.first, node.steps + 1);
                }
            }
            return (Vector3Int.zero, -1);
        }

        private void Enqueue(Vector3Int cell, Vector3Int heading, Vector3Int first, int steps)
        {
            // On ice the same cell can have different exits depending on the arrival direction.
            var slide = mustSlide(cell, heading) ? heading : Vector3Int.zero;
            if (visited.Add((cell, slide)))
                frontier.Enqueue((cell, slide, first, steps));
        }
    }
}
