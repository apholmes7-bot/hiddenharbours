using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>Laps at several paces, and pictures of the heath loop as the player sees it, in the real St Peters. Run by name;
    /// the folder they write to is HH_DIRT_OUT.</summary>
    [Explicit("Measures and photographs; the game's own checks are in DirtLoopPlayTests")]
    public class DirtLoopMeasurePlayTests
    {
        private const float Haste = 5f, LongestSeconds = 200f;
        private static readonly string[] Names = { StPetersMachines.QuadName, StPetersMachines.TrikeName, StPetersMachines.EnduroName };
        private WharfNightStage _stage;
        private DirtLoopTrial _trial;
        private ControlSwitcher _hands;
        private readonly HeldDriveInput _held = new HeldDriveInput();

        private static string Folder => System.Environment.GetEnvironmentVariable("HH_DIRT_OUT");

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return null;
            InteractionGate.Reset(); InteractChooser.Reset();
            if (_stage != null) yield return _stage.TearDown();
        }

        /// <summary>The player's own screen, 1920 by 1080.</summary>
        private IEnumerator WideOn(Vector2 at)
        {
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
            {
                f.ScreenPixelsOverride = new Vector2Int(1920, 1080);
                f.GetComponent<Camera>().aspect = 1920f / 1080f;
            }
            yield return _stage.FrameOn(at, 1080);
            Assert.That(_stage.Width, Is.EqualTo(1920));
            Time.timeScale = 1f;
        }

        private void DrawListThroughTheCamera()
        {
            foreach (Canvas one in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (one.isRootCanvas && one.renderMode == RenderMode.ScreenSpaceOverlay && one.GetComponentInParent<InteractChooserView>() != null)
                { one.renderMode = RenderMode.ScreenSpaceCamera; one.worldCamera = _stage.Camera; one.planeDistance = _stage.Camera.nearClipPlane + 1f; }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator WideDayPictures()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return SetUp(13f);
            DirtLoopDef loop = _trial.Loop;
            yield return WideOn(loop.StartPlace);
            ParkedVehicle quad = Parked(Names[0]);
            yield return Ride(quad);
            Follow(quad.Controller.transform);
            Object.FindAnyObjectByType<LoopRunCard>().DrawThrough(_stage.Camera);
            _held.Set(0f, 0f, false);
            Put(quad.Controller, loop.StartPlace, loop.StartForward);
            yield return new WaitForSeconds(0.5f);
            Assert.That(_trial.Ask(), Is.True);
            yield return new WaitForSeconds(0.1f);
            DrawListThroughTheCamera();
            yield return new WaitForSeconds(0.3f); yield return Shoot("wide-list");
            InteractChooser.Cancel();
            yield return null;
            Assert.That(_trial.TryStart(), Is.True);
            while (_trial.Stage != LoopRunStage.Riding) yield return null;
            var rider = new RouteDriver(quad.Controller.transform, new RouteFollowMath.RouteFollowTuning(3f, 7f, 1f, 0.6f, 16f, 18f));
            rider.Follow(loop.RidingLine);
            int jumps = 0, after = -1;
            bool was = false;
            for (float t = 0f; t < 120f && _trial.Stage == LoopRunStage.Riding && jumps < 3; t += Time.deltaTime)
            {
                _held.Set(rider.Read());
                float height = quad.Controller.HeightMetres;
                if (!was && height > 0.8f) { was = true; yield return Shoot("wide-jump-" + jumps); }
                else if (was && height <= 0f) { was = false; after = 0; }
                if (after >= 0 && (after == 1 || after == 5 || after == 12)) yield return Shoot($"wide-landing-{jumps}-{after}");
                if (after >= 0 && after++ == 12) { after = -1; jumps++; }
                yield return null;
            }
            Assert.That(jumps, Is.GreaterThan(0));
        }

        [UnityTest, Timeout(2400000)]
        public IEnumerator Lanterns()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return SetUp(1f);
            DirtLoopDef loop = _trial.Loop;
            TrackLanternLook kept = loop.Lanterns;
            try
            {
                yield return WideOn(loop.StartPlace);
                ParkedVehicle quad = Parked(Names[0]);
                yield return Ride(quad);
                Follow(quad.Controller.transform);
                Object.FindAnyObjectByType<LoopRunCard>().DrawThrough(_stage.Camera);
                _held.Set(0f, 0f, false);
                Put(quad.Controller, loop.StartPlace, loop.StartForward);
                for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
                Assert.That(_trial.TryStart(), Is.True);
                while (_trial.Stage != LoopRunStage.Riding) yield return null;
                GameServices.Clock.SeekTo((1.0 + 1.0 / 24.0) * GameServices.Config.SecondsPerDay);
                var pools = Resources.FindObjectsOfTypeAll<LampPoolSystem>().FirstOrDefault();
                var told = new List<string> { "place,lanterns,lit in view,pools drawn,frame ms,draw and read back ms" };
                // The start, ten metres before the long jump, and ten before the sharpest bend.
                float sharp = 0f;
                for (float s = 0f; s < _trial.Track.LengthMetres; s += 1f)
                    if (Mathf.Abs(_trial.Track.At(s).Bend) > Mathf.Abs(_trial.Track.At(sharp).Bend)) sharp = s;
                float ramp = loop.Mounds.OrderByDescending(m => m.HeightMetres).First().AtMetres;
                foreach ((string name, float at) in new[] { ("start", 0f), ("ramp", ramp - 5f), ("bend", sharp - 4f) })
                    foreach (bool on in new[] { false, true })
                    {
                        TrackLanternLook look = kept; look.Out = on; loop.Lanterns = look;
                        DirtTrack.Place place = _trial.Track.At(Mathf.Repeat(at, _trial.Track.LengthMetres));
                        Put(quad.Controller, place.Middle, place.Way);
                        yield return new WaitForSeconds(0.5f); yield return Shoot($"lantern-{name}-{(on ? "with" : "now")}");
                        Camera cam = _stage.Camera;
                        int seen = 0;
                        foreach (LitSign one in Object.FindObjectsByType<LitSign>(FindObjectsSortMode.None))
                        {
                            Vector2 off = one.transform.position - cam.transform.position;
                            if (one.IsLit && one.name.StartsWith("TrackLantern") && Mathf.Abs(off.x) < cam.orthographicSize * cam.aspect && Mathf.Abs(off.y) < cam.orthographicSize) seen++;
                        }
                        const int Frames = 90;
                        float from = Time.realtimeSinceStartup;
                        for (int i = 0; i < Frames; i++) yield return null;
                        float frame = (Time.realtimeSinceStartup - from) / Frames * 1000f;
                        var drawing = System.Diagnostics.Stopwatch.StartNew();
                        for (int i = 0; i < 10; i++) { SortingGroup.UpdateAllSortingGroups(); _stage.Capture(); }
                        told.Add($"{name},{on},{seen},{(pools != null ? pools.ActivePoolCount : -1)},{frame:0.00},{drawing.ElapsedMilliseconds / 10f:0.0}");
                        File.WriteAllLines(Path.Combine(Folder, "lanterns.csv"), told);
                    }
                // What they cost at the ramp: turn about, so that whatever else the machine does falls on both alike.
                DirtTrack.Place by = _trial.Track.At(ramp - 5f);
                Put(quad.Controller, by.Middle, by.Way);
                var cost = new List<string> { "round,lanterns,frame ms,draw and read back ms" };
                for (int round = 0; round < 24; round++)
                {
                    bool on = round % 4 == 1 || round % 4 == 2;
                    TrackLanternLook look = kept; look.Out = on; loop.Lanterns = look;
                    for (int i = 0; i < 10; i++) yield return null;
                    float from = Time.realtimeSinceStartup;
                    for (int i = 0; i < 120; i++) yield return null;
                    float frame = (Time.realtimeSinceStartup - from) / 120f * 1000f;
                    var drawing = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 20; i++) { SortingGroup.UpdateAllSortingGroups(); _stage.Capture(); }
                    cost.Add($"{round},{on},{frame:0.00},{drawing.ElapsedMilliseconds / 20f:0.00}");
                }
                File.WriteAllLines(Path.Combine(Folder, "lantern-cost.csv"), cost);
            }
            finally { loop.Lanterns = kept; }
        }

        private IEnumerator SetUp(float hour)
        {
            if (string.IsNullOrEmpty(Folder)) Assert.Ignore("No HH_DIRT_OUT: nowhere to write");
            _stage = new WharfNightStage("StPeters", "DirtLoopMeasure");
            yield return _stage.Load();
            foreach (var intro in Object.FindObjectsByType<ArrivalOpening>()) intro.enabled = false;
            ShellFlow.ContinueGame();
            ShellFlow.Reset(); InteractionGate.Reset(); GameServices.OpeningCinematicRunning = false;
            yield return _stage.SetNight(hour);
            GameServices.Clock.IsHeld = GameServices.Clock.IsPaused = false;
            _trial = Object.FindAnyObjectByType<DirtLoopGround>().Trial;
            _hands = Object.FindAnyObjectByType<ControlSwitcher>();
            _hands.ConfigureDriveInput(_held);
        }

        private static ParkedVehicle Parked(string placed) => GameObject.Find(placed).GetComponentInChildren<ParkedVehicle>();

        private IEnumerator Ride(ParkedVehicle parked)
        {
            _held.Set(0f, 0f, true);
            if (_hands.Mode == ControlMode.Driving) { yield return new WaitForSeconds(0.3f); _hands.LeaveDriving(); yield return null; }
            for (int i = 0; i < 600 && _hands.Mode != ControlMode.Driving; i++) { _hands.TryEnterDriving(parked.Door); yield return null; }
            Assert.That(_hands.Mode, Is.EqualTo(ControlMode.Driving));
        }

        private static void Put(VehicleController machine, Vector2 at, Vector2 way)
        {
            var body = machine.GetComponent<Rigidbody2D>();
            Quaternion turn = Quaternion.LookRotation(Vector3.forward, way);
            machine.transform.SetPositionAndRotation(new Vector3(at.x, at.y, machine.transform.position.z), turn);
            body.position = at; body.rotation = turn.eulerAngles.z;
            body.linearVelocity = Vector2.zero; body.angularVelocity = 0f;
        }

        [UnityTest, Timeout(2400000)]
        public IEnumerator Laps()
        {
            yield return SetUp(13f);
            DirtLoopDef loop = _trial.Loop;
            var told = new List<string> { "machine,pace,wet,late s,seconds,missed" };
            // Cruise, in the bends, seconds the hands are late.
            var paces = new[] { ("careful", .45f, .3f, .25f), ("easy", .6f, .4f, .25f), ("fair", .75f, .45f, .2f), ("good", .9f, .5f, .15f), ("quick", 1f, .6f, .1f), ("flat out", 1f, .85f, 0f) };
            foreach (string placed in Names)
            {
                ParkedVehicle parked = Parked(placed);
                yield return Ride(parked);
                foreach (float wet in new[] { 0f, 1f })
                    foreach (var (name, cruise, bends, late) in paces)
                    {
                        if (wet > 0f && name != "good") continue;
                        parked.Controller.GroundWetForced = wet;
                        _held.Set(0f, 0f, false);
                        Put(parked.Controller, loop.StartPlace, loop.StartForward);
                        for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
                        Assert.That(_trial.Stage == LoopRunStage.Waiting ? _trial.TryStart() : _trial.Again(), Is.True, placed + " " + name);
                        Time.timeScale = Haste;
                        var rider = new RouteDriver(parked.Controller.transform, new RouteFollowMath.RouteFollowTuning(3f, 7f, cruise, bends, 16f, 18f));
                        rider.Follow(loop.RidingLine);
                        var asked = new Queue<DriveDemand>();
                        for (float t = 0f; t < LongestSeconds && _trial.Stage != LoopRunStage.Finished; t += Time.fixedDeltaTime)
                        {
                            asked.Enqueue(rider.Read());
                            if (asked.Count * Time.fixedDeltaTime > late) _held.Set(asked.Dequeue());
                            yield return new WaitForFixedUpdate();
                        }
                        Time.timeScale = 1f;
                        bool home = _trial.Stage == LoopRunStage.Finished;
                        told.Add($"{placed},{name},{wet},{late},{(home ? _trial.Run.TotalSeconds.ToString("0.00") : "not home")},{_trial.Run.Missed}");
                        File.WriteAllLines(Path.Combine(Folder, "laps.csv"), told);
                        if (!home) { yield return Ride(parked); }
                    }
                parked.Controller.GroundWetForced = null;
            }
        }

        private IEnumerator Shoot(string name)
        {
            // Everything moves on a little, then is drawn.
            for (int i = 0; i < 3; i++) yield return null;
            SortingGroup.UpdateAllSortingGroups();
            byte[] rgba = _stage.Capture();
            var tex = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        private void Follow(Transform what)
        {
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f.GetComponent<Camera>() == _stage.Camera) { f.Target = what; f.Smooth = 1000f; }
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator DayPictures()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return SetUp(13f);
            DirtLoopDef loop = _trial.Loop;
            yield return _stage.FrameOn(loop.StartPlace + Vector2.up * 2f);
            Time.timeScale = 1f;
            yield return Shoot("day-stack-and-sign");
            LoopRunCard card = Object.FindAnyObjectByType<LoopRunCard>();
            ParkedVehicle quad = Parked(Names[0]);
            yield return Ride(quad);
            Follow(quad.Controller.transform);
            card.DrawThrough(_stage.Camera);
            Put(quad.Controller, loop.StartPlace + Vector2.left * 20f, loop.StartForward);
            yield return new WaitForSeconds(0.3f); yield return Shoot("day-riding-up");
            Put(quad.Controller, loop.StartPlace, -loop.StartForward);
            yield return new WaitForSeconds(0.3f); yield return Shoot("day-wrong-way");
            Put(quad.Controller, loop.StartPlace, loop.StartForward);
            yield return new WaitForSeconds(0.3f); yield return Shoot("day-at-start");
            Assert.That(_trial.Ask(), Is.True);
            yield return new WaitForSeconds(0.1f);      // the list makes its canvas when it is first asked
            DrawListThroughTheCamera();
            yield return new WaitForSeconds(0.3f); yield return Shoot("day-list");
            InteractChooser.Cancel();
            yield return null;
            Assert.That(_trial.TryStart(), Is.True);
            yield return new WaitForSeconds(loop.DarkSeconds.x + loop.DarkSeconds.y * 0.5f); yield return Shoot("day-dark");
            yield return new WaitForSeconds(loop.DarkSeconds.y * 0.5f + loop.DarkSeconds.z + 0.3f); yield return Shoot("day-countdown");

            RideMascotDef hen = Resources.LoadAll<RideMascotDef>(RideMascotDef.ResourcesFolder).Single();
            for (int m = 0; m < Names.Length; m++)
            {
                ParkedVehicle parked = Parked(Names[m]);
                yield return Ride(parked);
                Follow(parked.Controller.transform);
                if (m > 0) Put(Parked(Names[m - 1]).Controller, loop.StartPlace + Vector2.left * (14f + 4f * m), loop.StartForward);
                Put(parked.Controller, loop.StartPlace + Vector2.right * 3f, Vector2.up);
                yield return new WaitForSeconds(1f);
                RideMascot sits = RideMascot.Fit(hen, loop.Boards[m].VehicleId, parked.Controller.transform);
                Assert.That(sits, Is.Not.Null, Names[m]);
                for (int h = 0; h < 8; h++)
                {
                    Vector2 way = Quaternion.Euler(0f, 0f, -45f * h) * Vector3.up;
                    Put(parked.Controller, loop.StartPlace + Vector2.right * 3f, way);
                    yield return new WaitForSeconds(0.15f); yield return Shoot($"hen-{m}-{h}");
                }
            }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator NightPictures()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return SetUp(1f);
            DirtLoopDef loop = _trial.Loop;
            yield return _stage.FrameOn(loop.StartPlace);
            Time.timeScale = 1f;
            ParkedVehicle quad = Parked(Names[0]);
            yield return Ride(quad);
            Follow(quad.Controller.transform);
            LoopRunCard card = Object.FindAnyObjectByType<LoopRunCard>();
            card.DrawThrough(_stage.Camera);
            _held.Set(0f, 0f, false);
            Put(quad.Controller, loop.StartPlace, loop.StartForward);
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            yield return Shoot("night-at-start");
            Assert.That(_trial.TryStart(), Is.True);
            while (_trial.Stage != LoopRunStage.Riding) yield return null;
            GameServices.Clock.SeekTo((1.0 + 1.0 / 24.0) * GameServices.Config.SecondsPerDay);

            // A second and a half out at a good pace, where a rider has to know what is coming.
            const float Ahead = 12f;
            var places = new List<(string, float)>();
            foreach (var one in loop.Mounds) if (one.HeightMetres > 0.5f) places.Add(("ramp-" + places.Count, one.AtMetres));
            places.Add(("row", loop.Mounds[0].AtMetres));
            int bends = 0;
            bool inBend = false;
            for (float s = 0f; s < _trial.Track.LengthMetres; s += 1f)
            {
                bool now = Mathf.Abs(_trial.Track.At(s).Bend) * loop.Walls.BalesBelowRadiusMetres > 1f;
                if (now && !inBend) places.Add(("bend-" + bends++, s));
                inBend = now;
            }
            foreach ((string name, float at) in places)
            {
                float from = Mathf.Repeat(at - Ahead, _trial.Track.LengthMetres);
                DirtTrack.Place place = _trial.Track.At(from);
                Put(quad.Controller, place.Middle, place.Way);
                yield return new WaitForSeconds(0.25f); yield return Shoot($"night-{name}-{at:000}m");
            }
        }
    }
}
