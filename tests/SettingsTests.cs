using System;
using System.IO;
using System.Reflection;
using System.Xml.Serialization;

// Exercise the real Settings XML contract without starting Unity or writing user settings.
class SettingsTests
{
    static int checks;
    static string managed;
    static void Check(bool condition, string message)
    { checks++; if (!condition) throw new Exception(message); }

    static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name + ".dll";
        foreach (string folder in new[] { managed, Path.Combine(managed, "UnityModManager") })
        {
            string path = Path.Combine(folder, name);
            if (File.Exists(path)) return Assembly.LoadFrom(path);
        }
        return null;
    }

    static int Main(string[] args)
    {
        try
        {
            managed = args[0];
            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            var assembly = Assembly.LoadFrom(args[1]);
            var type = assembly.GetType("LFLibrary.Settings", true);
            var serializer = new XmlSerializer(type);
            Check((bool)type.GetField("IconColors").GetValue(Activator.CreateInstance(type)), "Icon colors default to enabled for a new installation");
            object defaults = Activator.CreateInstance(type);
            Check((int)type.GetField("DifficultyMin").GetValue(defaults) == 0, "Difficulty filter starts unfiltered");
            Check((int)type.GetField("DifficultyMax").GetValue(defaults) == 10, "Difficulty filter covers every value");
            type.GetField("DifficultyMin").SetValue(defaults, 3);
            type.GetField("DifficultyMax").SetValue(defaults, 8);
            string rangeXml;
            using (var rangeWriter = new StringWriter()) { serializer.Serialize(rangeWriter, defaults); rangeXml = rangeWriter.ToString(); }
            object rangeRestored;
            using (var rangeReader = new StringReader(rangeXml)) rangeRestored = serializer.Deserialize(rangeReader);
            Check((int)type.GetField("DifficultyMin").GetValue(rangeRestored) == 3
                && (int)type.GetField("DifficultyMax").GetValue(rangeRestored) == 8, "Difficulty filter survives restart");
            var preferenceType = assembly.GetType("LFLibrary.LevelPreference", true);
            var preference = Activator.CreateInstance(preferenceType);
            Check((int)preferenceType.GetField("ClearCount").GetValue(preference) == 0, "Clear count starts at zero");
            Check((int)preferenceType.GetField("DeathCount").GetValue(preference) == 0, "Death count starts at zero");
            Check((float)preferenceType.GetField("BestAccuracy").GetValue(preference) == 0f, "Best accuracy starts empty");
            Check((int)preferenceType.GetField("BestJudgement").GetValue(preference) == 0, "Best judgement starts empty");
            foreach (string hex in new[] { "#4DD6A3", "#9B8CFF", "#E6AE62", "#172035" })
            {
                object settings = Activator.CreateInstance(type);
                type.GetField("ThemeHex").SetValue(settings, hex);
                type.GetField("Language").SetValue(settings, 4);
                type.GetField("Grid").SetValue(settings, false);
                string xml;
                using (var writer = new StringWriter()) { serializer.Serialize(writer, settings); xml = writer.ToString(); }
                object restored;
                using (var reader = new StringReader(xml)) restored = serializer.Deserialize(reader);
                Check((string)type.GetField("ThemeHex").GetValue(restored) == hex, "Theme survives XML reload: " + hex);
                Check((int)type.GetField("Language").GetValue(restored) == 4, "Dropdown language survives XML reload");
                Check(!(bool)type.GetField("Grid").GetValue(restored), "Existing view setting survives XML reload");
            }
            using (var reader = new StringReader("<Settings><AutoOpen>false</AutoOpen><Language>2</Language></Settings>"))
            {
                object legacy = serializer.Deserialize(reader);
                Check((string)type.GetField("ThemeHex").GetValue(legacy) == "#61B7E8", "Old XML without theme keeps default");
                Check((int)type.GetField("Language").GetValue(legacy) == 2, "Old language selection is compatible");
                Check((bool)type.GetField("IconColors").GetValue(legacy), "Old XML without IconColors enables original coloring");
            }
            foreach (bool enabled in new[] { false, true })
            {
                object settings = Activator.CreateInstance(type);
                type.GetField("IconColors").SetValue(settings, enabled);
                string xml;
                using (var writer = new StringWriter()) { serializer.Serialize(writer, settings); xml = writer.ToString(); }
                using (var reader = new StringReader(xml))
                    Check((bool)type.GetField("IconColors").GetValue(serializer.Deserialize(reader)) == enabled,
                        "Icon color choice survives restart: " + enabled);
            }
            var localization = assembly.GetType("LFLibrary.Localization", true);
            for (int language = 0; language <= 4; language++)
            {
                Check(!string.IsNullOrEmpty((string)localization.GetMethod("LanguageName").Invoke(null, new object[] { language })),
                    "Dropdown option has a label: " + language);
                foreach (string key in new[] { "iconColors", "iconColorsHint", "on", "off", "modNotRecorded", "statsPlaysGame", "statsMinDeaths" })
                    Check((string)localization.GetMethod("Text").Invoke(null, new object[] { language, key }) != key,
                        "Icon color toggle localized: " + language + "/" + key);
            }
            Console.WriteLine("PASS: " + checks + " settings/language checks (real Settings XML serializer)");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
