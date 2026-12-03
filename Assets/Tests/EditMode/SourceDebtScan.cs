using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// A conservative source census, NOT a type checker, allocation profiler or magic-number verdict.
    /// All branches and all members count, including setup, Def defaults and editor code. No Unity API.
    /// Keep categories separate: deleting a loop cannot buy another string-formatting site.
    /// </summary>
    public static class SourceDebtScan
    {
        public static readonly string[] Categories =
            { "Numbers", "Construction", "Formatting", "Materialization", "Discovery", "Loops" };

        public sealed class Site
        {
            public int Category;
            public int Line;
            public string Token;
        }

        static readonly Regex Number = new Regex(
            @"\G(?:0[xX][0-9a-fA-F_]+[uUlL]*|0[bB][01_]+[uUlL]*|(?:[0-9][0-9_]*(?:\.[0-9_]+)?|\.[0-9_]+)(?:[eE][+-]?[0-9_]+)?[fFdDmMuUlL]*)",
            RegexOptions.CultureInvariant);
        static readonly HashSet<string> Formatting = new HashSet<string>(StringComparer.Ordinal)
            { "ToString", "Format", "Concat", "Join", "Substring", "Replace", "Split" };
        static readonly HashSet<string> Materialization = new HashSet<string>(StringComparer.Ordinal)
            { "ToArray", "ToList", "ToDictionary", "ToHashSet", "GetPixels", "GetPixels32", "GetComponents",
              "GetComponentsInChildren", "GetComponentsInParent", "FindObjectsByType", "FindObjectsOfType", "LoadAll" };
        static readonly HashSet<string> Discovery = new HashSet<string>(StringComparer.Ordinal)
            { "GetComponent", "TryGetComponent", "GetComponentInChildren", "GetComponentInParent", "GetComponents",
              "GetComponentsInChildren", "GetComponentsInParent", "FindObjectOfType", "FindObjectsOfType",
              "FindAnyObjectByType", "FindFirstObjectByType", "FindObjectsByType", "Find", "Load", "LoadAll" };

        public static List<Site> Read(string source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return new Reader(source).Read();
        }

        public static int[] Counts(IEnumerable<Site> sites)
        {
            var result = new int[Categories.Length];
            foreach (Site site in sites) result[site.Category]++;
            return result;
        }

        /// <summary>Only named-finding files participate; unrelated source is not scanned.</summary>
        public static List<string> CompareFile(string path, string source, IReadOnlyDictionary<string, int[]> baseline)
            => baseline.TryGetValue(path, out int[] expected)
                ? Compare(Counts(Read(source)), expected) : new List<string>();

        /// <summary>Growth fails independently per category; reductions and unchanged counts pass.</summary>
        public static List<string> Compare(int[] actual, int[] expected)
        {
            if (actual.Length != Categories.Length || expected.Length != Categories.Length)
                throw new ArgumentException("A census row needs every category.");
            var errors = new List<string>();
            for (int i = 0; i < Categories.Length; i++)
            {
                if (expected[i] < 0 || actual[i] < 0) throw new ArgumentException("Negative census count.");
                if (actual[i] > expected[i])
                    errors.Add(Categories[i] + " grew from " + expected[i] + " to " + actual[i] + "; remove or separately review the new site, never raise this baseline.");
            }
            return errors;
        }

        sealed class Reader
        {
            readonly string _source;
            readonly List<Site> _sites = new List<Site>();
            int _at;
            int _line = 1;
            public Reader(string source) { _source = source; }
            public List<Site> Read() { Code(false); return _sites; }
            char Peek(int ahead = 0) => _at + ahead < _source.Length ? _source[_at + ahead] : '\0';
            void Advance() { if (Peek() == '\n') _line++; _at++; }
            void Add(int category, string token, int line) => _sites.Add(new Site { Category = category, Token = token, Line = line });

            void Code(bool interpolation)
            {
                int braces = 0;
                while (_at < _source.Length)
                {
                    char c = Peek();
                    if (interpolation && c == '}' && braces == 0) { Advance(); return; }
                    if (c == '/' && Peek(1) == '/')
                    {
                        while (_at < _source.Length && Peek() != '\n') Advance();
                        continue;
                    }
                    if (c == '/' && Peek(1) == '*')
                    {
                        Advance(); Advance();
                        while (_at < _source.Length && !(Peek() == '*' && Peek(1) == '/')) Advance();
                        if (_at == _source.Length) throw new FormatException("Unclosed block comment.");
                        Advance(); Advance(); continue;
                    }
                    if (c == '\'') { QuotedChar(); continue; }
                    if (c == '"' || (c == '@' && (Peek(1) == '"' || Peek(1) == '$')) ||
                        (c == '$' && (Peek(1) == '"' || Peek(1) == '@')))
                    {
                        String(); continue;
                    }
                    if (char.IsLetter(c) || c == '_' || c == '@')
                    {
                        int start = _at, line = _line;
                        Advance();
                        while (char.IsLetterOrDigit(Peek()) || Peek() == '_') Advance();
                        string token = _source.Substring(start, _at - start);
                        int next = _at;
                        while (next < _source.Length && char.IsWhiteSpace(_source[next])) next++;
                        bool call = next < _source.Length && (_source[next] == '(' || _source[next] == '<');
                        if (token == "new") Add(1, token, line); // also includes value types / the new modifier
                        if (token == "for" || token == "foreach" || token == "while") Add(5, token, line);
                        if (call && Formatting.Contains(token)) Add(2, token, line);
                        if (call && Materialization.Contains(token)) Add(3, token, line);
                        if (call && Discovery.Contains(token)) Add(4, token, line);
                        continue;
                    }
                    if (char.IsDigit(c) || (c == '.' && char.IsDigit(Peek(1))))
                    {
                        Match match = Number.Match(_source, _at);
                        if (!match.Success) throw new FormatException("Unrecognised number at line " + _line);
                        string token = match.Value;
                        if (!ZeroOrOne(token)) Add(0, token, _line);
                        _at += token.Length;
                        continue;
                    }
                    if (c == '{') braces++;
                    if (c == '}') braces--;
                    Advance();
                }
                if (interpolation) throw new FormatException("Unclosed interpolation.");
            }

            void QuotedChar()
            {
                Advance();
                while (_at < _source.Length)
                {
                    char c = Peek(); Advance();
                    if (c == '\\') { Advance(); continue; }
                    if (c == '\'') return;
                }
                throw new FormatException("Unclosed character literal.");
            }

            void String()
            {
                bool verbatim = false, interpolated = false;
                int line = _line;
                while (Peek() == '$' || Peek() == '@')
                {
                    verbatim |= Peek() == '@'; interpolated |= Peek() == '$'; Advance();
                }
                if (Peek() != '"') throw new FormatException("Unrecognised string prefix.");
                if (!verbatim && Peek(1) == '"' && Peek(2) == '"')
                    throw new NotSupportedException("Raw strings need explicit scanner support, not silent omission.");
                if (interpolated) Add(2, "$string", line);
                Advance();
                while (_at < _source.Length)
                {
                    char c = Peek(); Advance();
                    if (!verbatim && c == '\\') { Advance(); continue; }
                    if (c == '"')
                    {
                        if (verbatim && Peek() == '"') { Advance(); continue; }
                        return;
                    }
                    if (interpolated && c == '{')
                    {
                        if (Peek() == '{') { Advance(); continue; }
                        Code(true);
                    }
                    else if (interpolated && c == '}' && Peek() == '}') Advance();
                }
                throw new FormatException("Unclosed string.");
            }
        }

        static bool ZeroOrOne(string token)
        {
            string n = token.Replace("_", "");
            if (n.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                n = n.Substring(2).TrimEnd('u', 'U', 'l', 'L');
                return ulong.TryParse(n, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong value) && value <= 1;
            }
            if (n.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
            {
                n = n.Substring(2).TrimEnd('u', 'U', 'l', 'L').TrimStart('0');
                return n.Length == 0 || n == "1";
            }
            n = n.TrimEnd('f', 'F', 'd', 'D', 'm', 'M', 'u', 'U', 'l', 'L');
            return double.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && (number == 0 || number == 1);
        }
    }
}
