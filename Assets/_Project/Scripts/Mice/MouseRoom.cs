using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(Tilemap))]
    public sealed class MouseRoom : MonoBehaviour
    {
        [SerializeField] private Tilemap blocks;
        [SerializeField] private Tilemap surface;
        [SerializeField] private TileBase ice;
        [SerializeField] private TileBase alternateIce;

        private readonly List<MouseRaider> mice = new List<MouseRaider>();
        private Tilemap floor;
        [SerializeField] private Transform treeBase;
        [SerializeField] private MouseBurrow[] burrows;
        [SerializeField] private GridMovement player;
        internal static readonly Vector3Int[] Directions =
            { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        private float roundAge;
        private float nextWave = 1f;
        private int wave;
        private bool waitingForRaiders;
        internal SnowDefences Defences { get; set; }
        internal DefenceArt Art { get; private set; }
        private int lastBurrow = -1;
        private Vector3Int trunkCell;
        internal GridMovement Player => player;
        internal Vector3Int CellAt(Vector3 point) => GetComponent<Tilemap>().WorldToCell(point);

        internal MouseBurrow ChooseBurrow(GiftPile pile, MouseRaider requester, out RoomGift target)
        {
            target = null;
            int count = burrows.Length;
            if (count == 0) return null;
            int first = lastBurrow < 0 ? Random.Range(0, count) : (lastBurrow + Random.Range(1, Mathf.Max(2, count))) % count;
            for (int i = 0; i < count; i++)
            {
                int index = (first + i) % count;
                var hole = burrows[index];
                if (!hole || !hole.isActiveAndEnabled || !IsOpen(hole.Entrance(this))) continue;
                target = pile.ChooseTarget(hole.Entrance(this), Vector3Int.zero, requester);
                if (!target) continue;
                lastBurrow = index;
                return hole;
            }
            return null;
        }
        internal MousePathfinder Routes { get; private set; }

        internal MouseBurrow FindEscape(Vector3Int cell, Vector3Int heading, MouseBurrow blocked, int route)
        {
            for (int i = 0; i < burrows.Length; i++)
            {
                var hole = burrows[(route + i) % burrows.Length];
                if (!hole || hole == blocked || !hole.isActiveAndEnabled) continue;
                var exit = hole.Entrance(this);
                if (IsOpen(exit) && (cell == exit || Routes.NextStep(cell, heading, exit, route) != Vector3Int.zero))
                    return hole;
            }
            return null;
        }

        private void Awake()
        {
            floor = GetComponent<Tilemap>();
            if (treeBase) trunkCell = floor.WorldToCell(treeBase.position);
            Routes = new MousePathfinder(IsOpen, MustSlide);
            Art = Resources.Load<DefenceArt>("DefenceArt");
        }

        private void Start()
        {
            if (mice.Count != 1) return;
            var lead = mice[0];
            int level = RoundProgress.Current;
            // Instantiate before changing the lead mouse's appearance or role.
            for (int i = 0; i <= level; i++)
            {
                var helper = Instantiate(lead, transform.parent);
                helper.SetRole(RoundProgress.IsFinal(level) && i == 0 ? MouseRaider.Role.Torch : MouseRaider.Role.Scout, Art);
            }
            lead.SetRole(RoundProgress.IsFinal(level) ? MouseRaider.Role.King : MouseRaider.Role.Scout, Art);
        }

        private void Update()
        {
            if (!RoundSession.Flow.RunsGameplay) return;
            roundAge += Time.deltaTime;
            if (waitingForRaiders && mice.TrueForAll(mouse => mouse.AwaitingWave))
            {
                nextWave = Mathf.Min(nextWave, roundAge + 0.75f);
                waitingForRaiders = false;
            }
            if (roundAge < nextWave) return;
            int level = RoundProgress.Current;
            int count = level == 0 && wave == 0 ? 1 : mice.Count;
            for (int i = 0; i < count; i++)
                mice[i].JoinWave(0.9f * i, roundAge);
            wave++;
            waitingForRaiders = true;
            nextWave = roundAge + (level == 1 ? 14f : 15f);
        }

        internal bool IsReserved(Vector3Int cell)
        {
            foreach (var hole in burrows)
                if (hole && hole.Entrance(this) == cell) return true;
            foreach (var mouse in mice)
                if (mouse.Reserves(cell)) return true;
            return false;
        }

        internal bool HasLooseSnow(Vector3Int cell)
        {
            var tile = surface.GetTile(cell);
            return tile && tile != ice && tile != alternateIce;
        }

        internal bool IsOpen(Vector3Int cell) => floor.HasTile(cell) && !blocks.HasTile(cell) && (!treeBase || cell != trunkCell);
        internal Vector3 Center(Vector3Int cell) => floor.GetCellCenterWorld(cell);

        internal Vector3 Feet(Vector3Int cell)
        {
            Vector3 center = Center(cell);
            return center - (Center(cell + Vector3Int.up) - center) * 0.5f;
        }

        internal bool MustSlide(Vector3Int cell, Vector3Int heading)
        {
            if (heading == Vector3Int.zero) return false;
            var tile = surface.GetTile(cell);
            return tile && (tile == ice || tile == alternateIce) && IsOpen(cell + heading);
        }

        internal void Register(MouseRaider mouse) => mice.Add(mouse);
        internal void Unregister(MouseRaider mouse) => mice.Remove(mouse);

        internal bool IsBeingChased(RoomGift gift, MouseRaider requester = null)
        {
            foreach (var mouse in mice)
                if (mouse != requester && mouse.Pursues(gift)) return true;
            return false;
        }

        internal int HitCell(Vector3Int cell, bool rolling)
        {
            int count = 0;
            foreach (var mouse in mice)
            {
                if (!mouse.TryHit(cell, rolling)) continue;
                count++;
                if (!rolling) break;
            }
            return count;
        }
    }
}
