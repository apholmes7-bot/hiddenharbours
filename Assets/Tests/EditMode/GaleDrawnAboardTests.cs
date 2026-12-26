using System.Collections.Generic;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    // A boat jerks at her line in a hard wind: what is drawn aboard her goes and turns with her picture, and what
    // is measured of her does not. The truth is what her renderer was told.
    public class GaleDrawnAboardTests
    {
        private sealed class Night : IGameClock
        {
            public double TotalSeconds => 1000.0;
            public GameTime Now => default;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 23f;
            public float DayFraction => 0.95f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class Blow : IEnvironmentService
        {
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(new Vector2(12f, -9f), Vector2.zero, 0f, SeaState.Gale, 1f);
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        private sealed class Told : IHullMeshRenderer
        {
            public float HeadingDirUnits { get; set; }
            public float RollDegrees { get; set; }
            public float PitchDegrees { get; set; }
            public float HeavePixels { get; set; }
            public float RidePixels { get; set; }
            public bool IsConfigured => true;
            public void SetSorting(int sortingLayerId, int sortingOrder) { }
            public void SetDeckOccupant(Vector3 rigLocalMeters, bool active) { }
            public float DeckOccluderId => 0f;
            public IDeckOccupantSlots DeckOccupants => NoDeckOccupantSlots.Instance;
        }

        private sealed class OneRenderer : IHullMeshPresentationService
        {
            public IHullMeshRenderer Renderer;
            public IHullMeshRenderer Install(GameObject host, HullMeshDef def, HullPaintSchemeDef scheme = null) => Renderer;
            public IHullPropRenderer AttachProp(GameObject host, HullPropMeshDef def, string slot) => null;
            public void DetachProps(GameObject host) { }
            public void DetachProp(GameObject host, string slot) { }
            public void Remove(GameObject host) { }
        }

        private sealed class Bollard : IMooringCleat
        {
            public string Id => "test.bollard";
            public CleatSide Side => CleatSide.Shore;
            public Vector2 WorldPosition { get; set; }
            public float ElevationMeters => 1f;
        }

        private const float Elevation = 40f;
        private readonly List<Object> _made = new List<Object>();
        private IHullMeshPresentationService _service;
        private Told _told;
        private GameObject _root;
        private Transform _picture;
        private MeshHullDriver _driver;
        private MooredTug _tug;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            GameServices.Clock = new Night();
            GameServices.Environment = new Blow();
            HullPresences.Clear();
            _service = HullMeshPresentation.Service;
        }

        [TearDown]
        public void TearDown()
        {
            HullMeshPresentation.Service = _service;
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            HullPresences.Clear();
            GameServices.Reset();
        }

        private T New<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        /// <summary>A mesh hull as the skinner leaves her, 5 m long, bow east, on a line.</summary>
        private void Skin(params System.Type[] parts)
        {
            var def = New<HullMeshDef>();
            def.ElevationDeg = Elevation;
            def.AzimuthCounterClockwise = true;
            def.PxPerMetre = 32;
            def.RestingDraftMeters = 0.3f;
            def.Mesh = new Mesh();
            _made.Add(def.Mesh);
            def.Ramps = new[] { new HullMeshDef.Ramp { Colors = new[] { new Color32(1, 2, 3, 255) } } };
            def.Bayer16 = new float[16];
            def.CellW = 456; def.CellH = 420;
            var visual = New<BoatVisualDef>();
            visual.Id = "visual.gale_aboard_test";
            visual.Variant = BoatHullVariant.Mesh;
            visual.HullMesh = def;

            _root = new GameObject("GaleAboard");
            _made.Add(_root);
            _root.transform.SetPositionAndRotation(new Vector3(3f, 2f, 0f), Quaternion.Euler(0f, 0f, -90f));
            _root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            _root.AddComponent<BoatMooring>();   // she lies here: nothing throws a boat that is not lying anywhere
            foreach (System.Type t in parts) _root.AddComponent(t);
            _told = new Told();
            HullMeshPresentation.Service = new OneRenderer { Renderer = _told };
            BoatHullSkinner.Rig rig = BoatHullSkinner.Apply(_root, visual, boat: null,
                new BoatHullSkinner.Options { SkipWaveMotion = true, SkipOars = true });
            Assert.IsTrue(rig.Skinned, "harness: she is skinned as a mesh");
            _picture = rig.Visual;
            _driver = _root.GetComponent<MeshHullDriver>();
            _tug = MooredTug.Ensure(_root, _picture);
        }

        /// <summary>Blow till she is well thrown and swung, then let her renderer be told.</summary>
        private void Throw()
        {
            for (int i = 0; i < 6000 && (_tug.Offset.magnitude < 0.1f || Mathf.Abs(_tug.YawDegrees) < 1f); i++) _tug.Tick(1f / 60f);
            Assert.Greater(Mathf.Abs(_tug.YawDegrees), 1f, "control: her head is thrown off");
            _driver.Drive();
        }

        /// <summary>Where a point of her deck is on screen: her picture's origin and the turn her renderer got.</summary>
        private Vector2 OnScreen(Vector3 rig) =>
            (Vector2)_picture.position + MountedRockPoseMath.Project(rig, _told.HeadingDirUnits * Mathf.PI / 4f, 0f, 0f, Elevation * Mathf.Deg2Rad);

        private static void Late(Component c) =>
            c.GetType().GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(c, null);

        [Test]
        public void TheCatchTray_GoesAndTurnsWithHerPicture()
        {
            var texture = new Texture2D(8, 8);
            _made.Add(texture);
            Sprite painted = Sprite.Create(texture, new Rect(0f, 0f, 8f, 8f), Vector2.zero, 32f);
            _made.Add(painted);
            var hull = New<BoatHullDef>();
            hull.DeckContainer = New<DeckContainerDef>();
            hull.DeckContainer.FillSprites = new[] { painted, painted };
            hull.DeckContainerOffset = new Vector2(0.3f, 1.4f);
            Skin(typeof(ShipHold));
            _root.GetComponent<ShipHold>().SetHull(hull);
            if (!_root.TryGetComponent(out DeckContainerPresenter tray)) tray = _root.AddComponent<DeckContainerPresenter>();
            typeof(DeckContainerPresenter).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(tray, null);
            tray.Refresh();
            Late(tray);
            Vector2 still = tray.ContainerWorldPosition, root = _root.transform.position;
            Assert.Greater(Vector2.Distance(still, root), 0.2f, "harness: it stands off her middle");
            Throw();
            Late(tray);
            Vector2 arm = Quaternion.Euler(0f, 0f, -_tug.YawDegrees) * (still - root);
            Assert.Less(Vector2.Distance(tray.ContainerWorldPosition, root + _tug.Offset + arm), 0.002f,
                        "the tray slides across her while she jerks at her line");
        }

        [Test]
        public void ABucketSetDown_StandsOnTheSamePlankOfThePicture()
        {
            Skin(typeof(DeckSetDownHost));
            var deckDef = Deck();
            var host = _root.GetComponent<DeckSetDownHost>();
            host.Configure(BoatHullPresenterHost.Resolve(_root), deckDef);
            var go = new GameObject("bucket");
            _made.Add(go);
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(20, go.AddComponent<SpriteRenderer>(), "container.bucket#gale-test");
            var spot = new Vector3(0.4f, 1.8f, 0.5f);
            host.Restore(bucket, spot, 0f, null);
            Throw();
            host.Draw();
            Assert.Less(Vector2.Distance(go.transform.position, OnScreen(spot)), 0.002f, "the bucket slides on her deck");
            Assert.IsTrue(host.TryGetLevelPoint(bucket, out Vector2 reach));
            Assert.Less(Vector2.Distance(reach, (Vector2)_root.transform.position + DeckAreaMath.DeckToWorld(new Vector2(spot.x, spot.y), spot.z, 90f, Elevation)),
                        1e-3f, "where he reaches for it must stay where she lies");
        }

        [Test]
        public void ANeighboursCrew_StandOnTheSamePlankOfThePicture()
        {
            Skin();
            Throw();
            var stand = new Vector3(-0.5f, -1.9f, 0.4f);
            Vector2 at = NpcPotDeck.DrawnDeckPoint(DrawnHull.RootOf(_root.transform), BoatHullPresenterHost.Resolve(_root), stand, 0f);
            Assert.Less(Vector2.Distance(at, OnScreen(stand)), 0.002f, "her crew slide on the deck");
        }

        [Test]
        public void TheLinesEnd_StaysOnHerCleat_AndPullsNoHarder()
        {
            Skin();
            BoatDeckDef deck = Deck();
            var bow = new Vector3(0f, 2.4f, 0.8f);
            deck.Id = "deck.gale_test";
            deck.Cleats = new[] { new DeckCleat { Id = "bow_1", Type = "cleat", PositionMeters = bow } };
            BoatCleats.Write(_root, null, deck);
            IMooringCleat cleat = _root.GetComponent<BoatCleats>().Published[0];
            var mooring = _root.GetComponent<BoatMooring>();
            var rope = new GameObject("line");
            _made.Add(rope);
            var line = rope.AddComponent<LineRenderer>();
            typeof(BoatMooring).GetField("_rope", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(mooring, line);
            Assert.IsTrue(mooring.MakeFast(cleat, new Bollard { WorldPosition = new Vector2(7f, 4f) }, 5f));
            Vector2 lies = cleat.WorldPosition;
            float load = Load(mooring);
            Throw();
            Late(mooring);
            Assert.Less(Vector2.Distance(line.GetPosition(line.positionCount - 1), OnScreen(bow)), 0.002f, "the line leaves her cleat");
            Assert.AreEqual(0f, Vector2.Distance(lies, cleat.WorldPosition), 1e-6f, "the picture moved the cleat her line is measured from");
            Assert.AreEqual(load, Load(mooring), 1e-6f, "a picture pulls on her line");
        }

        private static float Load(BoatMooring mooring) => (float)typeof(BoatMooring)
            .GetMethod("ComputeLoad01", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(mooring, null);

        private BoatDeckDef Deck()
        {
            var def = New<BoatDeckDef>();
            def.Areas = new[]
            {
                DeckArea.From("sole", DeckAreaKind.Deck, new[]
                {
                    new Vector3(-1f, -2.4f, 0.5f), new Vector3(1f, -2.4f, 0.5f), new Vector3(1f, 2.4f, 0.5f), new Vector3(-1f, 2.4f, 0.5f),
                }),
            };
            return def;
        }
    }
}