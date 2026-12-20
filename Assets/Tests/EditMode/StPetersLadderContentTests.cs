using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    public sealed class StPetersLadderContentTests
    {
        [Test]
        public void TheVisibleWharfLadder_HasItsRuntimeClimbAndMeasuredTop()
        {
            string scene = File.ReadAllText("Assets/_Project/Scenes/StPeters.unity");
            string meta = File.ReadAllText("Assets/_Project/Code/World/WharfLadder.cs.meta");
            string guid = Regex.Match(meta, @"(?m)^guid: (\w+)").Groups[1].Value;
            string[] docs = Regex.Split(scene, @"(?m)(?=^--- !u!)");
            string[] ladders = docs.Where(d => d.Contains("guid: " + guid + ",")).ToArray();
            // The landing's ladder (the island lobster boat's berth) and the wharf extension's (the player's berth).
            Assert.AreEqual(StPetersWharf.Fittings().Count(f => f.Name == "ladder")
                            + StPetersWharf.ExtensionFittings().Count(f => f.Name == "ladder"), ladders.Length,
                "a painted ladder without the runtime component cannot offer a low-water climb");
            Assert.AreEqual(2, ladders.Length);
            string deck = docs.Single(d => d.Contains("\n  _id: wharf.st_peters\n"));
            string elevation = Regex.Match(deck, @"(?m)^  _deckElevation: (.+)$").Groups[1].Value.Trim();
            var expected = new[]
            {
                ("wharf.st_peters.ladder_0", StPetersWharf.LadderPosition()),
                ("wharf.st_peters.ladder_1", StPetersWharf.PlayerLadderPosition()),
            };
            foreach (var (id, fitting) in expected)
            {
                string ladder = ladders.Single(l => l.Contains("  _id: " + id + "\n") || l.Contains("  _id: " + id + "\r\n"));
                StringAssert.Contains("  _topElevationMeters: " + elevation, ladder, id);
                StringAssert.Contains("  _faceHeadingDegrees: 180", ladder, id);
                string goId = Regex.Match(ladder, @"m_GameObject: \{fileID: (\d+)\}").Groups[1].Value;
                string transform = docs.Single(d => d.StartsWith("--- !u!4 ") &&
                    d.Contains("m_GameObject: {fileID: " + goId + "}"));
                string pos = $"  m_LocalPosition: {{x: {fitting.x.ToString(System.Globalization.CultureInfo.InvariantCulture)}, " +
                             $"y: {fitting.y.ToString(System.Globalization.CultureInfo.InvariantCulture)}, z: 0}}";
                StringAssert.Contains(pos, transform, id + ": runtime and visible fitting share one placement source");
            }
        }
    }
}
