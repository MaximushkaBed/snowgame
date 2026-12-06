using UnityEngine;
using UnityEngine.InputSystem;

namespace SnowGame
{
    [RequireComponent(typeof(Camera))]
    public sealed class RoomCamera : MonoBehaviour
    {
        private const float RoomWidth = 640f / 32f;
        private const float RoomHeight = 552f / 32f;
        private Camera view;
        private Transform stage;
        private float aspect;

        private void Awake()
        {
            view = GetComponent<Camera>();
            var sprite = Resources.Load<Sprite>("UI/theatre");
            if (sprite)
            {
                var backdrop = new GameObject("Toy Theatre").AddComponent<SpriteRenderer>();
                stage = backdrop.transform;
                stage.SetParent(transform, false);
                stage.localPosition = Vector3.forward * 15f;
                backdrop.sortingOrder = -1000;
                backdrop.sprite = sprite;
            }
            Fit();
        }

        private void LateUpdate()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f11Key.wasPressedThisFrame && !Application.isEditor)
            {
                bool windowed = Screen.fullScreen;
                var desktop = Screen.currentResolution;
                int width = windowed ? Mathf.Min(1280, desktop.width * 4 / 5) : Display.main.systemWidth;
                int height = windowed ? Mathf.Min(800, desktop.height * 4 / 5) : Display.main.systemHeight;
                Screen.SetResolution(width, height, windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
            }
            if (!Mathf.Approximately(view.aspect, aspect)) Fit();
        }

        private void Fit()
        {
            aspect = Mathf.Max(0.01f, view.aspect);
            float height = Mathf.Max(RoomHeight, RoomWidth / aspect);
            view.orthographicSize = height * 0.5f;
            if (!stage) return;
            var size = stage.GetComponent<SpriteRenderer>().sprite.bounds.size;
            float scale = Mathf.Max(height / size.y, height * aspect / size.x);
            stage.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
