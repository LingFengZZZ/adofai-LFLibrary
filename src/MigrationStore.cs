using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace LFLibrary
{
    internal static class MigrationStore
    {
        public static IEnumerable<LevelPreference> ReadLegacy(UnityModManagerNet.UnityModManager.ModEntry entry)
        {
            var roots = new[]
            {
                Path.Combine(entry.Path, "Settings.xml"),
                Path.Combine(Path.GetDirectoryName(entry.Path.TrimEnd('\\', '/')), "LFlibrary", "Settings.xml"),
                Path.Combine(Path.GetDirectoryName(entry.Path.TrimEnd('\\', '/')), "GlassLibrary", "Settings.xml")
            };
            foreach (var candidate in roots.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    if (!File.Exists(candidate)) continue;
                    var serializer = new XmlSerializer(typeof(LegacySettings));
                    using (var stream = File.OpenRead(candidate))
                    {
                        var legacy = (LegacySettings)serializer.Deserialize(stream);
                        var values = legacy.Levels ?? new List<LevelPreference>();
                        if (values.Count == 0) continue;
                        entry.Logger.Log("从旧版 Mod 设置迁移 " + values.Count + " 条收藏/标签记录。");
                        return values;
                    }
                }
                catch (Exception e) { entry.Logger.Warning("读取旧版用户记录失败：" + candidate + " / " + e); }
            }
            return Enumerable.Empty<LevelPreference>();
        }

    }

    // XmlSerializer generates a dynamic assembly; a nested type cannot be reached from it,
    // which made every legacy settings read fail with MethodAccessException.
    [Serializable]
    [XmlRoot("Settings")]
    public sealed class LegacySettings
    {
        public List<LevelPreference> Levels = new List<LevelPreference>();
    }
}
