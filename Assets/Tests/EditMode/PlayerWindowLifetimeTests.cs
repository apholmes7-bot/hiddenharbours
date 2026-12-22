using System;
using HiddenHarbours.App;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    public class PlayerWindowLifetimeTests
    {
        [TestCase(0x003D, -25, true)]  // WM_GETOBJECT, UiaRootObjectId
        [TestCase(0x003D, -4, false)]  // OBJID_CLIENT
        [TestCase(0x003D, 0, false)]   // OBJID_WINDOW
        [TestCase(0x0010, -25, false)] // WM_CLOSE
        public void OnlyTheAutomationRootUsesTheWindowsProxy(int message, int objectId, bool expected)
        {
            Assert.AreEqual(expected, PlayerWindowLifetime.UseDefaultProvider((uint)message, new IntPtr(objectId)));
        }

        [Test]
        public void ZeroExtendedRootIdAlsoUsesTheProxy()
        {
            if (IntPtr.Size == 8)
                Assert.IsTrue(PlayerWindowLifetime.UseDefaultProvider(0x003D, new IntPtr(0xffffffe7L)));
        }
    }
}
