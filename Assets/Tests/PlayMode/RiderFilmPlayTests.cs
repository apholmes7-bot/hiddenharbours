using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The real rider on the real machines in the real St Peters: on the machine's own picture from the first
    /// frame to the last. With HH_RIDER_FILM set to a folder, every frame is also written there.</summary>
    public class RiderFilmPlayTests
    {
        private const int FramesPerSecond = 25;
        private const string Data = "Assets/_Project/Data/";
        private WharfNightStage _stage;
        private DirtLoopTrial _trial;
        private readonly List<string> _notes = new List<string>();
        private int _shot;
        private Posed _posed;
        private readonly HashSet<Object> _leftBehind = new HashSet<Object>();

        // The one this load brought: an earlier class may have left its own player in the run.
        private T Brought<T>() where T : Object
        {
            foreach (T one in Object.FindObjectsByType<T>()) if (!_leftBehind.Contains(one)) return one;
            foreach (T one in Object.FindObjectsByType<T>()) return one;
            return null;
        }

        /// <summary>The last word of a frame: everything has moved, nothing has been drawn.</summary>
        [DefaultExecutionOrder(32000)]
        private sealed class Posed : MonoBehaviour
        {
            public bool Ready = true;
            public WharfNightStage Take;
            public byte[] Rgba;

            private void LateUpdate()
            {
                if (Ready) return;
                if (Take != null) { SortingGroup.UpdateAllSortingGroups(); Rgba = Take.Capture(); }
                Ready = true;
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            if (_trial != null) Object.Destroy(_trial.gameObject);
            yield return null;
            InteractionGate.Reset();
            if (_stage != null) yield return _stage.TearDown();
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator BikeAndQuad_AreRiddenByTheRealRider()
        {
            yield return SetUpTheTrack();
            _shot = 0;
            yield return Ride("bike", StPetersMachines.EnduroName, "Enduro250", 62f, 9.5f);
            yield return Ride("quad", StPetersMachines.QuadName, "UtilityQuad", 114f, 9.8f);
            WriteNotes("notes.txt");
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheTrike_IsRiddenOverTheRow_AndLaidIntoAFullSlide()
        {
            yield return SetUpTheTrack();
            _shot = 1000;                       // its own numbers, beside the other two's
            yield return Ride("trike", StPetersMachines.TrikeName, "Trike200", 62f, 13f, slideFrom: 96f);
        }

        private IEnumerator SetUpTheTrack()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _stage = new WharfNightStage("StPeters", "RiderFilm");
            _notes.Clear();
            _leftBehind.Clear();
            foreach (var old in Object.FindObjectsByType<ControlSwitcher>()) _leftBehind.Add(old);
            foreach (var old in Object.FindObjectsByType<PlayerDrivePresenter>()) _leftBehind.Add(old);
            yield return _stage.Load();
            foreach (var intro in Object.FindObjectsByType<ArrivalOpening>()) intro.enabled = false;
            ShellFlow.ContinueGame();
            ShellFlow.Reset(); InteractionGate.Reset(); GameServices.OpeningCinematicRunning = false;
            yield return _stage.SetNight(13f);
            GameServices.Clock.IsHeld = GameServices.Clock.IsPaused = false;

            var loop = AssetDatabase.LoadAssetAtPath<DirtLoopDef>(Data + "Racing/StPetersHeath.asset");
            _trial = DirtLoopTrial.PutUp(loop);
        }

        private void WriteNotes(string file)
        {
            string folder = System.Environment.GetEnvironmentVariable("HH_RIDER_FILM");
            if (!string.IsNullOrEmpty(folder)) File.WriteAllLines(Path.Combine(folder, file), _notes);
        }

        private CarriableTool Tool(string asset, Vector2 at)
        {
            var def = AssetDatabase.LoadAssetAtPath<ToolDef>(Data + $"Tools/{asset}.asset");
            GameObject go = _stage.Track(new GameObject("FilmTool" + asset));
            go.transform.position = at;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, go.AddComponent<SpriteRenderer>(), def.Id + "#rider-film");
            return tool;
        }

        private IEnumerator Ride(string name, string placed, string def, float from, float seconds, float slideFrom = -1f)
        {
            string folder = System.Environment.GetEnvironmentVariable("HH_RIDER_FILM");
            var parked = GameObject.Find(placed).GetComponentInChildren<ParkedVehicle>();
            VehicleController machine = parked.Controller;
            machine.Jump = AssetDatabase.LoadAssetAtPath<VehicleJumpDef>(Data + $"Vehicles/Jumping/{def}Jump.asset");
            machine.Slide = AssetDatabase.LoadAssetAtPath<VehicleSlideDef>(Data + $"Vehicles/Sliding/{def}Slide.asset");
            Assert.That(machine.Jump, Is.Not.Null); Assert.That(machine.Slide, Is.Not.Null);
            var body = machine.GetComponent<Rigidbody2D>();
            DirtTrack track = _trial.Track;
            DirtTrack.Place start = track.At(from);
            Quaternion turn = Quaternion.LookRotation(Vector3.forward, start.Way);
            machine.transform.SetPositionAndRotation(new Vector3(start.Middle.x, start.Middle.y, machine.transform.position.z), turn);
            body.position = start.Middle; body.rotation = turn.eulerAngles.z;

            ControlSwitcher hands = Brought<ControlSwitcher>();
            PlayerDrivePresenter drive = Brought<PlayerDrivePresenter>();
            var figure = drive.GetComponent<DeckRiderMeshPresenter>();
            var player = drive.GetComponent<Rigidbody2D>();
            Vector2 beside = machine.transform.TransformPoint(new Vector3(-1f, 0f, 0f));
            drive.transform.position = new Vector3(beside.x, beside.y, drive.transform.position.z);
            if (player != null) player.position = beside;
            Time.timeScale = 1f;
            yield return _stage.FrameOn(start.Middle);
            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / FramesPerSecond;
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f.GetComponent<Camera>() == _stage.Camera) { f.Target = machine.transform; f.Smooth = 12f; }
            drive.transform.position = new Vector3(beside.x, beside.y, drive.transform.position.z);

            // A tool in one hand and a pail in the other: on the bike the rod, on the quad the shovel.
            var carry = drive.GetComponent<CarryHands>();
            Assert.That(carry.Slots.IsEmpty, Is.True, name + ": both hands must be empty before");
            CarriableTool tool = Tool(name == "bike" ? "Rod" : "Shovel", beside);
            CarriableBucket pail = _stage.Track(DevBucketBuilder.Place(null, beside, "container.bucket#rider-film-" + name)).GetComponent<CarriableBucket>();
            yield return null;
            // On the quad the other way about, so that the tool goes to the back from the other hand and comes down to it.
            bool pailFirst = name == "quad";
            Assert.That(carry.TryPickUp(pailFirst ? pail : (ICarriable)tool), Is.EqualTo(CarryRefusal.None));
            Assert.That(carry.TryPickUp(pailFirst ? tool : (ICarriable)pail), Is.EqualTo(CarryRefusal.None));
            CarryHandSide toolHand = carry.Slots.SideOf(tool);
            int toolWrong = 0, pailWrong = 0;
            string firstWrong = "";

            var rider = new RouteDriver(machine.transform, new RouteFollowMath.RouteFollowTuning(3f, 7f, 0.8f, 0.5f, 16f, 18f));
            var route = new List<Vector2>();
            for (float s = 2f; s < 170f; s += 1.5f) route.Add(track.At((from + s) % track.LengthMetres).Middle);
            var held = new HeldDriveInput();
            hands.ConfigureDriveInput(held);
            var keys = new HashSet<string>();
            if (_posed == null) _posed = _stage.Track(new GameObject("Posed")).AddComponent<Posed>();   // the last test's is gone
            _posed.Take = string.IsNullOrEmpty(folder) ? null : _stage;
            int steppedOff = 0, wrong = 0, frames = (int)(seconds * FramesPerSecond), stopAt = frames - (int)(2.6f * FramesPerSecond);
            float leanMost = 0f, slideMost = 0f;
            int slides = -1, laidOver = 0;
            for (int i = 0; i < frames; i++)
            {
                if (i == 10) Assert.IsTrue(hands.TryEnterDriving(parked.Door), name + ": no way on");
                bool on = i >= 10 && hands.Mode == ControlMode.Driving;
                if (i == 10) { rider.Follow(route.ToArray()); hands.ConfigureDriveInput(held); }
                if (on)
                {
                    DriveDemand ask = rider.Read();
                    bool settled = !drive.Ride.GettingOn;
                    if (i >= stopAt) held.Set(0f, ask.Steer, true);
                    else held.Set(settled ? ask.Throttle : 0f, settled ? ask.Steer : 0f, settled && ask.Brake);
                    // On wet ground, at full lock and full throttle: as far round as she goes.
                    if (slideFrom >= 0f && slides < 0 && settled && track.Near(body.position).Along >= slideFrom && track.Near(body.position).Along < slideFrom + 12f)
                    {
                        slides = i;
                        machine.GroundWetForced = 1f;
                    }
                    if (slides >= 0) held.Set(i < slides + 40 ? 1f : 0f, i < slides + 40 ? 1f : 0f, i >= slides + 40);
                    slideMost = Mathf.Max(slideMost, machine.Slide01);
                    if (i > stopAt && Mathf.Abs(machine.SpeedMetersPerSecond) < 0.05f && name == "quad") { hands.LeaveDriving(); stopAt = int.MaxValue; }
                }
                // Read and filmed once everything has been posed: batch mode has no end of frame to wait for.
                _posed.Ready = false;
                while (!_posed.Ready) yield return null;
                if (hands.Mode == ControlMode.Driving)
                {
                    IsoCharacterFigureRenderer drawn = machine.GetComponentInChildren<IsoCharacterFigureRenderer>();
                    bool right = drive.RidesAstride && figure.DrawsInsteadOfSprite && drawn != null && drawn.Visible && RiderPose.IsRide(drawn.DrawnStateKey);
                    if (!right) wrong++;
                    else keys.Add(drawn.DrawnStateKey);
                    int tools = 0;
                    bool stowed = false;
                    foreach (HeldRodMesh one in new[] { carry.ToolMesh, drive.GetComponent<RodFightPresenter>().MeshRod })
                        if (one != null && one.Drawing) { tools++; stowed = one.Stowed; }
                    if (i > 11 && (tools != 1 || !stowed || !ReferenceEquals(carry.Slung, tool)))
                    {
                        if (toolWrong++ == 0) firstWrong += $" tool at {i}: drawn {tools}, stowed {stowed}, slung {carry.Slung != null}";
                    }
                    if (i > 11 && (carry.PailMesh == null || !carry.PailMesh.Drawing || !ReferenceEquals(carry.Slots.FirstOf(HandLoad.Container), pail)))
                    {
                        if (pailWrong++ == 0) firstWrong += $" pail at {i}";
                    }
                    if (drawn != null && drawn.DrawnStateKey == "ride_trike_slide" && drawn.DrawnFrame == 0) laidOver++;
                    float lean = machine.GetComponentInChildren<IsoFacetHullRenderer>().RollDegrees;
                    leanMost = Mathf.Max(leanMost, Mathf.Abs(lean));
                    _notes.Add($"{_shot} {name} {drawn?.DrawnStateKey} {drawn?.DrawnFrame} v {machine.SpeedMetersPerSecond:0.0} steer {machine.ShownSteer:0.00} slide {machine.SlideDegrees:0.0} up {machine.HeightMetres:0.00} air {machine.InAir} lean {lean:0.0}");
                }
                else
                {
                    if (i > 10 && drive.TryRidePose(out _, out string offKey, out _) && offKey.EndsWith("_on")) steppedOff++;
                    _notes.Add($"{_shot} {name} on foot {drive.Ride.Key} {drive.Ride.Frame}");
                }
                if (string.IsNullOrEmpty(folder)) continue;
                byte[] rgba = _posed.Rgba;
                var tex = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                tex.LoadRawTextureData(rgba);
                File.WriteAllBytes(Path.Combine(folder, $"f{_shot:0000}.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                _shot++;
            }
            Time.captureDeltaTime = 0f;
            if (hands.Mode == ControlMode.Driving) hands.LeaveDriving();
            yield return null;
            Assert.That(carry.TryPlace(pail), Is.EqualTo(CarryRefusal.None), name + ": the pail is set down again");
            carry.TakeBackSlung();
            Assert.That(carry.Slung, Is.Null, name + ": nothing is left on the back");
            Assert.That(carry.Slots.SideOf(tool), Is.Not.EqualTo(CarryHandSide.None), name + ": the tool is in a hand again (it was in the " + toolHand + ")");
            Assert.That(carry.TryPlace(tool), Is.EqualTo(CarryRefusal.None), name + ": and the tool, from the back by way of the hand");
            tool.gameObject.SetActive(false); pail.gameObject.SetActive(false);
            Debug.Log($"[RiderFilm] {name}: {string.Join(" ", keys)}; wrong {wrong}; lean {leanMost:0.0}");
            Assert.That((toolWrong, pailWrong), Is.EqualTo((0, 0)), name + ": the tool once and on the back, the pail on the handlebar;" + firstWrong);
            Assert.That(wrong, Is.Zero, name + ": frames where the rider was not on the machine's picture");
            Assert.That(keys, Has.Count.GreaterThanOrEqualTo(4), string.Join(" ", keys));
            if (slideFrom >= 0f)
            {
                WriteNotes("notes-trike.txt");
                Assert.That(slides, Is.GreaterThan(0), $"she never came to the slide's place: {track.Near(body.position).Along:0.0} m round the track at the end");
                machine.GroundWetForced = null;
                Assert.That(slideMost, Is.GreaterThan(0.95f), "a full slide");
                Assert.That(laidOver, Is.GreaterThan(5), "and the rider all the way into it, to the left");
            }
            if (name == "quad") Assert.That(steppedOff, Is.GreaterThan(8), "stepping down is drawn");
            if (name == "bike") Assert.That(leanMost, Is.InRange(5f, 21.01f));
        }
    }
}
