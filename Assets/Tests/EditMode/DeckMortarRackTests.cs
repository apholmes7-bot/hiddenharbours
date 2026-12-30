using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public sealed class DeckMortarRackTests
    {
        [TestCase("DeckMortarFour", 4)]
        [TestCase("DeckMortarSix", 6)]
        public void EverySocketMatchesItsExportedMouth(string name, int count)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Boats/{name}.prefab");
            var rack = root.GetComponent<DeckMortarRack>();
            Assert.That(rack.Fitting.IsUsable() && rack.Fitting.StandsOnDeck && rack.Fitting.FlatTones);
            Assert.That(rack.LaunchPoints.Length, Is.EqualTo(count));
            Assert.That(rack.LaunchPoints.Select(t => t.localPosition).Distinct().Count(), Is.EqualTo(count));
            using var host = RigScriptHostFactory.Create();
            RigMeshExtractor.ExtractFrom(host, rack.Fitting.SourceRigPath, name, new RigPropExtraction
            {
                FaceBuilderCall = "faces()", PivotCall = "origin()",
                PrerequisiteRigKeys = new[] { DeckGearMeshFleet.TurntableKey }
            });
            Assert.That(host.EvaluateNumber(name + ".sockets.length"), Is.EqualTo(count));
            for (int i = 0; i < count; i++)
            {
                Transform socket = rack.LaunchPoints[i];
                Assert.That(socket.parent, Is.EqualTo(root.transform));
                Assert.That(socket.name, Is.EqualTo($"Launch_{i + 1:00}"));
                for (int axis = 0; axis < 3; axis++)
                    Assert.That(socket.localPosition[axis],
                        Is.EqualTo(host.EvaluateNumber($"{name}.sockets[{i}][{axis}]")).Within(1e-5));
            }
        }
    }
}
