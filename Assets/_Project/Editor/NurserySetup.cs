using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace SnowGame.Editor
{
    internal static class NurserySetup
    {
        private const string Sample = "Assets/Scenes/SampleScene.unity";
        private const string SpriteFolder = "Assets/_Project/Sprites/";
        private const string TileFolder = "Assets/_Project/Tiles/";
        private const int Cell = PixelArtImport.PixelsPerUnit;

        // Rows follow the artwork from top to bottom. I = ice, S = snow, B = block.
        private static readonly string[] Layout =
        {
            "SS...SS...S.....S",
            "...BBBB...BBB....",
            "......I...I.B....",
            "............BIII.",
            "IIBBB.......B....",
            "....B.......BBB..",
            "S...BS........S..",
            "IIBBBIII.IIIIIIII",
            "....S..S.BBBB....",
            "SB....B........SS",
            "SB...BB...SS....S",
        };

        [MenuItem("Tools/SnowGame/Create Nursery Copy")]
        internal static void CreateCopy()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/Nursery.unity");
            if (!AssetDatabase.CopyAsset(Sample, path))
                throw new IOException($"Could not copy {Sample} to {path}");

            var scene = EditorSceneManager.OpenScene(path);
            ConfigureCamera(Camera.main);
            Place("Nursery Background", Sprite("background/room_background"), 320, 304, -10);
            PaintBoard();
            Place("Christmas Tree", Sprite("objects/tree_big"), 324, 374, 4);
            Place("Nutcracker", Sprite("characters/nutcracker_right", "nutcracker_right_0"), 96, 278, 5);

            var hud = new GameObject("HUD Artwork").transform;
            Place("Bar", Sprite("ui/hud_bar"), 320, 28, 10, hud);
            Place("Nutcracker Portrait", Sprite("ui/portrait_nutcracker"), 38, 28, 11, hud);
            Place("Mouse King Portrait", Sprite("ui/portrait_mouse_king"), 262, 28, 11, hud);
            Place("Snowflake", Sprite("ui/icon_snowflake"), 507, 28, 11, hud);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException($"Could not save {path}");
        }

        private static void ConfigureCamera(Camera camera)
        {
            camera.transform.position = new Vector3(8.5f, 7.0625f, -10);
            camera.orthographic = true;
            camera.orthographicSize = 552f / (2 * Cell);
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.backgroundColor = Color.black;
            var pixelCamera = camera.gameObject.AddComponent<PixelPerfectCamera>();
            pixelCamera.assetsPPU = Cell;
            pixelCamera.refResolutionX = 640;
            pixelCamera.refResolutionY = 552;
            pixelCamera.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
            pixelCamera.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
        }

        private static void PaintBoard()
        {
            var board = new GameObject("Board").AddComponent<Grid>();
            Tilemap floor = MakeLayer(board, "Floor", 0);
            // The background supplies the floor artwork, including the snow along the walls.
            floor.GetComponent<TilemapRenderer>().enabled = false;
            Tilemap iceLayer = MakeLayer(board, "Ice", 1);
            Tilemap blocks = MakeLayer(board, "Snow Blocks", 2);
            Tile[] wood = { TileAsset("floor"), TileAsset("floor_alt"), TileAsset("floor_speck") };
            Tile snow = TileAsset("snow");
            Tile ice = TileAsset("ice");
            Tile block = TileAsset("snow_block_0");

            for (int row = 0; row < Layout.Length; row++)
            {
                for (int col = 0; col < Layout[row].Length; col++)
                {
                    var position = new Vector3Int(col, Layout.Length - 1 - row, 0);
                    char cell = Layout[row][col];
                    var groundTile = cell == 'S' ? snow : wood[(col * 7 + row * 2 + col / 3) % wood.Length];
                    floor.SetTile(position, groundTile);
                    switch (cell)
                    {
                        case 'I': iceLayer.SetTile(position, ice); break;
                        case 'B': blocks.SetTile(position, block); break;
                    }
                }
            }
        }

        private static Tilemap MakeLayer(Grid grid, string name, int order)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(grid.transform, false);
            var map = layer.AddComponent<Tilemap>();
            layer.AddComponent<TilemapRenderer>().sortingOrder = order;
            return map;
        }

        private static Tile TileAsset(string name)
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(TileFolder + name + ".asset");
            return tile ? tile : throw new FileNotFoundException("Missing tile: " + name);
        }

        private static Sprite Sprite(string relativePath, string frame = null)
        {
            return AssetDatabase.LoadAllAssetsAtPath(SpriteFolder + relativePath + ".png")
                .OfType<Sprite>().First(sprite => frame == null || sprite.name == frame);
        }

        // Artwork coordinates start at the top left. Board cell (0, 0) starts at pixel (48, 502).
        private static void Place(string name, Sprite sprite, int x, int y, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((x - 48f) / Cell, (502f - y) / Cell, 0);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
        }
    }
}
