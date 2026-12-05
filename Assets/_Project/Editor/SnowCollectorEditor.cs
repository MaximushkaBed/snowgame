using UnityEditor;
using UnityEngine;

namespace SnowGame.Editor
{
    [CustomEditor(typeof(SnowCollector))]
    internal sealed class SnowCollectorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying)
                return;

            var collector = (SnowCollector)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Play Mode", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Snow", $"{collector.Amount} / {collector.Capacity}");
            EditorGUILayout.LabelField("Last result", collector.LastResult.ToString());
            if (collector.LastResult != SnowCollector.PickupResult.None)
                EditorGUILayout.LabelField("Last cell", collector.LastCell.ToString());
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
