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
                InteractionGate.Reset();
                host.AddComponent<DevToast>();
                var label = host.GetComponentsInChildren<Text>(true).Single();
                float ordinaryY = label.rectTransform.anchoredPosition.y;
                InteractionGate.IsBlocked = true;
                EventBus.Publish(new DevNotice("Cargo"));
                EventBus.Publish(new DevNotice("First", true));
                EventBus.Publish(new DevNotice("Second", true));
                yield return null;
                Assert.IsFalse(label.enabled);
                InteractionGate.Reset();
                yield return null;
                Assert.IsTrue(label.enabled);
                Assert.AreEqual("Cargo", label.text);
                yield return new WaitForSecondsRealtime(3.2f);
                Assert.IsTrue(label.enabled);
                Assert.AreEqual("Second", label.text);
                Assert.Greater(label.rectTransform.anchoredPosition.y, ordinaryY);
                EventBus.Publish(new DevNotice("Last", true));
                Assert.AreEqual("Last", label.text);
                Assert.AreEqual(1f, label.color.a);
                yield return new WaitForSecondsRealtime(3.2f);
                yield return null;
                Assert.IsFalse(label.enabled);
            }
            finally
            {
                Time.timeScale = speed;
                InteractionGate.Reset();
                Object.DestroyImmediate(host);
            }
        }

        [UnityTest]
        public IEnumerator ChangingHullOrLeavingTheHelmClearsOnlyBoatNotices()
        {
            var host = new GameObject("Boat notice cancellation");
            try
            {
                InteractionGate.Reset();
                var toast = host.AddComponent<DevToast>();
                var label = host.GetComponentsInChildren<Text>(true).Single();
                float ordinaryY = label.rectTransform.anchoredPosition.y;
                EventBus.Publish(new DevNotice("First", true));
                toast.Show("Cargo");
                EventBus.Publish(new ActiveBoatChanged("boat.punt", 10f, 5f));
                Assert.IsTrue(label.enabled);
                Assert.AreEqual("Cargo", label.text);
                Assert.AreEqual(ordinaryY, label.rectTransform.anchoredPosition.y);
                EventBus.Publish(new DevNotice("Second", true));
                toast.Show("Catch");
                EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
                Assert.AreEqual("Cargo", label.text);
                yield return new WaitForSecondsRealtime(3.2f);
                Assert.IsTrue(label.enabled);
                Assert.AreEqual("Catch", label.text);
                toast.enabled = false;
                toast.enabled = true;
                Assert.IsFalse(label.enabled);
                EventBus.Publish(new DevNotice("Last", true));
                Assert.IsTrue(label.enabled);
                EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
                Assert.IsFalse(label.enabled);
            }
            finally
            {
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
