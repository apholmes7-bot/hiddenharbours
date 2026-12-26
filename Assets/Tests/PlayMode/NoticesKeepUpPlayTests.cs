using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The one-line notices keep up with his hands. Digging and bucketing a clam says three things in two seconds;
    /// shown for three seconds each, the line on screen fell further behind with every clam.
    /// </summary>
    public class NoticesKeepUpPlayTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_go);
            InteractionGate.Reset();
        }

        [UnityTest]
        public IEnumerator AMessageWithOthersWaiting_GivesWaySooner_AndNoneIsLost()
        {
            InteractionGate.Reset();
            _go = new GameObject("Notices");
            DevToast toast = _go.AddComponent<DevToast>();
            Text label = _go.GetComponentInChildren<Text>(true);
            toast.Show("one"); toast.Show("two"); toast.Show("three");
            Assert.AreEqual("one", label.text);
            float began = Time.unscaledTime;
            string seen = "one";
            while (label.text != "three" && Time.unscaledTime < began + 12f)
            {
                if (!seen.EndsWith(label.text)) seen += "," + label.text;
                yield return null;
            }
            Assert.AreEqual("one,two", seen, "each is shown, in order");
            Assert.Less(Time.unscaledTime - began, 3f, "two messages passed in less than one used to take");

            float last = Time.unscaledTime;
            while (label.enabled && Time.unscaledTime < last + 12f) yield return null;
            Assert.Greater(Time.unscaledTime - last, 2f, "the last one, with nothing behind it, stays its full time");
        }
    }
}