using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace SnowGame.Editor
{
    internal static class SnowPickupSetup
    {
        internal static void Install(GameObject player, Tilemap surface, Transform hud)
        {
            var collector = player.AddComponent<SnowCollector>();
            var supply = new SerializedObject(collector);
            supply.FindProperty("surface").objectReferenceValue = surface;
            var tiles = supply.FindProperty("collectibleTiles");
            tiles.arraySize = 2;
            for (int i = 0; i < tiles.arraySize; i++)
            {
                string name = i == 0 ? "snow" : "snow_alt";
                tiles.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Tiles/" + name + ".asset");
            }
            supply.ApplyModifiedPropertiesWithoutUndo();

            var feedback = new SerializedObject(player.AddComponent<SnowPickupFeedback>());
            feedback.FindProperty("pickupSound").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Resources/SFX/snow_collect.wav");
            feedback.FindProperty("flake").objectReferenceValue =
                hud.Find("Snowflake").GetComponent<SpriteRenderer>().sprite;
            feedback.ApplyModifiedPropertiesWithoutUndo();
            CreateMeter(hud, collector);
        }

        private static void CreateMeter(Transform hud, SnowCollector collector)
        {
            var go = new GameObject("Snow Meter", typeof(RectTransform), typeof(Canvas));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 12;
            var rect = (RectTransform)go.transform;
            rect.SetParent(hud, false);
            rect.sizeDelta = new Vector2(96, 46);
            rect.localPosition = new Vector3((578f - 48) / 32, (502f - 28) / 32, 0);
            rect.localScale = Vector3.one / 32;

            var label = MakeRect("Amount", rect, new Vector2(96, 26), new Vector2(0, 6))
                .gameObject.AddComponent<TextMeshProUGUI>();
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 17;
            label.fontStyle = FontStyles.Bold;
            label.text = "0/100";
            label.raycastTarget = false;

            var track = MakeRect("Track", rect, new Vector2(80, 6), new Vector2(0, -12)).gameObject.AddComponent<Image>();
            track.color = new Color32(146, 50, 60, 255);
            track.raycastTarget = false;
            var fill = MakeRect("Fill", track.transform, Vector2.zero, Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0, 1);
            var color = fill.gameObject.AddComponent<Image>();
            color.color = new Color32(152, 224, 255, 255);
            color.raycastTarget = false;

            var meter = new SerializedObject(go.AddComponent<SnowMeter>());
            meter.FindProperty("supply").objectReferenceValue = collector;
            meter.FindProperty("counter").objectReferenceValue = label;
            meter.FindProperty("track").objectReferenceValue = track;
            meter.FindProperty("fill").objectReferenceValue = fill;
            meter.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void ConfigureThrowHint(Transform hud, SnowballThrower thrower)
        {
            var meter = hud.GetComponentInChildren<SnowMeter>();
            var hint = MakeRect("Throw Hint", meter.transform, new Vector2(184, 26), new Vector2(-190, 0))
                .gameObject.AddComponent<TextMeshProUGUI>();
            hint.font = meter.transform.Find("Amount").GetComponent<TMP_Text>().font;
            hint.alignment = TextAlignmentOptions.Center;
            hint.fontSize = 15;
            hint.raycastTarget = false;
            hint.text = string.Empty;
            var settings = new SerializedObject(meter);
            settings.FindProperty("throwHint").objectReferenceValue = hint;
            settings.FindProperty("thrower").objectReferenceValue = thrower;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform MakeRect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }
    }
}
