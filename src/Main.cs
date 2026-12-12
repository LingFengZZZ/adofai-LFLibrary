using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace LFLibrary
{
    public static class Main
    {
        public static UnityModManager.ModEntry Entry;
        public static Settings Settings;
        public static UserDataStore UserData;
        public static LibraryUI UI;
        private static Harmony harmony;
        private static bool enabled;
        private static float nextCheck;
        public static bool Blocking
        {
            get
            {
                // In gameplay scnCLS no longer exists; a stale UI reference must never keep
                // swallowing the planet's input.
                return enabled && scnCLS.instance && UI &&
                    (UI.IsOpen || Time.frameCount <= UI.InputCooldownFrame);
            }
        }

        public static bool Load(UnityModManager.ModEntry entry)
        {
            Entry = entry;
            Localization.SystemLanguageCode = Application.systemLanguage == SystemLanguage.Korean ? 3
                : Application.systemLanguage == SystemLanguage.Japanese ? 4
                : Application.systemLanguage == SystemLanguage.English ? 2 : 1;
            Settings = UnityModManager.ModSettings.Load<Settings>(entry);
            if (Settings.BrowserLayoutVersion < 1)
            {
                Settings.Grid = false;
                Settings.BrowserLayoutVersion = 1;
            }
            UserData = UserDataStore.Load(MigrationStore.ReadLegacy(entry));
            if (Settings.Levels != null && Settings.Levels.Count > 0 && UserData.Save())
            {
                Settings.Levels.Clear();
                Settings.Save(entry);
                entry.Logger.Log("收藏、标签和游玩记录已迁移到独立用户数据文件。");
            }
            Settings.Sort = Mathf.Clamp(Settings.Sort, 0, 4);
            Settings.DifficultyMin = Mathf.Clamp(Settings.DifficultyMin, 0, RangeSlider.Maximum);
            Settings.DifficultyMax = Mathf.Clamp(Settings.DifficultyMax, 0, RangeSlider.Maximum);
            if (Settings.DifficultyMin > Settings.DifficultyMax)
            {
                int swap = Settings.DifficultyMin;
                Settings.DifficultyMin = Settings.DifficultyMax;
                Settings.DifficultyMax = swap;
            }
            try { GameBridge.Validate(); }
            catch (Exception e) { entry.Logger.Error(e.ToString()); return false; }
            entry.OnToggle = Toggle;
            entry.OnUpdate = Update;
            entry.OnGUI = OnGUI;
            entry.OnSaveGUI = e => { Settings.Save(e); UserData.Save(); };
            entry.OnUnload = Unload;
            return true;
        }

        private static bool Toggle(UnityModManager.ModEntry entry, bool value)
        {
            if (value)
            {
                try
                {
                    // Old and new IDs must not install two navigation/input patches at once.
                    var previous = UnityModManager.modEntries.FirstOrDefault(m => m.Info.Id == "LFlibrary" || m.Info.Id == "GlassLibrary");
                    if (previous != null && previous.Active) previous.Active = false;
                    harmony = new Harmony(entry.Info.Id);
                    harmony.PatchAll(typeof(Main).Assembly);
                    enabled = true;
                    entry.Logger.Log("LFLibrary 已启用；目标 ADOFAI 3.3.1。按 F8 切换库界面。");
                }
                catch (Exception e)
                {
                    if (harmony != null) harmony.UnpatchAll(entry.Info.Id);
                    entry.Logger.Error(e.ToString());
                    return false;
                }
            }
            else
            {
                enabled = false;
                if (UI) { UI.Close(); UnityEngine.Object.Destroy(UI); }
                UI = null;
                if (harmony != null) harmony.UnpatchAll(entry.Info.Id);
            }
            return true;
        }

        private static void Update(UnityModManager.ModEntry entry, float dt)
        {
            StatsTracker.Tick();
            if (!enabled || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .4f;
            var scene = scnCLS.instance;
            if (!scene || UI) return;
            try
            {
                UI = scene.gameObject.AddComponent<LibraryUI>();
                UI.Initialize(scene);
                entry.Logger.Log("游戏报告版本：" + (ADOBase.gc ? ADOBase.gc.version : "未知"));
            }
            catch (Exception e)
            {
                entry.Logger.Error(e.ToString());
                if (UI) UnityEngine.Object.Destroy(UI);
                enabled = false; // No retry storm, original game remains usable.
            }
        }

        private static bool Unload(UnityModManager.ModEntry entry)
        { Settings.Save(entry); UserData.Save(); Toggle(entry, false); return true; }

        private static void OnGUI(UnityModManager.ModEntry entry)
        {
            Settings.AutoOpen = GUILayout.Toggle(Settings.AutoOpen, "进入 库 时自动打开新版界面");
            if (UI && GUILayout.Button(UI.IsOpen ? "返回原版界面" : "打开新版谱面库")) UI.Toggle();
        }
    }

    // Suppress only library navigation input, not refresh, preview, Steam callbacks or gameplay.
    [HarmonyPatch(typeof(scnCLS), "Update")]
    internal static class LibraryInputPatch
    {
        private static void Prefix(scnCLS __instance, out bool? __state)
        {
            __state = null;
            if (!Main.Blocking || !__instance.optionsPanels) return;
            __state = __instance.optionsPanels.searchMode;
            __instance.optionsPanels.searchMode = true;
        }
        private static void Postfix(scnCLS __instance, bool? __state)
        { if (__state.HasValue && __instance.optionsPanels) __instance.optionsPanels.searchMode = __state.Value; }
        private static Exception Finalizer(scnCLS __instance, bool? __state, Exception __exception)
        { Postfix(__instance, __state); return __exception; }
    }

    [HarmonyPatch(typeof(OptionsPanelsCLS), "LateUpdate")]
    internal static class OptionsInputPatch { private static bool Prefix() { return !Main.Blocking; } }

    [HarmonyPatch(typeof(scrPlayer), "ValidInputWasTriggered")]
    internal static class PlanetInputPatch
    {
        private static bool Prefix(ref bool __result)
        { if (!Main.Blocking) return true; __result = false; return false; }
    }

    [HarmonyPatch(typeof(PauseMenu), "Update")]
    internal static class PauseInputPatch { private static bool Prefix() { return !Main.Blocking; } }

    [HarmonyPatch(typeof(scnCLS), "CreateFloors")]
    internal static class LibraryRefreshPatch
    {
        private static void Postfix(scnCLS __instance)
        { if (Main.UI) Main.UI.MarkDirty(); }
    }

    // Per-level statistics. The game persists attempts and best accuracy by level hash
    // but never clear counts, total deaths or clear judgement, so LFLibrary counts them.
    [HarmonyPatch(typeof(scrController), "OnPlayerDied")]
    internal static class DeathStatsPatch
    {
        private static void Prefix() { StatsTracker.CountDeath(); }
    }

    [HarmonyPatch(typeof(scrController), "Won_Enter")]
    internal static class ClearStatsPatch
    {
        private static void Postfix(scrController __instance)
        {
            var manager = __instance ? __instance.mistakesManager : null;
            float accuracy = 0f;
            if (manager != null)
            {
                try { accuracy = manager.percentXAcc; } catch { accuracy = 0f; }
            }
            int difficulty = 1;
            try { difficulty = (int)GCS.difficulty; } catch { difficulty = 1; }
            StatsTracker.CountClear(accuracy, difficulty);
        }
    }
}
