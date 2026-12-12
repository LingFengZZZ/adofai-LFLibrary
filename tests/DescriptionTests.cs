using System;
using System.IO;
using System.Reflection;
using System.Text;

class DescriptionTests
{
    static string managed, fixture;
    static MethodInfo read;
    static int checks;
    static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        string file = Path.Combine(managed, new AssemblyName(args.Name).Name + ".dll");
        return File.Exists(file) ? Assembly.LoadFrom(file) : null;
    }
    static void Check(bool value, string name)
    { checks++; if (!value) throw new Exception(name); }
    static object Read(string key)
    { return read.Invoke(null, new object[] { fixture, key }); }
    static string Field(object value, string name)
    { return (string)value.GetType().GetField(name).GetValue(value); }
    static void Write(string name, string text)
    { File.WriteAllText(Path.Combine(fixture, name), text, new UTF8Encoding(true)); }

    static int Main(string[] args)
    {
        try
        {
            managed = args[0];
            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            read = Assembly.LoadFrom(args[1]).GetType("LFLibrary.LevelDescriptionReader", true).GetMethod("Read");
            fixture = Path.Combine(Path.GetTempPath(), "LFLibrary-description-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(fixture);
            Write("main.adofai", "{\"settings\":{\"levelDesc\":\"中文简介\\nEnglish 한국어 日本語\"},\"actions\":[]}");
            var result = Read("123456");
            Check(Field(result,"Error")==null, "UTF-8 BOM level reads successfully");
            Check(Field(result,"Description")=="中文简介\nEnglish 한국어 日本語", "Missing index falls back to actual multilingual levelDesc");
            Write("sub.adofai", "{\"settings\":{\"levelDesc\":\"子谱面简介\"}}");
            Check(Field(Read("123456"),"Description").StartsWith("中文简介"), "Workshop main takes priority over unrelated sublevels");
            Check(Field(Read("sub.adofai"),"Description")=="子谱面简介", "Exact local file key takes priority over main");
            Check(Field(Read("sub"),"Description")=="子谱面简介", "Extensionless local sublevel key takes priority over main");
            Check(Field(Read(Path.Combine(fixture,"sub.adofai")),"Description")=="子谱面简介", "Absolute sublevel key within indexed root takes priority over main");
            Check(Field(Read(Path.Combine(Path.GetTempPath(),"outside.adofai")),"Error")!=null, "Absolute key outside indexed root is rejected");
            Write("main.adofai", "{\"angleData\":[0,90],\"settings\":{\"levelDesc\":\"\\u4e2d\\u6587 <b>内容</b><br/>下一行\"},\"actions\":[");
            result = Read("123456");
            Check(Field(result,"Error")==null && Field(result,"Description")=="中文 内容\n下一行", "Escaped CJK and markup recovered without parsing the action array");
            Write("main.adofai", "{\"settings\":{\"levelDesc\":\"中文\r\\n한국어\n日本語\tEnglish\"}}");
            Check(Field(Read("123456"),"Description")=="中文\n한국어\n日本語\tEnglish", "Legacy literal line breaks in quoted workshop metadata are readable");
            Write("main.adofai", "{/*header*/\"pathData\":\"RR\",\"settings\":{\"tags\":[1,2,],// comment\n\"other\":{\"a\":true,},\"levelDesc\":\"中文\\\"引号\\\"\\uD83D\\uDE42\",},}");
            Check(Field(Read("123456"),"Description")=="中文\"引号\"🙂", "Comments, trailing commas, quotes and surrogate escapes are compatible");
            Write("main.adofai", "{\"custom\":{\"levelDesc\":\"错误简介\"},\"settings\":{},\"actions\":[{\"levelDesc\":\"也不应该读取\"}]}");
            Check(Field(Read("123456"),"Description")=="", "Ignore descriptions outside root settings");
            Write("main.adofai", "{\"settings\":{\"levelDesc\":null}}");
            Check(Field(Read("123456"),"Error")==null && Field(Read("123456"),"Description")=="", "Actual null description is empty, not a read error");
            Write("main.adofai", "{\"settings\":{\"levelDesc\":42}}");
            Check(Field(Read("123456"),"Error")!=null, "Invalid description type is a read error, not no-description");
            Write("main.adofai", "{\"settings\":{\"levelDesc\":\"\n");
            Check(Field(Read("123456"),"Error")!=null, "Broken JSON is a read error");
            File.Delete(Path.Combine(fixture,"main.adofai"));
            Check(Field(Read("123456"),"Description")=="子谱面简介", "A single non-main file can be resolved");
            Write("other.adofai", "{\"settings\":{\"levelDesc\":\"另一子谱面\"}}");
            Check(Field(Read("123456"),"Error")!=null, "Ambiguous files do not leak another level's description");
            Check(Field(Read("../outside.adofai"),"Error")!=null, "Relative traversal cannot select an outside file");
            Console.WriteLine("PASS: " + checks + " description file fallback checks");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally
        {
            // Delete only this test's uniquely created temporary directory.
            if (fixture != null && Path.GetFullPath(fixture).StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
                && Path.GetFileName(fixture).StartsWith("LFLibrary-description-", StringComparison.Ordinal))
                Directory.Delete(fixture, true);
        }
    }
}
