using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SnowGame.Editor
{
    internal static class NurserySetup
    {
        private const string Nursery = "Assets/Scenes/Nursery.unity";

        [MenuItem("Tools/SnowGame/Create Nursery Copy")]
        internal static void CreateCopy()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var copy = AssetDatabase.GenerateUniqueAssetPath(Nursery);
            if (!AssetDatabase.CopyAsset(Nursery, copy))
                throw new IOException($"Could not copy {Nursery} to {copy}");
            EditorSceneManager.OpenScene(copy);
        }
    }
}
