using UnityEngine;
using UnityEngine.Tilemaps;

namespace SnowGame
{
    public sealed class DefenceArt : ScriptableObject
    {
        public Font interfaceFont;
        public static Font InterfaceFont => Resources.Load<DefenceArt>("DefenceArt").interfaceFont;
        public Sprite snowPile;
        public Sprite rollingBall;
        public TileBase[] barriers;
        public Sprite[] torchDown, torchLeft, torchRight;
        public Sprite[] kingDown, kingLeft, kingRight;
    }
}
