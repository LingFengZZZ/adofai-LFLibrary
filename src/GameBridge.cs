using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ADOFAI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    // All private game dependencies are isolated here; Validate fails closed after API changes.
    public static class GameBridge
    {
        private static readonly FieldInfo Category = AccessTools.Field(typeof(scnCLS), "category");
        private static readonly FieldInfo Dirs = AccessTools.Field(typeof(scnCLS), "loadedLevelDirs");
        private static readonly FieldInfo Tiles = AccessTools.Field(typeof(scnCLS), "loadedLevelTiles");
        private static readonly FieldInfo Workshop = AccessTools.Field(typeof(scnCLS), "isWorkshopLevel");
        private static readonly FieldInfo Deleted = AccessTools.Field(typeof(scnCLS), "loadedLevelIsDeleted");
        private static readonly FieldInfo Selection = AccessTools.Field(typeof(scnCLS), "levelToSelect");

        public static void Validate()
        {
            if (Category == null || Dirs == null || Tiles == null || Workshop == null || Deleted == null || Selection == null)
                throw new NotSupportedException("scnCLS API 不兼容，保留原版界面。");
        }

        public static bool IsLibrary(scnCLS scene)
        {
            // Workshop is the game's Library category: it includes subscribed AND local levels.
            return scene && !scene.showingInitialMenu && (int)(scnCLS.Category)Category.GetValue(scene) == 1;
        }

        public static string SelectedKey(scnCLS scene) { return (string)Selection.GetValue(scene); }

        private static bool localizationUnavailable;

        public static string LocalizedDescription(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            // scnCLS.DisplayLevel checks this before GenericDataCLS.description.
            // Use the game's loaded language tables, not Steam/web requests or levelDesc.
            try
            {
                bool exists;
                string text = RDString.GetWithCheck("workshop." + key + ".description", out exists);
                return exists ? LibraryModel.DescriptionText(text) : "";
            }
            catch (Exception e)
            {
                // A game update or an unloaded language table must not kill the library UI;
                // fall back to the level file and report the cause once per session.
                if (!localizationUnavailable)
                {
                    localizationUnavailable = true;
                    if (Main.Entry != null)
                        Main.Entry.Logger.Warning("原版本地化查询不可用，已回退文件简介：" + e.Message);
                }
                return "";
            }
        }

        public static List<LevelRecord> Snapshot(scnCLS scene)
        {
            var dirs = (Dictionary<string, string>)Dirs.GetValue(scene);
            var workshop = (Dictionary<string, bool>)Workshop.GetValue(scene);
            var deleted = (Dictionary<string, bool>)Deleted.GetValue(scene);
            var result = new List<LevelRecord>();
            foreach (var pair in scene.loadedLevels)
            {
                bool removed;
                if (deleted.TryGetValue(pair.Key, out removed) && removed) continue;
                var data = pair.Value;
                string directory;
                dirs.TryGetValue(pair.Key, out directory);
                bool isWorkshop;
                workshop.TryGetValue(pair.Key, out isWorkshop);
                var record = new LevelRecord
                {
                    Key = pair.Key, Hash = data.Hash, Title = LibraryModel.Plain(data.title), Artist = LibraryModel.Plain(data.artist),
                    Author = LibraryModel.Plain(data.author), Description = LibraryModel.DescriptionText(data.description),
                    Difficulty = data.difficulty, Directory = directory, IsWorkshop = isWorkshop,
                    IsFolder = data.isFolder, ParentFolder = data.parentFolderName, Tags = data.tags ?? new string[0],
                    // Track icons use previewIcon; the portal preview is kept separately.
                    IconPath = LibraryModel.SafeAssetPath(directory, data.previewIcon),
                    IconColorHex = ColorUtility.ToHtmlStringRGBA(data.previewIconColor),
                    PreviewPath = LibraryModel.SafeAssetPath(directory, data.previewImage),
                    SeizureWarning = data.level != null && data.level.seizureWarning
                };
                record.SearchText = LibraryModel.Normalize(record.Title + " " + record.Artist + " " + record.Author + " " + string.Join(" ", record.Tags));
                result.Add(record);
            }
            return result;
        }

        public static CustomLevelTile TrackTile(scnCLS scene, string key)
        {
            var tiles = (Dictionary<string, CustomLevelTile>)Tiles.GetValue(scene);
            CustomLevelTile tile;
            return tiles != null && tiles.TryGetValue(key, out tile) ? tile : null;
        }

        public static RenderTexture RenderTrackIcon(scnCLS scene, LevelRecord record, Texture source)
        {
            var tile = TrackTile(scene, record.Key);
            if (!tile || !tile.blur) throw new NotSupportedException("原版图标配色组件尚未就绪。");
            GameObject host = null;
            RenderTexture input = null, output = null;
            scrBlur processor = null;
            var previousActive = RenderTexture.active;
            try
            {
                // Match CustomLevelTile.ProcessIconTexture's maximum source size of 128.
                float scale = Mathf.Min(1f, 128f / Mathf.Max(source.width, source.height));
                input = RenderTexture.GetTemporary(Mathf.Max(1, Mathf.RoundToInt(source.width * scale)),
                    Mathf.Max(1, Mathf.RoundToInt(source.height * scale)), 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(source, input);
                host = new GameObject("LFLibrary.IconProcessor", typeof(RectTransform));
                host.SetActive(false);
                var image = host.AddComponent<RawImage>();
                image.texture = input;
                processor = host.AddComponent<scrBlur>();
                processor.tileTexture = tile.blur.tileTexture;
                processor.tinting = tile.blur.tinting;
                processor.blurSize = tile.blur.blurSize;
                processor.passes = tile.blur.passes;
                Color color;
                processor.baseTint = ColorUtility.TryParseHtmlString("#" + record.IconColorHex, out color) ? color : Color.white;
                processor.blurTint = Color.black;
                // Calls the same game shader/blur pipeline without mutating a native tile.
                processor.UpdateTexture();
                output = processor.destTexture;
                if (!output) throw new InvalidOperationException("原版图标配色未生成纹理。");
                output.wrapMode = TextureWrapMode.Clamp;
                output.filterMode = FilterMode.Bilinear;
                return output;
            }
            catch
            {
                if (output) { output.Release(); UnityEngine.Object.Destroy(output); }
                else if (processor && processor.destTexture) { processor.destTexture.Release(); UnityEngine.Object.Destroy(processor.destTexture); }
                throw;
            }
            finally
            {
                if (processor && processor.blurMaterial) UnityEngine.Object.Destroy(processor.blurMaterial);
                if (host) UnityEngine.Object.Destroy(host);
                if (input) RenderTexture.ReleaseTemporary(input);
                RenderTexture.active = previousActive;
            }
        }

        public static void Select(scnCLS scene, LevelRecord record)
        {
            if (!scene.loadedLevels.ContainsKey(record.Key))
                throw new InvalidOperationException("谱面尚未就绪，请刷新后重试。");
            var tiles = (Dictionary<string, CustomLevelTile>)Tiles.GetValue(scene);
            CustomLevelTile tile;
            if (tiles != null && tiles.TryGetValue(record.Key, out tile) && tile)
            {
                scene.SelectLevel(tile, true);
                return;
            }
            // 3.4.0 creates CustomLevelTiles lazily, so an indexed level may not own a tile
            // yet. EnterLevel only needs levelToSelect, so set it directly instead of
            // refusing to enter the level.
            Selection.SetValue(scene, record.Key);
            Log("谱面无 tile，直接设置 levelToSelect：" + record.Key
                + "（tiles=" + (tiles == null ? 0 : tiles.Count) + " / levels=" + scene.loadedLevels.Count + "）");
        }

        public static void Play(scnCLS scene, LevelRecord record)
        {
            Select(scene, record);
            // EnterLevel reads levelToSelect synchronously and keeps DLC/save/Steam behavior.
            Log("进入关卡：" + record.Key + " / levelToSelect=" + SelectedKey(scene));
            scene.EnterLevel();
            Log("EnterLevel 已调用：" + record.Key);
        }

        private static void Log(string message)
        { if (Main.Entry != null) Main.Entry.Logger.Log(message); }
    }
}
