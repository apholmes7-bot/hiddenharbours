using System.Collections;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HiddenHarbours.Tests.PlayMode
{
    public class PlaytestEdgePlayTests
    {
        [UnityTest]
        public IEnumerator OnlyTheCurrentNameSurvivesAndItExpiresWithoutScaledTime()
        {
            var host = new GameObject("Name lifetime");
            float speed = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                host.AddComponent<DevToast>();
                var labels = host.GetComponentsInChildren<Text>(true);
                bool Visible(string value) => labels.Any(t => t.enabled && t.text == value);
                EventBus.Publish(new DevNotice("Cargo"));
                EventBus.Publish(new DevNotice("First", true));
                EventBus.Publish(new DevNotice("Second", true));
                Assert.IsTrue(Visible("Cargo") && Visible("Second") && !Visible("First"));
                EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
                Assert.IsTrue(Visible("Cargo") && !Visible("Second"));
                EventBus.Publish(new DevNotice("Last", true));
                Assert.IsTrue(Visible("Last"));
                yield return new WaitForSecondsRealtime(3.2f);
                yield return null;
                Assert.IsFalse(Visible("Last"));
            }
            finally
            {
                Time.timeScale = speed;
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void PickerDeclinesBeforeReplacingTheBoatAndCyclesPastTheRefusal()
        {
            var host = new GameObject("At the head");
            string old = GameServices.CurrentRegionId;
            BoatHullDef Load(string id) => AssetDatabase.LoadAssetAtPath<BoatHullDef>(
                "Assets/_Project/Data/Boats/" + id + ".asset");
            try
            {
                GameServices.CurrentRegionId = "region.st_peters";
                host.transform.position = HiddenHarbours.App.Editor.StPetersBuilder.DoryMooredPos;
                var boat = host.AddComponent<BoatController>();
                var dory = Load("Dory");
                var punt = Load("Punt");
                boat.BerthRegionId = GameServices.CurrentRegionId;
                boat.SetHull(dory);
                var picker = host.AddComponent<DevBoatPicker>();
                picker.Configure(new[] { dory, Load("Tanker"), punt }, boat, null, host.AddComponent<SpriteRenderer>());
                Vector3 mark = host.transform.position;
                picker.Next();
                Assert.AreSame(dory, boat.Hull);
                Assert.AreSame(dory, picker.Current);
                Assert.AreEqual(mark, host.transform.position);
                picker.Next();
                Assert.AreSame(punt, boat.Hull);
                Assert.AreSame(punt, picker.Current);
                var slot = boat.Berths.At(GameServices.CurrentRegionId, mark);
                Assert.AreEqual(slot.Centre(punt), (Vector2)host.transform.position);
            }
            finally
            {
                Object.DestroyImmediate(host);
                GameServices.CurrentRegionId = old;
            }
        }
    }
}
