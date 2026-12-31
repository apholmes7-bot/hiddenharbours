using System.IO;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    public class ReadingSurfaceTests
    {
        [Test]
        public void ReadingIsReservedAboveEveryWorldLayer()
        {
            int id = SortingLayer.NameToID(ReadingSurface.Layer);
            Assert.That(id, Is.Not.Zero, "Reading must not fall back to Default.");
            int value = SortingLayer.GetLayerValueFromID(id);
            foreach (var layer in SortingLayer.layers)
                if (layer.id != id)
                    Assert.Less(layer.value, value, layer.name);

            // A SortingGroup can override all its children. Check the serialized layer
            // on groups and renderers alike, including inactive St Peters scenery.
            string reserved = "m_SortingLayerID: " + id;
            foreach (var line in File.ReadLines("Assets/_Project/Scenes/StPeters.unity"))
                if (line.Contains(reserved)) Assert.Fail("World renderer on Reading in St Peters.");
        }

        /// <summary>The calm water mirrors every picture the camera takes: words in the world are read upside down in
        /// it, whatever draws the water. They lie over the screen.</summary>
        [Test]
        public void NoWordsAreDrawnInTheWorld()
        {
            foreach (string file in Directory.GetFiles("Assets/_Project/Code", "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/Editor/")) continue;
                string code = File.ReadAllText(file);
                StringAssert.DoesNotContain("RenderMode.WorldSpace", code, file);
                StringAssert.DoesNotContain("TextMesh", code, file);
            }
            foreach (string folder in new[] { "Assets/_Project/Prefabs", "Assets/_Project/Resources" })
                foreach (string file in Directory.GetFiles(folder, "*.prefab", SearchOption.AllDirectories))
                    foreach (string line in File.ReadLines(file))
                        if (line.StartsWith("TextMesh:") || line.Contains("m_RenderMode: 2")) Assert.Fail(file + ": " + line);
        }

        [TestCase(960, 540)]
        [TestCase(1920, 1080)]
        public void LongestPromptClearsTaskAndEntireWatchBand(int w, int h)
        {
            var helm = HelmFootprintArea.None;
            float scale = HudBandLayout.ScaleFactor(w, h);
            float bandBottom = h - HudBandLayout.ReservedTopPx(w, h, 0);
            for (int rows = 1; rows <= QuestPanelLayout.MaxLines; rows++)
            {
                var fit = QuestPanelLayout.Fit(rows, w, h);
                Assert.GreaterOrEqual(fit.Scale, 2);
                Check(QuestPanelLayout.NoteScreenRect(in fit, in helm, w, h));
                Check(QuestPanelLayout.ChipScreenRect(fit.Scale, in helm, w, h));
            }

            void Check(Rect note)
            {
                Rect prompt = InteractPopupLayout.PanelScreenRect(in helm, note, w, h);
                prompt.xMin = prompt.xMax - InteractPopupLayout.MaxBubbleWidth * scale;
                Assert.IsFalse(prompt.Overlaps(note));
                foreach (Rect rect in new[] { prompt, note })
                {
                    Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0));
                    Assert.That(rect.xMax, Is.LessThanOrEqualTo(w));
                    Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(0));
                    Assert.That(rect.yMax, Is.LessThanOrEqualTo(bandBottom));
                }
            }
        }

        [Test]
        public void PromptReservesItsOverhangEvenIfOnlyTheLongestLabelWouldTouch()
        {
            const int w = 960, h = 540;
            Rect panel = InteractPopupLayout.PanelScreenRect(w, h);
            Rect note = new Rect(panel.xMin - 70, panel.yMin, 40, panel.height);
            Rect moved = InteractPopupLayout.PanelScreenRect(HelmFootprintArea.None, note, w, h);
            moved.xMin = moved.xMax - InteractPopupLayout.MaxBubbleWidth * HudBandLayout.ScaleFactor(w, h);
            Assert.IsFalse(moved.Overlaps(note));
        }
    }
}
