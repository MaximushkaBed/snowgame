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
        private RoomGift returned;
        private float returnedUntil;

        private void Start() => boardCamera = Camera.main;

        private void OnGUI()
        {
            if (!boardCamera || !RoundSession.Flow.RunsGameplay || Event.current.type != EventType.Repaint) return;
            Vector3Int cell = pile.ReturnCell;
            string caption;
            if (carried) caption = Localization.Get("return_here", "Вернуть сюда");
            else
            {
                var drop = pile.ClosestDrop(room.CellAt(transform.position));
                if (drop)
                {
                    cell = drop.State.Cell;
                    caption = Localization.Get("gift_pick_up", "Подобрать");
                }
                else if (returned && Time.time < returnedUntil && returned.State.Location == GiftLocation.Waiting)
                    caption = Localization.Get("gift_returned", "Подарок спасён");
                else return;
            }
            if (markerStyle == null)
            {
                markerStyle = new GUIStyle(GUI.skin.box) { font = DefenceArt.InterfaceFont, alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold };
                markerStyle.normal.textColor = new Color(1f, 0.88f, 0.58f);
            }
            var pos = boardCamera.WorldToScreenPoint(room.Center(cell));
            var next = boardCamera.WorldToScreenPoint(room.Center(cell + Vector3Int.up));
            float scale = Screen.height / 552f;
            float half = Mathf.Abs(next.y - pos.y) / (2f * scale);
            float x = pos.x / scale, y = (Screen.height - pos.y) / scale;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var color = GUI.color;
            GUI.color = markerStyle.normal.textColor;
            for (int dx = -1; dx <= 1; dx += 2)
                for (int dy = -1; dy <= 1; dy += 2)
                {
                    float edgeX = x + dx * half, edgeY = y + dy * half;
                    GUI.DrawTexture(new Rect(edgeX - (dx > 0 ? 6 : 0), edgeY - (dy > 0 ? 2 : 0), 6, 2), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(edgeX - (dx > 0 ? 2 : 0), edgeY - (dy > 0 ? 6 : 0), 2, 6), Texture2D.whiteTexture);
                }
            GUI.color = color;
            var content = new GUIContent(caption);
            float width = markerStyle.CalcSize(content).x + 12;
            GUI.Box(new Rect(x - width / 2, y + half + 2, width, 20), content, markerStyle);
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
                Return(carried);
                carried = null;
                return;
            }
            Collect(pile.DroppedAt(cell), cell);
        }

        private void Collect(RoomGift gift, Vector3Int cell)
        {
            if (!pile.TryLift(gift, transform, cell, true)) return;
            if (cell == pile.ReturnCell) Return(gift);
            else carried = gift;
        }

        private void Return(RoomGift gift)
        {
            pile.Rescue(gift, transform);
            returned = gift;
            returnedUntil = Time.time + 1f;
        }
    }
}
