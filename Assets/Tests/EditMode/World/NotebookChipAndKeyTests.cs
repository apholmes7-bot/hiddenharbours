using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using HiddenHarbours.World;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>
    /// Two pins from the owner's 2026-08-20 eyeball pass on the rendered proofs.
    ///
    /// <para><b>A five-letter label stays on its stub.</b> The proofs showed TASKS running over the end of
    /// its own chip. The stubs now stand out past the cover, one tab column wide with the letters two
    /// pixels in, and the test stands on the BUILT hierarchy, so any width or place that lets a label run
    /// off its stub goes red.</para>
    ///
    /// <para><b>N is the book's key.</b> The owner's ruling; the tide table moved to Tab for it. The
    /// pin here holds the constant; the tide table's side is pinned beside its own class (UI tests),
    /// because these assemblies deliberately cannot see each other.</para>
    /// </summary>
    public class NotebookChipAndKeyTests
    {
        [Test]
        public void TheBooksKeyIsN_TheOwnersRuling()
        {
            Assert.AreEqual(Key.N, NotebookPresenter.OpenKey,
                "NotebookPresenter.OpenKey is the owner's 2026-08-20 ruling (notebook = N; tide " +
                "table = Tab). Changing it is his call, not a refactor.");
        }

        [Test]
        public void ChipLaneHoldsTheKitsFullLabelBudget()
        {
            Assert.GreaterOrEqual(
                NotebookKit.TabChipWidth - 2 * NotebookKit.TabPad,
                NotebookKit.ChipChars * NotebookKit.CellWidth,
                "A ChipChars-long label must fit the chip's text lane — the kit publishes both " +
                "numbers, and validation holds authored labels to ChipChars on the promise they fit.");
        }

        [Test]
        public void EveryLabelStaysOnItsStub()
        {
            var host = new GameObject("[NotebookChipTest]");
            NotebookPresenter p = host.AddComponent<NotebookPresenter>();
            try
            {
                p.WireContent(() => new List<QuestDef>(),
                              () => new List<KnowledgePageDef>(),
                              () => new List<NotebookNote>(),
                              new InMemoryFlagStore());
                p.Open();

                RectTransform[] chips = host.GetComponentsInChildren<RectTransform>(true)
                                            .Where(r => r.name == "Tab").ToArray();
                Assert.IsNotEmpty(chips, "an open book draws its fore-edge stubs");

                foreach (RectTransform chip in chips)
                {
                    var label = chip.GetComponentInChildren<UnityEngine.UI.Text>();
                    int end = (int)label.rectTransform.anchoredPosition.x +
                              NotebookKit.ChipChars * NotebookKit.CellWidth - NotebookKit.Slack;
                    Assert.LessOrEqual(end, NotebookKit.TabCol, "five letters fit on the stub");
                    Assert.GreaterOrEqual((int)chip.sizeDelta.x, NotebookKit.TabCol, "a stub is a tab column wide");
                    Assert.GreaterOrEqual(chip.anchoredPosition.x, NotebookKit.SpreadWidthFor(p.Fit.Cols) - NotebookKit.TabCol,
                                          "and stands clear of the cover");
                }
            }
            finally
            {
                p.Close();
                Object.DestroyImmediate(host);
            }
        }
    }
}
