using System;
using System.Collections;
using HiddenHarbours.Core;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Runs outside UnitySetUp/UnityTearDown, so a leak is charged to the case that left it.
    /// A whole-registry reset is intentional in synthetic worlds. Scene fixtures that borrow
    /// the run's services must return both slots, even if they started empty.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CheckPlayModeStateAttribute : NUnitAttribute, IOuterUnityTestAction
    {
        public bool BorrowServices { get; set; }

        private float _scale, _captureStep;
        private string _redirect, _savePath;
        private ISaveService _save;
        private ILicenseService _licenses;

        public IEnumerator BeforeTest(ITest test)
        {
            _scale = Time.timeScale;
            _captureStep = Time.captureDeltaTime;
            _redirect = SaveStore.ActivePath;
            _save = GameServices.Save;
            _savePath = (_save as SaveService)?.SavePath;
            _licenses = GameServices.Licenses;
            yield break;
        }

        public IEnumerator AfterTest(ITest test)
        {
            string origin = test.FullName + " leaked ";
            Assert.That(Time.timeScale, Is.EqualTo(_scale), origin + "Time.timeScale");
            Assert.That(Time.captureDeltaTime, Is.EqualTo(_captureStep), origin + "Time.captureDeltaTime");
            Assert.That(SaveStore.ActivePath, Is.EqualTo(_redirect), origin + "the save redirect");
            if (BorrowServices)
            {
                Assert.That(GameServices.Save, Is.SameAs(_save), origin + "GameServices.Save");
                Assert.That((_save as SaveService)?.SavePath, Is.EqualTo(_savePath), origin + "the open save file");
                Assert.That(GameServices.Licenses, Is.SameAs(_licenses), origin + "GameServices.Licenses");
            }
            yield break;
        }
    }
}
