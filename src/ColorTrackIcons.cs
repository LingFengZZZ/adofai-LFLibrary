using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    // Keep source images and owned native-color outputs separate for instant switching.
    public sealed class ColorTrackIcons : IDisposable
    {
        private readonly PreviewImageCache images = new PreviewImageCache(96, 2);
        private sealed class Entry { public RenderTexture Texture; public int LastUse; }
        private readonly Dictionary<string, Entry> colored = new Dictionary<string, Entry>();
        private readonly Dictionary<string, LevelRecord> pending = new Dictionary<string, LevelRecord>();
        private readonly HashSet<string> failed = new HashSet<string>();
        private readonly scnCLS scene;
        private int use;

        public ColorTrackIcons(scnCLS scene) { this.scene = scene; }
        private static string Key(LevelRecord record) { return record.Key + "\n" + record.IconPath + "\n" + record.IconColorHex; }

        public Texture Get(LevelRecord record)
        {
            if (record == null || string.IsNullOrEmpty(record.IconPath)) return null;
            if (!Main.Settings.IconColors) return images.Get(record.IconPath);
            string key = Key(record);
            Entry entry;
            if (colored.TryGetValue(key, out entry) && entry.Texture) { entry.LastUse = ++use; return entry.Texture; }
            var source = images.Get(record.IconPath);
            if (source && !failed.Contains(key) && !pending.ContainsKey(key) && pending.Count < 96)
                pending[key] = record;
            return source;
        }

        public void Tick()
        {
            images.Tick();
            if (!Main.Settings.IconColors || !scene || scene.refreshing || scene.initializing) return;
            foreach (var job in pending.ToArray())
            {
                var source = images.Get(job.Value.IconPath);
                if (!source) continue;
                pending.Remove(job.Key);
                try
                {
                    var texture = GameBridge.RenderTrackIcon(scene, job.Value, source);
                    if (colored.Count >= 96)
                    {
                        var old = colored.OrderBy(p => p.Value.LastUse).First();
                        Release(old.Value.Texture); colored.Remove(old.Key);
                    }
                    colored[job.Key] = new Entry { Texture = texture, LastUse = ++use };
                }
                catch (Exception e)
                {
                    failed.Add(job.Key);
                    Main.Entry.Logger.Warning("图标配色失败，保留源图：" + job.Value.Key + " / " + e.Message);
                }
                break; // At most one shader/blur conversion per frame.
            }
        }
        private static void Release(RenderTexture texture)
        { if (texture) { texture.Release(); UnityEngine.Object.Destroy(texture); } }
        public void ResetFailures() { images.ResetFailures(); failed.Clear(); pending.Clear(); }

        public static bool Apply(RawImage target, Texture texture)
        {
            bool available = texture;
            target.texture = available ? texture : null;
            // Use the normal UI shader and a white multiplier to preserve RGB + alpha.
            target.material = null;
            target.uvRect = new Rect(0, 0, 1, 1);
            target.color = available ? Color.white : Color.clear;
            return available;
        }

        public void Dispose()
        {
            images.Dispose();
            foreach (var entry in colored.Values) Release(entry.Texture);
            colored.Clear(); pending.Clear(); failed.Clear();
        }
    }
}
