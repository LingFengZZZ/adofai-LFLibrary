using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace LFLibrary
{
    // Loads the same previewImage file used by scnCLS.DisplayLevel, with decoding
    // kept on the Unity thread and file IO off the frame loop.
    public sealed class PreviewImageCache : IDisposable
    {
        private sealed class Item { public Texture2D Texture; public int LastUse; }
        private readonly Dictionary<string, Item> cache = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Task<byte[]>> loading = new Dictionary<string, Task<byte[]>>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly int capacity, concurrency;
        private int use;

        public PreviewImageCache(int capacity = 8, int concurrency = 1)
        {
            this.capacity = Math.Max(1, capacity);
            this.concurrency = Math.Max(1, concurrency);
        }

        public Texture2D Get(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            Item item;
            if (cache.TryGetValue(path, out item)) { item.LastUse = ++use; return item.Texture; }
            if (!loading.ContainsKey(path) && !failed.Contains(path) && loading.Count < concurrency)
                loading.Add(path, Task.Run(() =>
                {
                    try
                    {
                        var info = new FileInfo(path);
                        return !info.Exists || info.Length > 16 * 1024 * 1024 ? null : File.ReadAllBytes(path);
                    }
                    catch { return null; }
                }));
            return null;
        }

        public void Tick()
        {
            foreach (var pair in loading.Where(p => p.Value.IsCompleted).ToArray())
            {
                loading.Remove(pair.Key);
                if (pair.Value.IsFaulted || pair.Value.IsCanceled || pair.Value.Result == null)
                { failed.Add(pair.Key); continue; }
                Texture2D decoded = null;
                try
                {
                    decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!ImageConversion.LoadImage(decoded, pair.Value.Result, true)) throw new InvalidDataException();
                    decoded.wrapMode = TextureWrapMode.Clamp;
                    decoded.filterMode = FilterMode.Bilinear;
                    if (cache.Count >= capacity)
                    {
                        var old = cache.OrderBy(p => p.Value.LastUse).First();
                        UnityEngine.Object.Destroy(old.Value.Texture); cache.Remove(old.Key);
                    }
                    cache[pair.Key] = new Item { Texture = decoded, LastUse = ++use };
                    decoded = null;
                }
                catch { failed.Add(pair.Key); }
                finally { if (decoded) UnityEngine.Object.Destroy(decoded); }
            }
        }

        public void ResetFailures() { failed.Clear(); }

        public void Dispose()
        {
            foreach (var item in cache.Values) UnityEngine.Object.Destroy(item.Texture);
            cache.Clear(); loading.Clear(); failed.Clear();
        }
    }
}
