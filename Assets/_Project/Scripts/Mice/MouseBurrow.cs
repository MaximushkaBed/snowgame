using UnityEngine;

namespace SnowGame
{
    public sealed class MouseBurrow : MonoBehaviour
    {
        [SerializeField] private Vector3Int approachOffset;
        internal Vector3Int Entrance(MouseRoom room) => room.CellAt(transform.position) + approachOffset;
    }
}
