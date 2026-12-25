using System.Linq;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The camera's soft background: the kept picture's arithmetic, and what is held in focus when.</summary>
    public class PhotoSoftBackgroundTests
    {
        const string Seal = "wildlife.grey_seal";
        const int W = 24, H = 12;

        PhotoSoftBackgroundDef _def;
        PhotoCameraDef _camera;

        sealed class Herd : IWildlifePresence, IWildlifePictures
        {
            public WildlifeSighting[] Animals = new WildlifeSighting[0];
            public Renderer Picture;
            public int Count => Animals.Length;
            public int CopySightings(WildlifeSighting[] into)
            {
                int n = Mathf.Min(into.Length, Animals.Length);
                for (int i = 0; i < n; i++) into[i] = Animals[i];
                return n;
            }
            public int CopyPictures(string subjectId, int key, Renderer[] into, int count)
            {
                for (int i = 0; i < Animals.Length; i++)
                    if (Animals[i].Key == key && Animals[i].SubjectId == subjectId && count < into.Length) into[count++] = Picture;
                return count;
            }
        }

        [SetUp]
        public void SetUp()
        {
            _def = ScriptableObject.CreateInstance<PhotoSoftBackgroundDef>();
            _camera = ScriptableObject.CreateInstance<PhotoCameraDef>();
            _camera.Subjects.Add(new PhotoSubjectEntry { SubjectId = Seal, DisplayName = "grey seal" });
            WildlifePresences.Reset();
            PhotoFocus.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_def);
            Object.DestroyImmediate(_camera);
            WildlifePresences.Reset();
            PhotoFocus.Clear();
        }

        // Dark and light stripes, with a pale animal in the middle.
        static Color32[] Picture(out bool[] animal)
        {
            var px = new Color32[W * H];
            animal = new bool[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    bool mine = x >= 9 && x < 15 && y >= 4 && y < 8 && !(x == 9 && y == 4);
                    animal[y * W + x] = mine;
                    px[y * W + x] = mine ? new Color32(250, 240, 230, 255) : x % 2 == 0 ? new Color32(10, 40, 80, 0) : new Color32(50, 80, 20, 0);
                }
            return px;
        }

        [Test]
        public void TheAnimalKeepsItsOutline_AndNoneOfItsLightRunsOut([Values(PhotoSoftLook.Soft, PhotoSoftLook.SoftAndCalm)] PhotoSoftLook look)
        {
            _def.Look = look;
            Color32[] source = Picture(out bool[] animal);
            var soft = new Color32[W * H];
            Assert.IsTrue(PhotoSoftBackground.Average(_def, 1f, _def.Calm, 20f, source, W, H, soft, W, H));
            bool changed = false;
            for (int i = 0; i < soft.Length; i++)
            {
                Assert.AreEqual(255, soft[i].a);
                if (animal[i])
                {
                    float light = _def.Calm.z;
                    Assert.AreEqual(Mathf.Min(255f, source[i].r * light), soft[i].r, 1f, "sharp and in its own colour");
                    Assert.AreEqual(Mathf.Min(255f, source[i].b * light), soft[i].b, 1f, "sharp and in its own colour");
                    continue;
                }
                Assert.LessOrEqual(soft[i].r, 58, "no glow round the animal");
                Assert.LessOrEqual(soft[i].g, 90, "no glow round the animal");
                changed |= soft[i].r != source[i].r;
            }
            Assert.IsTrue(changed, "the rest goes soft");
        }

        [Test]
        public void ASoftGroundLiesInFlatPatches_AndCalmIsDarkerStill()
        {
            var source = new Color32[W * H];
            for (int i = 0; i < source.Length; i++) { byte v = (byte)(40 + i % W * 3); source[i] = new Color32(v, v, v, 0); }
            var soft = new Color32[W * H];
            _def.Look = PhotoSoftLook.Soft;
            _def.LightSteps = 10;
            PhotoSoftBackground.Average(_def, 1f, _def.Calm, 20f, source, W, H, soft, W, H);
            Assert.LessOrEqual(soft.Select(c => c.r).Distinct().Count(), 4, "a slope of light becomes a few flat steps");
            var calm = new Color32[W * H];
            _def.Look = PhotoSoftLook.SoftAndCalm;
            PhotoSoftBackground.Average(_def, 1f, _def.Calm, 20f, source, W, H, calm, W, H);
            for (int i = 0; i < calm.Length; i++) Assert.LessOrEqual(calm[i].r, soft[i].r);
            Assert.Less(calm.Sum(c => c.r), soft.Sum(c => c.r));
        }

        // An even ground, with an animal in the middle whose lower half is as dark as the ground.
        static Color32[] Lost(byte ground, byte body, byte legs)
        {
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    bool mine = x >= 9 && x < 15 && y >= 4 && y < 8;
                    byte v = !mine ? ground : y < 6 ? legs : body;
                    px[y * W + x] = new Color32(v, v, v, (byte)(mine ? 255 : 0));
                }
            return px;
        }

        [Test]
        public void ALostAnimalGetsALighterGround_TheSameEverywhere_AndIsNotTouched()
        {
            _def.Look = PhotoSoftLook.SoftAndCalm;
            var kept = new Color32[W * H];
            var plain = new Color32[W * H];
            Color32[] source = Lost(50, 150, 48);
            Assert.IsTrue(PhotoSoftBackground.Average(_def, 1f, Vector3.one, 20f, source, W, H, kept, W, H));
            _def.ApartStep = 0f;
            Assert.IsTrue(PhotoSoftBackground.Average(_def, 1f, Vector3.one, 20f, source, W, H, plain, W, H));
            int ground = kept[0].g;
            Assert.Greater(ground, plain[0].g + 4, "lighter");
            for (int i = 0; i < kept.Length; i++)
                if (source[i].a > 0) Assert.AreEqual(plain[i], kept[i], "the animal is not touched");
                else Assert.AreEqual(ground, kept[i].g, 1f, "one ground, and no line round the animal");
        }

        [Test]
        public void AnAnimalThatShowsKeepsItsGround()
        {
            _def.Look = PhotoSoftLook.SoftAndCalm;
            foreach (Color32[] source in new[] { Lost(50, 150, 120), Lost(160, 40, 30) })
            {
                float was = _def.ApartStep;
                var kept = new Color32[W * H];
                var plain = new Color32[W * H];
                PhotoSoftBackground.Average(_def, 1f, Vector3.one, 20f, source, W, H, kept, W, H);
                _def.ApartStep = 0f;
                PhotoSoftBackground.Average(_def, 1f, Vector3.one, 20f, source, W, H, plain, W, H);
                _def.ApartStep = was;
                CollectionAssert.AreEqual(plain, kept);
            }
        }

        [Test]
        public void TheGroundRightAtTheAnimalIsLessSoft()
        {
            _def.SoftAtTheAnimal = 0.25f;
            Assert.AreEqual(0.25f, _def.SoftnessWhere(0.5f));
            Assert.AreEqual(0.625f, _def.SoftnessWhere(0.8f));
            Assert.AreEqual(1f, _def.SoftnessWhere(1f));
        }

        [Test]
        public void OffOrWithNothingInFocus_ThePictureIsThePlainOne()
        {
            Color32[] source = Picture(out _);
            var plain = new Color32[12 * 6];
            var soft = new Color32[12 * 6];
            PhotoThumbnail.Average(source, W, H, plain, 12, 6);
            _def.Look = PhotoSoftLook.Off;
            Assert.IsTrue(PhotoSoftBackground.Average(_def, 1f, _def.Calm, 10f, source, W, H, soft, 12, 6));
            CollectionAssert.AreEqual(plain, soft);
            _def.Look = PhotoSoftLook.Soft;
            Assert.IsTrue(PhotoSoftBackground.Average(_def, 0f, _def.Calm, 10f, source, W, H, soft, 12, 6));
            CollectionAssert.AreEqual(plain, soft);
        }

        [Test]
        public void TheShippedLookIsSoftAndCalm()
        {
            var shipped = PhotoSoftBackgroundDef.Load();
            Assert.IsNotNull(shipped);
            Assert.AreEqual(PhotoSoftLook.SoftAndCalm, shipped.Look);
        }

        static WildlifeSighting At(float x, int key = 1, WildlifePose pose = WildlifePose.Resting)
            => new WildlifeSighting(Seal, new Vector2(x, 0f), pose, key);

        static readonly Rect Frame = new Rect(-5f, -3.5f, 10f, 7f);
        float _now;

        void Step(float seconds, params WildlifeSighting[] seen)
        {
            const float dt = 0.05f;
            for (float t = 0f; t < seconds - 0.001f; t += dt)
            {
                _now += dt;
                PhotoFocus.Step(_camera, _def, Vector2.zero, Frame, seen, seen.Length, _now, dt);
            }
        }

        [Test]
        public void ItComesInGently_AndGoesWhenTheAnimalLeaves()
        {
            _def.Look = PhotoSoftLook.Soft;
            Step(0.05f, At(0f));
            Assert.Greater(PhotoFocus.Amount, 0f);
            Assert.Less(PhotoFocus.Amount, 0.5f, "gently");
            Step(1f, At(0f));
            Assert.AreEqual(1f, PhotoFocus.Amount);
            Step(_def.KeepSeconds + _def.GoSeconds + 0.2f, At(20f));
            Assert.AreEqual(0f, PhotoFocus.Amount);
            Assert.AreEqual(0, PhotoFocus.AnimalCount);
            Assert.IsFalse(PhotoFocus.IsLive);
        }

        [Test]
        public void AnAnimalOnTheEdgeDoesNotFlicker()
        {
            _def.Look = PhotoSoftLook.Soft;
            Step(1f, At(4.9f));
            for (int i = 0; i < 40; i++)
            {
                Step(0.05f, At(i % 2 == 0 ? 5.3f : 4.9f));
                Assert.AreEqual(1f, PhotoFocus.Amount, "held a little way over the edge");
            }
            PhotoFocus.Clear();
            Step(1f, At(5.3f));
            Assert.AreEqual(0f, PhotoFocus.Amount, "but it does not come in there");
        }

        [Test]
        public void AnAnimalCutByTheEdgeIsSharpToo_ButKeepsNothingSoft()
        {
            _def.Look = PhotoSoftLook.Soft;
            Step(1f, At(0f), At(6.2f, 2));
            Assert.AreEqual(2, PhotoFocus.AnimalCount);
            Assert.IsFalse(PhotoFocus.Holds(Seal, 2));
            Step(2f, At(20f), At(6.2f, 2));
            Assert.AreEqual(0f, PhotoFocus.Amount);
            Assert.AreEqual(0, PhotoFocus.AnimalCount);
        }

        [Test]
        public void AnEvenSeaKeepsOneTintInTheAlbum()
        {
            // A slope of light in one blue: every patch, once stored and read back, is still that blue.
            var source = new Color32[W * H];
            for (int i = 0; i < source.Length; i++) { int v = 70 + i % W; source[i] = new Color32((byte)v, (byte)(v + 17), (byte)(v + 33), 0); }
            var soft = new Color32[W * H];
            _def.Look = PhotoSoftLook.Soft;
            PhotoSoftBackground.Average(_def, 1f, _def.Calm, 10f, source, W, H, soft, W, H);
            Color32[] kept = PhotoThumbnail.Decode(PhotoThumbnail.Encode(soft, W, H), out _, out _);
            int least = kept.Min(c => c.b - c.r), most = kept.Max(c => c.b - c.r);
            Assert.Greater(least, 16);
            Assert.LessOrEqual(most - least, 9, "one tint");
        }

        [Test]
        public void DarkRockDoesNotTurnGreenInTheAlbum()
        {
            var soft = new Color32[W * H];
            _def.Look = PhotoSoftLook.SoftAndCalm;
            for (byte v = 24; v < 90; v += 3)
            {
                Color32[] source = Enumerable.Repeat(new Color32((byte)(v + 6), (byte)(v + 1), v, 0), W * H).ToArray();
                PhotoSoftBackground.Average(_def, 1f, _def.Calm, 10f, source, W, H, soft, W, H);
                Color32 kept = PhotoThumbnail.Decode(PhotoThumbnail.Encode(soft, W, H), out _, out _)[0];
                Assert.LessOrEqual(kept.g - Mathf.Max(kept.r, kept.b), 4, $"rock of {v} came out {kept}");
            }
        }

        [Test]
        public void APictureCloserThanTheArtIsSoftToo()
        {
            var source = new Color32[12 * 6];
            for (int i = 0; i < source.Length; i++) source[i] = new Color32(90, 100, 110, (byte)(i == 30 ? 255 : 0));
            var into = new Color32[W * H];
            _def.Look = PhotoSoftLook.SoftAndCalm;
            Assert.IsTrue(PhotoSoftBackground.Average(_def, 1f, _def.Calm, 40f, source, 12, 6, into, W, H));
            Assert.IsTrue(into.All(c => c.a == 255 && c.g > 0));
        }

        [Test]
        public void EveryProducerOfAnimalsGivesTheirPictures()
        {
            // An animal without them goes soft with the ground, and counts even behind a wall.
            var producers = System.AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("HiddenHarbours.") && !a.GetName().Name.Contains("Tests"))
                .SelectMany(a => a.GetTypes())
                .Where(t => t.IsClass && !t.IsAbstract && typeof(IWildlifePresence).IsAssignableFrom(t)).ToArray();
            Assert.GreaterOrEqual(producers.Length, 5, "seals, swimmers, land animals, gulls and the other birds");
            foreach (System.Type t in producers)
                Assert.IsTrue(typeof(IWildlifePictures).IsAssignableFrom(t), $"{t.Name} must also be an IWildlifePictures");
        }

        [Test]
        public void ADarkAnimalIsNotHiddenByADarkerSea()
        {
            _def.Look = PhotoSoftLook.SoftAndCalm;
            _def.DarkAnimals = new[] { "wildlife.dark" };
            _camera.Subjects.Add(new PhotoSubjectEntry { SubjectId = "wildlife.dark", DisplayName = "dark one" });
            var dark = new WildlifeSighting("wildlife.dark", Vector2.zero, WildlifePose.Swimming, 7);
            Step(1f, dark);
            Assert.AreEqual(new Vector3(_def.GroundColour, 1f, 1f), PhotoFocus.Calm, "greyer, no darker");
            Step(1f, dark, At(1f));
            Assert.AreEqual(_def.Calm, PhotoFocus.Calm, "with a pale one beside it, as for the pale one");
        }

        [Test]
        public void OnlyANamedAnimalInTheFrameAndNearEnoughCounts()
        {
            _def.Look = PhotoSoftLook.Soft;
            Step(1f, new WildlifeSighting("wildlife.unknown", Vector2.zero, WildlifePose.Resting, 1));
            Assert.AreEqual(0f, PhotoFocus.Amount);
            Step(1f, At(0f, 1, WildlifePose.Diving));
            Assert.AreEqual(0f, PhotoFocus.Amount, "under the water there is nothing to focus on");
            _def.FocusWithinMetres = 2f;
            Step(1f, At(4f));
            Assert.AreEqual(0f, PhotoFocus.Amount, "too far off");
            _def.FocusWithinMetres = 26f;
            _def.Look = PhotoSoftLook.Off;
            Step(1f, At(0f));
            Assert.IsFalse(PhotoFocus.IsLive);
        }

        [Test]
        public void EveryAnimalInTheFrameIsSharp_AndSteppingAllocatesNothing()
        {
            _def.Look = PhotoSoftLook.Soft;
            var go = new GameObject("seal");
            try
            {
                var herd = new Herd { Animals = new[] { At(0f), At(2f, 2), At(9f, 3) }, Picture = go.AddComponent<SpriteRenderer>() };
                WildlifePresences.Register(herd);
                Step(1f, herd.Animals);
                Assert.AreEqual(2, PhotoFocus.PictureCount, "the two in the frame");
                Assert.IsTrue(PhotoFocus.Sharpness.Take(2).All(v => v == 1f));
                Assert.IsTrue(PhotoFocus.Holds(Seal, 1) && PhotoFocus.Holds(Seal, 2) && !PhotoFocus.Holds(Seal, 3));
                Assert.That(() => PhotoFocus.Step(_camera, _def, Vector2.zero, Frame, herd.Animals, 3, _now, 0.02f),
                            Is.Not.AllocatingGCMemory());
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}