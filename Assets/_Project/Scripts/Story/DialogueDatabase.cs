using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace EyesOnTheLight.Story
{
    public sealed class DialogueSpeaker
    {
        public string Name { get; }
        public string Color { get; }
        internal DialogueSpeaker(string name, string color) { Name = name; Color = color; }
    }

    public sealed class DialogueLine
    {
        public string Id { get; }
        public string Speaker { get; }
        public string Text { get; }
        public string Mode { get; }
        public DialogueLine WithSide(string side) => new DialogueLine(Id, Speaker, Text.Replace("{side}", side), Mode);
        internal DialogueLine(string id, string speaker, string text, string mode)
        { Id = id; Speaker = speaker; Text = text; Mode = mode; }
    }

    public sealed class DialogueHint
    {
        public string Id { get; }
        public string Text { get; }
        public string Desktop { get; }
        // Optional extension; existing files need only the three fields above.
        public string Icon { get; }
        internal DialogueHint(string id, string text, string desktop, string icon)
        { Id = id; Text = text; Desktop = desktop; Icon = icon; }
    }

    /// <summary>Immutable, Unity-independent database. Loading Resources is the caller's job.</summary>
    public sealed partial class DialogueDatabase
    {
        // Resources/Dialogue/<en|ko>/<scene>.json schema:
        // { "speakers": { "peter": { "name": "Peter", "color": "#5E9E98" } },
        //   "lines": [{ "id": "S0_01", "speaker": "peter", "text": "...", "mode": "dialogue|bark" }],
        //   "hints": [{ "id": "T0-1", "text": "...", "desktop": "WASD", "icon": "stick" }] }
        // desktop and icon are optional. narration normally has an empty name and a grey color.
        // All ids are case-sensitive. Duplicates, unknown speakers, and invalid modes are errors.
        public IReadOnlyDictionary<string, DialogueSpeaker> Speakers { get; }
        public IReadOnlyDictionary<string, DialogueLine> Lines { get; }
        public IReadOnlyDictionary<string, DialogueHint> Hints { get; }

        private DialogueDatabase(Dictionary<string, DialogueSpeaker> speakers,
            Dictionary<string, DialogueLine> lines, Dictionary<string, DialogueHint> hints)
        {
            Speakers = new ReadOnlyDictionary<string, DialogueSpeaker>(speakers);
            Lines = new ReadOnlyDictionary<string, DialogueLine>(lines);
            Hints = new ReadOnlyDictionary<string, DialogueHint>(hints);
        }

        private DialogueDatabase fallback;
        private Action<string> warnMissing;
        public static DialogueDatabase WithFallback(DialogueDatabase primary, DialogueDatabase alternate, Action<string> warning)
        {
            primary.fallback = alternate;
            primary.warnMissing = warning;
            return primary;
        }
        public DialogueLine GetLine(string id) => TryGetLine(id, out var line) ? line : throw new KeyNotFoundException(id);
        public DialogueHint GetHint(string id) => TryGetHint(id, out var hint) ? hint : throw new KeyNotFoundException(id);
        public DialogueSpeaker GetSpeaker(string id) => Speakers.TryGetValue(id, out var speaker) ? speaker :
            fallback != null ? fallback.GetSpeaker(id) : throw new KeyNotFoundException(id);
        public bool TryGetLine(string id, out DialogueLine line)
        {
            if (Lines.TryGetValue(id, out line)) return true;
            if (fallback == null || !fallback.Lines.TryGetValue(id, out line)) return false;
            warnMissing?.Invoke(id);
            return true;
        }
        public bool TryGetHint(string id, out DialogueHint hint)
        {
            if (Hints.TryGetValue(id, out hint)) return true;
            if (fallback == null || !fallback.Hints.TryGetValue(id, out hint)) return false;
            warnMissing?.Invoke(id);
            return true;
        }
        public static IReadOnlyDictionary<string, string> ParseStrings(string json)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in Map(new JsonReader(json).Read()))
            {
                if (!(entry.Value is string value) || string.IsNullOrWhiteSpace(value))
                    throw new FormatException("Empty or invalid string: " + entry.Key);
                values.Add(entry.Key, value);
            }
            return new ReadOnlyDictionary<string, string>(values);
        }

        public static DialogueDatabase Parse(string json)
        {
            var root = Map(new JsonReader(json).Read());
            var speakers = new Dictionary<string, DialogueSpeaker>(StringComparer.Ordinal);
            foreach (var entry in Map(Required(root, "speakers")))
            {
                var item = Map(entry.Value);
                string color = String(item, "color");
                if (color.Length != 7 || color[0] != '#' ||
                    !int.TryParse(color.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
                    throw new FormatException("Speaker color must be #RRGGBB: " + entry.Key);
                speakers.Add(entry.Key, new DialogueSpeaker(String(item, "name"), color));
            }
            var lines = new Dictionary<string, DialogueLine>(StringComparer.Ordinal);
            foreach (object value in List(Required(root, "lines")))
            {
                var item = Map(value);
                string id = Id(item), speaker = String(item, "speaker"), mode = String(item, "mode");
                if (!speakers.ContainsKey(speaker)) throw new FormatException("Unknown speaker: " + speaker);
                if (mode != "dialogue" && mode != "bark") throw new FormatException("Invalid mode: " + mode);
                if (lines.ContainsKey(id)) throw new FormatException("Duplicate line: " + id);
                lines.Add(id, new DialogueLine(id, speaker, String(item, "text"), mode));
            }
            var hints = new Dictionary<string, DialogueHint>(StringComparer.Ordinal);
            foreach (object value in List(Required(root, "hints")))
            {
                var item = Map(value);
                string id = Id(item);
                if (hints.ContainsKey(id)) throw new FormatException("Duplicate hint: " + id);
                hints.Add(id, new DialogueHint(id, String(item, "text"),
                    String(item, "desktop", ""), String(item, "icon", "button")));
            }
            return new DialogueDatabase(speakers, lines, hints);
        }

        private static string Id(Dictionary<string, object> item)
        {
            string id = String(item, "id");
            if (string.IsNullOrWhiteSpace(id)) throw new FormatException("An id cannot be empty.");
            return id;
        }
        private static object Required(Dictionary<string, object> map, string key) =>
            map.TryGetValue(key, out object value) ? value : throw new FormatException("Missing field: " + key);
        private static string String(Dictionary<string, object> map, string key, string fallback = null)
        {
            object value = map.TryGetValue(key, out object found) ? found : fallback;
            return value as string ?? throw new FormatException("Expected string: " + key);
        }
        private static Dictionary<string, object> Map(object value) => value as Dictionary<string, object>
            ?? throw new FormatException("Expected JSON object.");
        private static List<object> List(object value) => value as List<object>
            ?? throw new FormatException("Expected JSON array.");

        // Small JSON reader avoids Unity's dictionary-unsupported JsonUtility and package dependencies.
        private sealed class JsonReader
        {
            private readonly string source;
            private int position;
            public JsonReader(string json) { source = json ?? throw new ArgumentNullException(nameof(json)); }
            public object Read()
            {
                object value = Value(0);
                White();
                if (position != source.Length) throw Error();
                return value;
            }
            private FormatException Error() => new FormatException("Invalid JSON at character " + position);
            private void White() { while (position < source.Length && char.IsWhiteSpace(source[position])) position++; }
            private bool Take(char c)
            {
                White();
                if (position >= source.Length || source[position] != c) return false;
                position++;
                return true;
            }
            private void Expect(char c) { if (!Take(c)) throw Error(); }
            private object Value(int depth)
            {
                if (depth > 64) throw Error();
                White();
                if (position >= source.Length) throw Error();
                char c = source[position];
                if (c == '"') return ReadString();
                if (Take('{'))
                {
                    var map = new Dictionary<string, object>(StringComparer.Ordinal);
                    if (Take('}')) return map;
                    do
                    {
                        string key = ReadString();
                        Expect(':');
                        if (map.ContainsKey(key)) throw Error();
                        map.Add(key, Value(depth + 1));
                    } while (Take(','));
                    Expect('}');
                    return map;
                }
                if (Take('['))
                {
                    var list = new List<object>();
                    if (Take(']')) return list;
                    do { list.Add(Value(depth + 1)); } while (Take(','));
                    Expect(']');
                    return list;
                }
                foreach (string token in new[] { "true", "false", "null" })
                    if (position + token.Length <= source.Length &&
                        string.CompareOrdinal(source, position, token, 0, token.Length) == 0)
                    { position += token.Length; return token == "null" ? null : (object)(token == "true"); }
                int start = position;
                Take('-');
                if (position >= source.Length || source[position] < '0' || source[position] > '9') throw Error();
                if (source[position] == '0') position++;
                else Digits();
                if (position < source.Length && source[position] == '.') { position++; Digits(); }
                if (position < source.Length && (source[position] == 'e' || source[position] == 'E'))
                {
                    position++;
                    if (position < source.Length && (source[position] == '+' || source[position] == '-')) position++;
                    Digits();
                }
                if (!double.TryParse(source.Substring(start, position - start), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double number)) throw Error();
                return number;
            }
            private void Digits()
            {
                int start = position;
                while (position < source.Length && source[position] >= '0' && source[position] <= '9') position++;
                if (position == start) throw Error();
            }
            private string ReadString()
            {
                Expect('"');
                var text = new StringBuilder();
                while (position < source.Length)
                {
                    char c = source[position++];
                    if (c == '"') return text.ToString();
                    if (c < 32) throw Error();
                    if (c != '\\') { text.Append(c); continue; }
                    if (position >= source.Length) throw Error();
                    c = source[position++];
                    switch (c)
                    {
                        case '"': case '\\': case '/': text.Append(c); break;
                        case 'b': text.Append('\b'); break;
                        case 'f': text.Append('\f'); break;
                        case 'n': text.Append('\n'); break;
                        case 'r': text.Append('\r'); break;
                        case 't': text.Append('\t'); break;
                        case 'u':
                            if (position + 4 > source.Length || !ushort.TryParse(source.Substring(position, 4),
                                NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code)) throw Error();
                            text.Append((char)code); position += 4; break;
                        default: throw Error();
                    }
                }
                throw Error();
            }
        }
    }
}
