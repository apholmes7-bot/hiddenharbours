using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Field = HiddenHarbours.Tests.EditMode.FirstWeekTextGuard.TextField;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The player builds their own figure, so no spoken or shown word may settle their age or their gender: nobody calls
    /// them "child", "nephew", "lad", and no notice says "he" of them. A line that says such a word of somebody else goes
    /// on <see cref="OfOthers"/> with who is meant.
    /// </summary>
    public class PlayerIsAnybodyTests
    {
        const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        static readonly Regex Fixes = new Regex(
            @"\b(?:child|kid|kiddo|boy|girl|lad|laddie|lass|lassie|son|sonny|daughter|nephew|niece|grandson|granddaughter"
            + @"|youngster|sir|madam|ma'?am|missy|mister|fisherman|young\s+(?:one|man|woman|lady|fella|fellow))\b"
            + @"|,\s*miss[.,!?]|\byou(?:'|’|'')?(?:re|\s+are)\s+an?\s+(?:\w+\s+)?(?:man|woman)\b", Options);

        /// <summary>The same words used to somebody's face, for code, where "child" is mostly a scene object.</summary>
        static readonly Regex CalledOut = new Regex(
            @"(?:,|\bOh,?)\s+(?:child|kiddo|lad|laddie|lass|lassie|son|sonny|sir|madam|ma'?am|miss|missy|mister)\s*(?:[.!?—]|,\s+[a-z])", Options);

        static readonly Regex ThirdPerson = new Regex(@"\b(?:he|him|his|himself|she|hers|herself)\b", Options);
        static readonly Regex Literal = new Regex("\"(?:[^\"\\\\\\n]|\\\\.)*\"", RegexOptions.CultureInvariant);

        /// <summary>Fields only an author reads.</summary>
        static readonly HashSet<string> AuthorFields = new HashSet<string>(StringComparer.Ordinal)
            { "Note", "Why", "Basis", "Reason", "Source", "Value", "MetadataJson", "Comment" };

        /// <summary>Lines that say one of the words of somebody who is not the player.</summary>
        static readonly Dictionary<string, string> OfOthers = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Our girl is at the university in Antigonish. Eileen says the road doesn't send them back. I say it sends them home at Christmas."] = "Fernand's daughter",
            ["How thoughtful. My niece Yvette fishes lobster across the bar, so I know what a fish costs somebody. Thank you."] = "Eileen's niece",
            ["New nails off the boat. I've been like a boy at Christmas since noon."] = "Paul, of himself",
            ["There is a young one that waits to be last. Bring your camera, and leave the talk."] = "a seal",
            ["There's a house on the square still has a fisherman's things in it, just as they were left."] = "Rose's Alec",
        };

        static List<Field> _data;
        static int _assetsRead, _objectsRead;

        static IEnumerable<string> Files(string root, string pattern)
            => Directory.GetFiles(root, pattern, SearchOption.AllDirectories).Select(f => f.Replace('\\', '/'));

        static string Leaf(string field) => field.Substring(field.LastIndexOf('.') + 1).Split('[')[0];

        /// <summary>Every sentence with one of the words in it, in the data assets, the prefabs and the scenes.</summary>
        static List<Field> DataText()
        {
            if (_data != null) return _data;
            var rows = new List<Field>();
            foreach (string path in Files("Assets/_Project/Data", "*.asset"))
            {
                _assetsRead++;
                if (!Fixes.IsMatch(File.ReadAllText(path))) continue;
                var asset = AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject;
                if (asset == null) continue;
                using (var serialized = new SerializedObject(asset))
                {
                    var property = serialized.GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType != SerializedPropertyType.String) continue;
                        string field = Regex.Replace(property.propertyPath, @"\.Array\.data\[(\d+)\]", "[$1]");
                        if (property.stringValue.Contains(" ") && !AuthorFields.Contains(Leaf(field)))
                            rows.Add(new Field(path, field, property.stringValue));
                    }
                }
            }
            foreach (string path in Files("Assets/_Project/Prefabs", "*.prefab").Concat(Files("Assets/_Project/Scenes", "*.unity")))
                foreach (string block in Regex.Split(File.ReadAllText(path), @"(?m)^(?=--- )"))
                {
                    _objectsRead++;
                    if (Fixes.IsMatch(block))
                        rows.AddRange(FirstWeekTextCorpus.SceneText(path, block.Split('\n').Select(l => l.TrimEnd('\r'))));
                }
            return _data = rows;
        }

        /// <summary>Every word in the classes that hold the game's own words.</summary>
        static IEnumerable<Field> CodeWords()
            => AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("HiddenHarbours.", StringComparison.Ordinal) && !a.GetName().Name.Contains("Test"))
                .SelectMany(a => a.GetTypes()).Where(t => t.Name.EndsWith("Strings", StringComparison.Ordinal))
                .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .SelectMany(f => (f.FieldType == typeof(string) ? new[] { (string)f.GetValue(null) } : f.GetValue(null) as string[] ?? new string[0])
                    .Where(w => w != null).Select(w => new Field(f.DeclaringType.Name, f.Name, w)));

        [Test, Timeout(600000)]
        public void NobodyFixesThePlayersAgeOrGender()
        {
            var said = DataText().Concat(CodeWords()).Where(f => Fixes.IsMatch(f.Text)).ToList();
            Assert.That(said.Where(f => !OfOthers.ContainsKey(f.Text)).Select(f => f.Key + ": " + f.Text), Is.Empty,
                "The player may be anybody. Leave the word out, or name who else is meant on the list.");
            CollectionAssert.AreEquivalent(OfOthers.Keys, said.Select(f => f.Text).Distinct(), "a line on the list is no longer said");
            Assert.That(_assetsRead, Is.GreaterThan(500), "every data asset");
            Assert.That(_objectsRead, Is.GreaterThan(1000), "every prefab and scene object");
        }

        /// <summary>The builders write words into assets, so the old word must not wait there either.</summary>
        [Test]
        public void NoWordsInCode_CallThePlayerOne()
        {
            var found = new List<string>();
            int read = 0;
            foreach (string path in Files("Assets/_Project/Code", "*.cs"))
            {
                read++;
                foreach (string line in File.ReadLines(path))
                    if (!line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                        found.AddRange(Literal.Matches(line).Cast<Match>().Where(m => CalledOut.IsMatch(m.Value)).Select(m => path + ": " + m.Value));
            }
            Assert.That(found, Is.Empty);
            Assert.That(read, Is.GreaterThan(500));
        }

        /// <summary>What the game says of the player's own doings, and of their own things, says "you".</summary>
        [Test]
        public void NoticesAboutThePlayer_SayYou()
        {
            var notices = CodeWords().Where(f => f.File == nameof(WorldStrings) && Regex.IsMatch(f.Field, "^(Wash|Sit)")).ToList();
            Assert.That(notices.Count, Is.GreaterThan(10));

            ConstructorInfo check = typeof(PickingBedCheck).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(PickingBedStatus), typeof(int) }, null);
            Assert.That(check, Is.Not.Null);
            foreach (PickingBedStatus status in Enum.GetValues(typeof(PickingBedStatus)))
                notices.Add(new Field(nameof(PickingBedCheck), status.ToString(), ((PickingBedCheck)check.Invoke(new object[] { status, 1 })).Reason));

            int prefabLines = 0;
            foreach (string path in Files("Assets/_Project/Prefabs", "*.prefab"))
            {
                string text = File.ReadAllText(path);
                if (!text.Contains("_beginLine:") && !text.Contains("_sitLine:")) continue;
                foreach (Field f in FirstWeekTextCorpus.SceneText(path, text.Split('\n').Select(l => l.TrimEnd('\r'))))
                    if (Regex.IsMatch(f.Field, @"_(begin|done|sit)Line")) { notices.Add(f); prefabLines++; }
            }
            Assert.That(prefabLines, Is.GreaterThan(10));

            foreach (string path in Files("Assets/_Project/Data/Stowage", "*.asset").Concat(Files("Assets/_Project/Data/Resources/Catalog/Gear", "*.asset")))
                if (AssetDatabase.LoadMainAssetAtPath(path) is ScriptableObject asset)
                    notices.AddRange(FirstWeekTextCorpus.AssetText(asset, path).Where(f => Leaf(f.Field) == "Flavor"));

            Assert.That(notices.Where(f => ThirdPerson.IsMatch(f.Text)).Select(f => f.Key + ": " + f.Text), Is.Empty);
        }

        [TestCase("Get some sleep, child. Mind the tide when you go.", true)]
        [TestCase("Oh, child — you made it out to the island.", true)]
        [TestCase("You will be Ned's nephew.", true)]
        [TestCase("The young\n    one's coming to the island.", true)]
        [TestCase("Mind yourself, miss.", true)]
        [TestCase("You're a fisherman now.", true)]
        [TestCase("You're a brave man.", true)]
        [TestCase("The children may know more.", false)]
        [TestCase("Miss Doiron lets me ring the bell.", false)]
        [TestCase("There's men gone west who miss that.", false)]
        [TestCase("There's a season in it.", false)]
        public void TheWordsAreTold(string line, bool fixes) => Assert.That(Fixes.IsMatch(line), Is.EqualTo(fixes));

        [TestCase("\"Get some sleep, child. Mind the tide.\"", true)]
        [TestCase("\"Oh, child — you came.\"", true)]
        [TestCase("\"You put that right, child, and well.\"", true)]
        [TestCase("\"no rider child is wired\"", false)]
        public void TheCodeWordsAreTold(string line, bool fixes) => Assert.That(CalledOut.IsMatch(line), Is.EqualTo(fixes));
    }
}
