using System.Collections.Generic;
using UnityEngine;

namespace SnowGame
{
    // Texts from Resources/Localization.csv (columns: key;ru;en;kk).
    public static class Localization
    {
        // ru, en or kk. Chosen on the start screen and remembered between launches.
        public static string Language
        {
            get => language ??= PlayerPrefs.GetString(LanguageKey, "ru");
            set
            {
                language = value;
                PlayerPrefs.SetString(LanguageKey, value);
                PlayerPrefs.Save();
            }
        }

        private const string LanguageKey = "settings.language";
        private static string language;

        private static Dictionary<string, string> texts;
        private static string loaded;

        public static string Get(string key, string fallback)
        {
            if (texts == null || loaded != Language) Load();
            return texts.TryGetValue(key, out var value) && value.Length > 0 ? value : fallback;
        }

        private static void Load()
        {
            texts = new Dictionary<string, string>();
            loaded = Language;
            var file = Resources.Load<TextAsset>("Localization");
            if (!file) return;
            var lines = file.text.Split('\n');
            int column = System.Array.IndexOf(lines[0].Trim().Trim('﻿').Split(';'), Language);
            if (column < 0) return;
            for (int i = 1; i < lines.Length; i++)
            {
                var cells = lines[i].Trim().Split(';');
                if (cells.Length > column)
                    texts[cells[0]] = cells[column];
            }
        }
    }
}
