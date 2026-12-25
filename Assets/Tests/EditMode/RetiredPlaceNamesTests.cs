using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Field = HiddenHarbours.Tests.EditMode.FirstWeekTextGuard.TextField;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Coddle Cove was retired on 2026-12-24 and St Peters is the home island. Its scene, region asset and ids stay,
    /// so what this holds is the WORDS: nothing a player can read may send him there. "Shipwright" is held with it,
    /// because the world calls that business a boat yard.
    /// </summary>
    public class RetiredPlaceNamesTests
    {
        const string CoveId = "region.coddle_cove";
        const string CoveAsset = "Assets/_Project/Data/Regions/CoddleCove.asset";

        /// <summary>Files that still carry the name and that no player is shown, each with the reason.</summary>
        static readonly Dictionary<string, string> NeverShown = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [CoveAsset] = "a region's name is shown only once a registrar lists it; TheRetiredCoveCannotBeEnteredOrNamed holds that none does",
            ["Assets/_Project/Data/FishingSeasons/LobsterCoddleCove.asset"] = "no code reads a season's DisplayName",
            ["Assets/_Project/Data/Wind/Wind_CoddleCove.asset"] = "no code shows a wind profile's DisplayName",
        };

        /// <summary>Built scenes no travel leads to: the old cove itself, the sample, and the retired port.</summary>
        static readonly string[] NotEntered = { "Greybox", "SampleScene", "Greywick" };

        static readonly Regex Cove = new Regex(@"\bCoddle\s+Cove\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex Shipwright = new Regex(@"\bshipwrights?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Either name in a file as it is stored. Most data is numbers, so only a file or scene object that matches is
        /// decoded into its fields; a name folded over two lines still matches.</summary>
        static readonly Regex Mentioned = new Regex(@"\bCoddle\s+Cove\b|\bshipwrights?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static List<Field> _text;
        static int _assetsRead, _sceneBlocksRead;

        /// <summary>The island's words, every data asset's words, every built scene's words and every named string constant.</summary>
        static List<Field> PlayerText()
        {
            if (_text != null) return _text;
            var rows = new Dictionary<string, Field>(StringComparer.Ordinal);
            void Take(Field f) { rows[f.Key] = f; }

            foreach (var f in FirstWeekTextCorpus.Read().Fields) Take(f);
            foreach (string file in Directory.GetFiles("Assets/_Project/Data", "*.asset", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                _assetsRead++;
                if (!Mentioned.IsMatch(File.ReadAllText(path))) continue;
                var asset = AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject;
                if (asset == null) continue;
                foreach (var f in FirstWeekTextCorpus.AssetText(asset, path)) Take(f);
            }
            foreach (string scene in EnteredScenes())
                foreach (string block in Blocks(scene))
                {
                    _sceneBlocksRead++;
                    if (!Mentioned.IsMatch(block)) continue;
                    foreach (var f in FirstWeekTextCorpus.SceneText(scene, block.Split('\n').Select(l => l.TrimEnd('\r')))) Take(f);
                }

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                string name = assembly.GetName().Name;
                if (!name.StartsWith("HiddenHarbours.", StringComparison.Ordinal) || name.Contains("Test") || name.Contains("Editor")) continue;
                foreach (var type in assembly.GetTypes())
                    foreach (var field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                        if (field.IsLiteral && field.FieldType == typeof(string) && field.GetRawConstantValue() is string words && words.Contains(" "))
                            Take(new Field(name + "/" + type.FullName, field.Name, words));
            }
            return _text = rows.Values.ToList();
        }

        static string[] EnteredScenes() => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path)
            .Where(p => !NotEntered.Contains(Path.GetFileNameWithoutExtension(p))).ToArray();

        [Test, Timeout(600000)] // it reads every data asset and entered scene once, for the whole class
        public void NoTextAPlayerCanReach_NamesTheRetiredCove()
        {
            var found = PlayerText().Where(f => Cove.IsMatch(f.Text)).ToList();
            Assert.That(found.Where(f => !NeverShown.ContainsKey(f.File)).Select(f => f.Key + ": " + f.Text), Is.Empty,
                "Coddle Cove is retired; home is St Peters.");
            CollectionAssert.AreEquivalent(NeverShown.Keys, found.Select(f => f.File).Distinct(),
                "Every file listed as never shown must still need its entry (this also proves the reader sees the name).");
        }

        [Test]
        public void NoTextAPlayerCanReach_SaysShipwright()
            => Assert.That(PlayerText().Where(f => Shipwright.IsMatch(f.Text)).Select(f => f.Key + ": " + f.Text), Is.Empty,
                "The world calls it a boat yard.");

        [Test]
        public void TheReaderSeesEveryKindOfPlayerText()
        {
            var text = PlayerText();
            Assert.That(text.Any(f => f.File.EndsWith("/GinnyOpening.asset", StringComparison.Ordinal)), Is.True, "speech");
            Assert.That(text.Any(f => f.File == CoveAsset && f.Field == "DisplayName"), Is.True, "an asset off the island");
            Assert.That(text.Any(f => f.Field == "NoticeNoPots"), Is.True, "a private notice in code");
            Assert.That(text.Any(f => f.Field == nameof(WorldStrings.OnboardSailHome)), Is.True, "the opening's notes");
            Assert.That(_assetsRead, Is.GreaterThan(500), "every data asset");
            Assert.That(_sceneBlocksRead, Is.GreaterThan(1000), "every object of the entered scenes");
            foreach (string wrapped in new[] { "Coddle\n    Cove", "the shipwright's", "CODDLE COVE." })
                Assert.That(Mentioned.IsMatch(wrapped), Is.True, wrapped);
            Assert.That(Mentioned.IsMatch("Aunt Ginny Coddle, ShipwrightOffer, region.coddle_cove"), Is.False, "her name, a type and an id stay");
        }

        [Test]
        public void TheRetiredCoveCannotBeEnteredOrNamed()
        {
            var map = WorldMap.LoadShipped();
            Assert.That(map, Is.Not.Null, "the shipped map");
            var frame = map.BuildFrame();
            Assert.That(frame.Contains(CoveId), Is.False, "the cove is not on the map, so no edge leads to it");

            string cove = AssetDatabase.AssetPathToGUID(CoveAsset);
            string registrar = ScriptGuid(nameof(RegionDisplayNameRegistrar)), passage = ScriptGuid(nameof(RegionPassage));
            Assert.That(cove, Is.Not.Empty);
            int registrars = 0;
            foreach (string scene in EnteredScenes())
            {
                var region = AssetDatabase.FindAssets("t:RegionDef").Select(g => AssetDatabase.LoadAssetAtPath<RegionDef>(AssetDatabase.GUIDToAssetPath(g)))
                    .Single(r => r.SceneName == Path.GetFileNameWithoutExtension(scene));
                foreach (string block in Blocks(scene))
                {
                    bool names = block.Contains(registrar);
                    if (names) registrars++;
                    if (!block.Contains(cove)) continue;
                    Assert.That(names, Is.False, scene + " gives the cove a name to show");
                    if (block.Contains(passage))
                        Assert.That(RegionPassage.StandsDownForWorldFrame(frame, region.Id, false), Is.True,
                            scene + " has a door to the cove that still opens");
                }
            }
            Assert.That(registrars, Is.GreaterThan(0), "no registrar read: the check would prove nothing");
        }

        static string ScriptGuid(string type)
        {
            string guid = AssetDatabase.FindAssets(type + " t:MonoScript")
                .Single(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == type);
            return guid;
        }

        static IEnumerable<string> Blocks(string scene)
        {
            var block = new System.Text.StringBuilder();
            foreach (string line in File.ReadLines(scene))
            {
                if (line.StartsWith("---", StringComparison.Ordinal)) { yield return block.ToString(); block.Clear(); }
                block.AppendLine(line);
            }
            yield return block.ToString();
        }
    }
}
