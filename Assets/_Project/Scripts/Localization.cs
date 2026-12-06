using System.Collections.Generic;
using UnityEngine;

namespace SnowGame
{
    // Texts from Resources/Localization.csv (columns: key;ru;en;kk).
    public static class Localization
    {
        private static readonly string[] Languages = { "ru", "kk", "en" };
        public static string Language { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restore() => Language = PlayerPrefs.GetString("ui.language", "ru");

        internal static void SetLanguage(string language)
        {
            if (Language == language || System.Array.IndexOf(Languages, language) < 0) return;
            Language = language;
            PlayerPrefs.SetString("ui.language", language);
            PlayerPrefs.Save();
        }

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
