using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LFLibrary
{
    public sealed class DescriptionCache
    {
        private readonly Dictionary<string, DescriptionResult> cache = new Dictionary<string, DescriptionResult>(StringComparer.Ordinal);
        private Task<DescriptionResult> pending;
        private string pendingKey;

        public DescriptionResult Get(LevelRecord record)
        {
            if (pending != null && pending.IsCompleted)
            {
                var result = pending.IsFaulted || pending.IsCanceled
                    ? new DescriptionResult { Error = "Description task failed." } : pending.Result;
                cache[pendingKey] = result;
                if (result.Error != null && Main.Entry != null)
                    Main.Entry.Logger.Warning("简介读取失败：" + pendingKey + " / 文件=" + result.Path + " / " + result.Error);
                else if (Main.Entry != null)
                    Main.Entry.Logger.Log("简介文件核对：" + pendingKey + " / 文件=" + result.Path + " / 正文长度=" + result.Description.Length);
                pending = null; pendingKey = null;
            }
            string key = record.Directory + "|" + record.Key;
            DescriptionResult cached;
            if (cache.TryGetValue(key, out cached)) return cached;
            if (pending == null)
            {
                string directory = record.Directory, levelKey = record.Key;
                pendingKey = key;
                pending = Task.Run(() => LevelDescriptionReader.Read(directory, levelKey));
            }
            return null;
        }

        public void Clear() { cache.Clear(); pending = null; pendingKey = null; }
    }
}
