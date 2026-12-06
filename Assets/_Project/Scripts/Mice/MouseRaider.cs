using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(SpriteRenderer), typeof(AudioSource))]
    public sealed class MouseRaider : MonoBehaviour
    {
        public enum Phase { InHole, Emerging, Approaching, AtGifts, Carrying, Retreating, Stunned }
        internal enum Role { Scout, Torch, King }

        [SerializeField] private MouseRoom room;
        private Vector3Int entrance;
        private MouseBurrow burrow;
        private RoomGift target;
        private RoomGift carried;
        private RoomGift extraGift;
        internal bool Pursues(RoomGift gift) => target == gift &&
            (State == Phase.Emerging || State == Phase.Approaching || State == Phase.AtGifts);
        private Role role;
        private bool furious;
        internal bool Reserves(Vector3Int at) => pile.ReturnCell == at || pile.HasGiftAt(at) ||
            (State != Phase.InHole && (cell == at || next == at));
        private int route;
        private bool dodgeAvailable;
        private Vector3Int? approachVia;
        [SerializeField, Range(0f, 1f)] private float dodgeChance = 0.5f;
        [SerializeField, Min(1)] private int dangerRange = 3;
        [SerializeField, Min(0.05f)] private float cellsPerSecond = 1.5f;
        [SerializeField, Min(0f)] private float emergeDelay = 1f;
        [SerializeField] private Sprite[] downFrames;
        [SerializeField] private Sprite[] leftFrames;
        [SerializeField] private Sprite[] rightFrames;
        [SerializeField] private AudioClip squeak;
        [SerializeField] private AudioClip hitSound;

        [SerializeField] private GiftPile pile;
        [SerializeField] private AudioClip stealSound;
        [SerializeField, Min(0f)] private float pickupSeconds = 0.4f;

        // Points awarded for this hit, including the target type and any carried gift.
        public static event System.Action<int> Hit;
        // Later rounds make every mouse faster; RoundReferee sets it when a round starts.
        public static float SpeedScale = 1f;

        public Phase State { get; private set; }
        public float WalkCellsPerSecond => cellsPerSecond * SpeedScale * (furious ? 1.3f : 1f);
        public Vector3Int OccupiedCell => stepProgress >= 0.5f ? next : cell;

        private SpriteRenderer body;
        private AudioSource audioSource;
        private Vector3Int cell, next, heading;
        private float stepProgress, timer;
        private float routeRetryAt;

        private Vector3 HolePosition => burrow.transform.position;

        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (!room || !pile || !HasFrames(downFrames) || !HasFrames(leftFrames) || !HasFrames(rightFrames))
            {
                Debug.LogError("Assign the mouse room, gifts and animation frames.", this);
                enabled = false;
                return;
            }
            room.Register(this);
            HideInHole();
        }

        internal void SetRole(Role kind, DefenceArt art)
        {
            role = kind;
            if (kind == Role.Scout) return;
            bool king = kind == Role.King;
            downFrames = king ? art.kingDown : art.torchDown;
            leftFrames = king ? art.kingLeft : art.torchLeft;
            rightFrames = king ? art.kingRight : art.torchRight;
        }

        internal void JoinWave(float delay, float elapsed)
        {
            if (role == Role.King && !furious && elapsed >= 60f)
            {
                furious = true;
                body.color = new Color(1f, 0.72f, 0.65f);
                Sfx.Play("king_laugh");
            }
            if (State == Phase.InHole) timer = Mathf.Min(timer, delay + emergeDelay);
        }

        private static bool HasFrames(Sprite[] frames)
        {
            if (frames == null || frames.Length == 0) return false;
            foreach (var frame in frames)
                if (!frame) return false;
            return true;
        }

        private void OnDisable()
        {
            if (room && pile) DropCargo(OccupiedCell);
            if (room) room.Unregister(this);
            body.enabled = false;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            if (role == Role.Torch && (State == Phase.Approaching || State == Phase.Carrying))
                room.Defences?.Heat(OccupiedCell);
            switch (State)
            {
                case Phase.InHole:
                    timer -= Time.deltaTime;
                    if (timer <= 0f && pile.Delivered < pile.Count)
                    {
                        route = Random.Range(0, 8);
                        burrow = room.ChooseBurrow(pile, route, out target);
                        if (burrow) Emerge();
                        else timer = 0.5f;
                    }
                    break;
                case Phase.Emerging:
                    timer = Mathf.Min(1f, timer + Time.deltaTime * cellsPerSecond);
                    transform.position = Vector3.Lerp(HolePosition, room.Feet(entrance), timer);
                    if (timer >= 1f) State = Phase.Approaching;
                    break;
                case Phase.Stunned:
                    timer -= Time.deltaTime;
                    if (timer <= 0f) State = Phase.Approaching;
                    break;
                case Phase.AtGifts:
                    timer -= Time.deltaTime;
                    if (timer <= 0f) PickUpGift();
                    break;
                case Phase.Approaching:
                case Phase.Carrying:
                case Phase.Retreating:
                    Walk(Time.deltaTime * WalkCellsPerSecond);
                    break;
            }
        }

        private void Emerge()
        {
            entrance = burrow.Entrance(room);
            dodgeAvailable = Random.value < dodgeChance;
            approachVia = FlankCell(entrance, target.State.Cell);
            cell = next = entrance;
            heading = Vector3Int.zero;
            routeRetryAt = 0f;
            stepProgress = 0f;
            transform.position = HolePosition;
            body.sprite = downFrames[0];
            body.enabled = true;
            State = Phase.Emerging;
            timer = 0f;
            if (squeak) audioSource.PlayOneShot(squeak, 0.55f);
        }

        // Choose at most one bend for the whole raid. Carriers always take a route home.
        private Vector3Int? FlankCell(Vector3Int start, Vector3Int goal)
        {
            var span = goal - start;
            if ((route & 1) == 0 || Mathf.Abs(span.x) + Mathf.Abs(span.y) < 5) return null;
            var middle = new Vector3Int((start.x + goal.x) / 2, (start.y + goal.y) / 2, 0);
            var side = Mathf.Abs(span.x) >= Mathf.Abs(span.y) ? Vector3Int.up : Vector3Int.right;
            if ((route & 2) == 0) side = -side;
            for (int i = 0; i < 2; i++, side = -side)
            {
                var cell = middle + 2 * side;
                if (cell != start && cell != goal && room.IsOpen(cell) &&
                    room.Routes.NextStep(start, Vector3Int.zero, cell, route) != Vector3Int.zero &&
                    room.Routes.NextStep(cell, Vector3Int.zero, goal, route, true) != Vector3Int.zero)
                    return cell;
            }
            return null;
        }

        private void Walk(float distance)
        {
            if (Time.time < routeRetryAt) return;
            if (next != cell && !room.IsOpen(next))
            {
                next = cell;
                stepProgress = 0f;
                transform.position = room.Feet(cell);
            }
            while (distance > 0f)
            {
                if (cell == next)
                {
                    if (State == Phase.Approaching)
                    {
                        var dropped = pile.DroppedAt(cell);
                        if (dropped) target = dropped;
                    }
                    if (State == Phase.Approaching && (!target || !target.State.OnFloor))
                    {
                        approachVia = null;
                        target = pile.ChooseTarget(cell, route);
                        if (!target) State = Phase.Retreating;
                    }
                    bool approaching = State == Phase.Approaching;
                    var destination = approaching ? target.State.Cell : entrance;
                    if (cell == destination)
                    {
                        if (approaching)
                        {
                            State = Phase.AtGifts;
                            timer = pickupSeconds;
                        }
                        else
                        {
                            if (carried)
                            {
                                pile.Deliver(carried, transform, cell);
                                if (extraGift) pile.Deliver(extraGift, transform, cell);
                                carried = extraGift = null;
                                if (stealSound) audioSource.PlayOneShot(stealSound);
                            }
                            HideInHole();
                        }
                        return;
                    }
                    if (approachVia == cell) approachVia = null;
                    var direction = Dodge(destination);
                    if (direction == Vector3Int.zero && approaching && approachVia.HasValue)
                    {
                        direction = room.Routes.NextStep(cell, heading, approachVia.Value, route);
                        if (direction == Vector3Int.zero) approachVia = null;
                    }
                    if (direction == Vector3Int.zero)
                        direction = room.Routes.NextStep(cell, heading, destination, route, approaching);
                    if (direction == Vector3Int.zero)
                    {
                        if (approaching) target = pile.ChooseTarget(cell, route);
                        else
                        {
                            var escape = room.FindEscape(cell, heading, burrow, route);
                            if (escape)
                            {
                                burrow = escape;
                                entrance = escape.Entrance(room);
                            }
                        }
                        routeRetryAt = Time.time + 0.25f;
                        return;
                    }
                    heading = direction;
                    next = cell + heading;
                }

                float advance = Mathf.Min(distance, 1f - stepProgress);
                stepProgress += advance;
                distance -= advance;
                transform.position = Vector3.Lerp(room.Feet(cell), room.Feet(next), stepProgress);
                var frames = heading.x < 0 ? leftFrames : heading.x > 0 ? rightFrames : downFrames;
                body.sprite = frames[Mathf.Min((int)(stepProgress * frames.Length), frames.Length - 1)];
                if (stepProgress < 1f) return;
                cell = next;
                stepProgress = 0f;
            }
        }

        private void PickUpGift()
        {
            bool king = role == Role.King;
            Vector3? offset = king ? new Vector3(-0.24f, 1.65f, 0f) : (Vector3?)null;
            if (pile.TryLift(target, transform, cell, false, offset))
            {
                carried = target;
                if (king && furious)
                {
                    var nearby = pile.OtherGiftAt(cell);
                    if (pile.TryLift(nearby, transform, cell, false, new Vector3(0.50f, 1.30f, 0f)))
                        extraGift = nearby;
                }
                State = Phase.Carrying;
            }
            else State = Phase.Approaching;
        }

        // A mouse gets at most one sidestep per raid, and only on open ground in the line of fire.
        private Vector3Int Dodge(Vector3Int goal)
        {
            var hero = room.Player;
            if (!dodgeAvailable || !hero || room.MustSlide(cell, heading)) return Vector3Int.zero;
            var facing = hero.FacingDirection;
            var from = room.CellAt(hero.transform.position);
            int distance = Mathf.Abs(cell.x - from.x) + Mathf.Abs(cell.y - from.y);
            if (distance == 0 || distance > dangerRange || from + facing * distance != cell) return Vector3Int.zero;
            for (int i = 1; i < distance; i++) if (!room.IsOpen(from + facing * i)) return Vector3Int.zero;
            dodgeAvailable = false;
            var side = new Vector3Int(-facing.y, facing.x, 0) * (route % 2 == 0 ? 1 : -1);
            for (int i = 0; i < 2; i++, side = -side)
            {
                var nextCell = cell + side;
                if (room.IsOpen(nextCell) && (nextCell == goal ||
                    room.Routes.NextStep(nextCell, side, goal, route, State == Phase.Approaching) != Vector3Int.zero)) return side;
            }
            return Vector3Int.zero;
        }

        private void DropCargo(Vector3Int at)
        {
            if (carried) pile.Drop(carried, transform, at);
            if (extraGift) pile.Drop(extraGift, transform, at);
            carried = extraGift = null;
        }

        internal bool TryHit(Vector3Int impact, bool rolling)
        {
            if (State == Phase.InHole || State == Phase.Emerging || State == Phase.Stunned || OccupiedCell != impact)
                return false;
            int points = role == Role.King ? (rolling ? 50 : 15) : carried ? 25 : role == Role.Torch ? 20 : 10;
            DropCargo(impact);
            approachVia = null;
            target = null;
            if (role == Role.King)
            {
                cell = next = impact;
                stepProgress = 0f;
                transform.position = room.Feet(cell);
                State = Phase.Stunned;
                timer = rolling ? 3f : 1f;
                Sfx.Play("king_hurt");
            }
            else
            {
                HideInHole();
                if (hitSound) audioSource.PlayOneShot(hitSound, 0.65f);
            }
            Hit?.Invoke(points);
            return true;
        }

        private void HideInHole()
        {
            State = Phase.InHole;
            timer = float.PositiveInfinity;
            transform.rotation = Quaternion.identity;
            body.enabled = false;
        }
    }
}
