using UnityEditor;
using UnityEngine;

namespace SnowGame.Editor
{
    [CustomEditor(typeof(MouseRaider))]
    internal sealed class MouseRaiderEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying) return;
            var mouse = (MouseRaider)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("State", mouse.State.ToString());
            EditorGUILayout.LabelField("Walking speed (cells/s)", mouse.WalkCellsPerSecond.ToString("0.##"));
            if (mouse.State == MouseRaider.Phase.Approaching || mouse.State == MouseRaider.Phase.AtGifts || mouse.State == MouseRaider.Phase.Carrying)
                EditorGUILayout.LabelField("Occupied cell", mouse.OccupiedCell.ToString());
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
