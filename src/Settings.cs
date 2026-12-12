using System;
using System.Collections.Generic;
using UnityEngine;
using UnityModManagerNet;

namespace LFLibrary
{
    [Serializable]
    public class LevelPreference
    {
        public string Key = "";
        public bool Favorite;
        public string Tags = "";
        public long LastPlayed;
        public int PlayCount;
        // The game persists attempts and best accuracy per level hash, but never clear
        // counts, total deaths or clear judgement. These are owned by LFLibrary.
        public int ClearCount;
        public int DeathCount;
        public float BestAccuracy;
        public int BestJudgement;
    }

    public class Settings : UnityModManager.ModSettings
    {
        public bool AutoOpen = true;
        public bool Grid;
        public int BrowserLayoutVersion;
        public bool IconColors = true;
        public int Sort;
        public int Language;
        public string ThemeHex = "#61B7E8";
        public int Wallpaper;
        public int DifficultyMin;
        public int DifficultyMax = 10;
        public List<LevelPreference> Levels = new List<LevelPreference>();

        public static Color ParseThemeColor(string value)
        {
            Color color;
            return !string.IsNullOrEmpty(value) && ColorUtility.TryParseHtmlString(value, out color)
                ? color : new Color(97f / 255f, 183f / 255f, 232f / 255f, 1f);
        }
        public override void Save(UnityModManager.ModEntry entry)
        {
            UnityModManager.ModSettings.Save(this, entry);
        }
    }
}
