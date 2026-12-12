using System;
using System.Collections.Generic;
using System.IO;
using ADOFAI;
using UnityEngine;

namespace LFLibrary
{
    // The game persists attempts and best accuracy per custom level hash, but never
    // stores clear counts, total deaths or clear judgement. Those are accumulated here
    // and written to LFLibraryUserData.xml, keyed by the library record key.
    //
    // Attribution: the level started from this mod is remembered as pendingKey; the
    // live scnGame.levelPath is preferred when it can be mapped back to a loaded record,
    // so levels started from the original UI are still counted correctly.
    public static class StatsTracker
    {
        private static readonly Dictionary<string, string> byPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static string pendingKey;
        private static bool dirty;
        private static float nextSave;
        private static bool failureLogged;
        private static bool clearHookLogged;

        public static void Register(IEnumerable<LevelRecord> records)
        {
            byPath.Clear();
            if (records == null) return;
            foreach (var record in records)
            {
                string path = Normalize(record.Directory);
                if (path != null && !byPath.ContainsKey(path)) byPath[path] = record.Key;
            }
        }

        public static void Begin(string key) { pendingKey = key; }

        public static void CountDeath()
        {
            // A Harmony prefix must never throw: that would abort the game's death flow and
            // leave the level stuck. Statistics are best-effort only.
            try
            {
                string key = ResolveKey();
                var preference = Preference(key);
                if (preference == null)
                {
                    Log("统计：死亡未归属（没有匹配的谱面记录）");
                    return;
                }
                preference.DeathCount++;
                dirty = true;
                nextSave = Time.unscaledTime + 2f;
                Log("统计：死亡 +1 / " + key + " / 累计 " + preference.DeathCount);
            }
            catch (Exception e) { Fail("死亡统计", e); }
        }

        public static void CountClear(float accuracy, int difficulty)
        {
            try
            {
                var preference = Preference(ResolveKey());
                if (preference == null) return;
                preference.ClearCount++;
                preference.BestAccuracy = LevelStats.BetterAccuracy(preference.BestAccuracy, accuracy);
                preference.BestJudgement = LevelStats.BetterJudgement(preference.BestJudgement,
                    LevelStats.MarginFromDifficulty(difficulty));
                dirty = true;
                nextSave = Time.unscaledTime + 2f;
                if (!clearHookLogged)
                {
                    clearHookLogged = true;
                    Log("通关统计钩子已触发");
                }
            }
            catch (Exception e) { Fail("通关统计", e); }
        }

        // Called from Main.Update. Writes are deferred until the gameplay scene is gone so
        // the death/clear frame never pays for XML serialisation.
        public static void Tick()
        {
            if (!dirty || Main.UserData == null || Time.unscaledTime < nextSave) return;
            if (scnGame.instance)
            {
                nextSave = Time.unscaledTime + 1f;
                return;
            }
            nextSave = Time.unscaledTime + 2f;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            bool saved = Main.UserData.Save();
            if (watch.ElapsedMilliseconds > 200) Log("用户数据保存耗时 " + watch.ElapsedMilliseconds + " ms");
            if (saved) dirty = false;
        }

        private static void Fail(string where, Exception e)
        {
            if (failureLogged) return;
            failureLogged = true;
            if (Main.Entry != null) Main.Entry.Logger.Warning(where + "失败（已忽略，不影响游戏）：" + e);
        }

        private static void Log(string message)
        { if (Main.Entry != null) Main.Entry.Logger.Log(message); }

        public static void Flush()
        {
            if (!dirty || Main.UserData == null) return;
            dirty = false;
            Main.UserData.Save();
        }

        // Default per-level data recorded by the game itself. The original portal reads the
        // same getters (scnCLS.DisplayLevel), so the numbers match the game's own save.
        public static int GameAttempts(LevelRecord record)
        {
            string hash = Hash(record);
            if (hash == null) return 0;
            try { return Persistence.GetCustomWorldAttempts(hash); }
            catch { return 0; }
        }

        public static int GameMinDeaths(LevelRecord record)
        {
            string hash = Hash(record);
            if (hash == null) return 0;
            try { return Persistence.GetCustomWorldMinDeaths(hash); }
            catch { return 0; }
        }

        public static bool GameHasEntered(LevelRecord record)
        {
            string hash = Hash(record);
            if (hash == null) return false;
            try { return Persistence.GetCustomWorldHasBeenEntered(hash); }
            catch { return false; }
        }

        private static string Hash(LevelRecord record)
        {
            return record == null || string.IsNullOrEmpty(record.Hash) ? null : record.Hash;
        }

        private static LevelPreference Preference(string key)
        {
            return string.IsNullOrEmpty(key) || Main.UserData == null ? null : Main.UserData.Get(key);
        }

        private static string ResolveKey()
        {
            string mapped = FindByPath(CurrentLevelPath());
            return mapped ?? pendingKey;
        }

        private static string CurrentLevelPath()
        {
            try { return scnGame.instance ? scnGame.instance.levelPath : null; }
            catch { return null; }
        }

        private static string FindByPath(string path)
        {
            string normalized = Normalize(path);
            if (normalized == null) return null;
            string exact;
            if (byPath.TryGetValue(normalized, out exact)) return exact;
            // A level path can sit below the indexed folder (for example a sub-level file).
            string best = null;
            int bestLength = -1;
            foreach (var pair in byPath)
            {
                if (pair.Key.Length <= bestLength) continue;
                if (normalized.Length <= pair.Key.Length) continue;
                if (!normalized.StartsWith(pair.Key, StringComparison.OrdinalIgnoreCase)) continue;
                best = pair.Value;
                bestLength = pair.Key.Length;
            }
            return best;
        }

        private static string Normalize(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try { return Path.GetFullPath(path).TrimEnd('\\', '/'); }
            catch { return null; }
        }
    }
}
