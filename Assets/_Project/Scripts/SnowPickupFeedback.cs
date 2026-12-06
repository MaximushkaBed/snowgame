using System.Collections;
using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(SnowCollector), typeof(AudioSource))]
    public sealed class SnowPickupFeedback : MonoBehaviour
    {
        [SerializeField] private AudioClip pickupSound;
        [SerializeField, Range(0f, 1f)] private float volume = 0.8f;
        [SerializeField] private Sprite flake;
        [SerializeField, Min(0.01f)] private float duration = 0.22f;
        [SerializeField, Min(0.01f)] private float flakeScale = 0.16f;
        [SerializeField] private Vector2 target = new Vector2(0, 0.48f);
        [SerializeField] private Vector2[] flakeOffsets =
        {
            new Vector2(-0.42f, 0.18f), new Vector2(0.06f, 0.08f), new Vector2(0.43f, 0.24f)
        };

        internal Sprite Flake => flake;
        private SnowCollector collector;
        private AudioSource sound;
        private SpriteRenderer[] flakes;
        private Coroutine animationRoutine;

        private void Awake()
        {
            collector = GetComponent<SnowCollector>();
            sound = GetComponent<AudioSource>();
            var character = GetComponent<SpriteRenderer>();
            flakes = new SpriteRenderer[flake ? flakeOffsets.Length : 0];
            for (int i = 0; i < flakes.Length; i++)
            {
                var particle = new GameObject("Pickup Flake");
                particle.transform.SetParent(transform, false);
                var renderer = particle.AddComponent<SpriteRenderer>();
                renderer.sprite = flake;
                renderer.sortingLayerID = character.sortingLayerID;
                renderer.sortingOrder = character.sortingOrder + 1;
                renderer.enabled = false;
                flakes[i] = renderer;
            }
        }

        private void OnEnable() => collector.Collected += Play;

        private void OnDisable()
        {
            collector.Collected -= Play;
            if (animationRoutine != null)
                StopCoroutine(animationRoutine);
            HideFlakes();
        }

        private void Play()
        {
            if (pickupSound)
                sound.PlayOneShot(pickupSound, volume);
            if (flakes.Length == 0)
                return;
            if (animationRoutine != null)
                StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(AnimateFlakes());
        }

        private IEnumerator AnimateFlakes()
        {
            foreach (var particle in flakes)
            {
                particle.transform.localScale = Vector3.one * flakeScale;
                particle.enabled = true;
            }
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                for (int i = 0; i < flakes.Length; i++)
                    flakes[i].transform.localPosition = Vector2.Lerp(flakeOffsets[i], target, elapsed / duration);
                yield return null;
            }
            HideFlakes();
        }

        private void HideFlakes()
        {
            foreach (var particle in flakes)
                particle.enabled = false;
            animationRoutine = null;
        }
    }
}
