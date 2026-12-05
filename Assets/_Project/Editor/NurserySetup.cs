using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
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
            Place("Nursery Background", Sprite("background/room_background_no_snow"), 320, 304, -10);
            PaintBoard(out Tilemap floor, out Tilemap surface, out Tilemap blocks);
            Place("Christmas Tree", Sprite("objects/tree_big"), 324, 374, 4);
            var player = Place("Nutcracker", Sprite("characters/nutcracker_right", "nutcracker_right_0"), 96, 278, 5);
            ConfigurePlayer(player, floor, surface, blocks);

            var hud = new GameObject("HUD Artwork").transform;
            Place("Bar", Sprite("ui/hud_bar"), 320, 28, 10, hud);
            Place("Nutcracker Portrait", Sprite("ui/portrait_nutcracker"), 38, 28, 11, hud);
            Place("Mouse King Portrait", Sprite("ui/portrait_mouse_king"), 262, 28, 11, hud);
            Place("Snowflake", Sprite("ui/icon_snowflake"), 507, 28, 11, hud);
            SnowPickupSetup.Install(player, surface, hud);
            ConfigureSnowball(player, floor, blocks);
            SnowPickupSetup.ConfigureThrowHint(hud, player.GetComponent<SnowballThrower>());
            ConfigureMouse(floor, surface, blocks);
            ConfigureGifts(GameObject.Find("Mouse Raider").GetComponent<MouseRaider>(), hud);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException($"Could not save {path}");
        }

        internal static void ConfigurePlayer(GameObject player, Tilemap floor, Tilemap surface, Tilemap blocks)
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
            if (!actions || actions.FindAction("Player/Move") == null)
                throw new InvalidOperationException("Missing input action Player/Move");

            if (!player.TryGetComponent(out PlayerInput input))
                input = player.AddComponent<PlayerInput>();
            input.actions = actions;
            input.defaultActionMap = "Player";
            input.defaultControlScheme = "Keyboard&Mouse";
            input.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
            if (!player.TryGetComponent(out AudioSource sound))
                sound = player.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            if (!player.TryGetComponent(out GridMovement movement))
                movement = player.AddComponent<GridMovement>();
            var settings = new SerializedObject(movement);
            settings.FindProperty("floor").objectReferenceValue = floor;
            settings.FindProperty("snowBlocks").objectReferenceValue = blocks;
            settings.FindProperty("surface").objectReferenceValue = surface;
            settings.FindProperty("iceTile").objectReferenceValue = TileAsset("ice");
            settings.FindProperty("alternateIceTile").objectReferenceValue = TileAsset("ice_alt");
            settings.FindProperty("slideSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/_Project/Resources/SFX/ice_slide.wav");
            foreach (string direction in new[] { "up", "down", "left", "right" })
            {
                string sheet = "nutcracker_" + direction;
                settings.FindProperty(direction + "Sprite").objectReferenceValue = Sprite("characters/" + sheet, sheet + "_0");
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            ConfigureWalkAnimation(player);
            if (!player.TryGetComponent(out IceSlideTrail trail))
                trail = player.AddComponent<IceSlideTrail>();
            var trailSettings = new SerializedObject(trail);
            trailSettings.FindProperty("skidMark").objectReferenceValue = Sprite("objects/ice_skid");
            trailSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void ConfigureMouse(Tilemap floor, Tilemap surface, Tilemap blocks)
        {
            var room = floor.gameObject.AddComponent<MouseRoom>();
            var board = new SerializedObject(room);
            board.FindProperty("blocks").objectReferenceValue = blocks;
            board.FindProperty("surface").objectReferenceValue = surface;
            board.FindProperty("ice").objectReferenceValue = TileAsset("ice");
            board.FindProperty("alternateIce").objectReferenceValue = TileAsset("ice_alt");
            board.ApplyModifiedPropertiesWithoutUndo();

            var mouse = new GameObject("Mouse Raider");
            var renderer = mouse.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite("characters/mouse_down", "mouse_down_0");
            renderer.sortingOrder = 6;
            renderer.enabled = false;
            mouse.transform.position = floor.GetCellCenterWorld(new Vector3Int(8, 10, 0));
            mouse.AddComponent<AudioSource>().playOnAwake = false;
            var settings = new SerializedObject(mouse.AddComponent<MouseRaider>());
            settings.FindProperty("room").objectReferenceValue = room;
            settings.FindProperty("squeak").objectReferenceValue = Sound("mouse_squeak");
            settings.FindProperty("hitSound").objectReferenceValue = Sound("snowball_hit");
            foreach (string direction in new[] { "down", "left", "right" })
            {
                var frames = settings.FindProperty(direction + "Frames");
                frames.arraySize = 2;
                string sheet = "mouse_" + direction;
                for (int i = 0; i < frames.arraySize; i++)
                    frames.GetArrayElementAtIndex(i).objectReferenceValue = Sprite("characters/" + sheet, sheet + "_" + i);
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void ConfigureGifts(MouseRaider mouse, Transform hud)
        {
            var pile = GameObject.Find("Christmas Tree").AddComponent<GiftPile>();
            var stock = new SerializedObject(pile);
            var gifts = stock.FindProperty("gifts");
            string[] colors = { "red", "green", "blue", "green", "blue", "red" };
            gifts.arraySize = colors.Length;
            for (int i = 0; i < colors.Length; i++)
                gifts.GetArrayElementAtIndex(i).objectReferenceValue = Sprite("objects/gift_" + colors[i]);
            stock.ApplyModifiedPropertiesWithoutUndo();

            var parcel = new GameObject("Carried Gift").AddComponent<SpriteRenderer>();
            parcel.transform.SetParent(mouse.transform, false);
            parcel.transform.localPosition = Vector3.up * 1.1f;
            parcel.transform.localScale = Vector3.one * 0.7f;
            parcel.sprite = Sprite("objects/gift_red");
            parcel.sortingOrder = 7;
            parcel.enabled = false;
            var raider = new SerializedObject(mouse);
            raider.FindProperty("pile").objectReferenceValue = pile;
            raider.FindProperty("parcel").objectReferenceValue = parcel;
            raider.FindProperty("stealSound").objectReferenceValue = Sound("mouse_steal");
            raider.ApplyModifiedPropertiesWithoutUndo();

            var tray = new GameObject("Gifts Remaining");
            tray.transform.SetParent(hud, false);
            tray.transform.localPosition = new Vector3((82f - 48) / Cell, (502f - 28) / Cell, 0f);
            var counter = new SerializedObject(tray.AddComponent<GiftCounter>());
            counter.FindProperty("pile").objectReferenceValue = pile;
            counter.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void ConfigureSnowball(GameObject player, Tilemap floor, Tilemap blocks)
        {
            if (!player.TryGetComponent(out SnowballThrower thrower))
                thrower = player.AddComponent<SnowballThrower>();
            var settings = new SerializedObject(thrower);
            settings.FindProperty("floor").objectReferenceValue = floor;
            settings.FindProperty("blocks").objectReferenceValue = blocks;
            settings.FindProperty("ball").objectReferenceValue = Sprite("objects/snowball");
            settings.FindProperty("throwLeft").objectReferenceValue = Sprite("characters/nutcracker_throw_left", "nutcracker_throw_left_1");
            settings.FindProperty("throwRight").objectReferenceValue = Sprite("characters/nutcracker_throw_right", "nutcracker_throw_right_1");
            settings.FindProperty("throwSound").objectReferenceValue = Sound("snowball_throw");
            settings.FindProperty("splatSound").objectReferenceValue = Sound("snowball_splat");
            settings.FindProperty("emptySound").objectReferenceValue = Sound("no_snow");
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioClip Sound(string name)
        {
            string path = "Assets/_Project/Resources/SFX/" + name + ".wav";
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        internal static void ConfigureWalkAnimation(GameObject player)
        {
            if (!player.TryGetComponent(out GridWalkAnimation animation))
                animation = player.AddComponent<GridWalkAnimation>();
            var settings = new SerializedObject(animation);
            foreach (string direction in new[] { "up", "down", "left", "right" })
            {
                string sheet = "nutcracker_" + direction;
                settings.FindProperty(direction + "Step").objectReferenceValue = Sprite("characters/" + sheet, sheet + "_1");
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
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

        private static void PaintBoard(out Tilemap floor, out Tilemap surface, out Tilemap blocks)
        {
            var board = new GameObject("Board").AddComponent<Grid>();
            floor = MakeLayer(board, "Floor", 0);
            surface = MakeLayer(board, "Snow and Ice", 1);
            blocks = MakeLayer(board, "Snow Blocks", 2);
            Tile[] wood = { TileAsset("floor"), TileAsset("floor_alt"), TileAsset("floor_speck") };
            Tile snow = TileAsset("snow");
            Tile ice = TileAsset("ice");
            Tile block = TileAsset("snow_block_0");

            for (int row = 0; row < Layout.Length; row++)
            {
                for (int col = 0; col < Layout[row].Length; col++)
                {
                    var position = new Vector3Int(col, Layout.Length - 1 - row, 0);
                    floor.SetTile(position, wood[(col * 7 + row * 2 + col / 3) % wood.Length]);
                    switch (Layout[row][col])
                    {
                        case 'S': surface.SetTile(position, snow); break;
                        case 'I': surface.SetTile(position, ice); break;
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
        private static GameObject Place(string name, Sprite sprite, int x, int y, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((x - 48f) / Cell, (502f - y) / Cell, 0);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return go;
        }
    }
}
