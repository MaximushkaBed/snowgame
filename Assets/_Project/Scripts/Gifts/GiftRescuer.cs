using UnityEngine;

namespace SnowGame
{
    [RequireComponent(typeof(GridMovement))]
    public sealed class GiftRescuer : MonoBehaviour
    {
        [SerializeField] private GiftPile pile;
        [SerializeField] private MouseRoom room;
        private GridMovement movement;
        private RoomGift carried;
        private Camera boardCamera;
        private GUIStyle markerStyle;

        private void Start() => boardCamera = Camera.main;

        private void OnGUI()
        {
            if (!carried || !boardCamera || !RoundSession.Flow.RunsGameplay) return;
            if (markerStyle == null)
            {
                markerStyle = new GUIStyle(GUI.skin.box) { font = DefenceArt.InterfaceFont, alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold };
                markerStyle.normal.textColor = new Color(1f, 0.88f, 0.58f);
            }
            var pos = boardCamera.WorldToScreenPoint(room.Center(pile.ReturnCell));
            float scale = Screen.height / 552f;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.Box(new Rect(pos.x / scale - 52, (Screen.height - pos.y) / scale + 8, 104, 24),
                Localization.Get("return_here", "Вернуть сюда"), markerStyle);
            GUI.matrix = old;
        }


        private void Awake() => movement = GetComponent<GridMovement>();
        private void OnEnable()
        {
            movement.EnteredCell += Visit;
            pile.Dropped += CatchAtFeet;
        }
        private void OnDisable()
        {
            movement.EnteredCell -= Visit;
            pile.Dropped -= CatchAtFeet;
            if (pile && carried && room) pile.Drop(carried, transform, room.CellAt(transform.position));
            carried = null;
        }

        private void CatchAtFeet(RoomGift gift)
        {
            if (!carried && RoundSession.Flow.RunsGameplay && room.CellAt(transform.position) == gift.State.Cell)
                Collect(gift, gift.State.Cell);
        }

        private void Visit(Vector3Int cell)
        {
            if (carried)
            {
                if (cell != pile.ReturnCell) return;
                pile.Rescue(carried, transform);
                carried = null;
                return;
            }
            Collect(pile.DroppedAt(cell), cell);
        }

        private void Collect(RoomGift gift, Vector3Int cell)
        {
            if (!pile.TryLift(gift, transform, cell, true)) return;
            if (cell == pile.ReturnCell) pile.Rescue(gift, transform);
            else carried = gift;
        }
    }
}
