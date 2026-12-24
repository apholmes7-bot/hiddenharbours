using HiddenHarbours.Core;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.Tests.EditMode
{
    public class VehicleDashTests
    {
        VehicleDashHost _host;
        VehicleDashDef _dash;
        DashPieceDef _piece;
        Texture2D _sheet;
        static readonly Rect Safe = new Rect(20, 10, 200, 100);

        DashPart Part(DashDrive drive, int count, int lamp = 0)
        {
            return new DashPart
            {
                Drive = drive, LampFrame = lamp,
                Strip = new HelmPiecePart
                {
                    Sheet = _sheet, Cell = Vector2Int.one, Frames = count, Columns = 8,
                    LinesPerState = 6, StateRows = 2, At = new Vector2Int(2, 3),
                    FrameNames = new[] { "red", "green", "blue", "grey" }
                }
            };
        }

        [SetUp]
        public void Setup()
        {
            BoatUiWindows.Reset();
            HelmFootprint.Reset();
            _host = new GameObject().AddComponent<VehicleDashHost>();
            _dash = ScriptableObject.CreateInstance<VehicleDashDef>();
            _piece = ScriptableObject.CreateInstance<DashPieceDef>();
            _sheet = new Texture2D(8, 12);
            _piece.Body = _sheet;
            _piece.Size = new Vector2Int(2, 12);
            _piece.Parts = new[]
            {
                Part(DashDrive.Speed, 41), Part(DashDrive.Steer, 17), Part(DashDrive.Paint, 4),
                Part(DashDrive.Throttle, 3), Part(DashDrive.Brake, 3),
                Part(DashDrive.Headlamps, 3, 1), Part(DashDrive.Reverse, 3, 2)
            };
            _dash.FullScaleMetersPerSecond = 10;
            _dash.Size = new Vector2Int(60, 20);
            _dash.Stack = new[] { new DashLayer { Piece = _piece, At = Vector2Int.one } };
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(_host.gameObject);
            Object.DestroyImmediate(_sheet);
            Object.DestroyImmediate(_piece);
            Object.DestroyImmediate(_dash);
            HelmFootprint.Reset();
            BoatUiWindows.Reset();
        }

        RawImage[] Show(float speed = 0, float steer = 0, bool night = false, string paint = "unknown",
                        bool brake = false, bool headlights = false, float throttle = 0)
        {
            var reading = new DriveReading(speed, throttle, steer, brake, headlights, false, paint, _dash);
            _host.Draw(in reading, Safe, 2, night);
            return _host.GetComponentsInChildren<RawImage>();
        }

        static int Frame(RawImage image) =>
            Mathf.RoundToInt(image.uvRect.x * 8) + 8 * Mathf.RoundToInt((1 - image.uvRect.yMax) * 12);

        [TestCase(0, 1, 0, 0)]
        [TestCase(5, 0, 20, 8)]
        [TestCase(-5, -1, 20, 16)]
        [TestCase(10, -1, 40, 16)]
        [TestCase(12, 1, 40, 0)]
        public void OrderedCellsAndPlaces(float speed, float steer, int needle, int bars)
        {
            var images = Show(speed, steer);
            Assert.AreEqual(8, images.Length);
            Assert.AreEqual(new Vector2(1, -1), images[0].rectTransform.anchoredPosition);
            Assert.AreEqual(new Vector2(3, -4), images[1].rectTransform.anchoredPosition);
            Assert.AreEqual(needle, Frame(images[1]));
            Assert.AreEqual(bars, Frame(images[2]));
            Assert.AreEqual(0, Frame(images[3]));
            Assert.AreEqual(0, Frame(images[4]));
            Assert.IsFalse(images[5].enabled || images[6].enabled);
            Assert.AreEqual(speed < 0, images[7].enabled);
        }

        [Test]
        public void DayNightPaintAndLamps()
        {
            var images = Show(-5, night: true, paint: "grey", brake: true, headlights: true, throttle: -1);
            Assert.AreEqual(0.25f, images[0].uvRect.x);
            CollectionAssert.AreEqual(new[] { 68, 56, 51, 50, 48, 49, 50 },
                System.Array.ConvertAll(images[1..], Frame));
            Assert.IsTrue(images[5].enabled && images[6].enabled && images[7].enabled);
            int frame = 0;
            foreach (string paint in new[] { "red", "green", "blue", "grey" })
                Assert.AreEqual(frame++, Frame(Show(paint: paint)[3]));
            Assert.AreEqual(0, images[0].uvRect.x);
        }

        [Test]
        public void LeverFollowsBarsWithoutChangingThrottle()
        {
            _piece.Body = null;
            _piece.Parts = new[] { Part(DashDrive.Throttle, 3) };
            _dash.Stack[0].AtSteer = new[] { Vector2Int.zero, Vector2Int.one, Vector2Int.right };
            var thumb = Show(steer: 1, throttle: 0.5f)[0];
            Assert.AreEqual(1, Frame(thumb));
            Assert.AreEqual(new Vector2(2, -3), thumb.rectTransform.anchoredPosition);
            Show(steer: -1, throttle: 0.5f);
            Assert.AreEqual(new Vector2(3, -3), thumb.rectTransform.anchoredPosition);
        }

        [Test]
        public void SafeAreaHideAndOwnership()
        {
            _host.Draw(default, Safe, 2, false);
            Assert.IsNull(_host.GetComponentInChildren<RawImage>());
            Show();
            Assert.AreEqual(new Rect(60, 10, 120, 40), HelmFootprint.Current.Rect);
            BoatUiWindows.ToggleHideAll();
            Assert.IsEmpty(Show());
            Assert.IsTrue(HelmFootprint.Current.IsNone);
            BoatUiWindows.ToggleHideAll();
            Show();
            HelmFootprint.Publish(HelmFootprintArea.FullWidthBand(80));
            _host.Draw(default, Safe, 2, false);
            Assert.IsTrue(HelmFootprint.Current.SpansFullWidth);
        }

        [Test]
        public void ThousandFramesAllocateNothing()
        {
            var reading = new DriveReading(1, 1, -1, true, true, false, "grey", _dash);
            _host.Draw(in reading, Safe, 2, false);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) _host.Draw(in reading, Safe, 2, false);
            long used = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Zero(used);
        }
    }
}
