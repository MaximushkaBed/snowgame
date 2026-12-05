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
        [Tooltip("Seconds between walking steps while a direction is held.")]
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
        public Vector3Int SlideTargetCell => slide.TargetCell;

        private PlayerInput input;
        private SpriteRenderer character;
        private AudioSource audioSource;
        private readonly GridMoveInput moveInput = new GridMoveInput();
        private readonly GridIceSlide slide = new GridIceSlide();
        private float nextStepTime;

        private void Awake()
        {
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
            if (IsSliding)
            {
                transform.position = slide.LastReachedPosition;
                slide.Stop();
            }
        }

        private void OnInput(InputAction.CallbackContext context)
        {
            if (moveInput.ReadPress(context) && !IsSliding && Time.timeScale > 0f)
                Step(HeldDirection);
        }

        private void Update()
        {
            if (IsSliding)
            {
                AdvanceSlide();
                return;
            }

            if (HeldDirection != Vector3Int.zero && Time.time >= nextStepTime && Time.timeScale > 0f)
                Step(HeldDirection);
        }

        private void Step(Vector3Int direction)
        {
            nextStepTime = Time.time + secondsPerStep;
            FacingDirection = direction;
            character.sprite = FacingSprite;
            Vector3Int current = floor.WorldToCell(transform.position);
            Vector3Int next = current + direction;
            if (!CanEnter(next))
                return;

            // Keep the feet at their original offset inside the cell.
            transform.position = PositionInNextCell(current, next);
            EnteredCell?.Invoke(next);
            if (!isActiveAndEnabled)
                return;
            if (!TryStartSlideCell(next, direction))
            {
                Walked?.Invoke(direction);
                return;
            }
            if (slideSound)
                audioSource.PlayOneShot(slideSound);
        }

        private bool CanEnter(Vector3Int cell)
        {
            return floor.HasTile(cell) && !snowBlocks.HasTile(cell);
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
            nextStepTime = Time.time + secondsPerStep;
        }
    }
}
