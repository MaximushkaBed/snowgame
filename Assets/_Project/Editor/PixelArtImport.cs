using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SnowGame.Editor
{
    internal static class PixelArtImport
    {
        private const string SpriteFolder = "Assets/_Project/Sprites";
        internal const int PixelsPerUnit = 32;

        [MenuItem("Tools/SnowGame/Apply Pixel Art Settings")]
        private static void Apply()
        {
            var factories = new SpriteDataProviderFactories();
            factories.Init();

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                string name = Path.GetFileNameWithoutExtension(path);
                bool isCharacter = path.StartsWith(SpriteFolder + "/characters/", System.StringComparison.Ordinal);
                bool standsOnCell = name == "tree_big" || name == "tree" || name == "snowball_rolling";

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = isCharacter ? SpriteImportMode.Multiple : SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)(standsOnCell ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
                importer.SetTextureSettings(settings);

                if (isCharacter)
                    SlicePair(importer, name, factories);

                importer.SaveAndReimport();
            }
        }

        // Each character sheet supplied with the game has two equally wide frames.
        private static void SlicePair(TextureImporter importer, string name, SpriteDataProviderFactories factories)
        {
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existing = provider.GetSpriteRects();
            var frames = new SpriteRect[2];
            var ids = new List<SpriteNameFileIdPair>();

            for (int i = 0; i < frames.Length; i++)
            {
                string frameName = $"{name}_{i}";
                var frame = existing.FirstOrDefault(sprite => sprite.name == frameName)
                    ?? new SpriteRect { spriteID = GUID.Generate() };
                frame.name = frameName;
                frame.rect = new Rect(i * width / 2, 0, width / 2, height);
                frame.alignment = SpriteAlignment.BottomCenter;
                frame.pivot = new Vector2(0.5f, 0);
                frames[i] = frame;
                ids.Add(new SpriteNameFileIdPair(frameName, frame.spriteID));
            }

            provider.SetSpriteRects(frames);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(ids);
            provider.Apply();
        }
    }
}
