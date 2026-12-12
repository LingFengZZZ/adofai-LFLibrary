using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace LFLibrary
{
    [Serializable]
    public sealed class UserDataStore
    {
        public List<LevelPreference> Levels = new List<LevelPreference>();
        public string LastLevelKey = "";
        public int Version;
        [XmlIgnore] private Dictionary<string, LevelPreference> index;
        [XmlIgnore] private string path;
        // Building an XmlSerializer for a type with a nested list is expensive on Mono;
        // the instance is stateless and safe to reuse, so keep one for the whole session.
        private static XmlSerializer serializer;

        private static XmlSerializer Serializer()
        {
            if (serializer == null) serializer = new XmlSerializer(typeof(UserDataStore));
            return serializer;
        }

        public static UserDataStore Load(IEnumerable<LevelPreference> legacyLevels)
        {
            var data = new UserDataStore { path = Path.Combine(UnityEngine.Application.persistentDataPath, "LFLibraryUserData.xml") };
            try
            {
                if (File.Exists(data.path))
                {
                    using (var stream = File.OpenRead(data.path))
                        data = (UserDataStore)Serializer().Deserialize(stream);
                    data.path = Path.Combine(UnityEngine.Application.persistentDataPath, "LFLibraryUserData.xml");
                }
            }
            catch (Exception e)
            {
                // A damaged file must not delete history, but the reason has to be visible.
                if (Main.Entry != null)
                    Main.Entry.Logger.Warning("用户数据读取失败，本次使用空数据：" + data.path + " / " + e.Message);
            }
            bool upgraded = false;
            if (data.Version < 2)
            {
                // 0.9.18 changed the judgement meaning from pure/perfect/clear to the
                // hit-margin preset (宽判/标判/严判); old values would be misread.
                if (data.Levels != null)
                    foreach (var item in data.Levels)
                        if (item != null) item.BestJudgement = 0;
                data.Version = 2;
                upgraded = true;
            }
            if (data.Version < 3)
            {
                // 0.9.22 stores X-accuracy instead of raw accuracy; the two are not
                // comparable, so old best-accuracy values must not be shown.
                if (data.Levels != null)
                    foreach (var item in data.Levels)
                        if (item != null) item.BestAccuracy = 0f;
                data.Version = 3;
                upgraded = true;
            }
            bool changed = data.MergeLegacy(legacyLevels);
            if (changed || upgraded || !File.Exists(data.path)) data.Save();
            return data;
        }

        private bool MergeLegacy(IEnumerable<LevelPreference> legacyLevels)
        {
            bool changed = false;
            if (Levels == null) Levels = new List<LevelPreference>();
            foreach (var old in legacyLevels ?? Enumerable.Empty<LevelPreference>())
            {
                if (old == null || string.IsNullOrEmpty(old.Key)) continue;
                var current = Get(old.Key);
                if (old.Favorite && !current.Favorite) { current.Favorite = true; changed = true; }
                if (string.IsNullOrWhiteSpace(current.Tags) && !string.IsNullOrWhiteSpace(old.Tags))
                { current.Tags = old.Tags; changed = true; }
                if (old.LastPlayed > current.LastPlayed) { current.LastPlayed = old.LastPlayed; changed = true; }
                if (old.PlayCount > current.PlayCount) { current.PlayCount = old.PlayCount; changed = true; }
            }
            return changed;
        }

        public LevelPreference Get(string key)
        {
            if (index == null)
            {
                index = new Dictionary<string, LevelPreference>(StringComparer.Ordinal);
                if (Levels == null) Levels = new List<LevelPreference>();
                foreach (var item in Levels.Where(p => p != null && !string.IsNullOrEmpty(p.Key))) index[item.Key] = item;
            }
            LevelPreference value;
            if (!index.TryGetValue(key, out value))
            {
                value = new LevelPreference { Key = key };
                index[key] = value; Levels.Add(value);
            }
            return value;
        }

        public bool Save()
        {
            if (string.IsNullOrEmpty(path)) path = Path.Combine(UnityEngine.Application.persistentDataPath, "LFLibraryUserData.xml");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var temporary = path + ".tmp";
                using (var stream = File.Create(temporary)) Serializer().Serialize(stream, this);
                if (File.Exists(path))
                {
                    try { File.Replace(temporary, path, null); }
                    catch { File.Copy(temporary, path, true); File.Delete(temporary); }
                }
                else File.Move(temporary, path);
                return File.Exists(path) && new FileInfo(path).Length > 0;
            }
            catch (Exception first)
            {
                try
                {
                    var temporary = path + ".tmp";
                    if (!File.Exists(temporary)) throw first;
                    File.Copy(temporary, path, true);
                    File.Delete(temporary);
                    return File.Exists(path) && new FileInfo(path).Length > 0;
                }
                catch (Exception second)
                {
                    if (Main.Entry != null) Main.Entry.Logger.Warning("个人数据保存失败，旧数据仍保留：" + second.Message);
                    return false;
                }
            }
        }
    }
}
