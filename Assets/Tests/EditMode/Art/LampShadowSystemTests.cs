using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <see cref="LampShadowSystem"/>'s pairing and pooling rules, driven explicitly — the shape
    /// <c>WaterLightBridgeTests</c> established. Edit mode runs no <c>OnEnable</c>, so lamps and
    /// casters are registered by hand here exactly as their runtime hooks do; the hooks themselves
    /// are proved in <c>LampShadowPlayTests</c>.
    ///
    /// <para><b>Teardown matters.</b> The registries are static and the day/night tint is a global;
    /// both are put back so no later fixture inherits this one's lamps or its night.</para>
    /// </summary>
    public class LampShadowSystemTests
    {
        private static readonly int IdDayNightTint = Shader.PropertyToID("_DayNightTint");
        private static readonly int IdHullIds = Shader.PropertyToID("_HullIds");
        private static readonly int IdShadowColor = Shader.PropertyToID("_ShadowColor");

        /// <summary>The shipped 02:00 tint (ADR 0013's profile at the dead of night): deep enough that every gate is open.</summary>
        private static readonly Color Night = new Color(0.016f, 0.020f, 0.040f, 1f);

        private const string DoryMeshPath = "Assets/_Project/Data/Boats/HullMeshes/DoryIsoHullMesh.asset";

        private readonly List<Object> _spawned = new List<Object>();
        private LampShadowSystem _system;
        private Camera _cam;
        private Color _tintBefore;

        /// <summary>A caster with no scene behind it — the interface is all the system needs.</summary>
        private sealed class FakeCaster : ILampShadowCaster
        {
            public LampShadowCasterState State;
            public bool Valid = true;
            public bool TryGetLampShadowCaster(out LampShadowCasterState state) { state = State; return Valid && state.IsValid; }
        }

        [SetUp]
        public void SetUp()
        {
            LampShadowSystem.ClearRegistries();
            _tintBefore = Shader.GetGlobalColor(IdDayNightTint);
            Shader.SetGlobalColor(IdDayNightTint, Night);

            var host = new GameObject("LampShadowSystemTestHost") { hideFlags = HideFlags.HideAndDontSave };
            _spawned.Add(host);
            _system = host.AddComponent<LampShadowSystem>();
            _system.Profile = LampShadowProfile.CreateDefault();
            _spawned.Add(_system.Profile);

            var camGo = new GameObject("LampShadowTestCam");
            _spawned.Add(camGo);
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, 0f, -10f);
            _cam.nearClipPlane = 0.3f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
            LampShadowSystem.ClearRegistries();
            Shader.SetGlobalColor(IdDayNightTint, _tintBefore);
        }

        // ---- helpers ------------------------------------------------------------------------------

        private SceneLight Lamp(Vector2 at, float range = 9f, float halfAngle = 180f, Vector2? facing = null)
        {
            var go = new GameObject("lamp");
            _spawned.Add(go);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            if (facing.HasValue) go.transform.up = new Vector3(facing.Value.x, facing.Value.y, 0f);
            var light = go.AddComponent<SceneLight>();
            light.Shape = halfAngle >= 180f ? SceneLight.LightShape.Radial : SceneLight.LightShape.Cone;
            light.ConeHalfAngle = Mathf.Min(halfAngle, 180f);
            light.Range = range;
            light.Intensity = 1.5f;
            LampShadowSystem.RegisterLight(light);   // what OnEnable does at runtime (edit mode runs none)
            return light;
        }

        private Texture2D Sheet()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            _spawned.Add(tex);
            return tex;
        }

        private FakeCaster Caster(Vector2 foot, float width = 0.5f, float height = 2f)
        {
            var caster = new FakeCaster
            {
                State = new LampShadowCasterState
                {
                    Foot = foot,
                    RectMin = new Vector2(foot.x - width * 0.5f, foot.y),
                    RectMax = new Vector2(foot.x + width * 0.5f, foot.y + height),
                    Sheet = Sheet(),
                    UvRect = new Vector4(0f, 0f, 1f, 1f),
                },
            };
            LampShadowSystem.RegisterCaster(caster);
            return caster;
        }

        private int EnabledSlots()
        {
            int n = 0;
            for (int i = 0; i < _system.PoolSize; i++)
                if (_system.SlotRenderer(i) != null && _system.SlotRenderer(i).enabled) n++;
            return n;
        }

        // ---- the pairing ----------------------------------------------------------------------------

        /// <summary>A low lamp throws a tree's shadow far past its own light: walking off, the light leaves the view first.</summary>
        [Test]
        public void AShadowLongerThanItsLampsLight_StaysWhileItIsSeen_AndGoesWithoutAJump()
        {
            _cam.orthographicSize = 5.6f; _cam.aspect = 16f / 9f;
            _system.Profile.PoolsOnlyInView = true; _system.Profile.PoolHandOverSeconds = 0.35f;
            SceneLight lamp = Lamp(Vector2.zero, range: 4f);
            lamp.LampHeightMeters = 1.2f;
            Caster(new Vector2(1.5f, 0f), width: 1f, height: 4f);
            const float Frame = 1f / 60f, Walk = 1.5f;
            float halfWide = 5.6f * 16f / 9f, before = -1f, worst = 0f;
            int seenPastTheLight = 0;
            var block = new MaterialPropertyBlock();
            _cam.transform.position = new Vector3(10f, 0f, -10f);
            for (int i = 0; i < 60; i++) _system.Step(_cam, i % 6 == 0, Frame);
            for (int i = 0; i < 1500; i++)
            {
                _cam.transform.position += new Vector3(Walk * Frame, 0f, 0f);
                _system.Step(_cam, i % 6 == 0, Frame);
                MeshRenderer drawn = _system.SlotRenderer(0);
                float left = _cam.transform.position.x - halfWide, now = 0f;
                if (drawn != null && drawn.enabled)
                {
                    drawn.GetPropertyBlock(block);
                    now = block.GetColor("_ShadowColor").a;
                    bool seen = drawn.transform.position.x + drawn.transform.localScale.x > left;
                    if (seen && left > 4f) seenPastTheLight++;
                }
                if (before >= 0f) worst = Mathf.Max(worst, Mathf.Abs(now - before));
                before = now;
            }
            Assert.That(seenPastTheLight, Is.GreaterThan(30), "the long end is still in the picture after the lamp's light has left it");
            Assert.That(worst, Is.LessThanOrEqualTo(0.08f), "the largest change between two frames");
            Assert.That(_system.ActiveShadowCount, Is.Zero, "and out of view its place is given back");
        }

        /// <summary>Every place taken and a stronger lamp comes: it waits for the weakest one's place, and nobody else loses theirs meanwhile.</summary>
        [Test]
        public void AStrongerLampInAFullPool_TakesTheWeakestPlace_AndTheOthersKeepTheirStrength()
        {
            const float Frame = 1f / 60f;
            _system.Profile.PoolHandOverSeconds = 0.35f;
            _system.Profile.PoolsOnlyInView = false;
            _system.Profile.MaxShadows = 4;
            SceneLight One(float x, float intensity)
            {
                SceneLight lamp = Lamp(new Vector2(x, 0f));
                lamp.Intensity = intensity;
                Caster(new Vector2(x + 3f, 0f));
                return lamp;
            }
            var kept = new[] { One(0f, 1.4f), One(40f, 1.2f), One(80f, 1f) };
            One(120f, 0.3f);
            var block = new MaterialPropertyBlock();
            float Strength(SceneLight lamp)
            {
                for (int i = 0; i < _system.ActiveShadowCount; i++)
                    if (_system.SlotLight(i) == lamp && _system.SlotRenderer(i).enabled)
                    {
                        _system.SlotRenderer(i).GetPropertyBlock(block);
                        return block.GetColor("_ShadowColor").a;
                    }
                return 0f;
            }
            for (int i = 0; i < 60; i++) _system.Step(_cam, i % 6 == 0, Frame);
            Assert.That(_system.ActiveShadowCount, Is.EqualTo(4), "every place is taken");
            float[] before = System.Array.ConvertAll(kept, l => Strength(l));
            Assert.That(before, Has.All.GreaterThan(0.05f));
            SceneLight late = One(160f, 1.5f);
            for (int i = 0; i < 90; i++)
            {
                _system.Step(_cam, i % 6 == 0, Frame);
                for (int k = 0; k < kept.Length; k++) Assert.That(Strength(kept[k]), Is.EqualTo(before[k]).Within(1e-4f), "lamp " + k + ", frame " + i);
            }
            Assert.That(Strength(late), Is.GreaterThan(0.05f), "and the new one has the weakest one's place");
        }

        [Test]
        public void ALampPutOutWhileItsShadowFades_GivesItsPlaceBack()
        {
            _system.Profile.PoolHandOverSeconds = 0.35f;
            SceneLight lamp = Lamp(Vector2.zero);
            Caster(new Vector2(3f, 0f));
            for (int i = 0; i < 60; i++) _system.Step(_cam, i % 6 == 0, 1f / 60f);
            Assert.That(_system.ActiveShadowCount, Is.EqualTo(1));
            lamp.Intensity = 0f;
            for (int i = 0; i < 12; i++) _system.Step(_cam, i % 6 == 0, 1f / 60f);
            Assert.That(_system.ActiveShadowCount, Is.Zero);
        }

        [Test]
        public void AStrongerLampOffTheScreen_TakesNoShadowFromTheOneInView()
        {
            _cam.orthographicSize = 5.6f; _cam.aspect = 16f / 9f;
            _system.Profile.MaxShadows = 1;
            Lamp(Vector2.zero, range: 6f);
            FakeCaster seen = Caster(new Vector2(3f, 0f));
            Lamp(new Vector2(60f, 0f), range: 6f).Intensity = 3f;
            FakeCaster away = Caster(new Vector2(60.5f, 0f));

            _system.Profile.PoolsOnlyInView = false;
            _system.PublishFrame(_cam);
            Assert.AreSame(away, _system.SlotCaster(0), "with the rule off the stronger pair wins, wherever it is");
            _system.Profile.PoolsOnlyInView = true;
            _system.PublishFrame(_cam);
            Assert.AreSame(seen, _system.SlotCaster(0), "with it on the slot goes to what the player sees");
            _cam.transform.position = new Vector3(60f, 0f, -10f);
            _system.PublishFrame(_cam);
            Assert.AreSame(away, _system.SlotCaster(0), "and it follows the camera");
        }

        [Test]
        public void ACasterInsideALampsRange_GetsAShadow_AndOneOutsideDoesNot()
        {
            Lamp(Vector2.zero, range: 9f);
            FakeCaster inside = Caster(new Vector2(3f, 0f));
            Caster(new Vector2(30f, 0f));

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount, "one pair is in range");
            Assert.AreSame(inside, _system.SlotCaster(0));
            Assert.AreEqual(1, EnabledSlots(), "one quad drawn, the rest pooled off");
        }

        [Test]
        public void ThePose_ReadsTheReachThePairingReads_NotTheBloom()
        {
            SceneLight lamp = Lamp(Vector2.zero, range: LightPresets.For(LightPresets.Kind.Lightpost).Range);
            lamp.ReachMetres = LightPresets.ReachMetres(LightPresets.Kind.Lightpost);
            FakeCaster caster = Caster(new Vector2(2f, 0f));

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount);
            Assert.AreSame(caster, _system.SlotCaster(0));
            Assert.IsTrue(_system.SlotRenderer(0).enabled);
            var block = new MaterialPropertyBlock();
            _system.SlotRenderer(0).GetPropertyBlock(block);
            Assert.Greater(block.GetColor(IdShadowColor).a, 0f,
                "A caster beyond the source bloom still stands in the ground the lamp lights.");

            Vector2 beyond = new Vector2(lamp.ReachMetres + 0.1f, 0f);
            Vector2 move = beyond - caster.State.Foot;
            caster.State.Foot = beyond;
            caster.State.RectMin += move;
            caster.State.RectMax += move;
            _system.PublishFrame(_cam);

            Assert.AreEqual(0, _system.ActiveShadowCount);
            Assert.AreEqual(0, EnabledSlots(), "Beyond the lit reach there is no shadow.");
        }

        [Test]
        public void ThePose_FallsBackToRange_WhenTheLampHasNoReach()
        {
            SceneLight lamp = Lamp(Vector2.zero, range: 9f);
            Assert.AreEqual(0f, lamp.ReachMetres, "The existing bare-lamp fixture has no separate reach.");
            FakeCaster caster = Caster(new Vector2(2f, 0f));

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount);
            Assert.AreSame(caster, _system.SlotCaster(0));
            Assert.IsTrue(_system.SlotRenderer(0).enabled);
            var block = new MaterialPropertyBlock();
            _system.SlotRenderer(0).GetPropertyBlock(block);
            float fallbackAlpha = block.GetColor(IdShadowColor).a;
            Assert.Greater(fallbackAlpha, 0f);

            lamp.ReachMetres = lamp.Range;
            _system.PublishFrame(_cam);
            _system.SlotRenderer(0).GetPropertyBlock(block);
            Assert.AreEqual(fallbackAlpha, block.GetColor(IdShadowColor).a,
                "An absent reach poses exactly like an explicit reach equal to the old range.");
        }

        [Test]
        public void AtNoon_TheLampsThrowNothing_TheNoonControl()
        {
            Lamp(Vector2.zero);
            Caster(new Vector2(3f, 0f));
            Shader.SetGlobalColor(IdDayNightTint, Color.white);   // a bright noon: the gate is shut

            _system.PublishFrame(_cam);

            Assert.AreEqual(0, _system.ActiveShadowCount, "the shadow gates with its lamp — nothing at noon");
            Assert.AreEqual(0, EnabledSlots());
        }

        [Test]
        public void AtStrengthZero_NothingIsDrawn_ThePassthrough()
        {
            Lamp(Vector2.zero);
            Caster(new Vector2(3f, 0f));
            _system.Profile.Strength = 0f;

            _system.PublishFrame(_cam);

            Assert.AreEqual(0, _system.ActiveShadowCount);
            Assert.AreEqual(0, EnabledSlots(), "strength 0 is today's frame: no quad is even enabled");
        }

        [Test]
        public void ALampThatOptsOut_OrIsDark_ThrowsNothing()
        {
            SceneLight lamp = Lamp(Vector2.zero);
            Caster(new Vector2(3f, 0f));

            lamp.CastsShadows = false;
            _system.PublishFrame(_cam);
            Assert.AreEqual(0, _system.ActiveShadowCount, "opted out");

            lamp.CastsShadows = true;
            lamp.Intensity = 0f;
            _system.PublishFrame(_cam);
            Assert.AreEqual(0, _system.ActiveShadowCount, "a dark lamp throws nothing");
        }

        [Test]
        public void ACasterOutsideTheCone_ThrowsNothing_EvenInsideTheRange()
        {
            Lamp(Vector2.zero, range: 9f, halfAngle: 26f, facing: Vector2.up);
            FakeCaster ahead = Caster(new Vector2(0f, 3f));
            Caster(new Vector2(3f, 0f));   // abeam: 90° off a 26° cone

            _system.PublishFrame(_cam);

            // Both are paired (the pairing is by range); only the one in the beam is DRAWN.
            Assert.AreEqual(1, EnabledSlots(), "the abeam caster is paired but its alpha is 0 — nothing drawn");
            int drawn = -1;
            for (int i = 0; i < _system.PoolSize; i++)
                if (_system.SlotRenderer(i).enabled) drawn = i;
            Assert.AreSame(ahead, _system.SlotCaster(drawn));
        }

        [Test]
        public void PastThePool_TheNearestPairsWin()
        {
            _system.Profile.MaxShadows = 3;
            Lamp(Vector2.zero, range: 20f);
            // Register FAR to NEAR so a system that kept the first three it saw would fail.
            FakeCaster c5 = Caster(new Vector2(5f, 0f));
            FakeCaster c4 = Caster(new Vector2(4f, 0f));
            FakeCaster c3 = Caster(new Vector2(3f, 0f));
            FakeCaster c2 = Caster(new Vector2(2f, 0f));
            FakeCaster c1 = Caster(new Vector2(1f, 0f));

            _system.PublishFrame(_cam);

            Assert.AreEqual(3, _system.PoolSize, "the pool is the profile's budget");
            Assert.AreEqual(3, _system.ActiveShadowCount, "saturates at the budget, never past it");
            Assert.AreSame(c1, _system.SlotCaster(0), "nearest first");
            Assert.AreSame(c2, _system.SlotCaster(1));
            Assert.AreSame(c3, _system.SlotCaster(2));
            Assert.IsNull(_system.SlotCaster(3));
            Assert.AreNotSame(c4, _system.SlotCaster(2));
            Assert.AreNotSame(c5, _system.SlotCaster(2));
        }

        /// <summary>
        /// <b>Ranked by strength, not distance.</b> A dim lamp right beside one caster and a bright lamp a
        /// few metres from another: with a pool of one, the bright lamp's pair wins, though it is farther.
        /// </summary>
        [Test]
        public void PastThePool_TheStrongestPairsWin_NotTheNearest()
        {
            _system.Profile.MaxShadows = 1;
            SceneLight dim = Lamp(Vector2.zero, range: 12f);
            dim.Intensity = 0.2f;
            Caster(new Vector2(1.5f, 0f));
            SceneLight bright = Lamp(new Vector2(40f, 0f), range: 12f);
            bright.Intensity = 2f;
            FakeCaster far = Caster(new Vector2(44f, 0f));

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount);
            Assert.AreSame(far, _system.SlotCaster(0), "the bright lamp's caster, four metres out, wins");
            Assert.AreSame(bright, _system.SlotLight(0));
            Assert.Greater(_system.GlobalCut, 0f, "and the dim pair is the cut");
            Assert.Less(_system.GlobalCut, _system.SlotScore(0));
        }

        /// <summary>
        /// <b>K per caster.</b> One caster among three lamps throws its strongest two shadows and the third
        /// lamp spends nothing; a second caster still gets its own. With K raised to 3 all three throw.
        /// </summary>
        [Test]
        public void ACasterThrowsItsStrongestKShadows_AndTheRestSpendNothing()
        {
            SceneLight a = Lamp(new Vector2(-3f, 0f), range: 12f);
            SceneLight b = Lamp(new Vector2(3f, 0f), range: 12f);
            SceneLight c = Lamp(new Vector2(0f, 6f), range: 12f);
            c.Intensity = 0.5f;
            FakeCaster figure = Caster(Vector2.zero);

            _system.PublishFrame(_cam);

            Assert.AreEqual(2, _system.ActiveShadowCount, "K = 2 by default");
            var lights = new List<SceneLight> { _system.SlotLight(0), _system.SlotLight(1) };
            CollectionAssert.AreEquivalent(new[] { a, b }, lights, "the two strong lamps throw him; the weak one does not");
            Assert.AreSame(figure, _system.SlotCaster(0));
            Assert.AreSame(figure, _system.SlotCaster(1));

            _system.Profile.MaxShadowsPerCaster = 3;
            _system.PublishFrame(_cam);
            Assert.AreEqual(3, _system.ActiveShadowCount, "K = 3: every lamp throws him");
            Assert.NotNull(c);
        }

        /// <summary>
        /// <b>The eased edge.</b> A pair barely stronger than the pair the pool turned away draws barely at
        /// all; a pair far above the cut draws in full. So the swap at the edge happens between two faint
        /// shadows, not by a full one vanishing.
        /// </summary>
        [Test]
        public void APairAtTheBudgetEdge_IsFaded_AndOneWellAboveIsNot()
        {
            _system.Profile.MaxShadows = 2;
            Lamp(Vector2.zero, range: 20f);
            Caster(new Vector2(0.1f, 0f));      // strong: more than a fade width above the cut
            Caster(new Vector2(6.0f, 0f));      // just above the cut
            Caster(new Vector2(6.1f, 0f));      // the cut

            _system.PublishFrame(_cam);

            Assert.AreEqual(2, _system.ActiveShadowCount);
            Assert.Greater(_system.GlobalCut, 0f);
            var block = new MaterialPropertyBlock();
            _system.SlotRenderer(0).GetPropertyBlock(block);
            float strongAlpha = block.GetColor(IdShadowColor).a;
            Assert.Greater(strongAlpha, 0f);
            Assert.AreEqual(_system.Profile.Strength * Mathf.Min(1f, _system.SlotScore(0) / 1.5f), strongAlpha, 1e-3f,
                "well above the cut: exactly the unfaded alpha");
            float edgeAlpha = 0f;
            if (_system.SlotRenderer(1).enabled)
            {
                _system.SlotRenderer(1).GetPropertyBlock(block);
                edgeAlpha = block.GetColor(IdShadowColor).a;
            }
            float unfaded = _system.Profile.Strength * (_system.SlotScore(1) / 1.5f);
            Assert.Less(edgeAlpha, 0.25f * unfaded, "a hair above the cut: faded nearly to nothing");
        }

        /// <summary>Rule 7: once the pool exists, a pairing tick and a pose allocate nothing.</summary>
        [Test]
        public void ThePairingAndThePose_AllocateNothing_OnceWarm()
        {
            for (int i = 0; i < 4; i++) Lamp(new Vector2(i * 5f, 0f), range: 12f);
            for (int i = 0; i < 200; i++) Caster(new Vector2((i % 20) * 1.1f, (i / 20) * 0.9f));
            _system.PublishFrame(_cam);
            _system.PublishFrame(_cam);

            Assert.Greater(_system.ActiveShadowCount, 0, "precondition: the pool is in use");
            Assert.That(() => { _system.PublishFrame(_cam, reselect: true); },
                Is.Not.AllocatingGCMemory(),
                "no per-frame allocation in the pairing or the pose");
        }

        [Test]
        public void UnregisteringTheLamp_ReleasesItsShadows()
        {
            SceneLight lamp = Lamp(Vector2.zero);
            Caster(new Vector2(3f, 0f));
            _system.PublishFrame(_cam);
            Assert.AreEqual(1, _system.ActiveShadowCount, "precondition");

            LampShadowSystem.UnregisterLight(lamp);
            _system.PublishFrame(_cam);
            Assert.AreEqual(0, _system.ActiveShadowCount, "a dead lamp must not leave a shadow lying on the ground");
            Assert.AreEqual(0, EnabledSlots());
        }

        [Test]
        public void RegisteringTwice_DoesNotDoubleTheShadow()
        {
            SceneLight lamp = Lamp(Vector2.zero);
            FakeCaster c = Caster(new Vector2(3f, 0f));
            LampShadowSystem.RegisterLight(lamp);
            LampShadowSystem.RegisterCaster(c);

            _system.PublishFrame(_cam);
            Assert.AreEqual(1, _system.ActiveShadowCount, "one lamp, one caster, one shadow");
        }

        // ---- the quad: where it sorts, where it sits ------------------------------------------------

        [Test]
        public void TheShadowQuad_SortsAtTheCeiling_AndSitsNearerThanAGlowQuad()
        {
            Lamp(Vector2.zero);
            Caster(new Vector2(3f, 0f));
            _system.PublishFrame(_cam);

            MeshRenderer mr = _system.SlotRenderer(0);
            Assert.IsTrue(mr.enabled);
            Assert.AreEqual(SceneLight.MaxSortingOrder, mr.sortingOrder,
                "the shadow draws at the same ceiling order as the glow it darkens");
            Assert.Greater(mr.sortingOrder, 0, "and it fits in the 16-bit field — no wrap");
            Assert.AreEqual(SceneLight.MaxSortingOrder, mr.GetComponent<SortingGroup>().sortingOrder);

            float expected = LampShadowSystem.PinnedDepth(_cam);
            Assert.AreEqual(expected, mr.transform.position.z, 1e-5f, "pinned in front of the camera");
            float glowZ = LightMath.CameraDepthZ(_cam.transform.position.z, _cam.transform.forward.z,
                                                _cam.nearClipPlane, SceneLight.DefaultCameraDepthOffset);
            Assert.Less(mr.transform.position.z, glowZ, "nearer than a light quad, so it draws after the glow");
        }

        [Test]
        public void TheShadowQuad_CoversTheShearedSilhouette_AndCarriesTheLampsAlphaAtTheFeet()
        {
            SceneLight lamp = Lamp(new Vector2(-3f, 0f));
            FakeCaster c = Caster(new Vector2(0f, 0f), width: 0.5f, height: 2f);
            _system.PublishFrame(_cam);

            MeshRenderer mr = _system.SlotRenderer(0);
            LampShadowProfile p = _system.Profile;
            // Predict from the same maths: the shadow runs +x, so the quad must reach past the caster's own rect.
            Vector2 foot = LampShadowMath.SnapToPixels(c.State.Foot, p.PixelsPerUnit);
            Vector2 dir = LampShadowMath.ShadowDirection(lamp.WorldOrigin, foot, Vector2.down);
            float len = LampShadowMath.ShadowLengthMultiple(
                LampShadowMath.LampElevation(lamp.LampHeightMeters, 3f, p.MinLampHeightMeters),
                p.LengthAtNoon, p.LengthAtHorizon, p.MaxLength);
            LampShadowMath.ShearedBounds(c.State.RectMin, c.State.RectMax, foot, dir, len, out Vector2 bmin, out Vector2 bmax);

            Vector3 pos = mr.transform.position;
            Vector3 scale = mr.transform.localScale;
            Assert.LessOrEqual(pos.x, bmin.x + 1e-4f);
            Assert.GreaterOrEqual(pos.x + scale.x, bmax.x - 1e-4f);
            Assert.LessOrEqual(pos.y, bmin.y + 1e-4f);
            Assert.GreaterOrEqual(pos.y + scale.y, bmax.y - 1e-4f);
            Assert.Greater(bmax.x, c.State.RectMax.x + 1f, "the rake genuinely extends past the caster");

            var mpb = new MaterialPropertyBlock();
            mr.GetPropertyBlock(mpb);
            float alpha = mpb.GetColor(IdShadowColor).a;
            float shape = LampShadowMath.LampShapeAtFoot(lamp.WorldOrigin, lamp.BeamDirection, lamp.Range, 180f,
                                                         lamp.AngularSoftness, lamp.EdgeSoftness, foot);
            Assert.AreEqual(p.Strength * shape, alpha, 1e-4f,
                "alpha = strength × the lamp's own falloff at the feet (the gate is fully open at 02:00)");
            Assert.Greater(alpha, 0f);
            Assert.Less(alpha, p.Strength, "three metres out, the radial falloff has already taken some");
        }

        // ---- casters -------------------------------------------------------------------------------

        [Test]
        public void ASpriteShadowCaster_PublishesItsCellRectItsFeetAndItsSheet()
        {
            var tex = new Texture2D(16, 96, TextureFormat.RGBA32, false);
            _spawned.Add(tex);
            // The second row of a two-row sheet, pivot a tenth of the way up — the shape every caster in production is.
            var sprite = Sprite.Create(tex, new Rect(0f, 48f, 16f, 48f), new Vector2(0.5f, 0.1f), 32f);
            _spawned.Add(sprite);

            var go = new GameObject("post");
            _spawned.Add(go);
            go.transform.position = new Vector3(4f, 2f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            var caster = go.AddComponent<SpriteShadow>();

            Assert.IsTrue(caster.TryGetLampShadowCaster(out LampShadowCasterState s));
            Assert.AreEqual(4f, s.Foot.x, 1e-5f);
            Assert.AreEqual(2f, s.Foot.y, 1e-5f, "the feet are the pivot (foot offset 0)");
            Assert.AreEqual(4f - 0.25f, s.RectMin.x, 1e-5f);
            Assert.AreEqual(2f - 4.8f / 32f, s.RectMin.y, 1e-5f, "the cell hangs 4.8 px below the pivot");
            Assert.AreEqual(4f + 0.25f, s.RectMax.x, 1e-5f);
            Assert.AreEqual(s.RectMin.y + 1.5f, s.RectMax.y, 1e-5f);
            Assert.AreSame(tex, s.Sheet);
            Assert.AreEqual(new Vector4(0f, 0.5f, 1f, 0.5f), s.UvRect, "the second row's uv");
            Assert.IsFalse(s.IsHull);
        }

        [Test]
        public void AMeshHull_IsACasterWithTheHullMaterial_AndHandsItsIdsToTheShader()
        {
            var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(DoryMeshPath);
            Assert.IsNotNull(def, "the dory's hull mesh def must exist");

            var host = new GameObject("dory");
            _spawned.Add(host);
            var hull = host.AddComponent<IsoFacetHullRenderer>();   // [ExecuteAlways]: OnEnable registers her id
            hull.Configure(IsoFacetHullPresentationService.ToSetup(def));
            hull.ApplyPose();
            Assert.Greater(hull.HullId, 0, "precondition: she holds a facet id");

            HullLampShadowCaster caster = HullLampShadowCaster.Fit(host);
            Assert.AreSame(caster, HullLampShadowCaster.Fit(host), "Fit is idempotent");
            LampShadowSystem.RegisterCaster(caster);

            Assert.IsTrue(caster.TryGetLampShadowCaster(out LampShadowCasterState s));
            Assert.IsTrue(s.IsHull);
            Assert.Greater(s.RectMax.x - s.RectMin.x, 1f, "her overlay quad is the cell, metres wide");
            Assert.Greater(s.RectMax.y - s.RectMin.y, 1f);
            Assert.AreEqual(0f, s.Foot.x, 1e-4f, "her feet are her waterline pivot at the root");
            Assert.AreEqual(0f, s.Foot.y, 1e-4f);

            Lamp(new Vector2(-4f, 0f), range: 12f);
            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount);
            Assert.IsTrue(_system.SlotIsHull(0), "a hull draws with the screen-texture variant");
            Assert.AreEqual(LampShadowSystem.HullMaterialPath, _system.SlotRenderer(0).sharedMaterial.name);

            var mpb = new MaterialPropertyBlock();
            _system.SlotRenderer(0).GetPropertyBlock(mpb);
            Vector4 ids = mpb.GetVector(IdHullIds);
            Assert.AreEqual(hull.HullId / 255f, ids.x, 1e-6f, "her id, over 255, as the overlay shader reads it");
            Assert.AreEqual(hull.ForeHullId / 255f, ids.y, 1e-6f);
            Assert.AreEqual(IsoFacetHullRenderer.DeckOccupantSlots, ids.z, 1e-6f);
        }

        [Test]
        public void ThePresentationService_FitsAHullCasterWhereItFitsHerLamps()
        {
            var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(DoryMeshPath);
            Assert.IsNotNull(def);
            var host = new GameObject("dory-installed");
            _spawned.Add(host);

            var service = new IsoFacetHullPresentationService();
            Assert.IsNotNull(service.Install(host, def), "the dory installs as a mesh hull");
            Assert.IsNotNull(host.GetComponent<HullLampShadowCaster>(),
                "every mesh hull the service builds throws — boats cast (owner ruling 2026-08-05)");
        }

        [Test]
        public void ThePresentationService_TakesTheCasterWithTheRendererItRemoves()
        {
            var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(DoryMeshPath);
            Assert.IsNotNull(def);
            var host = new GameObject("dory-removed");
            _spawned.Add(host);

            var service = new IsoFacetHullPresentationService();
            Assert.IsNotNull(service.Install(host, def));
            Assert.IsNotNull(host.GetComponent<HullLampShadowCaster>(), "precondition: she casts");

            service.Remove(host);
            Assert.IsNull(host.GetComponent<HullLampShadowCaster>(),
                "a host sent back to the sprite path has no id block to cast with — the caster leaves with the renderer");
        }

        /// <summary>
        /// <b>The owner's dial is an ASSET, and the asset is the shipped numbers.</b> Rule 6: the tunables live
        /// where the owner can edit them, and <c>Resources/LampShadowProfile.asset</c> is what
        /// <see cref="LampShadowSystem"/> loads at <see cref="LampShadowSystem.ProfileResourcePath"/>. This
        /// holds that asset to the code defaults value by value (the GameConfigAssetCoverage pattern), so a
        /// stale asset — a field added to the code and never written to the file, or a value that drifted —
        /// reddens here rather than silently shipping a different look from the one the tests describe.
        /// </summary>
        [Test]
        public void TheShippedProfileAsset_LoadsFromResources_AndCarriesTheCodeDefaults()
        {
            var asset = Resources.Load<LampShadowProfile>(LampShadowSystem.ProfileResourcePath);
            Assert.IsNotNull(asset,
                $"Resources/{LampShadowSystem.ProfileResourcePath}.asset is missing — the owner has no dial " +
                "for Strength or the length curve, and the system is running on the code defaults instead");

            var code = LampShadowProfile.CreateDefault();
            _spawned.Add(code);
            Assert.AreEqual(code.Strength, asset.Strength, 1e-6f, "Strength");
            Assert.AreEqual(code.ShadowColor, asset.ShadowColor, "ShadowColor");
            Assert.AreEqual(code.MaxShadows, asset.MaxShadows, "MaxShadows");
            Assert.AreEqual(code.MaxShadowsPerCaster, asset.MaxShadowsPerCaster, "MaxShadowsPerCaster");
            Assert.AreEqual(code.BudgetFadeWidth, asset.BudgetFadeWidth, 1e-6f, "BudgetFadeWidth");
            Assert.AreEqual(code.RefreshHz, asset.RefreshHz, 1e-6f, "RefreshHz");
            Assert.AreEqual(code.GroundArtBelowFootFraction, asset.GroundArtBelowFootFraction, 1e-6f, "GroundArtBelowFootFraction");
            Assert.AreEqual(code.LengthAtNoon, asset.LengthAtNoon, 1e-6f, "LengthAtNoon");
            Assert.AreEqual(code.LengthAtHorizon, asset.LengthAtHorizon, 1e-6f, "LengthAtHorizon");
            Assert.AreEqual(code.MaxLength, asset.MaxLength, 1e-6f, "MaxLength");
            Assert.AreEqual(code.MinLampHeightMeters, asset.MinLampHeightMeters, 1e-6f, "MinLampHeightMeters");
            Assert.AreEqual(code.MinShearDenominator, asset.MinShearDenominator, 1e-6f, "MinShearDenominator");
            Assert.AreEqual(code.PixelSnap, asset.PixelSnap, "PixelSnap");
            Assert.AreEqual(code.PixelsPerUnit, asset.PixelsPerUnit, 1e-6f, "PixelsPerUnit");

            // And the FILE carries every serialized field the code declares, and none the code no longer
            // does — a key missing from the YAML deserialises to the C# default and would pass the value
            // checks above by accident only while the two happen to agree.
            string path = AssetDatabase.GetAssetPath(asset);
            string yaml = System.IO.File.ReadAllText(path);
            var declared = new List<string>();
            foreach (var f in typeof(LampShadowProfile).GetFields(
                         System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                if (f.GetCustomAttributes(typeof(SerializeField), true).Length > 0) declared.Add(f.Name);
            Assert.Greater(declared.Count, 5, "the profile declares its tunables as serialized fields");
            foreach (string name in declared)
                StringAssert.Contains("\n  " + name + ":", yaml, $"{path} does not carry '{name}' — the asset is behind the code");
            foreach (System.Text.RegularExpressions.Match m in
                     System.Text.RegularExpressions.Regex.Matches(yaml, @"(?m)^  (_[A-Za-z0-9]+):"))
                Assert.Contains(m.Groups[1].Value, declared, $"{path} carries '{m.Groups[1].Value}', which the code no longer declares");
        }

        [Test]
        public void TheCodeDefaults_AreTheShippedNumbers()
        {
            var p = LampShadowProfile.CreateDefault();
            _spawned.Add(p);
            Assert.AreEqual(0.8f, p.Strength, 1e-6f);
            Assert.AreEqual(48, p.MaxShadows, "the pool, N (2026-11-25 shadow design)");
            Assert.AreEqual(2, p.MaxShadowsPerCaster, "K per caster");
            Assert.AreEqual(0.5f, p.BudgetFadeWidth, 1e-6f);
            Assert.AreEqual(10f, p.RefreshHz, 1e-6f);
            Assert.AreEqual(0.5f, p.GroundArtBelowFootFraction, 1e-6f);
            Assert.AreEqual(0.35f, p.LengthAtNoon, 1e-6f);
            Assert.AreEqual(5f, p.LengthAtHorizon, 1e-6f);
            Assert.AreEqual(7f, p.MaxLength, 1e-6f);
            Assert.AreEqual(0.5f, p.MinLampHeightMeters, 1e-6f);
            Assert.IsTrue(p.PixelSnap);
            Assert.AreEqual(32f, p.PixelsPerUnit, 1e-6f);
        }

        /// <summary>
        /// <b>⭐ THE CARRIER RULE.</b> A lamp POST carries its light and its own sun-shadow caster on ONE
        /// GameObject, which no other object in the game does — so its lamp-to-feet distance is just the
        /// light's origin offset, the smallest anywhere, and <see cref="LampShadowSystem"/> would sort it
        /// to the very front of the nearest-N pool. Every post would then spend a pooled quad throwing a
        /// stub of itself at its own foot, and the bollard four metres away — the thing the lamp was put
        /// there to reveal — would be crowded out of the budget.
        ///
        /// <para>Driven at a pool of ONE so the crowding is the assertion, not a detail: with the rule the
        /// single slot goes to the bollard, and the post's self-pair never enters the sort at all.</para>
        /// </summary>
        [Test]
        public void ALampNeverThrowsTheSilhouetteOfTheCasterItIsMountedOn_TheCarrierRule()
        {
            _system.Profile.MaxShadows = 1;   // the pool is sized inside PublishFrame

            // The post: one GameObject carrying BOTH the lamp and the caster, the way LampPosts builds it.
            var tex = new Texture2D(16, 96, TextureFormat.RGBA32, false);
            _spawned.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, 16f, 96f), new Vector2(0.5f, 0f), 32f);
            _spawned.Add(sprite);

            var post = new GameObject("lampPost");
            _spawned.Add(post);
            post.transform.position = Vector3.zero;
            post.AddComponent<SpriteRenderer>().sprite = sprite;
            var light = post.AddComponent<SceneLight>();
            light.Shape = SceneLight.LightShape.Radial;
            light.ConeHalfAngle = 180f;
            light.Range = 9f;
            light.Intensity = 1.5f;
            light.OriginOffset = new Vector2(0f, -0.2f);      // the Lightpost preset's own offset
            LampShadowSystem.RegisterLight(light);
            var self = post.AddComponent<SpriteShadow>();
            LampShadowSystem.RegisterCaster(self);

            // What the lamp is FOR: something else, four metres away and therefore much further from the
            // lamp than the post is from itself.
            FakeCaster bollard = Caster(new Vector2(4f, 0f));

            Assert.IsTrue(self.TryGetLampShadowCaster(out LampShadowCasterState mine),
                "the post really is a valid caster — the rule has to exclude it, not rely on it failing");
            Assert.Less((mine.Foot - light.WorldOrigin).sqrMagnitude, 1f,
                "and it really is the nearest thing to its own lamp, which is why it would win the sort");

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount, "the one slot is spent");
            Assert.AreSame(bollard, _system.SlotCaster(0),
                "and it is spent on the bollard, not on the post throwing a stub of itself at its own foot");
        }

        /// <summary>
        /// The rule is about the CARRIER, not about being close: a caster standing right beside a lamp on
        /// its own GameObject still throws. Without this the "fix" could have been a minimum-distance
        /// cutoff, which would have silently stopped a crate against a post from casting at all.
        /// </summary>
        [Test]
        public void ACasterBesideALampButNotOnIt_StillThrows()
        {
            SceneLight lamp = Lamp(Vector2.zero, range: 9f);
            FakeCaster hardUpAgainstIt = Caster(new Vector2(0.2f, 0f));

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount);
            Assert.AreSame(hardUpAgainstIt, _system.SlotCaster(0),
                "proximity is not the rule; sharing a GameObject with the lamp is");
            Assert.NotNull(lamp);
        }

        /// <summary>
        /// <b>⭐ THE CARRIER IS THE NEAREST CASTER AT OR ABOVE THE LAMP — the walker's mounting.</b>
        ///
        /// <para>PR 2's rule compared the light's own GameObject and stopped, which is right for a lamp
        /// POST: post, light and sun-shadow all sit on one object. The walker does not work that way. Her
        /// headlamp hangs off a CHILD so it can turn with her face while she does not, and her
        /// <c>SpriteShadow</c> is on her root — so an exact compare sees two different transforms, decides
        /// the lamp is mounted on nothing, and lets her throw her own silhouette down her own beam from a
        /// lamp-to-feet distance of centimetres. Being the nearest pair in the sort, she would win a slot
        /// off the tree in front of her every frame.</para>
        ///
        /// <para>Driven at a pool of ONE, so the crowding is the assertion and not a detail.</para>
        /// </summary>
        [Test]
        public void ALampOnAChildOfItsCarrier_StillDoesNotThrowIt_TheWalkersMounting()
        {
            _system.Profile.MaxShadows = 1;

            var tex = new Texture2D(16, 96, TextureFormat.RGBA32, false);
            _spawned.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, 16f, 96f), new Vector2(0.5f, 0f), 32f);
            _spawned.Add(sprite);

            // Her: the caster is on the ROOT, the way PlayerShadowInstaller puts it there.
            var walker = new GameObject("walker");
            _spawned.Add(walker);
            walker.transform.position = Vector3.zero;
            walker.AddComponent<SpriteRenderer>().sprite = sprite;
            var herShadow = walker.AddComponent<SpriteShadow>();
            LampShadowSystem.RegisterCaster(herShadow);

            // Her headlamp: a CHILD, so it can be aimed without turning her.
            var brow = new GameObject("headlamp");
            _spawned.Add(brow);
            brow.transform.SetParent(walker.transform, worldPositionStays: false);
            var light = brow.AddComponent<SceneLight>();
            light.Shape = SceneLight.LightShape.Radial;
            light.ConeHalfAngle = 180f;
            light.Range = 9f;
            light.Intensity = 1.5f;
            LampShadowSystem.RegisterLight(light);

            // What the beam is FOR: a trunk four metres away, much further from the lamp than she is.
            FakeCaster tree = Caster(new Vector2(4f, 0f));

            Assert.IsTrue(herShadow.TryGetLampShadowCaster(out LampShadowCasterState mine),
                "she really is a valid caster — the rule has to exclude her, not rely on her failing");
            Assert.Less((mine.Foot - light.WorldOrigin).sqrMagnitude, 1f,
                "and she really is the nearest thing to her own lamp, which is why she would win the sort");

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount, "the one slot is spent");
            Assert.AreSame(tree, _system.SlotCaster(0),
                "and it is spent on the tree, not on her throwing her own silhouette down her own beam");
        }

        /// <summary>
        /// <b>What hangs under the carrier is the carrier too.</b> His silhouette mask is a caster of its own on
        /// a CHILD of his body; the walk up from the lamp stops at his root and an exact compare against it let
        /// the mask through, so his headlamp threw his own outline down its beam: the dark wedge beside the
        /// pool when he faced north (2026-11-25). Pool of ONE, so the crowding is the assertion.
        /// </summary>
        [Test]
        public void ACasterUnderTheCarrier_IsNotThrownByItsLamp_HisSilhouetteMask()
        {
            _system.Profile.MaxShadows = 1;

            var tex = new Texture2D(16, 96, TextureFormat.RGBA32, false);
            _spawned.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, 16f, 96f), new Vector2(0.5f, 0f), 32f);
            _spawned.Add(sprite);

            var walker = new GameObject("walker");
            _spawned.Add(walker);
            walker.transform.position = Vector3.zero;
            walker.AddComponent<SpriteRenderer>().sprite = sprite;
            LampShadowSystem.RegisterCaster(walker.AddComponent<SpriteShadow>());

            var mask = new GameObject("HHSilhouetteMask");
            _spawned.Add(mask);
            mask.transform.SetParent(walker.transform, worldPositionStays: false);
            mask.AddComponent<SpriteRenderer>().sprite = sprite;
            var maskShadow = mask.AddComponent<SpriteShadow>();
            LampShadowSystem.RegisterCaster(maskShadow);

            var brow = new GameObject("headlamp");
            _spawned.Add(brow);
            brow.transform.SetParent(walker.transform, worldPositionStays: false);
            var light = brow.AddComponent<SceneLight>();
            light.Shape = SceneLight.LightShape.Radial;
            light.ConeHalfAngle = 180f;
            light.Range = 9f;
            light.Intensity = 1.5f;
            LampShadowSystem.RegisterLight(light);

            FakeCaster tree = Caster(new Vector2(4f, 0f));

            Assert.IsTrue(maskShadow.TryGetLampShadowCaster(out LampShadowCasterState m),
                "the mask really is a valid caster — the rule has to exclude it, not rely on it failing");
            Assert.Less((m.Foot - light.WorldOrigin).sqrMagnitude, 1f, "and it is nearer the lamp than the tree");

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount, "the one slot is spent");
            Assert.AreSame(tree, _system.SlotCaster(0), "on the tree, not on his own outline from under his body");
        }

        /// <summary>
        /// <b>Art lying on the ground throws no lamp shadow.</b> The cannery's trolley line is drawn from a pivot
        /// at its north end with nine metres of track down the screen below it; paired with the headlamp it folded
        /// that track back across the pool as a dark wedge. A standing caster (feet at its bottom) still throws,
        /// and a dial of 1 restores the old pairing.
        /// </summary>
        [Test]
        public void ArtLyingOnTheGround_ThrowsNoLampShadow_StandingArtStillDoes()
        {
            Lamp(Vector2.zero, range: 12f);
            FakeCaster track = Caster(new Vector2(0f, 3f));
            track.State.RectMin = new Vector2(0f, -6f);    // 9 m drawn below its feet, 0.5 m above
            track.State.RectMax = new Vector2(8f, 3.5f);
            FakeCaster post = Caster(new Vector2(4f, 0f));

            Assert.IsTrue(LampShadowMath.LiesOnTheGround(track.State, 0.5f), "the track lies on the ground");
            Assert.IsFalse(LampShadowMath.LiesOnTheGround(post.State, 0.5f), "the post stands");
            Assert.IsFalse(LampShadowMath.LiesOnTheGround(track.State, 1f), "1 never skips");

            _system.PublishFrame(_cam);
            Assert.AreEqual(1, _system.ActiveShadowCount, "only the standing caster is paired");
            Assert.AreSame(post, _system.SlotCaster(0));

            _system.Profile.GroundArtBelowFootFraction = 1f;
            _system.PublishFrame(_cam);
            Assert.AreEqual(2, _system.ActiveShadowCount, "the dial at 1 pairs the track again");
        }

        /// <summary>
        /// <b>The carrier walk is BOUNDED at the first caster, and this is the trap it avoids.</b> Every
        /// placed lamp in the game is parented under plain grouping objects — <c>NineMileCreekDressing</c>
        /// and its <c>Lamps</c> child, the region root above those. A walk that climbed to the scene root
        /// looking for "the thing this is mounted on" would find whatever happens to be up there, and if
        /// anything above a lamp were ever a caster, EVERY caster beneath it would silently stop throwing
        /// from that lamp. Nothing would error; the harbour would just quietly lose its shadows.
        ///
        /// <para>So: a lamp under two plain parents, with nothing above it that casts, throws everything —
        /// exactly as it did before the walk existed.</para>
        /// </summary>
        [Test]
        public void ALampUnderPlainGroupingObjects_StillThrowsEverything_TheWalkIsBounded()
        {
            var region = new GameObject("NineMileCreekDressing");
            _spawned.Add(region);
            var group = new GameObject("Lamps");
            _spawned.Add(group);
            group.transform.SetParent(region.transform, worldPositionStays: false);

            var post = new GameObject("lamp");
            _spawned.Add(post);
            post.transform.SetParent(group.transform, worldPositionStays: false);
            var light = post.AddComponent<SceneLight>();
            light.Shape = SceneLight.LightShape.Radial;
            light.ConeHalfAngle = 180f;
            light.Range = 9f;
            light.Intensity = 1.5f;
            LampShadowSystem.RegisterLight(light);

            FakeCaster bollard = Caster(new Vector2(2f, 0f));

            _system.PublishFrame(_cam);

            Assert.AreEqual(1, _system.ActiveShadowCount,
                "nothing above this lamp casts, so the walk finds no carrier and excludes nobody");
            Assert.AreSame(bollard, _system.SlotCaster(0));
        }

    }
}
