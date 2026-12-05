using UnityEditor;
using UnityEngine;

namespace SnowGame.Editor
{
    [CustomEditor(typeof(GridMovement))]
    internal sealed class GridMovementEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying)
                return;

            var movement = (GridMovement)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Play Mode", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Held direction", movement.HeldDirection.ToString());
            EditorGUILayout.LabelField("Sliding", movement.IsSliding ? "Yes" : "No");
            if (movement.IsSliding)
                EditorGUILayout.LabelField("Slide target cell", movement.SlideTargetCell.ToString());
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
