using System.Linq;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// No outline on vehicles (the standing art ruling: no outlines on any art). The 1 px keyline round a facet
    /// hull is drawn only by the resolve pass's flood, and that flood is gated by the owner's
    /// <see cref="GameConfig.HullKeylineFlood"/> (ADR 0031). Vehicles draw through the same pass as every facet
    /// hull, so the committed config is where "no outline" lives; this holds it there.
    /// </summary>
    public sealed class VehicleNoOutlineTests
    {
        [Test]
        public void TheShippedConfig_FloodsNoKeyline_SoNoVehicleIsOutlined()
        {
            Assert.That(GameConfig.DefaultHullKeylineFlood, Is.False, "the class default must stay outline-free");
            string[] guids = AssetDatabase.FindAssets("t:GameConfig", new[] { "Assets/_Project/Data/Config" });
            Assert.That(guids, Is.Not.Empty, "no committed GameConfig");
            foreach (var cfg in guids.Select(g => AssetDatabase.LoadAssetAtPath<GameConfig>(AssetDatabase.GUIDToAssetPath(g))))
                Assert.That(cfg.HullKeylineFlood, Is.False,
                    $"{AssetDatabase.GetAssetPath(cfg)}: the keyline flood is on, which outlines every vehicle (and hull)");
        }
    }
}
