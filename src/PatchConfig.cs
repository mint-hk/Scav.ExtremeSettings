using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Scav.ExtremeSettings.Patcher
{
    internal sealed class PatchConfig
    {
        private static readonly HashSet<string> RootNames = new HashSet<string>(new[] { "schemaVersion", "enabled", "diagnostics", "description", "settings" }, StringComparer.Ordinal);
        private static readonly HashSet<string> EntryNames = new HashSet<string>(new[] { "type", "minimum", "maximum", "displayName", "unit" }, StringComparer.Ordinal);

        public bool Enabled { get; private set; }
        public Dictionary<string, ConfiguredRange> Ranges { get; } = new Dictionary<string, ConfiguredRange>(StringComparer.Ordinal);

        public static PatchConfig Load(string path)
        {
            var root = RequireObject(JsonParser.Parse(File.ReadAllText(path)), "root");
            RejectUnknown(root, RootNames, "root");
            if (RequireInt(root, "schemaVersion", "root") != 1) throw new InvalidDataException("Unsupported schemaVersion; expected 1.");
            var result = new PatchConfig { Enabled = RequireBool(root, "enabled", "root") };
            RequireBool(root, "diagnostics", "root");
            OptionalString(root, "description", "root");
            var settings = RequireObject(Require(root, "settings", "root"), "root.settings");
            foreach (var pair in settings)
            {
                var pathName = "settings." + pair.Key;
                var entry = RequireObject(pair.Value, pathName);
                RejectUnknown(entry, EntryNames, pathName);
                if (RequireString(entry, "type", pathName) != "float") throw new InvalidDataException(pathName + ".type: only 'float' is supported.");
                var minimum = RequireFloat(entry, "minimum", pathName);
                var maximum = RequireFloat(entry, "maximum", pathName);
                if (minimum > maximum) throw new InvalidDataException(pathName + ": minimum cannot exceed maximum.");
                OptionalString(entry, "displayName", pathName);
                OptionalString(entry, "unit", pathName);
                result.Ranges.Add(pair.Key, new ConfiguredRange(pair.Key, minimum, maximum));
            }
            return result;
        }

        private static object Require(Dictionary<string, object> value, string name, string path)
        {
            if (!value.TryGetValue(name, out var found) || found == null) throw new InvalidDataException(path + "." + name + ": required value is missing.");
            return found;
        }
        private static Dictionary<string, object> RequireObject(object value, string path) => value as Dictionary<string, object> ?? throw new InvalidDataException(path + ": expected an object.");
        private static string RequireString(Dictionary<string, object> value, string name, string path) => Require(value, name, path) as string ?? throw new InvalidDataException(path + "." + name + ": expected a string.");
        private static bool RequireBool(Dictionary<string, object> value, string name, string path) => Require(value, name, path) is bool b ? b : throw new InvalidDataException(path + "." + name + ": expected a boolean.");
        private static int RequireInt(Dictionary<string, object> value, string name, string path)
        {
            var number = Require(value, name, path);
            if (!(number is double d) || d != Math.Truncate(d) || d < int.MinValue || d > int.MaxValue) throw new InvalidDataException(path + "." + name + ": expected an integer.");
            return (int)d;
        }
        private static float RequireFloat(Dictionary<string, object> value, string name, string path)
        {
            var number = Require(value, name, path);
            if (!(number is double d) || double.IsNaN(d) || double.IsInfinity(d) || d < -float.MaxValue || d > float.MaxValue) throw new InvalidDataException(path + "." + name + ": expected a finite float.");
            return (float)d;
        }
        private static void OptionalString(Dictionary<string, object> value, string name, string path)
        {
            if (value.TryGetValue(name, out var found) && !(found is string)) throw new InvalidDataException(path + "." + name + ": expected a string.");
        }
        private static void RejectUnknown(Dictionary<string, object> value, HashSet<string> allowed, string path)
        {
            foreach (var key in value.Keys) if (!allowed.Contains(key)) throw new InvalidDataException(path + "." + key + ": unknown property.");
        }

        public const string DefaultDocument = "{\n" +
            "  \"schemaVersion\": 1,\n" +
            "  \"enabled\": true,\n" +
            "  \"diagnostics\": false,\n" +
            "  \"description\": \"Expanded limits are unions with vanilla limits; vanilla defaults remain unchanged.\",\n" +
            "  \"settings\": {\n" +
            "    \"baselootdensity\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Base loot density\", \"unit\": \"x\" },\n" +
            "    \"lootmultiplier\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Loot multiplier\", \"unit\": \"x\" },\n" +
            "    \"basetrapdensity\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Base trap density\", \"unit\": \"x (10 = 1000%)\" },\n" +
            "    \"trapincrease\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Trap increase\", \"unit\": \"x\" },\n" +
            "    \"timelimit\": { \"type\": \"float\", \"minimum\": 1.0, \"maximum\": 1440.0, \"displayName\": \"Time limit\", \"unit\": \"m\" },\n" +
            "    \"xpgain\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 20.0, \"displayName\": \"XP gain\", \"unit\": \"x\" },\n" +
            "    \"metabolismrate\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Metabolism rate\", \"unit\": \"x\" },\n" +
            "    \"healingrate\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Healing rate\", \"unit\": \"x\" },\n" +
            "    \"fracturepain\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Fracture pain\", \"unit\": \"x\" },\n" +
            "    \"bleedrate\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Bleed rate\", \"unit\": \"x\" },\n" +
            "    \"infectionspeed\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Infection speed\", \"unit\": \"x\" },\n" +
            "    \"infectionchance\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Infection chance\", \"unit\": \"x\" },\n" +
            "    \"fibrillationrate\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Fibrillation rate\", \"unit\": \"x\" },\n" +
            "    \"moodnormalizationrate\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Mood normalization rate\", \"unit\": \"x\" },\n" +
            "    \"bonuslimbarmor\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 20.0, \"displayName\": \"Bonus limb armor\", \"unit\": \"x\" },\n" +
            "    \"staminaregen\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Stamina regeneration\", \"unit\": \"x\" },\n" +
            "    \"attackdamage\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 20.0, \"displayName\": \"Attack damage\", \"unit\": \"x\" },\n" +
            "    \"minigamehandshake\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Minigame handshake\", \"unit\": \"x\" },\n" +
            "    \"sleepcyclespeed\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Sleep cycle speed\", \"unit\": \"x\" },\n" +
            "    \"encumbrancecap\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 20.0, \"displayName\": \"Encumbrance cap\", \"unit\": \"x\" },\n" +
            "    \"traderchance\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 100.0, \"displayName\": \"Trader chance\", \"unit\": \"%\" },\n" +
            "    \"traderitemamount\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Trader item amount\", \"unit\": \"x\" },\n" +
            "    \"traderrepoffset\": { \"type\": \"float\", \"minimum\": -500.0, \"maximum\": 500.0, \"displayName\": \"Trader reputation offset\", \"unit\": \"\" },\n" +
            "    \"itemdecayrate\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Item decay rate\", \"unit\": \"x\" },\n" +
            "    \"lockpickprecision\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 10.0, \"displayName\": \"Lockpick precision\", \"unit\": \"x\" },\n" +
            "    \"layermodifierchance\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 100.0, \"displayName\": \"Layer modifier chance\", \"unit\": \"%\" },\n" +
            "    \"timebetweenearthquakes\": { \"type\": \"float\", \"minimum\": 0.01, \"maximum\": 20.0, \"displayName\": \"Time between earthquakes\", \"unit\": \"x\" },\n" +
            "    \"temperatureoffset\": { \"type\": \"float\", \"minimum\": -200.0, \"maximum\": 200.0, \"displayName\": \"Temperature offset\", \"unit\": \"'C\" },\n" +
            "    \"oreamount\": { \"type\": \"float\", \"minimum\": 0.0, \"maximum\": 10.0, \"displayName\": \"Ore amount\", \"unit\": \"x\" }\n" +
            "  }\n}";
    }

    internal sealed class ConfiguredRange
    {
        public ConfiguredRange(string key, float minimum, float maximum) { Key = key; RequestedMinimum = minimum; RequestedMaximum = maximum; }
        public string Key { get; }
        public float RequestedMinimum { get; }
        public float RequestedMaximum { get; }
        public float VanillaMinimum { get; set; }
        public float VanillaMaximum { get; set; }
        public float EffectiveMinimum { get; set; }
        public float EffectiveMaximum { get; set; }
    }

    // Dependency-free strict JSON reader so the patcher can run before game assemblies are loaded.
    internal sealed class JsonParser
    {
        private readonly string _text; private int _position;
        private JsonParser(string text) { _text = text ?? throw new ArgumentNullException(nameof(text)); }
        public static object Parse(string text) { var p = new JsonParser(text); var result = p.Value(); p.White(); if (p._position != p._text.Length) p.Fail("unexpected trailing content"); return result; }
        private object Value()
        {
            White(); if (_position >= _text.Length) Fail("unexpected end of input");
            switch (_text[_position])
            {
                case '{': return Object(); case '[': return Array(); case '"': return String();
                case 't': Literal("true"); return true; case 'f': Literal("false"); return false; case 'n': Literal("null"); return null;
                default: if (_text[_position] == '-' || IsAsciiDigit(_text[_position])) return Number(); Fail("expected a JSON value"); return null;
            }
        }
        private Dictionary<string, object> Object()
        {
            var result = new Dictionary<string, object>(StringComparer.Ordinal); Take('{'); White(); if (Try('}')) return result;
            while (true) { White(); if (_position >= _text.Length || _text[_position] != '"') Fail("expected an object property"); var key = String(); White(); Take(':'); var value = Value(); if (result.ContainsKey(key)) Fail("duplicate property '" + key + "'"); result.Add(key, value); White(); if (Try('}')) return result; Take(','); }
        }
        private List<object> Array()
        {
            var result = new List<object>(); Take('['); White(); if (Try(']')) return result;
            while (true) { result.Add(Value()); White(); if (Try(']')) return result; Take(','); }
        }
        private string String()
        {
            Take('"'); var result = new System.Text.StringBuilder();
            while (_position < _text.Length) { var c = _text[_position++]; if (c == '"') return result.ToString(); if (c < 0x20) Fail("control character in string"); if (c != '\\') { result.Append(c); continue; } if (_position >= _text.Length) Fail("incomplete escape"); c = _text[_position++]; switch (c) { case '"': case '\\': case '/': result.Append(c); break; case 'b': result.Append('\b'); break; case 'f': result.Append('\f'); break; case 'n': result.Append('\n'); break; case 'r': result.Append('\r'); break; case 't': result.Append('\t'); break; case 'u': result.Append(Unicode()); break; default: Fail("invalid escape"); break; } }
            Fail("unterminated string"); return null;
        }
        private char Unicode() { if (_position + 4 > _text.Length) Fail("incomplete unicode escape"); var value = 0; for (var i = 0; i < 4; i++) { var c = _text[_position++]; value <<= 4; if (c >= '0' && c <= '9') value += c - '0'; else if (c >= 'a' && c <= 'f') value += c - 'a' + 10; else if (c >= 'A' && c <= 'F') value += c - 'A' + 10; else Fail("invalid unicode escape"); } return (char)value; }
        private double Number()
        {
            var start = _position; Try('-'); if (Try('0')) { if (_position < _text.Length && char.IsDigit(_text[_position])) Fail("leading zero in number"); } else { Digits(); }
            if (Try('.')) Digits(); if (_position < _text.Length && (_text[_position] == 'e' || _text[_position] == 'E')) { _position++; if (_position < _text.Length && (_text[_position] == '+' || _text[_position] == '-')) _position++; Digits(); }
            if (!double.TryParse(_text.Substring(start, _position - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || double.IsNaN(result) || double.IsInfinity(result)) Fail("invalid number"); return result;
        }
        private void Digits() { var start = _position; while (_position < _text.Length && IsAsciiDigit(_text[_position])) _position++; if (start == _position) Fail("expected a digit"); }
        private static bool IsAsciiDigit(char value) => value >= '0' && value <= '9';
        private void Literal(string value) { if (_position + value.Length > _text.Length || string.CompareOrdinal(_text, _position, value, 0, value.Length) != 0) Fail("invalid literal"); _position += value.Length; }
        private void White() { while (_position < _text.Length && char.IsWhiteSpace(_text[_position])) _position++; }
        private bool Try(char value) { if (_position < _text.Length && _text[_position] == value) { _position++; return true; } return false; }
        private void Take(char value) { if (!Try(value)) Fail("expected '" + value + "'"); }
        private void Fail(string message) { throw new InvalidDataException("Malformed JSON at character " + _position + ": " + message + "."); }
    }
}
