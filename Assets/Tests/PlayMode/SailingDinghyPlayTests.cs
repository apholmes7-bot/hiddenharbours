using System.Collections;
using System.Collections.Generic;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The shipped sailing dinghy sailed by her own physics on flat water: her pace against her polar, a
    /// tack, a gybe, and the way out of irons. Her drawn sail, heel and helm side ride along on the same
    /// hull, so what is asserted is what the player sees.
    /// </summary>
    public class SailingDinghyPlayTests
    {
        const string HullPath = "Assets/_Project/Data/Boats/SailingDinghy.asset";
        static readonly Vector2 PlayersHullCapsule = new Vector2(1.7f, 4.0f);

        readonly List<Object> _spawned = new List<Object>();

        sealed class GlassSea : IEnvironmentService
        {
            public Vector2 Wind;
            public int WorldSeed => 0;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(Wind, Vector2.zero, tideHeight: 0f,
                HiddenHarbours.Core.SeaState.Calm, visibility: 1f, seaState01: 0f);
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        [SetUp]
        public void SetUp() => GameServices.Reset();

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            GameServices.Reset();
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

#if UNITY_EDITOR
        BoatController _boat;
        SailMeshLayer _sail;
        Rigidbody2D _body;

        float Heading => BoatKinematics.BearingDegrees(_boat.transform.up);
        float WayKn => SailDrive.ToKnots(Vector2.Dot(_body.linearVelocity, _boat.transform.up));

        /// <summary>Wind from compass north; she lies on <paramref name="headingDeg"/> with nobody's way on.</summary>
        IEnumerator Launch(float headingDeg, float windKn)
        {
            GameServices.Environment = new GlassSea { Wind = Vector2.down * SailDrive.ToMetresPerSecond(windKn) };
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(HullPath);
            Assert.IsNotNull(hull, HullPath);
            var go = new GameObject("dinghy");
            _spawned.Add(go);
            go.transform.rotation = Quaternion.Euler(0f, 0f, -headingDeg);
            _boat = go.AddComponent<BoatController>();
            var capsule = go.GetComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = PlayersHullCapsule;
            _body = go.GetComponent<Rigidbody2D>();
            yield return null;
            _boat.SetHull(hull);
            BoatHullSkinner.Apply(go, hull.Visual, _boat);
            GameServices.Helm.SetPilotedHull(_boat);
            yield return null;
            _sail = go.GetComponentInChildren<SailMeshLayer>();
            Assert.IsNotNull(_sail, "her sail is wired by the same road as every hull's fittings");
            Assert.IsTrue(_sail.IsWired);
        }

        IEnumerator Sail(float seconds, float helm = 0f)
        {
            _boat.SetControl(0f, helm);
            int steps = Mathf.RoundToInt(seconds / Time.fixedDeltaTime);
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
        }

        /// <summary>A plain helmsman: helm in proportion to the heading left to turn.</summary>
        IEnumerator Steer(float toHeading, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Time.fixedDeltaTime);
            for (int i = 0; i < steps; i++)
            {
                _boat.SetControl(0f, Mathf.Clamp(Mathf.DeltaAngle(Heading, toHeading) / 20f, -1f, 1f));
                yield return new WaitForFixedUpdate();
            }
        }

        [UnityTest]
        public IEnumerator SheSettlesOnHerPolar_AtFiveTenAndFifteenKnots()
        {
            Time.timeScale = 8f;
            var offPace = new StringBuilder();
            var table = new StringBuilder("[dinghy] speed in knots by true wind and heading off it\n");
            foreach (float wind in new[] { 5f, 10f, 15f })
                foreach (float off in new[] { 50f, 60f, 90f, 120f, 150f, 180f })
                {
                    yield return Launch(off, wind);
                    yield return Steer(off, 25f);
                    float target = SailDrive.TargetSpeedKn(_boat.Hull.SailPolar, off, wind, _boat.Hull.NoGoTrueWindDeg);
                    table.AppendLine($"wind {wind} kn, {off} deg: {WayKn:0.00} (polar {target:0.00}), boom {_sail.Drawn.BoomDegrees:0}, " +
                                     $"heel {_sail.Drawn.HeelDegrees:0.0}, fill {_sail.Drawn.Fill:0.00}, luff {_sail.Drawn.Luff:0.00}");
                    if (Mathf.Abs(target - WayKn) > 0.15f * target)
                        offPace.AppendLine($"wind {wind}, {off} degrees off it: {WayKn:0.00} kn, polar {target:0.00}");
                    Assert.LessOrEqual(Mathf.Abs(_sail.Drawn.HeelDegrees), _boat.Hull.Visual.SailRig.HeelMaxDegrees + 0.01f);
                    if (off < 175f)
                    {
                        // Wind from the north, sailing east of it: over the port bow, so the sail is to starboard.
                        Assert.Greater(_sail.Drawn.BoomDegrees, 0f, "the boom lies to leeward");
                        Assert.GreaterOrEqual(_sail.Drawn.HeelDegrees, 0f, "and she leans to leeward");
                        Assert.Less(_sail.HelmSide, 0f, "with the helm on the windward side");
                    }
                    Object.DestroyImmediate(_boat.gameObject);
                }
            Debug.Log(table.ToString());
            Assert.IsEmpty(offPace.ToString(), table.ToString());
        }

        [UnityTest]
        public IEnumerator PuttingTheHelmDown_TacksHer_AndTheSailAndHelmsmanChangeSide()
        {
            foreach (float wind in new[] { 6f, 12f })
            {
                yield return Launch(50f, wind);
                yield return Steer(50f, 8f);
                float before = WayKn, t = 0f, slowest = before;
                Assert.Greater(_sail.Drawn.BoomDegrees, 0f);
                _boat.SetControl(0f, -1f);
                while (Mathf.DeltaAngle(0f, Heading) > -50f && t < 15f)
                {
                    yield return new WaitForFixedUpdate();
                    t += Time.fixedDeltaTime;
                    slowest = Mathf.Min(slowest, WayKn);
                }
                Debug.Log($"[dinghy] tack at {wind} kn: 100 degrees in {t:0.0} s, {before:0.0} kn down to {slowest:0.0}");
                Assert.Less(t, 8f, $"at {wind} knots she must come about");
                Assert.Less(slowest, before * 0.95f, "going through the wind costs her way");
                yield return Steer(-50f, 5f);
                Assert.Less(_sail.Drawn.BoomDegrees, 0f, "the sail has gone across");
                Assert.Greater(_sail.HelmSide, 0f, "and so has the helm");
                Assert.Less(_sail.Drawn.HeelDegrees, 0f);
                Object.DestroyImmediate(_boat.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator BearingAwayThroughDeadDownwind_GybesHer()
        {
            yield return Launch(150f, 10f);
            yield return Steer(150f, 8f);
            Assert.Greater(_sail.Drawn.BoomDegrees, 30f);
            float t = 0f, slowest = WayKn;
            _boat.SetControl(0f, 1f);
            while (Mathf.DeltaAngle(150f, Heading) < 60f && t < 15f)
            {
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
                slowest = Mathf.Min(slowest, WayKn);
            }
            Debug.Log($"[dinghy] gybe at 10 kn: 60 degrees in {t:0.0} s, slowest {slowest:0.0} kn");
            Assert.Less(t, 8f);
            yield return Steer(210f, 4f);
            Assert.Less(_sail.Drawn.BoomDegrees, -30f, "the boom has gone right across");
            Assert.Greater(WayKn, 2f, "a gybe never stops her");
        }

        [UnityTest]
        public IEnumerator HeadToWind_SheStops_AndTheHelmAlwaysGetsHerOut()
        {
            foreach (float wind in new[] { 5f, 15f })
                foreach (float helm in new[] { -1f, 1f })
                {
                    // She is luffed up from a close reach and held head to wind: left alone she falls off by herself.
                    yield return Launch(60f, wind);
                    yield return Steer(60f, 8f);
                    Assert.Greater(WayKn, 1.5f, "harness: she is sailing");
                    yield return Steer(0f, 9f);
                    Assert.Less(Mathf.Abs(WayKn), 0.5f, "head to wind she makes no way");
                    Assert.Greater(_sail.Drawn.Luff, 0.8f, "and her sail flogs");
                    float t = 0f;
                    _boat.SetControl(0f, helm);
                    while (Mathf.Abs(Mathf.DeltaAngle(0f, Heading)) < 60f && t < 30f)
                    {
                        yield return new WaitForFixedUpdate();
                        t += Time.fixedDeltaTime;
                    }
                    Debug.Log($"[dinghy] out of irons at {wind} kn with helm {helm}: {t:0.0} s, heading {Heading:0}");
                    Assert.Less(t, 15f, $"stuck in irons at {wind} knots");
                    Assert.AreEqual(Mathf.Sign(helm), Mathf.Sign(Mathf.DeltaAngle(0f, Heading)), "she pays off the way she is steered");
                    yield return Steer(helm * 70f, 10f);
                    Assert.Greater(WayKn, 1.5f, "and gathers way");
                    Object.DestroyImmediate(_boat.gameObject);
                }
        }

        [UnityTest]
        public IEnumerator HerSailThrowsAShadowWithHerMast_AndNoOtherFittingDoes()
        {
            Vector4 sun = Shader.GetGlobalVector("_SunDir");
            float height = Shader.GetGlobalFloat("_SunElevation"), strength = Shader.GetGlobalFloat("_ShadowStrength");
            try
            {
                yield return Launch(90f, 12f);
                Shader.SetGlobalVector("_SunDir", new Vector4(0.7f, 0.7f, 0f, 0f));
                Shader.SetGlobalFloat("_SunElevation", 0.5f);
                Shader.SetGlobalFloat("_ShadowStrength", 1f);
                yield return Sail(3f);
                var caster = _boat.GetComponentInChildren<HullSunShadowCaster>();
                Assert.IsNotNull(caster);
                caster.Tick();
                if (!caster.ShadowRenderer.enabled) Assert.Ignore("this machine draws no hull, so it throws no shadow");
                foreach (var fitting in _boat.GetComponentsInChildren<IsoFacetPropRenderer>())
                    Assert.AreEqual(fitting.gameObject.name == BoatHullSkinner.SailChildName, fitting.CastsSunShadow, fitting.gameObject.name);
                MeshRenderer sail = caster.FittingShadowRenderer;
                Assert.IsNotNull(sail);
                Assert.IsTrue(sail.enabled);
                Assert.AreSame(caster.ShadowRenderer.sharedMaterial, sail.sharedMaterial, "in the hull's own shade");
                Assert.Greater(sail.GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);
                Shader.SetGlobalFloat("_SunElevation", 0f);
                caster.Tick();
                Assert.IsFalse(sail.enabled, "no sun, no shadow");
            }
            finally
            {
                Shader.SetGlobalVector("_SunDir", sun);
                Shader.SetGlobalFloat("_SunElevation", height);
                Shader.SetGlobalFloat("_ShadowStrength", strength);
            }
        }

        [UnityTest]
        public IEnumerator LayingTheSail_AllocatesNothing()
        {
            yield return Launch(90f, 12f);
            yield return Sail(1f);
            _sail.Step(0.02f);
            Assert.That(() => _sail.Step(0.02f), UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not));
        }
#endif
    }
}
