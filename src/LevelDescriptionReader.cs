using System;
using System.IO;
using System.Globalization;
using System.Text;

namespace LFLibrary
{
    public sealed class DescriptionResult
    {
        public string Description = "";
        public string Path;
        public string Error;
    }

    public static class LevelDescriptionReader
    {
        public static DescriptionResult Read(string directory, string key)
        {
            var result = new DescriptionResult();
            try
            {
                result.Path = ResolveFile(directory, key);
                using (var input = File.OpenText(result.Path))
                {
                    var reader = new MetadataReader(input);
                    result.Description = LibraryModel.DescriptionText(reader.Description());
                    return result;
                }
            }
            catch (Exception e) { result.Error = e.Message; return result; }
        }

        // Small streaming metadata reader: no dependency on the game's unsigned JSON
        // assembly, no full-file allocation, and stops before the large action array.
        private sealed class MetadataReader
        {
            private readonly TextReader input;
            public MetadataReader(TextReader input) { this.input = input; }
            private int Peek()
            {
                while (true)
                {
                    int c = input.Peek();
                    if (c >= 0 && (char.IsWhiteSpace((char)c) || c == 0xFEFF)) { input.Read(); continue; }
                    if (c != '/') return c;
                    input.Read(); c = input.Read();
                    if (c == '/') { while ((c = input.Read()) >= 0 && c != '\n') { } }
                    else if (c == '*')
                    {
                        int previous = 0;
                        while ((c = input.Read()) >= 0 && !(previous == '*' && c == '/')) previous = c;
                        if (c < 0) throw new InvalidDataException("Unclosed JSON comment.");
                    }
                    else throw new InvalidDataException("Invalid JSON comment.");
                }
            }
            private void Expect(char c)
            { if (Peek() != c) throw new InvalidDataException("Expected JSON token: " + c); input.Read(); }
            private string String()
            {
                Expect('"');
                var value = new StringBuilder();
                int c;
                while ((c = input.Read()) >= 0)
                {
                    if (c == '"') return value.ToString();
                    if (c == '\\')
                    {
                        c = input.Read();
                        switch (c)
                        {
                            case '"': case '\\': case '/': value.Append((char)c); break;
                            case 'n': value.Append('\n'); break;
                            case 'r': value.Append('\r'); break;
                            case 't': value.Append('\t'); break;
                            case 'b': value.Append('\b'); break;
                            case 'f': value.Append('\f'); break;
                            case 'u':
                                var hex = new char[4];
                                for (int i = 0; i < 4; i++)
                                { int digit = input.Read(); if (digit < 0) throw new InvalidDataException("Incomplete Unicode escape."); hex[i] = (char)digit; }
                                ushort unicode;
                                if (!ushort.TryParse(new string(hex), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out unicode))
                                    throw new InvalidDataException("Invalid Unicode escape.");
                                value.Append((char)unicode); break;
                            default: throw new InvalidDataException("Invalid JSON escape.");
                        }
                    }
                    // Legacy ADOFAI files in the workshop contain literal CR/LF/tab
                    // inside quoted metadata. Match the game's permissive reader.
                    else if (c < 32 && c != '\r' && c != '\n' && c != '\t') throw new InvalidDataException("Invalid JSON control character.");
                    else value.Append((char)c);
                }
                throw new InvalidDataException("Unclosed JSON string.");
            }
            private bool End(char closing)
            {
                if (Peek() == closing) { input.Read(); return true; }
                Expect(',');
                // The game's level files may contain trailing commas.
                if (Peek() == closing) { input.Read(); return true; }
                return false;
            }
            private void Skip(int depth)
            {
                if (depth > 128) throw new InvalidDataException("JSON nesting too deep.");
                int c = Peek();
                if (c == '"') { String(); return; }
                if (c == '{' || c == '[')
                {
                    input.Read(); char closing = c == '{' ? '}' : ']';
                    if (Peek() == closing) { input.Read(); return; }
                    do { if (c == '{') { String(); Expect(':'); } Skip(depth + 1); } while (!End(closing));
                    return;
                }
                var token = new StringBuilder();
                while ((c = input.Peek()) >= 0 && !char.IsWhiteSpace((char)c) && c != ',' && c != '}' && c != ']' && c != '/')
                    token.Append((char)input.Read());
                string literal = token.ToString(); double number;
                if (literal != "null" && literal != "true" && literal != "false" && !double.TryParse(literal, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                    throw new InvalidDataException("Invalid JSON value.");
            }
            public string Description()
            {
                Expect('{');
                if (Peek() == '}') throw new InvalidDataException("Level settings not found.");
                do
                {
                    string name = String(); Expect(':');
                    if (name == "settings") return Settings();
                    Skip(0);
                } while (!End('}'));
                throw new InvalidDataException("Level settings not found.");
            }
            private string Settings()
            {
                Expect('{');
                if (Peek() == '}') { input.Read(); return ""; }
                do
                {
                    string name = String(); Expect(':');
                    if (name == "levelDesc")
                    {
                        if (Peek() == '"') return String();
                        if (Peek() == 'n') { foreach (char c in "null") if (input.Read() != c) throw new InvalidDataException("Invalid null value."); return ""; }
                        throw new InvalidDataException("Invalid levelDesc value.");
                    }
                    Skip(0);
                } while (!End('}'));
                return "";
            }
        }

        private static string ResolveFile(string directory, string key)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new FileNotFoundException("Level directory is unavailable.");
            if (File.Exists(directory) && string.Equals(System.IO.Path.GetExtension(directory), ".adofai", StringComparison.OrdinalIgnoreCase))
                return directory;
            // A local key can name a specific level file inside the indexed directory.
            // Keep SafeAssetPath's traversal/absolute-path restriction for such keys.
            string path = null;
            // An absolute local level key is acceptable only inside the indexed root.
            if (!string.IsNullOrEmpty(key) && System.IO.Path.IsPathRooted(key))
            {
                string root = System.IO.Path.GetFullPath(directory).TrimEnd('\\', '/') + System.IO.Path.DirectorySeparatorChar;
                string full = System.IO.Path.GetFullPath(key);
                if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Level key is outside indexed directory.");
                path = full;
            }
            else path = LibraryModel.SafeAssetPath(directory, key);
            if (path != null && string.Equals(System.IO.Path.GetExtension(path), ".adofai", StringComparison.OrdinalIgnoreCase) && File.Exists(path)) return path;
            // Keys may use a relative extensionless filename, especially for sublevels.
            if (!string.IsNullOrWhiteSpace(key) && !System.IO.Path.IsPathRooted(key) && string.IsNullOrEmpty(System.IO.Path.GetExtension(key)))
            {
                path = LibraryModel.SafeAssetPath(directory, key + ".adofai");
                if (path != null && File.Exists(path)) return path;
            }
            path = LibraryModel.SafeAssetPath(directory, "main.adofai");
            if (path != null && File.Exists(path)) return path;
            string[] files = System.IO.Directory.GetFiles(directory, "*.adofai", SearchOption.TopDirectoryOnly);
            if (files.Length == 1) return files[0];
            // Do not borrow a random sublevel's description from an ambiguous directory.
            throw new FileNotFoundException(files.Length == 0 ? "Level file not found." : "Multiple level files; no exact match.");
        }
    }
}
