using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>No picture-taking test may crop or upscale the game's pixel perfect lens.</b> The figure pixel look
    /// (<c>IsoFacetFigureTarget</c>) refuses a pixel perfect camera whose crop is not None or that upscales
    /// through a texture, and then draws the figures at full screen resolution: smooth figures next to blocky
    /// furniture. The game ships the lens with no crop and never sets one, so a plate taken through a cropping
    /// lens is a picture of something the player never sees. Six plate harnesses did exactly that. This scan
    /// fails, naming file and line, on any such setting in the PlayMode tests.
    /// </summary>
    public class PlateLensGuardTests
    {
        const string PlayModeRoot = "Assets/Tests/PlayMode";

        // A crop other than None, or the upscaling grid snap, named anywhere in code (enum member or the
        // string a reflective write parses).
        static readonly Regex ForbiddenName = new Regex(
            @"\b(?:Pillarbox|Letterbox|Windowbox|StretchFill|UpscaleRenderTexture)\b", RegexOptions.CultureInvariant);

        // A direct assignment of the crop that is not None, or the upscale flag turned on.
        static readonly Regex DirectCrop = new Regex(@"\.\s*cropFrame\s*=(?!=)(?![^;]*\bNone\b)", RegexOptions.CultureInvariant);
        static readonly Regex DirectUpscale = new Regex(@"\.\s*upscaleRT\s*=\s*true\b", RegexOptions.CultureInvariant);

        // A reflective write of the crop, the grid snap or the upscale flag, by property name. The value cannot
        // be read from the text unless it names None, so anything else fails closed.
        static readonly Regex ReflectiveWrite = new Regex(
            @"\b(?:Write\w*|SetValue)\s*\(\s*""(?:cropFrame|gridSnapping|upscaleRT)""\s*,(?![^;]*\bNone\b)",
            RegexOptions.CultureInvariant);

        /// <summary>The violations on one line of source, comments stripped; empty when the line is clean.</summary>
        public static List<string> Violations(string line)
        {
            var found = new List<string>();
            int comment = line.IndexOf("//", System.StringComparison.Ordinal);
            string code = comment >= 0 ? line.Substring(0, comment) : line;
            Match name = ForbiddenName.Match(code);
            if (name.Success) found.Add($"names '{name.Value}'");
            if (DirectCrop.IsMatch(code)) found.Add("sets cropFrame to something other than None");
            if (DirectUpscale.IsMatch(code)) found.Add("turns upscaleRT on");
            if (ReflectiveWrite.IsMatch(code)) found.Add("writes the lens crop, grid snap or upscale by reflection");
            return found;
        }

        [Test]
        public void PlayModeTests_NeverCropOrUpscaleThePixelPerfectLens()
        {
            Assert.IsTrue(Directory.Exists(PlayModeRoot), $"no {PlayModeRoot} to scan");
            var failures = new List<string>();
            int scanned = 0;
            foreach (string path in Directory.GetFiles(PlayModeRoot, "*.cs", SearchOption.AllDirectories))
            {
                scanned++;
                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                    foreach (string why in Violations(lines[i]))
                        failures.Add($"{path.Replace('\\', '/')}:{i + 1} {why}: {lines[i].Trim()}");
            }
            Assert.Greater(scanned, 0, "the scan found no PlayMode sources, so it proved nothing");
            Assert.IsEmpty(failures,
                "A PlayMode test crops or upscales the pixel perfect lens. The figure pixel look refuses that lens, " +
                "so its pictures show the figures smooth instead of on the game's pixel grid. Leave the crop at None " +
                "(as the game ships it) and size or crop the PNG after capture instead:\n" + string.Join("\n", failures));
        }

        [TestCase("            Write(\"cropFrame\", System.Enum.Parse(_crop.GetType(), \"Letterbox\"));")]
        [TestCase("            WriteLens(\"cropFrame\", _previousCrop);")]
        [TestCase("            ppc.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;")]
        [TestCase("            ppc.cropFrame = savedCrop;")]
        [TestCase("            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;")]
        [TestCase("            ppc.upscaleRT = true;")]
        [TestCase("            prop.SetValue(\"upscaleRT\", true);")]
        public void TheScan_CatchesEachWayOfSettingACropOrUpscale(string line)
        {
            Assert.IsNotEmpty(Violations(line), $"the scan let this through: {line}");
        }

        [TestCase("            foreach (string name in new[] { \"gridSnapping\", \"cropFrame\", \"upscaleRT\", \"pixelSnapping\" })")]
        [TestCase("            _refY = Read<int>(\"refResolutionY\");")]
        [TestCase("            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;")]
        [TestCase("            WriteLens(\"cropFrame\", PixelPerfectCamera.CropFrame.None);")]
        [TestCase("            if (ppc.cropFrame == PixelPerfectCamera.CropFrame.None) return;")]
        [TestCase("            // the old harness set Letterbox here")]
        public void TheScan_LeavesReadsAndNoneAlone(string line)
        {
            Assert.IsEmpty(Violations(line), $"the scan flagged a clean line: {line}");
        }
    }
}
