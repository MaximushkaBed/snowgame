using UnityEngine;

namespace SnowGame
{
    // Brings the Mouse King into the room for the final: a copy of the room's mouse with the King's
    // sprites from Resources/King, his laugh and hurt sounds. Nothing has to be placed in the scene.
    internal static class MouseKing
    {
        private const float Speed = 0.85f;           // a little slower than a mouse: he is big
        private const float StunSeconds = 1.5f;      // standing still after a snowball
        private const float FirstEmergeSeconds = 3f; // he comes out a few seconds after «Вперёд!»

        internal static MouseRaider Spawn()
        {
            var mouse = Object.FindFirstObjectByType<MouseRaider>();
            var down = Frames("mouse_king_down");
            var left = Frames("mouse_king_left");
            var right = Frames("mouse_king_right");
            if (!mouse || down == null || left == null || right == null)
            {
                Debug.LogWarning("The Mouse King needs a Mouse Raider in the room and his sprites in Resources/King.");
                return null;
            }

            var king = Object.Instantiate(mouse, mouse.transform.parent);
            king.BecomeKing(down, left, right,
                Resources.Load<AudioClip>("SFX/king_laugh"), Resources.Load<AudioClip>("SFX/king_hurt"),
                Speed, StunSeconds, FirstEmergeSeconds);
            return king;
        }

        // Each sheet holds two walking frames side by side; the feet stand at the bottom centre, 32 pixels per cell.
        private static Sprite[] Frames(string sheet)
        {
            var texture = Resources.Load<Texture2D>("King/" + sheet);
            if (!texture) return null;
            texture.filterMode = FilterMode.Point;
            int width = texture.width / 2;
            var frames = new Sprite[2];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(texture, new Rect(i * width, 0, width, texture.height), new Vector2(0.5f, 0f), 32f);
            return frames;
        }
    }
}
