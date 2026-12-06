using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    [RequireComponent(typeof(PlayerInput), typeof(SpriteRenderer), typeof(AudioSource))]
    public sealed class GridMovement : MonoBehaviour
    {
        [Header("Board")]
        [SerializeField] private Tilemap floor;
        [SerializeField] private Tilemap snowBlocks;
        [SerializeField] private Tilemap surface;
        [SerializeField] private TileBase iceTile;
        [SerializeField] private TileBase alternateIceTile;
        [Header("Movement")]
        [SerializeField] private AudioClip slideSound;
        [Tooltip("Seconds to walk one cell; a held direction keeps walking at this pace.")]
        [SerializeField, Min(0.01f)] private float secondsPerStep = 0.16f;
        [Tooltip("Time to slide across one cell, in seconds.")]
        [SerializeField, Min(0.01f)] private float secondsPerSlideCell = 0.14f;
        [Header("Facing")]
        [SerializeField] private Sprite upSprite;
        [SerializeField] private Sprite downSprite;
        [SerializeField] private Sprite leftSprite;
        [SerializeField] private Sprite rightSprite;

        public event System.Action<Vector3Int> EnteredCell;
        public event System.Action<Vector3Int> Walked;
        public event System.Action<Vector3, Vector3Int> SlideCellStarted;
        public Vector3Int HeldDirection => moveInput.Direction;
        public Vector3Int FacingDirection { get; private set; } = Vector3Int.right;
        public Sprite FacingSprite => FacingDirection.x != 0
            ? (FacingDirection.x > 0 ? rightSprite : leftSprite)
            : (FacingDirection.y > 0 ? upSprite : downSprite);
        public bool IsSliding => slide.IsActive;
        public bool IsWalking => walking;
        public Vector3Int SlideTargetCell => slide.TargetCell;

        private MouseRoom room;
        private PlayerInput input;
        private SpriteRenderer character;
        private AudioSource audioSource;
        private readonly GridMoveInput moveInput = new GridMoveInput();
        private readonly GridIceSlide slide = new GridIceSlide();
        private float nextStepTime;

        // A walking step moves the sprite to the next cell over secondsPerStep instead of jumping.
        private bool walking;
        private Vector3 walkFrom;
        private Vector3 walkTo;
        private Vector3Int walkCell;
        private Vector3Int walkDirection;
        private float walkElapsed;
        private Vector3Int queuedDirection;

        private void Awake()
        {
            floor.TryGetComponent(out room);
            input = GetComponent<PlayerInput>();
            character = GetComponent<SpriteRenderer>();
            audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            input.onActionTriggered += OnInput;
        }

        private void OnDisable()
        {
            input.onActionTriggered -= OnInput;
            moveInput.Reset();
            queuedDirection = Vector3Int.zero;
            if (walking)
            {
                transform.position = walkTo;
                walking = false;
            }
            if (IsSliding)
            {
                transform.position = slide.LastReachedPosition;
                slide.Stop();
            }
        }

        private void OnInput(InputAction.CallbackContext context)
        {
            if (!moveInput.ReadPress(context) || Time.timeScale <= 0f)
                return;
            // A tap during a step is remembered and played right after it.
            if (walking || IsSliding)
                queuedDirection = HeldDirection;
            else
                Step(HeldDirection);
        }

        private void Update()
        {
            if (IsSliding)
            {
                AdvanceSlide();
                return;
            }

            if (walking)
            {
                AdvanceWalk();
                if (walking || IsSliding)
                    return;
            }

            if (HeldDirection != Vector3Int.zero && Time.time >= nextStepTime && Time.timeScale > 0f)
                Step(HeldDirection);
        }

        private void Step(Vector3Int direction)
        {
            nextStepTime = Time.time + secondsPerStep;
            Vector3Int current = floor.WorldToCell(transform.position);
            if (!CanEnter(current + direction) && direction == HeldDirection && moveInput.OtherDirection != Vector3Int.zero &&
                CanEnter(current + moveInput.OtherDirection))
                direction = moveInput.OtherDirection;
            Face(direction);
            Vector3Int next = current + direction;
            if (!CanEnter(next)) return;

            // Keep the feet at their original offset inside the cell.
            walkFrom = transform.position;
            walkTo = PositionInNextCell(current, next);
            walkCell = next;
            walkDirection = direction;
            walkElapsed = 0f;
            walking = true;
            Walked?.Invoke(direction);
        }

        internal void Face(Vector3Int direction)
        {
            FacingDirection = direction;
            character.sprite = FacingSprite;
        }

        private void AdvanceWalk()
        {
            walkElapsed += Time.deltaTime;
            if (walkElapsed < secondsPerStep)
            {
                transform.position = Vector3.Lerp(walkFrom, walkTo, walkElapsed / secondsPerStep);
                return;
            }

            transform.position = walkTo;
            walking = false;
            nextStepTime = Mathf.Min(nextStepTime, Time.time); // a held key continues without a pause
            EnteredCell?.Invoke(walkCell);
            if (!isActiveAndEnabled)
                return;
            if (TryStartSlideCell(walkCell, walkDirection))
            {
                if (slideSound)
                    audioSource.PlayOneShot(slideSound);
                return;
            }

            FinishStep();
        }

        private void FinishStep()
        {
            var turn = queuedDirection;
            queuedDirection = Vector3Int.zero;
            if (turn != Vector3Int.zero && HeldDirection == Vector3Int.zero)
                Step(turn);
        }

        internal bool IsEntering(Vector3Int cell) => (walking && walkCell == cell) || (IsSliding && slide.TargetCell == cell);

        private bool CanEnter(Vector3Int cell)
        {
            return room ? room.IsOpen(cell) : floor.HasTile(cell) && !snowBlocks.HasTile(cell);
        }

        private Vector3 PositionInNextCell(Vector3Int current, Vector3Int next)
        {
            return transform.position + (floor.GetCellCenterWorld(next) - floor.GetCellCenterWorld(current));
        }

        private bool TryStartSlideCell(Vector3Int current, Vector3Int direction)
        {
            TileBase tile = surface.GetTile(current);
            Vector3Int next = current + direction;
            if (!tile || (tile != iceTile && tile != alternateIceTile) || !CanEnter(next))
                return false;

            slide.BeginCell(direction, next, transform.position, PositionInNextCell(current, next));
            SlideCellStarted?.Invoke(floor.GetCellCenterWorld(current), direction);
            return true;
        }

        private void AdvanceSlide()
        {
            bool arrived = slide.Advance(Time.deltaTime, secondsPerSlideCell, out Vector3 position);
            transform.position = position;
            if (!arrived)
                return;

            Vector3Int cell = slide.TargetCell;
            EnteredCell?.Invoke(cell);
            if (!IsSliding || TryStartSlideCell(cell, slide.Direction))
                return;

            slide.Stop();
            nextStepTime = Time.time;
            FinishStep();
        }
    }
}
