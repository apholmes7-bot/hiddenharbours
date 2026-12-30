using System;
using System.IO;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Every New Game an EditMode test begins is on the authored seed, as in a PlayMode run
    /// (<c>TestRunSave</c>), so no test sees another world on another run. A launch that set
    /// <see cref="WorldSeeds.FixedSeedVariable"/> keeps its own. The draw itself is <see cref="WorldSeedTests"/>',
    /// which lifts this. A static holds it, not the variable: a cancelled run leaves nothing behind that a Play
    /// in the same editor would read.
    /// </summary>
    [SetUpFixture]
    public sealed class TestRunSeed
    {
        IDisposable _fixed;

        [OneTimeSetUp]
        public void Fix()
        {
            if (WorldSeeds.FixedSeed == 0) _fixed = WorldSeeds.Fix(WorldSeeds.Authored);
        }

        [OneTimeTearDown]
        public void Free() => _fixed?.Dispose();
    }

    public class TestRunSeedTests
    {
        [Test]
        public void ANewGameInATest_IsTheSameGameOnEveryRun()
        {
            string file = Path.Combine(Path.GetTempPath(), "hh_run_seed_" + Guid.NewGuid().ToString("N") + ".json");
            var host = new GameObject("run seed test");
            try
            {
                var save = host.AddComponent<SaveService>();
                save.Open(file);
                for (int i = 0; i < 3; i++)
                {
                    save.BeginNewGame();
                    Assert.AreNotEqual(0, WorldSeeds.FixedSeed);
                    Assert.AreEqual(WorldSeeds.FixedSeed, save.Current.WorldSeed);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                foreach (string made in Directory.GetFiles(Path.GetTempPath(), Path.GetFileNameWithoutExtension(file) + "*")) File.Delete(made);
            }
        }
    }
}