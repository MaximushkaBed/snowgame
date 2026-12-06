using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(SpriteRenderer), typeof(AudioSource))]
    public sealed class MouseRaider : MonoBehaviour
    {
        public enum Phase { InHole, Emerging, Approaching, AtGifts, Carrying, KnockedBack, Stunned }

        [SerializeField] private MouseRoom room;
        [SerializeField] private Vector3Int entrance = new Vector3Int(8, 10, 0);
        [SerializeField] private Vector3Int gifts = new Vector3Int(8, 4, 0);
        [SerializeField] private Vector2 holeOffset = new Vector2(-0.45f, 0.65f);
        [SerializeField, Min(0.05f)] private float cellsPerSecond = 1.5f;
        [SerializeField, Min(0f)] private float emergeDelay = 1f;
        [SerializeField, Min(0.05f)] private float returnSeconds = 0.5f;
        [SerializeField] private Sprite[] downFrames;
        [SerializeField] private Sprite[] leftFrames;
        [SerializeField] private Sprite[] rightFrames;
        [SerializeField] private AudioClip squeak;
        [SerializeField] private AudioClip hitSound;

        [SerializeField] private GiftPile pile;
        [SerializeField] private SpriteRenderer parcel;
        [SerializeField] private AudioClip stealSound;
        [SerializeField, Min(0f)] private float pickupSeconds = 0.4f;

        // Round rules listen here: true when the mouse was carrying a gift at the moment of the hit.
        public static event System.Action<bool> Hit;
        // Later rounds make every mouse faster; RoundReferee sets it when a round starts.
        public static float SpeedScale = 1f;

        // The Mouse King uses the same route, but a snowball only stuns him and makes him drop the gift.
        // True when he was carrying a gift at the moment of the hit.
        public static event System.Action<bool> KingHit;
        public bool IsKing { get; private set; }

        private int giftId = -1;
        private float kingSpeed = 1f;
        private float stunSeconds;
        private Color tint = Color.white;
        public Phase State { get; private set; }
        public float WalkCellsPerSecond => cellsPerSecond * SpeedScale * kingSpeed;
        public Vector3Int OccupiedCell => stepProgress >= 0.5f ? next : cell;

        private SpriteRenderer body;
        private AudioSource audioSource;
        private Vector3Int cell, next, heading;
        private float stepProgress, timer;
        private Vector3 hitPosition;
        private float routeRetryAt;

        private Vector3 HolePosition => room.Center(entrance) + (Vector3)holeOffset;

        private void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (!room || !pile || !parcel || !HasFrames(downFrames) || !HasFrames(leftFrames) || !HasFrames(rightFrames))
            {
                Debug.LogError("Assign the mouse room, gifts, carried sprite and animation frames.", this);
                enabled = false;
                return;
            }
            room.Register(this);
            HideInHole();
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
            ReleaseGift(false);
            if (room) room.Unregister(this);
            body.enabled = false;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            switch (State)
            {
                case Phase.InHole:
                    timer -= Time.deltaTime;
                    if (timer <= 0f && pile.Delivered < pile.Count && room.IsOpen(entrance)) Emerge();
                    break;
                case Phase.Emerging:
                    timer = Mathf.Min(1f, timer + Time.deltaTime * cellsPerSecond);
                    transform.position = Vector3.Lerp(HolePosition, room.Feet(entrance), timer);
                    if (timer >= 1f) State = Phase.Approaching;
                    break;
                case Phase.AtGifts:
                    timer -= Time.deltaTime;
                    if (timer <= 0f) PickUpGift();
                    break;
                case Phase.Approaching:
                case Phase.Carrying:
                    Walk(Time.deltaTime * WalkCellsPerSecond);
                    break;
                case Phase.KnockedBack:
                    ReturnToHole();
                    break;
                case Phase.Stunned:
                    // He blinks while stunned, then walks on from where he stands.
                    timer -= Time.deltaTime;
                    body.color = Mathf.Repeat(timer, 0.2f) < 0.1f ? new Color(1f, 0.55f, 0.55f) : tint;
                    if (timer <= 0f)
                    {
                        body.color = tint;
                        State = Phase.Approaching;
                    }
                    break;
            }
        }

        // Turns a copy of the room's mouse into the Mouse King: his sprites, sounds, speed and stun time.
        internal void BecomeKing(Sprite[] down, Sprite[] left, Sprite[] right, AudioClip laugh, AudioClip hurt,
            float speed, float stun, float firstEmergeDelay)
        {
            IsKing = true;
            name = "Mouse King";
            downFrames = down;
            leftFrames = left;
            rightFrames = right;
            if (laugh) squeak = laugh;
            if (hurt) hitSound = hurt;
            kingSpeed = speed;
            stunSeconds = stun;
            timer = firstEmergeDelay;
            // He is twice as tall as a mouse, so the gift rides higher.
            parcel.transform.localPosition *= 1.8f;
        }

        // The last part of the final: the King gets faster and turns red.
        internal void Enrage(float speedFactor)
        {
            kingSpeed *= speedFactor;
            tint = new Color(1f, 0.75f, 0.75f);
            body.color = tint;
            if (squeak) audioSource.PlayOneShot(squeak);
        }

        private void Emerge()
        {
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

        private void Walk(float distance)
        {
            if (Time.time < routeRetryAt) return;
            if (next != cell && !room.IsOpen(next))
            {
                next = cell;
                stepProgress = 0f;
                transform.position = room.Feet(cell);
            }
            var destination = State == Phase.Carrying ? entrance : gifts;
            while (distance > 0f)
            {
                if (cell == next)
                {
                    if (cell == destination && !room.MustSlide(cell, heading))
                    {
                        if (State == Phase.Carrying)
                        {
                            ReleaseGift(true);
                            if (stealSound) audioSource.PlayOneShot(stealSound);
                            HideInHole();
                        }
                        else
                        {
                            State = Phase.AtGifts;
                            timer = pickupSeconds;
                        }
                        return;
                    }
                    var direction = room.Routes.NextStep(cell, heading, destination);
                    if (direction == Vector3Int.zero)
                    {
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
            giftId = pile.TakeGift();
            if (giftId < 0)
            {
                HideInHole();
                return;
            }
            parcel.sprite = pile.Icon(giftId);
            parcel.enabled = true;
            State = Phase.Carrying;
        }

        private void ReleaseGift(bool delivered)
        {
            if (giftId < 0) return;
            if (pile) pile.FinishCarry(giftId, delivered);
            giftId = -1;
            if (parcel) parcel.enabled = false;
        }

        internal bool TryHit(Vector3Int target)
        {
            if ((State != Phase.Approaching && State != Phase.AtGifts && State != Phase.Carrying) || OccupiedCell != target)
                return false;
            if (IsKing)
            {
                StunKing();
                return true;
            }
            Hit?.Invoke(giftId >= 0);
            ReleaseGift(false);
            State = Phase.KnockedBack;
            hitPosition = transform.position;
            timer = 0f;
            if (hitSound) audioSource.PlayOneShot(hitSound);
            if (squeak) audioSource.PlayOneShot(squeak);
            return true;
        }

        // The King drops the gift (it goes back under the tree) and stands still for a moment on his cell.
        private void StunKing()
        {
            KingHit?.Invoke(giftId >= 0);
            ReleaseGift(false);
            cell = next = OccupiedCell;
            stepProgress = 0f;
            transform.position = room.Feet(cell);
            State = Phase.Stunned;
            timer = stunSeconds;
            if (hitSound) audioSource.PlayOneShot(hitSound);
        }

        private void ReturnToHole()
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / returnSeconds);
            transform.position = Vector3.Lerp(hitPosition, HolePosition, t)
                + Vector3.up * (4f * t * (1f - t));
            transform.rotation = Quaternion.Euler(0f, 0f, 360f * t);
            if (t >= 1f) HideInHole();
        }

        private void HideInHole()
        {
            State = Phase.InHole;
            timer = emergeDelay;
            transform.rotation = Quaternion.identity;
            body.enabled = false;
        }
    }
}
