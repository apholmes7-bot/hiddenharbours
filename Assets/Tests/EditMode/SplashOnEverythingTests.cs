using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    // A sea breaks on what stands or floats in it: where the water meets it, on the side it comes from, and over an
    // edge only when it is thrown higher than the edge stands.
    public partial class SplashOnEverythingTests
    {
        private sealed class HeldClock : IGameClock
        {
            public double TotalSeconds { get; set; } = 1000.0;
            public GameTime Now => default;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 12f;
            public float DayFraction => 0.5f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class Sea : IEnvironmentService
        {
            public Vector2 Wind = new Vector2(0f, 16f);
            public float Level;
            public int Seed = 1;
            public int WorldSeed => Seed;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(Wind, Vector2.zero, Level, SeaState.Gale, 1f);
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        private sealed class Bed : ITidalTerrain
        {
            public System.Func<Vector2, float> At = _ => -8f;
            public float ElevationAt(Vector2 p) => At(p);
        }

        /// <summary>A deck drawn where it lies, its front to the south: the sea in a south wind breaks on its long side.</summary>
        private sealed class Deck : IStandableSurface, IStruckDeck
        {
            public Rect Floor = new Rect(-20f, 0f, 40f, 4f);
            public float High = 5.35f;
            public bool Piles;
            public float DrawnUp;   // its edge drawn so much higher than its height says
            public string Id => "test.pier";
            public Rect Extent => Floor;
            public bool OnPiles => Piles;
            public float DrawnEdgeY(Vector2 edge) => edge.y + DrawnUp;
            public float DrawnWaterY(Vector2 edge, float level) => edge.y + (level - High) * IsoGround.HeightScale;
            public bool TryGetDeckElevation(Vector2 p, out float deck) { deck = High; return Floor.Contains(p); }
        }

        private sealed class Buoy : IStruckFloat
        {
            public Vector2 At;
            public bool Shows = true;
            public bool TryGetWaterline(out Vector2 at, out float radius, out float sortY) { at = At; radius = 0.4f; sortY = At.y; return Shows; }
        }

        private readonly List<Object> _made = new List<Object>();
        private HeldClock _clock;
        private Sea _sea;
        private Bed _bed;
        private IStandableSurface[] _others;
        private Camera[] _eyes;

        private List<GameObject> _left;

        [OneTimeSetUp]
        public void ClearTheScenes() => _left = SeaForSplashes.ClearTheScenes();

        [OneTimeTearDown]
        public void PutTheScenesBack() => SeaForSplashes.PutBack(_left);

        [SetUp]
        public void Wire()
        {
            GameServices.Reset();
            GameServices.Config = SeaForSplashes.Shipped;
            GameServices.Clock = _clock = new HeldClock();
            GameServices.Environment = _sea = new Sea();
            GameServices.TidalTerrain = _bed = new Bed();
            ShownRoofedRooms.Clear();
            _eyes = Camera.allCameras;   // the open scene's own, or it is looked through instead
            foreach (Camera eye in _eyes) eye.enabled = false;
            _others = StandableSurfaces.Active.ToArray();
            StandableSurfaces.Clear();
            StruckFloats.Clear();
            NoHulls();
        }

        /// <summary>One short look can catch a lucky wave: over many, the rougher sea is thrown higher at one and the same spot.</summary>
        [Test]
        public void OverManyWaves_TheRougherSea_IsThrownHigher()
        {
            const float Step = 1f / 20f, Look = 27f;
            const int Looks = 45;
            var winds = new[] { 5f, 9f, 12.5f, 14f, 16f };
            var mean = new float[winds.Length];
            var best = new float[winds.Length][];
            for (int k = 0; k < winds.Length; k++)
            {
                best[k] = new float[Looks];
                var all = new List<float>();
                float was = 0f, crest = 0f, quick = 0f;
                for (int n = 0; n < Looks * (int)(Look / Step); n++)
                {
                    SeaForSplashes.Run(new Vector2(0f, winds[k]), 1000.0 + n * Step);
                    float h = SeaForSplashes.Lift(new Vector2(3f, -5f));
                    if (n > 0 && h > 0f) { crest = Mathf.Max(crest, h); quick = Mathf.Max(quick, (h - was) / Step); }
                    else if (crest > 0f)
                    {
                        float up = SplashMath.Throw(GameServices.Splash, crest, quick, 1f);
                        all.Add(up);
                        int look = (int)(n * Step / Look);
                        best[k][look] = Mathf.Max(best[k][look], up);
                        crest = quick = 0f;
                    }
                    was = h;
                }
                all.Sort();
                mean[k] = all.Average();
                TestContext.WriteLine($"{winds[k]:0.0} m/s: {all.Count} waves, thrown {mean[k]:0.00} m on average, one in ten over {all[all.Count * 9 / 10]:0.00}, most {all[all.Count - 1]:0.00}; the strongest of {Look:0} s {best[k].Average():0.00} on average, from {best[k].Min():0.00} to {best[k].Max():0.00}");
            }
            for (int k = 1; k < winds.Length; k++)
            {
                TestContext.WriteLine($"{winds[k]:0.0} beats {winds[k - 1]:0.0} m/s in {Enumerable.Range(0, Looks).Count(i => best[k][i] > best[k - 1][i])} of {Looks} looks");
                Assert.Greater(mean[k], mean[k - 1], $"{winds[k]} m/s against {winds[k - 1]}");
            }
            TestContext.WriteLine($"16 beats 12.5 m/s in {Enumerable.Range(0, Looks).Count(i => best[4][i] > best[2][i])} of {Looks} looks");
        }

        [TearDown]
        public void Unwire()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            foreach (Camera eye in _eyes) if (eye != null) eye.enabled = true;
            _made.Clear();
            StandableSurfaces.Clear();
            foreach (IStandableSurface s in _others) StandableSurfaces.Register(s);
            StruckFloats.Clear();
            NoHulls();
            SeaForSplashes.None();
            _waves = null;
            GameServices.Reset();
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        private GaleSpray Spray()
        {
            GameObject eye = Make("eye");
            eye.tag = "MainCamera";
            var cam = eye.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            eye.transform.position = new Vector3(0f, 0f, -10f);
            return Make("spray").AddComponent<GaleSpray>();
        }

        private Vector2? _waves;   // the wind the sea was raised by, where it is not the wind of now

        private static List<SeaForSplashes.Bit> Flying(GaleSpray s) => SeaForSplashes.Flying(s);

        /// <summary>One step of the game: its clock, and the spray.</summary>
        private void Step(GaleSpray s, float dt) { RunOn(dt); s.Tick(dt); }

        private void RunOn(float dt) { _clock.TotalSeconds += dt; SeaForSplashes.Run(_waves ?? _sea.Wind, _clock.TotalSeconds); }

        private void Walk(GaleSpray s, float seconds, System.Action each = null)
        {
            for (int i = 0; i < seconds * 30f; i++) { Step(s, 1f / 30f); each?.Invoke(); }
        }

        private Deck Pier(bool piles = false)
        {
            var deck = new Deck { Piles = piles };
            StandableSurfaces.Register(deck);
            return deck;
        }

        // ---- the height --------------------------------------------------------------------------------

        [Test]
        public void ItBreaksWhereTheWaterIs_AllThroughATide()
        {
            Deck deck = Pier();
            GaleSpray spray = Spray();
            for (float level = -2.2f; level <= 2.21f; level += 0.4f)
            {
                _sea.Level = level;
                Walk(spray, 10f);
                float water = deck.Floor.yMin + (level - deck.High) * IsoGround.HeightScale;
                Assert.AreEqual(water, spray.StruckAt.y, 0.05f, $"water {level:0.0}: it breaks {spray.StruckAt.y - water:0.00} off the water's edge on the wall");
                Assert.AreEqual(deck.High - level, spray.StruckFreeboard, 0.03f);
                // The wall is drawn down to the still water's line whatever the wave: there it stands, all the while.
                float lowest = float.MaxValue, highest = float.MinValue;
                Walk(spray, 8f, () =>
                {
                    foreach (var r in SeaForSplashes.Seas(spray))
                    {
                        lowest = Mathf.Min(lowest, r.Foot.y); highest = Mathf.Max(highest, r.Foot.y);
                    }
                });
                Assert.AreEqual(water, lowest, 0.1f, $"water {level:0.0}: what is drawn starts elsewhere");
                Assert.AreEqual(water, highest, 0.1f, $"water {level:0.0}: what is drawn starts elsewhere");
            }
        }

        [Test]
        public void ItComesOverTheEdge_OnlyWhereItIsThrownHigher_AtTheSameSpot([Values(false, true)] bool piles)
        {
            Deck deck = Pier(piles);
            GaleSpray spray = Spray();
            int OnTheDeck(float level)
            {
                _sea.Level = level;
                Walk(spray, 6f);
                int on = 0;
                float up = 0f;   // the highest of them all: no two are as high
                Walk(spray, 60f, () => { up = Mathf.Max(up, spray.StruckThrow); on += Flying(spray).Count(r => r.bounds.min.y > deck.Floor.yMin + 0.05f); });
                TestContext.WriteLine($"water {level:0.0}: thrown {up:0.0} m, edge {spray.StruckFreeboard:0.0} m up, over it {on}");
                // Only the very highest lump goes as high as the sea is thrown: a hand's breadth more is seldom seen.
                if (up <= spray.StruckFreeboard) Assert.AreEqual(0, on, $"water {level:0.0}");
                else if (up > spray.StruckFreeboard + 0.8f) Assert.Greater(on, 0, $"water {level:0.0}");
                return on;
            }
            int low = OnTheDeck(-2.2f), middle = OnTheDeck(0f), high = OnTheDeck(2.2f);
            Assert.AreEqual(0, low, "at low water it is on the planks");
            Assert.Greater(high, 100, "at high water in a gale the planks stay dry");
            Assert.Less(middle, high / 4, "at middle water as much comes over as at high");
        }

        [Test]
        public void AWallDrawnTallerThanItIs_IsOnlyClearedWhereItIsDrawn()
        {
            Deck deck = Pier();
            deck.High = 3.4f;
            deck.DrawnUp = 4f;
            _sea.Level = 2.2f;
            GaleSpray spray = Spray();
            Walk(spray, 8f);
            Assert.Greater(spray.StruckFreeboard, 6f, "the picture's own wall is not counted");
            Walk(spray, 15f, () => Assert.IsFalse(Flying(spray).Any(r => r.bounds.min.y > deck.DrawnUp), "it lies on planks it could not reach"));
        }

        [Test]
        public void TheThrow_GrowsWithTheWave_AndIsNothingWithoutOne()
        {
            SplashSettings s = SplashSettings.Default;
            Assert.AreEqual(0f, SplashMath.Throw(s, 0f, 0f, 1f), "it splashes with no wave");
            Assert.AreEqual(0f, SplashMath.Throw(s, 1f, 2f, 0f), "it splashes on nothing");
            float last = 0f;
            for (float crest = 0.05f; crest <= 3f; crest += 0.05f)
            {
                float up = SplashMath.Throw(s, crest, 2.2f * crest, 1f);
                Assert.That(up, Is.InRange(last, s.HighestThrow));
                last = up;
            }
            // A low old swell laps, a steep sea of the same height slaps.
            Assert.Less(SplashMath.Throw(s, 0.3f, 0.3f, 1f), 0.5f * SplashMath.Throw(s, 0.3f, 1.3f, 1f));
        }

        // ---- the kinds ---------------------------------------------------------------------------------

        [Test]
        public void AtAnOpenPier_ItBreaksOnThePiles_AndTheSeaRunsUnderBetween()
        {
            Deck deck = Pier(piles: true);
            _sea.Wind = new Vector2(0f, 9f);
            _sea.Level = 0f;
            GaleSpray spray = Spray();
            PileRow piles = GameServices.Splash.PilesOf(deck.Id);
            float water = deck.Floor.yMin + (0f - deck.High) * IsoGround.HeightScale;
            int at = 0, between = 0;
            Walk(spray, 60f, () =>
            {
                foreach (var r in SeaForSplashes.Seas(spray))
                {
                    if (Mathf.Abs(r.Foot.y - water) > 0.25f) continue;
                    float off = (r.Foot.x - deck.Floor.xMin - piles.FirstX) / piles.PitchX;
                    if (Mathf.Abs(off - Mathf.Round(off)) * piles.PitchX < 0.8f) at++; else between++;
                }
            });
            TestContext.WriteLine($"by a pile {at}, in the open between {between}");
            Assert.Greater(at, 200);
            Assert.Less(between, at / 20, "it breaks on a wall that is not there");
        }

        /// <summary>A deck that tells nothing of where it is drawn: a gangway, hanging clear.</summary>
        private sealed class Gangway : IStandableSurface
        {
            public string Id => "test.gangway";
            public bool TryGetDeckElevation(Vector2 p, out float deck) { deck = 2f; return Mathf.Abs(p.x) < 1f && p.y > -6f; }
        }

        [Test]
        public void AGangwayHangingOverTheWater_IsNotStruck()
        {
            StandableSurfaces.Register(new Gangway());
            GaleSpray spray = Spray();
            Walk(spray, 20f, () => Assert.AreEqual(0, spray.Alive, "the sea breaks on a gangway"));
        }

        [Test]
        public void ShoreHiddenByAQuaysFace_IsStruckAtTheQuaysFoot_NotHalfwayUpTheWall()
        {
            Deck deck = Pier();
            _sea.Level = -2.2f;
            float foot = deck.Floor.yMin + (-2.2f - deck.High) * IsoGround.HeightScale;
            _bed.At = p => p.y > -2f ? 0f : -8f;   // the ground comes up behind the wall as it is drawn
            GaleSpray spray = Spray();
            int seen = 0;
            Walk(spray, 30f, () =>
            {
                foreach (var r in SeaForSplashes.Seas(spray)) { seen++; Assert.AreEqual(foot, r.Foot.y, 0.1f, "it stands on the wall"); }
            });
            Assert.Greater(seen, 50);
        }

        [Test]
        public void AtLowWater_TheBeachUnderAPier_ThrowsNothingOverItsPlanks()
        {
            Deck deck = Pier(piles: true);
            _sea.Level = -2.2f;
            // The beach comes up along the pier, and the water ends under it.
            _bed.At = p => p.x < -3f + 0.3f * p.y ? 1f : -8f;
            GaleSpray spray = Spray();
            float water = deck.Floor.yMin + (-2.2f - deck.High) * IsoGround.HeightScale;
            int seen = 0;
            Walk(spray, 60f, () =>
            {
                foreach (var r in Flying(spray))
                {
                    seen++;
                    if (r.Sea && r.Foot.y > water + 0.1f && r.Foot.y < deck.Floor.yMax)   // beyond the pier the beach is free
                        Assert.Less(r.bounds.max.y, deck.Floor.yMin, $"at {r.bounds.min} it stands before the planks");
                }
            });
            Assert.Greater(seen, 50);
        }

        [Test]
        public void AWharfsOwnHeightPicture_IsNoRock()
        {
            Pier();
            var heights = new Texture2D(64, 48);
            _made.Add(heights);
            var picture = Make("deck").AddComponent<SpriteRenderer>();
            picture.sprite = Sprite.Create(heights, new Rect(0, 0, 64, 48), new Vector2(0.5f, 0.5f), 32f);
            _made.Add(picture.sprite);
            picture.transform.position = new Vector3(0f, -0.3f, 0f);   // more piles than planks: its middle is out over the water
            var face = picture.gameObject.AddComponent<TidalFaceWaterline>();
            var told = new UnityEditor.SerializedObject(face);
            told.FindProperty("_heightTexture").objectReferenceValue = heights;
            told.FindProperty("_heightDecode").vector3Value = new Vector3(-3f, 7.9f, 2.2f);
            told.ApplyModifiedPropertiesWithoutUndo();
            GaleSpray spray = Spray();
            Walk(spray, 6f);
            Assert.AreEqual(0, spray.RockCount, "the wharf's own picture is taken for a rock");
        }

        [Test]
        public void ARock_IsStruckOnlyWhileTheTideLeavesItInTheSurface()
        {
            var picture = Make("Rock_test").AddComponent<SpriteRenderer>();
            var tex = new Texture2D(64, 48);
            _made.Add(tex);
            picture.sprite = Sprite.Create(tex, new Rect(0, 0, 64, 48), new Vector2(0.5f, 0.3f), 32f);
            _made.Add(picture.sprite);
            _bed.At = p => p.magnitude < 0.8f ? -0.5f : -8f;
            GaleSpray spray = Spray();
            int At(float level)
            {
                _sea.Level = level;
                Walk(spray, 4f);
                int seen = 0;
                Walk(spray, 12f, () => seen += spray.Alive);
                return seen;
            }
            int awash = At(-0.2f), covered = At(2f);
            Assert.AreEqual(1, spray.RockCount);
            Assert.AreEqual(0, covered, "a rock under the water is struck");
            Assert.Greater(awash, 100, "a rock awash is not struck");
        }

        /// <summary>A stack told by its height picture, in the one channel such pictures come in: 1 m under the middle
        /// water at its foot, 1 m above it at its top, a metre of height drawn as it is seen.</summary>
        [Test]
        public void ARockWithAHeightPicture_IsStruckWhereItIsSeenToEnd_CoveredItIsNot([Values(0f, 0.25f)] float shade)
        {
            const int wide = 96, tall = 96;
            var heights = new Texture2D(wide, tall, TextureFormat.R8, false);
            _made.Add(heights);
            var told = new byte[wide * tall];
            float Up(int y) => y / 32f / IsoGround.HeightScale - 1f;   // metres
            for (int y = 0; y < tall; y++)
                for (int x = 16; x < 80; x++)
                    if (Up(y) <= 1f) told[y * wide + x] = (byte)Mathf.Max(1, Mathf.RoundToInt((Up(y) + 1f) / 2f * 255f));
            heights.SetPixelData(told, 0);
            heights.Apply(false, false);
            var picture = Make("stack").AddComponent<SpriteRenderer>();
            picture.sprite = Sprite.Create(heights, new Rect(0, 0, wide, tall), new Vector2(0.5f, 0f), 32f);
            _made.Add(picture.sprite);
            var face = picture.gameObject.AddComponent<TidalFaceWaterline>();
            var set = new UnityEditor.SerializedObject(face);
            set.FindProperty("_heightTexture").objectReferenceValue = heights;
            set.FindProperty("_heightDecode").vector3Value = new Vector3(-1f, 2f, shade);
            set.ApplyModifiedPropertiesWithoutUndo();
            picture.sortingOrder = EffectSorting.OrderAt(SortedEffect.WindSpray, 0f) + 40;   // as the cliffs lay theirs, over where it stands
            GaleSpray spray = Spray();
            foreach (float level in new[] { -0.8f, -0.3f, 0.2f, 0.7f })
            {
                _sea.Level = level - shade;
                Walk(spray, 5f);
                float want = (level + 1f) * IsoGround.HeightScale, lowest = float.MaxValue, highest = float.MinValue;
                Walk(spray, 20f, () => { foreach (var r in SeaForSplashes.Seas(spray)) { lowest = Mathf.Min(lowest, r.Foot.y); highest = Mathf.Max(highest, r.Foot.y); } });
                Assert.AreEqual(want, lowest, 0.15f, $"water {level:0.0}");
                Assert.AreEqual(want, highest, 0.15f, $"water {level:0.0}: a crest carries it up the dry stone");
                int drawn = 0;
                Walk(spray, 10f, () => { for (int s = 0; s < GaleSpray.MostSeas; s++) if (spray.SeaAt(s, out _, out _, out _, out SpriteRenderer r)) { drawn++; Assert.Greater(r.sortingOrder, picture.sortingOrder, "it breaks behind the rock it climbs"); } });
                Assert.Greater(drawn, 0, "nothing breaks on it");
            }
            Assert.AreEqual(1, spray.RockCount);
            _sea.Level = 1.5f;
            Walk(spray, 5f);
            Walk(spray, 10f, () => Assert.AreEqual(0, spray.Alive, "a stack under the water is struck"));
        }

        /// <summary>A rock as the shore's are drawn: a dark wet picture down to the water, its top laid over that and ending a hand
        /// higher. The stone is seen down to the water, and on a flat ledge that hand is most of a metre of picture.</summary>
        [Test]
        public void ARockWithAWetBand_IsStruckUnderTheBand_AndOnALedgeToo()
        {
            const int wide = 96, tall = 96, ledge = 40;
            var heights = new Texture2D(wide, tall, TextureFormat.R8, false);
            _made.Add(heights);
            var told = new byte[wide * tall];
            // Sheer up to a hand under the water, a ledge rising 0.3 m through it over 40 rows, then sheer again.
            float Up(int y) => y < 10 ? -1f + 0.09f * y : y < 10 + ledge ? -0.1f + 0.3f * (y - 10) / ledge : Mathf.Min(1f, 0.2f + 0.1f * (y - 10 - ledge));
            for (int y = 0; y < tall; y++)
                for (int x = 16; x < 80; x++)
                    told[y * wide + x] = (byte)Mathf.Max(1, Mathf.RoundToInt((Up(y) + 1f) / 2f * 255f));
            heights.SetPixelData(told, 0);
            heights.Apply(false, false);
            var shape = Sprite.Create(heights, new Rect(0, 0, wide, tall), new Vector2(0.5f, 0f), 32f);
            _made.Add(shape);
            foreach (float shade in new[] { 0f, 0.25f })
            {
                var picture = Make("piece").AddComponent<SpriteRenderer>();
                picture.sprite = shape;
                var set = new UnityEditor.SerializedObject(picture.gameObject.AddComponent<TidalFaceWaterline>());
                set.FindProperty("_heightTexture").objectReferenceValue = heights;
                set.FindProperty("_heightDecode").vector3Value = new Vector3(-1f, 2f, shade);
                set.ApplyModifiedPropertiesWithoutUndo();
            }
            GaleSpray spray = Spray();
            _sea.Level = 0f;
            Walk(spray, 5f);
            Assert.AreEqual(1, spray.RockCount);
            int row = 0;
            while (Up(row) < 0f) row++;
            int seen = 0;
            Walk(spray, 20f, () => { foreach (var r in SeaForSplashes.Seas(spray)) { seen++; Assert.AreEqual(row / 32f, r.Foot.y, 0.1f, "it does not stand where the stone is seen to end"); } });
            Assert.Greater(seen, 0, "nothing breaks on it");
        }

        /// <summary>One rock in two pictures, the second half a metre nearer us: water meets only that one, and only there it breaks.</summary>
        [Test]
        public void ARockInTwoPieces_IsStruckOnlyWhereWaterMeetsIt()
        {
            const int wide = 96, tall = 96;
            var heights = new Texture2D(wide, tall, TextureFormat.R8, false);
            _made.Add(heights);
            var told = new byte[wide * tall];
            float Up(int y) => y / 32f / IsoGround.HeightScale - 1f;
            for (int y = 0; y < tall; y++)
                for (int x = 16; x < 80; x++)
                    if (Up(y) <= 1f) told[y * wide + x] = (byte)Mathf.Max(1, Mathf.RoundToInt((Up(y) + 1f) / 2f * 255f));
            heights.SetPixelData(told, 0);
            heights.Apply(false, false);
            var shape = Sprite.Create(heights, new Rect(0, 0, wide, tall), new Vector2(0.5f, 0f), 32f);
            _made.Add(shape);
            foreach (float nearer in new[] { 0f, 0.5f })
            {
                var picture = Make("piece").AddComponent<SpriteRenderer>();
                picture.transform.position = new Vector3(0f, -nearer, 0f);
                picture.sprite = shape;
                var set = new UnityEditor.SerializedObject(picture.gameObject.AddComponent<TidalFaceWaterline>());
                set.FindProperty("_heightTexture").objectReferenceValue = heights;
                set.FindProperty("_heightDecode").vector3Value = new Vector3(-1f, 2f, 0f);
                set.ApplyModifiedPropertiesWithoutUndo();
            }
            GaleSpray spray = Spray();
            _sea.Level = 0f;
            Walk(spray, 5f);
            Assert.AreEqual(2, spray.RockCount);
            int seen = 0;
            Walk(spray, 20f, () => { foreach (var r in SeaForSplashes.Seas(spray)) { seen++; Assert.AreEqual(IsoGround.HeightScale - 0.5f, r.Foot.y, 0.15f, "it breaks on the seam of two pieces"); } });
            Assert.Greater(seen, 0, "nothing breaks on it");
        }

        [Test]
        public void ABuoy_IsStruckAtItsOwnWaterline_WhereverTheTideHasPutIt()
        {
            var buoy = new Buoy();
            StruckFloats.Register(buoy);
            GaleSpray spray = Spray();
            foreach (float y in new[] { -1.7f, 0f, 1.7f })
            {
                buoy.At = new Vector2(1f, y);
                Walk(spray, 4f);
                int seen = 0;
                var stood = new Dictionary<int, float>();   // how high the sea stood when each struck
                Walk(spray, 30f, () =>
                {
                    foreach (var r in SeaForSplashes.Seas(spray))
                    {
                        seen++;
                        if (!stood.TryGetValue(r.Strike, out float then)) stood[r.Strike] = then = r.Lift;
                        // The buoy is held still here, the water is not: what is left of a sea sinks with it, and no further.
                        Assert.AreEqual(y, r.Foot.y - (r.Lift - then), 0.4f, $"strike {r.Strike}, the sea {r.Lift - then:0.00} m from where it struck");
                    }
                });
                Assert.Greater(seen, 50);
            }
            buoy.Shows = false;
            Walk(spray, 4f);
            Walk(spray, 6f, () => Assert.AreEqual(0, spray.Alive, "a buoy that is not there is struck"));
        }

        [Test]
        public void AHull_IsStruckOnHerWeatherSide_NeverInsideHer_AndItGoesWithHer([Values(0f, 40f, 90f, 200f)] float heading)
        {
            GaleSpray spray = Spray();
            Vector2 ahead = new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad)) * 5f, abeam = new Vector2(ahead.y, -ahead.x) * 0.3f;
            Vector2 middle = Vector2.zero;
            int weather = 0, lee = 0;
            bool Inside(Vector2 p)
            {
                Vector2 d = p - middle;
                float u = Vector2.Dot(d, ahead) / ahead.sqrMagnitude, v = Vector2.Dot(d, abeam) / abeam.sqrMagnitude;
                return (u < 0f ? Mathf.Sqrt(u * u * u * u + v * v * v * v) : u * u + v * v) < 0.8f;   // her quarters are square
            }
            int bodies = 0;
            for (int i = 0; i < 30 * 30; i++)
            {
                middle += ahead.normalized * (0.5f / 30f);
                Camera.main.transform.position = new Vector3(middle.x, middle.y, -10f);
                RunOn(1f / 30f);
                Vector2 drawn = SeaForSplashes.Laid(middle);
                PublishNow(drawn, SeaForSplashes.Laid(middle + ahead) - drawn, SeaForSplashes.Laid(middle + abeam) - drawn);
                spray.Tick(1f / 30f);
                foreach (var r in Flying(spray))
                {
                    Vector2 off = (Vector2)r.bounds.center - middle;
                    if (off.y > 0.6f + Extent(ahead, abeam)) lee++; else weather++;
                    Assert.Less(off.magnitude, 9f, "it is left behind over the sea");
                    if (!r.Sea) continue;
                    bodies++;
                    Assert.IsFalse(Inside(SeaForSplashes.Laid(r.Foot) + middle - drawn),   // her outline is laid under the lift: so is the foot
                        $"a sea stands up inside her, {off} from her middle");
                }
            }
            Assert.AreEqual(1, spray.HullCount);
            TestContext.WriteLine($"weather side {weather}, off her lee {lee}");
            Assert.Greater(weather, 100);
            Assert.Greater(bodies, 50);
            Assert.Less(lee, weather / 10, "it is thrown up in her lee");
        }

        [Test]
        public void AHullInASeaway_IsStruckWhereTheWaterIsDrawnAtThatEndOfHer()
        {
            {
                GaleSpray spray = Spray();
                Vector2 ahead = new Vector2(3.5f, -3.5f), abeam = new Vector2(-1f, -1f), middle = Vector2.zero;
                float Lift(Vector2 at) => SeaForSplashes.Lift(at);
                float Off(Vector2 foot, bool asAmidships)
                {
                    float least = float.MaxValue, amidships = Lift(middle);
                    for (int k = 0; k < 96; k++)
                    {
                        float a = k * Mathf.PI / 48f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                        if (c < 0f) { float q = Mathf.Pow(c * c * c * c + s * s * s * s, 0.25f); c /= q; s /= q; }
                        Vector2 rim = middle + ahead * c + abeam * s;
                        rim.y += asAmidships ? amidships : Lift(rim);
                        least = Mathf.Min(least, (rim - foot).magnitude);
                    }
                    return least;
                }
                var flew = new HashSet<int>();
                int thrown = 0;
                float worst = 0f, apart = 0f;
                for (int i = 0; i < 40 * 30; i++)
                {
                    RunOn(1f / 30f);
                    middle += ahead.normalized * (3f / 30f);
                    Camera.main.transform.position = new Vector3(middle.x, middle.y, -10f);
                    // As the game lays her: each point of her outline under the surface's own lift there.
                    Vector2 Laid(Vector2 drawn) { Vector2 at = drawn; for (int n = 0; n < 6; n++) at = drawn - Vector2.up * Lift(at); return at; }
                    Vector2 hers = middle + Vector2.up * Lift(middle);
                    PublishNow(Laid(hers), Laid(hers + ahead) - Laid(hers), Laid(hers + abeam) - Laid(hers));
                    spray.Tick(1f / 30f);
                    foreach (var r in SeaForSplashes.Seas(spray))
                    {
                        if (!flew.Add(r.Strike)) continue;
                        thrown++;
                        Vector2 foot = r.Foot;
                        worst = Mathf.Max(worst, Off(foot, false));
                        apart = Mathf.Max(apart, Off(foot, true));
                    }
                }
                TestContext.WriteLine($"{thrown} thrown up; from her drawn waterline {worst:0.00} m at most, from one laid level with her middle {apart:0.00} m");
                Assert.Greater(thrown, 20);
                Assert.Less(worst, 0.2f, "a sea breaks on nothing, off her side");
            }
        }

        private static float Extent(Vector2 ahead, Vector2 abeam) => Mathf.Sqrt(ahead.y * ahead.y + abeam.y * abeam.y);

        /// <summary>Out of play every step is one frame: an outline once laid stays till it is taken off.</summary>
        private static void Call(GaleSpray s, string what) => typeof(GaleSpray)
            .GetMethod(what, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(s, null);

        private static void NoHulls() => SeaForSplashes.NoHulls();

        private static void PublishNow(Vector2 middle, Vector2 ahead, Vector2 abeam)
        {
            NoHulls();
            HullFootprintRegistry.Publish(middle, ahead, abeam, 0.2f, 0.2f, 0f);
        }

        // ---- when it is none ---------------------------------------------------------------------------

        private void EverythingAtOnce()
        {
            Pier(piles: true);
            StandableSurfaces.Register(new Deck { Floor = new Rect(-20f, 6f, 40f, 4f) });
            for (int i = 0; i < 20; i++) StruckFloats.Register(new Buoy { At = new Vector2(-10f + i, -6f) });
        }

        [Test]
        public void InACalm_NothingSplashes()
        {
            EverythingAtOnce();
            _sea.Wind = Vector2.zero;
            GaleSpray spray = Spray();
            Walk(spray, 20f, () => Assert.AreEqual(0, spray.Alive));
        }

        [Test]
        public void AModerateSea_SlapsALittle_AndABlowALotMore()
        {
            EverythingAtOnce();
            GaleSpray spray = Spray();
            float In(float wind)
            {
                _sea.Wind = new Vector2(0f, wind);
                Walk(spray, 5f);
                long seen = 0; int steps = 0;
                Walk(spray, 30f, () => { seen += spray.PieceCount; steps++; });
                return seen / (float)steps;
            }
            float light = In(4f), fresh = In(6f), strong = In(9f), gale = In(14f);
            TestContext.WriteLine($"in the air: {light:0.0} at 4 m/s, {fresh:0.0} at 6, {strong:0.0} at 9, {gale:0.0} at 14");
            Assert.Greater(light, 0f, "a small sea does not even lap");
            Assert.Less(light, fresh);
            Assert.Less(fresh, strong);
            Assert.Less(strong, gale);
        }

        [Test]
        public void ThePoolIsNeverExceeded_AndNothingIsAllocated()
        {
            EverythingAtOnce();
            _sea.Wind = new Vector2(0f, 22f);
            GaleSpray spray = Spray();
            Walk(spray, 20f);
            int most = 0;
            Walk(spray, 30f, () => most = Mathf.Max(most, spray.Alive));
            Assert.LessOrEqual(most, GameServices.GaleLook.StreakCount + GaleSpray.MostSeas);
            Assert.AreEqual(GameServices.GaleLook.StreakCount + GaleSpray.MostSeas, spray.GetComponentsInChildren<SpriteRenderer>(true).Length);
            long made = 0;
            for (int i = 0; i < 600; i++)
            {
                RunOn(1f / 60f);
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                spray.Tick(1f / 60f);
                made += System.GC.GetAllocatedBytesForCurrentThread() - before;
            }
            Assert.Less(made, 600, "it makes something new each frame");
        }

        [Test]
        public void OnAnotherRegion_AndAtTheTitle_NothingIsLeftOfTheLast([Values(true, false)] bool region)
        {
            EverythingAtOnce();
            GaleSpray spray = Spray();
            Walk(spray, 10f);
            for (int i = 0; i < 300 && spray.Alive == 0; i++) Step(spray, 1f / 30f);
            Assert.Greater(spray.Alive, 0);
            Assert.Greater(spray.PlaceCount, 0, "control: places are remembered");
            StandableSurfaces.Clear();
            StruckFloats.Clear();
            if (region)
            {
                Call(spray, "OnEnable");   // out of play nothing starts by itself
                EventBus.Publish(new RegionReported("region.elsewhere"));
            }
            else GameServices.TidalTerrain = new Bed();
            if (!region) Step(spray, 1f / 30f);
            Assert.AreEqual(0, spray.PlaceCount, "it remembers the last region's edges");
            Assert.AreEqual(0, spray.Alive, "the last region's spray flies on here");
            Walk(spray, 10f, () => Assert.AreEqual(0, spray.Alive));
            if (region) Call(spray, "OnDisable");
        }
    }
}