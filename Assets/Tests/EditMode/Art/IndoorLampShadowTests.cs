using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The shadows inside a roofed room (recordings 2026-12-13/14: thin dark diagonals across the barroom at night,
    /// long ones up its north wall while the band played, broad sun bands across it by day, a long streak across
    /// the store floor from the lantern outside its door). A room's own lamps lay their shadows down as short pools
    /// at the feet, at a softer darkness; a lamp outside the walls throws nothing onto the floor inside them; the
    /// roof keeps the sun's shade off the shown room.
    /// </summary>
    public class IndoorLampShadowTests
    {
        private const float Eps = 1e-4f;
        private const float MinDen = 0.2f;
        private static readonly int IdDayNightTint = Shader.PropertyToID("_DayNightTint");
        private static readonly int IdShadowFoot = Shader.PropertyToID("_ShadowFoot");
        private static readonly int IdShadowColor = Shader.PropertyToID("_ShadowColor");
        private static readonly int IdShadowDir = Shader.PropertyToID("_ShadowDir");
        private static readonly Color Night = new Color(0.016f, 0.020f, 0.040f, 1f);

        private readonly List<Object> _spawned = new List<Object>();
        private Color _tintBefore;

        private sealed class FakeRoom : IRoofedRoom
        {
            public Rect Floor;
            public SpriteRenderer Sheet;
            public bool Covers(Vector2 world) => Floor.Contains(world);
            public SpriteRenderer ShownRoomSheet => Sheet;
        }

        private sealed class DeadRoomProbe : MonoBehaviour, IRoofedRoom
        {
            public bool Covers(Vector2 world) => true;
            public SpriteRenderer ShownRoomSheet => null;
        }

        private sealed class FakeCaster : ILampShadowCaster
        {
            public LampShadowCasterState State;
            public bool TryGetLampShadowCaster(out LampShadowCasterState state) { state = State; return state.IsValid; }
        }

        [SetUp]
        public void SetUp()
        {
            LampShadowSystem.ClearRegistries();
            ShownRoofedRooms.Clear();
            _tintBefore = Shader.GetGlobalColor(IdDayNightTint);
            Shader.SetGlobalColor(IdDayNightTint, Night);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
            LampShadowSystem.ClearRegistries();
            ShownRoofedRooms.Clear();
            Shader.SetGlobalColor(IdDayNightTint, _tintBefore);
        }

        // ---- the arithmetic ---------------------------------------------------------------------------

        [Test]
        public void LayDownZero_IsThePlainShear_SoEveryOutdoorShadowIsUnchanged()
        {
            var foot = new Vector2(1f, -2f);
            var dir = new Vector2(0.6f, -0.8f);
            for (float y = -1f; y <= 3f; y += 0.5f)
            {
                var c = new Vector2(0.4f, foot.y + y);
                Assert.AreEqual(LampShadowMath.Shear(c, foot, dir, 1.3f), LampShadowMath.Shear(c, foot, dir, 1.3f, 0f));
            }
            Assert.AreEqual(LampShadowMath.ClampShearFold(dir, 5f, MinDen), LampShadowMath.ClampShearFold(dir, 5f, MinDen, 0f), Eps);
            Assert.AreEqual(0f, LampShadowMath.LayDownFor(false, 0.9f, MinDen), "an outdoor lamp never lays its shadow down");
            Assert.AreEqual(1f, LampShadowMath.StrengthFor(false, 0.3f), "nor softens it");
        }

        [Test]
        public void LayDown_PullsAPointTowardTheFloorByItsShareOfTheHeight()
        {
            var foot = new Vector2(0f, 0f);
            Vector2 head = LampShadowMath.Shear(new Vector2(0f, 2f), foot, Vector2.right, 0.5f, 0.75f);
            Assert.AreEqual(1f, head.x, Eps, "pushed L x h along the direction, as before");
            Assert.AreEqual(0.5f, head.y, Eps, "and three quarters of its two metres laid flat");
        }

        [Test]
        public void ClampLayDown_KeepsTheMapInvertible()
        {
            Assert.AreEqual(0f, LampShadowMath.ClampLayDown(-1f, MinDen), Eps);
            Assert.AreEqual(0.5f, LampShadowMath.ClampLayDown(0.5f, MinDen), Eps);
            Assert.AreEqual(1f - MinDen, LampShadowMath.ClampLayDown(1f, MinDen), Eps, "never flatter than the shear's floor");
            Assert.AreEqual(1f - MinDen, LampShadowMath.LayDownFor(true, 5f, MinDen), Eps);
        }

        [Test]
        public void ALaidDownShadow_NeverFolds_InAnyDirection_AndUnshearsExactly()
        {
            var foot = new Vector2(-3f, 1.5f);
            float[] lays = { 0f, 0.4f, 0.7f, 0.8f };
            for (int a = 0; a < 16; a++)
            {
                float ang = a * Mathf.PI / 8f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                foreach (float lay in lays)
                foreach (float len in new[] { 0.2f, 0.6f, 3f })
                {
                    float L = LampShadowMath.ClampShearFold(dir, len, MinDen, lay);
                    float scale = 1f - lay + dir.y * L;
                    Assert.GreaterOrEqual(scale, MinDen - Eps, $"vertical scale at dir {dir} lay {lay} len {len}");
                    for (float x = -2f; x <= 2f; x += 1f)
                    for (float y = -1f; y <= 3f; y += 1f)
                    {
                        var c = new Vector2(foot.x + x, foot.y + y);
                        Vector2 back = LampShadowMath.Unshear(LampShadowMath.Shear(c, foot, dir, L, lay), foot, dir, L, lay);
                        Assert.AreEqual(c.x, back.x, 1e-3f);
                        Assert.AreEqual(c.y, back.y, 1e-3f);
                    }
                }
            }
        }

        [Test]
        public void ShearedBounds_LaidDown_HoldsEveryShearedCorner()
        {
            var min = new Vector2(-0.4f, 0f);
            var max = new Vector2(0.4f, 2.25f);
            var dir = new Vector2(-0.82f, 0.58f);
            LampShadowMath.ShearedBounds(min, max, Vector2.zero, dir, 0.6f, 0.7f, out Vector2 bmin, out Vector2 bmax);
            foreach (Vector2 c in new[] { min, max, new Vector2(min.x, max.y), new Vector2(max.x, min.y) })
            {
                Vector2 s = LampShadowMath.Shear(c, Vector2.zero, dir, 0.6f, 0.7f);
                Assert.That(s.x >= bmin.x - Eps && s.x <= bmax.x + Eps && s.y >= bmin.y - Eps && s.y <= bmax.y + Eps, $"{s}");
            }
        }

        [Test]
        public void TheShippedProfile_KeepsARoomsShadow_BelowTheCastersHead_AndShortAlongTheFloor()
        {
            var p = Resources.Load<LampShadowProfile>(LampShadowSystem.ProfileResourcePath);
            Assert.IsNotNull(p, "Resources/LampShadowProfile.asset");
            float lay = LampShadowMath.LayDownFor(true, p.IndoorLayDown, p.MinShearDenominator);
            Assert.Greater(lay, 0f, "a room's lamps lay their shadows down");
            Assert.Less(p.IndoorShadowStrength, 1f, "and soften them");
            const float lampHeight = 2f, figure = 2.25f;   // the tavern's wall lamps; a figure's image height
            float cap = LampShadowMath.MaxLengthFor(true, p.MaxLength, p.IndoorMaxLength);
            for (float d = 0.25f; d <= 6f; d += 0.25f)
            for (int a = 0; a < 24; a++)
            {
                float ang = a * Mathf.PI / 12f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float len = LampShadowMath.ShadowLengthMultiple(
                    LampShadowMath.LampElevation(lampHeight, d, p.MinLampHeightMeters), p.LengthAtNoon, p.LengthAtHorizon, cap);
                len = LampShadowMath.ClampShearFold(dir, len, p.MinShearDenominator, lay);
                Vector2 head = LampShadowMath.Shear(new Vector2(0f, figure), Vector2.zero, dir, len, lay);
                Assert.Less(head.y, figure, $"the shadow of the head climbs past the head (d {d}, dir {dir})");
                Assert.LessOrEqual(Mathf.Abs(head.x), cap * figure + Eps, $"the shadow runs off along the floor (d {d}, dir {dir})");
            }
        }

        [Test]
        public void OnlyALaidDownShadow_IsDrawnOnTheArtGrid()
        {
            Assert.AreEqual(32f, LampShadowMath.ArtGridFor(0.7f, true, 32f), Eps);
            Assert.AreEqual(0f, LampShadowMath.ArtGridFor(0f, true, 32f), Eps, "every other lamp's shadow as it was");
            Assert.AreEqual(0f, LampShadowMath.ArtGridFor(0.7f, false, 32f), Eps, "pixel snapping off");
            string src = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursLampShadow.shader");
            StringAssert.Contains("if (_ShadowDir.z > 0.0) p = (floor(p * _ShadowDir.z) + 0.5) / _ShadowDir.z;", src);
        }

        [Test]
        public void ALampOutsideTheWalls_ThrowsNothingOntoTheFloorInside()
        {
            Assert.IsTrue(LampShadowMath.ReachesThroughWalls(true, true), "the room's own lamp");
            Assert.IsTrue(LampShadowMath.ReachesThroughWalls(false, false), "outdoors, as ever");
            Assert.IsFalse(LampShadowMath.ReachesThroughWalls(false, true), "a doorstep lantern onto the store floor");
        }

        // ---- the system --------------------------------------------------------------------------------

        private LampShadowSystem MakeSystem(out Camera cam)
        {
            var host = new GameObject("IndoorLampShadowHost") { hideFlags = HideFlags.HideAndDontSave };
            _spawned.Add(host);
            LampShadowSystem sys = host.AddComponent<LampShadowSystem>();
            sys.Profile = LampShadowProfile.CreateDefault();
            _spawned.Add(sys.Profile);
            var camGo = new GameObject("IndoorLampShadowCam");
            _spawned.Add(camGo);
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            return sys;
        }

        private SceneLight Lamp(Vector2 at, bool indoor)
        {
            var go = new GameObject(indoor ? "wall lamp" : "doorstep lantern");
            _spawned.Add(go);
            go.transform.position = at;
            var light = go.AddComponent<SceneLight>();
            light.Shape = SceneLight.LightShape.Radial;
            light.Range = 9f;
            light.Intensity = 1.5f;
            light.LampHeightMeters = 2f;
            light.Indoor = indoor;
            LampShadowSystem.RegisterLight(light);
            return light;
        }

        private FakeCaster Caster(Vector2 foot)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            _spawned.Add(tex);
            var c = new FakeCaster
            {
                State = new LampShadowCasterState
                {
                    Foot = foot, RectMin = foot + new Vector2(-0.3f, 0f), RectMax = foot + new Vector2(0.3f, 2.25f),
                    Sheet = tex, UvRect = new Vector4(0f, 0f, 1f, 1f),
                },
            };
            LampShadowSystem.RegisterCaster(c);
            return c;
        }

        [Test]
        public void WithTheRoomShown_AnOutdoorLamp_PairsOnlyWithCastersOutsideTheRoom()
        {
            LampShadowSystem sys = MakeSystem(out Camera cam);
            var room = new FakeRoom { Floor = new Rect(0f, 0f, 6f, 5f) };
            Lamp(new Vector2(3f, -0.5f), indoor: false);        // the lantern by the door, outside the wall
            FakeCaster inside = Caster(new Vector2(3f, 1.5f));
            FakeCaster outside = Caster(new Vector2(4.5f, -2f));

            sys.PublishFrame(cam);
            Assert.AreEqual(2, sys.ActiveShadowCount, "with no room shown both are thrown");

            ShownRoofedRooms.Set(room, true);
            sys.PublishFrame(cam);
            Assert.AreEqual(1, sys.ActiveShadowCount, "with the room shown, the lantern throws only the one outside the walls");
            Assert.AreSame(outside, sys.SlotCaster(0));
            Assert.AreNotSame(inside, sys.SlotCaster(0));
        }

        [Test]
        public void WithTheRoomShown_TheRoomsOwnLamp_StillThrowsTheCasterOnItsFloor()
        {
            LampShadowSystem sys = MakeSystem(out Camera cam);
            ShownRoofedRooms.Set(new FakeRoom { Floor = new Rect(0f, 0f, 6f, 5f) }, true);
            Lamp(new Vector2(1f, 4.5f), indoor: true);
            FakeCaster figure = Caster(new Vector2(2f, 2f));
            sys.PublishFrame(cam);
            Assert.AreEqual(1, sys.ActiveShadowCount);
            Assert.AreSame(figure, sys.SlotCaster(0));
        }

        [Test]
        public void ARoomsLamp_PublishesItsLayDown_AndASofterShadow_AnOutdoorLampNeither()
        {
            LampShadowSystem sys = MakeSystem(out Camera cam);
            sys.Profile.IndoorLayDown = 0.7f;
            sys.Profile.IndoorShadowStrength = 0.5f;
            SceneLight wall = Lamp(new Vector2(0f, 1f), indoor: true);
            Caster(new Vector2(1.5f, 0f));
            sys.PublishFrame(cam);
            Assert.AreEqual(1, sys.ActiveShadowCount);
            var mpb = new MaterialPropertyBlock();
            sys.SlotRenderer(0).GetPropertyBlock(mpb);
            Assert.AreEqual(0.7f, mpb.GetVector(IdShadowFoot).w, Eps, "the lay-down rides in the feet vector's w");
            Assert.AreEqual(sys.Profile.PixelsPerUnit, mpb.GetVector(IdShadowDir).z, Eps, "drawn on the art-pixel grid");
            float indoorAlpha = mpb.GetColor(IdShadowColor).a;

            wall.Indoor = false;
            sys.PublishFrame(cam);
            sys.SlotRenderer(0).GetPropertyBlock(mpb);
            Assert.AreEqual(0f, mpb.GetVector(IdShadowFoot).w, Eps, "an outdoor lamp's shadow stands up as before");
            Assert.AreEqual(0f, mpb.GetVector(IdShadowDir).z, Eps, "and is drawn per screen pixel as before");
            Assert.AreEqual(indoorAlpha * 2f, mpb.GetColor(IdShadowColor).a, 1e-3f, "and is the full darkness");
        }

        // ---- the roof keeps the sun off ------------------------------------------------------------------

        private SpriteRenderer RoomSheet()
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            _spawned.Add(tex);
            var go = new GameObject("Interior");
            _spawned.Add(go);
            go.transform.position = new Vector3(2f, 3f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 4f);
            _spawned.Add(sr.sprite);
            return sr;
        }

        [Test]
        public void TheRoof_CoversTheShownSheet_OnlyWhileTheSwitchAndTheShadeAreOn()
        {
            SpriteRenderer sheet = RoomSheet();
            var room = new FakeRoom { Sheet = sheet };
            SpriteShadowProfile p = SpriteShadowProfile.CreateDefault();
            _spawned.Add(p);
            Assert.IsTrue(p.RoofKeepsSunOffRoom, "on by default");
            Assert.AreSame(sheet, RoomRoofShade.SheetToCover(room, p));
            Assert.IsNull(RoomRoofShade.SheetToCover(null, p), "outdoors");
            sheet.enabled = false;
            Assert.IsNull(RoomRoofShade.SheetToCover(room, p), "the cutaway not showing the room");
            sheet.enabled = true;
            p.RoofKeepsSunOffRoom = false;
            Assert.IsNull(RoomRoofShade.SheetToCover(room, p), "the switch off");
            p.RoofKeepsSunOffRoom = true;
            p.ScreenSpaceShade = false;
            Assert.IsNull(RoomRoofShade.SheetToCover(room, p), "the legacy arm has no stencil to claim");
        }

        [Test]
        public void TheRoof_DrawsTheSheet_UnderTheSunShade_WithTheStencilClaimingMaterial()
        {
            SpriteRenderer sheet = RoomSheet();
            var host = new GameObject("RoomRoofShadeHost") { hideFlags = HideFlags.HideAndDontSave };
            _spawned.Add(host);
            RoomRoofShade roof = host.AddComponent<RoomRoofShade>();
            SpriteShadowProfile p = SpriteShadowProfile.CreateDefault();
            _spawned.Add(p);

            var room = new FakeRoom { Sheet = sheet };
            ShownRoofedRooms.Set(room, true);
            roof.Publish(p);
            Assert.AreEqual(1, roof.CoveredCount);
            Assert.AreSame(sheet, roof.CoveringAt(0));
            SpriteRenderer mask = roof.MaskAt(0);
            Assert.IsTrue(mask.enabled);
            Assert.AreSame(sheet.sprite, mask.sprite);
            Assert.AreEqual((Vector2)sheet.transform.position, (Vector2)mask.transform.position);
            Assert.Less(mask.sortingOrder, SortingBands.SunShadePool, "before every sun shade draw");
            Assert.AreEqual("HiddenHarbours/RoomAmbient", mask.sharedMaterial.shader.name);

            ShownRoofedRooms.Set(room, false);
            roof.Publish(p);
            Assert.AreEqual(0, roof.CoveredCount);
            Assert.IsFalse(mask.enabled, "with no room shown it draws nothing");
        }

        [Test]
        public void TheRoof_CoversEveryShownRoom_OneMaskEach()
        {
            SpriteRenderer a = RoomSheet(), b = RoomSheet();
            b.transform.position = new Vector3(20f, 3f, 0f);
            var host = new GameObject("RoomRoofShadeHost") { hideFlags = HideFlags.HideAndDontSave };
            _spawned.Add(host);
            RoomRoofShade roof = host.AddComponent<RoomRoofShade>();
            SpriteShadowProfile p = SpriteShadowProfile.CreateDefault();
            _spawned.Add(p);
            ShownRoofedRooms.Set(new FakeRoom { Sheet = a }, true);
            ShownRoofedRooms.Set(new FakeRoom { Sheet = b }, true);
            roof.Publish(p);
            Assert.AreEqual(2, roof.CoveredCount, "two cutaways open on one screen: both roofs keep the sun off");
            Assert.AreEqual((Vector2)b.transform.position, (Vector2)roof.MaskAt(1).transform.position);
        }

        [Test]
        public void TheRoomAmbientShader_ClaimsTheSunShadesStencil()
        {
            string src = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursRoomAmbient.shader");
            StringAssert.Contains("Ref 1", src, "the value every sun-shade material refuses (NotEqual 1)");
            StringAssert.Contains("ReadMask 127", src);
            StringAssert.Contains("WriteMask 127", src, "the lamp pool's top bit is left alone");
            StringAssert.Contains("Pass Replace", src);
            foreach (string mat in new[] { "SpriteShadowShade", "PlantFieldSunShadow", "HullSunShadow" })
            {
                var m = Resources.Load<Material>(mat);
                Assert.IsNotNull(m, mat);
                Assert.AreEqual(1, (int)m.GetFloat("_StencilRef"), mat);
                Assert.AreEqual((int)UnityEngine.Rendering.CompareFunction.NotEqual, (int)m.GetFloat("_StencilComp"), mat);
            }
        }

        [Test]
        public void ShownRoofedRooms_IsKeyedByTheRoom_AndAsksNoPlayer()
        {
            var a = new FakeRoom { Floor = new Rect(0f, 0f, 2f, 2f) };
            var b = new FakeRoom { Floor = new Rect(10f, 0f, 2f, 2f) };
            Assert.AreEqual(0, ShownRoofedRooms.Count);
            ShownRoofedRooms.Set(a, true);
            ShownRoofedRooms.Set(a, true);
            Assert.AreEqual(1, ShownRoofedRooms.Count, "shown twice is shown once");
            ShownRoofedRooms.Set(b, true);
            Assert.IsTrue(ShownRoofedRooms.AnyCovers(new Vector2(1f, 1f)));
            Assert.IsTrue(ShownRoofedRooms.AnyCovers(new Vector2(11f, 1f)));
            Assert.IsFalse(ShownRoofedRooms.AnyCovers(new Vector2(5f, 1f)), "between the two rooms: outdoors");
            ShownRoofedRooms.Set(a, false);
            ShownRoofedRooms.Set(a, false);
            Assert.AreEqual(1, ShownRoofedRooms.Count);
            Assert.AreSame(b, ShownRoofedRooms.Get(0));
            Assert.IsFalse(ShownRoofedRooms.AnyCovers(new Vector2(1f, 1f)), "a shut cutaway covers nothing");
        }

        [Test]
        public void ARoomDestroyedWithoutShuttingItsCutaway_DropsOut()
        {
            var go = new GameObject("DeadRoom");
            var room = go.AddComponent<DeadRoomProbe>();
            ShownRoofedRooms.Set(room, true);
            Assert.AreEqual(1, ShownRoofedRooms.Count);
            Object.DestroyImmediate(go);
            Assert.AreEqual(0, ShownRoofedRooms.Count);
            Assert.IsFalse(ShownRoofedRooms.AnyCovers(Vector2.zero));
        }

        [Test]
        public void TheLightingCode_ReadsTheShownRooms_NotAPlayer()
        {
            foreach (string path in new[]
            {
                "Assets/_Project/Code/Art/LampShadowSystem.cs", "Assets/_Project/Code/Art/RoomRoofShade.cs",
                "Assets/_Project/Code/Core/World/ShownRoofedRooms.cs", "Assets/_Project/Code/Core/World/IRoofedRoom.cs",
            })
                StringAssert.DoesNotContain("PlayerStorey", System.IO.File.ReadAllText(path), path);
        }
    }
}
