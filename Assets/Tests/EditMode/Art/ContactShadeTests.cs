using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The prop contact shade: its sizing from data, its pixel grid and flat tones, its fade with the light,
    /// its sorting rung, and that every shade shares one material with no property block (one batch).
    /// </summary>
    public class ContactShadeTests
    {
        const float Eps = 1e-5f;
        const float Ppu = 32f;
        readonly List<Object> _made = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            ContactShade.SharedProfile = null;
        }

        GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        // ── the data ─────────────────────────────────────────────────────────────────────────────────

        [Test]
        public void TheShippedProfileIsTheBuiltInDefault()
        {
            var shipped = AssetDatabase.LoadAssetAtPath<ContactShadeProfile>("Assets/_Project/Resources/ContactShadeProfile.asset");
            Assert.IsNotNull(shipped, "Resources/ContactShadeProfile.asset is the owner's tuning surface");
            Assert.AreEqual("art.contact_shade", shipped.Id);
            var d = ContactShadeProfile.CreateDefault();
            try
            {
                Assert.AreEqual(d.MaxAlpha, shipped.MaxAlpha, Eps);
                Assert.AreEqual(d.AmbientFloor, shipped.AmbientFloor, Eps);
                Assert.AreEqual(d.Tones, shipped.Tones);
                Assert.AreEqual(d.SpreadPx, shipped.SpreadPx);
                Assert.AreEqual(d.SunOffsetPx, shipped.SunOffsetPx);
                Assert.AreEqual(d.PixelsPerUnit, shipped.PixelsPerUnit, Eps);
                Assert.AreEqual(d.FallbackDepthRatio, shipped.FallbackDepthRatio, Eps);
                Assert.AreEqual(d.Color, shipped.Color);
                Assert.AreEqual(32f, shipped.PixelsPerUnit, "the art grid is locked at 32 PPU");
            }
            finally { Object.DestroyImmediate(d); }
        }

        [Test]
        public void TheMarginCoversTheRimTheSunShiftAndOnePixelOfAir()
        {
            var p = ContactShadeProfile.CreateDefault();
            try
            {
                p.SpreadPx = 3; p.SunOffsetPx = 2;
                Assert.AreEqual(6, p.MarginPx);
            }
            finally { Object.DestroyImmediate(p); }
        }

        // ── sizing ───────────────────────────────────────────────────────────────────────────────────

        [Test]
        public void AGroundPolygonIsSquashedToTheScreenByTheCameraPitch()
        {
            var poly = new[] { new Vector2(-2f, -0.5f), new Vector2(2.5f, -0.5f), new Vector2(2.5f, 1f), new Vector2(-2f, 1f) };
            ContactShadeMath.FootprintFromGroundPolygon(poly, SpriteLightMath.GroundDepthScale, out var c, out var s);
            Assert.AreEqual(4.5f, s.x, Eps);
            Assert.AreEqual(1.5f * SpriteLightMath.GroundDepthScale, s.y, Eps);
            Assert.AreEqual(0.25f, c.x, Eps);
            Assert.AreEqual(0.25f * SpriteLightMath.GroundDepthScale, c.y, Eps);
        }

        [Test]
        public void AnEmptyPolygonGivesNoFootprint()
        {
            ContactShadeMath.FootprintFromGroundPolygon(new Vector2[0], 0.64f, out var c, out var s);
            Assert.AreEqual(Vector2.zero, s);
            Assert.AreEqual(Vector2.zero, c);
        }

        [Test]
        public void TheFootprintSnapsToWholePixelsWithItsCentreOnAPixelCorner()
        {
            ContactShadeMath.SnapToGrid(new Vector2(164.301f, -35.349f), new Vector2(4.53f, 1.26f), Ppu,
                                        out var centre, out var half);
            Assert.AreEqual(Mathf.Round(centre.x * Ppu), centre.x * Ppu, 1e-3f, "centre x on a pixel corner");
            Assert.AreEqual(Mathf.Round(centre.y * Ppu), centre.y * Ppu, 1e-3f, "centre y on a pixel corner");
            Assert.AreEqual(new Vector2Int(72, 20), half);   // 4.53 m / 2 * 32 = 72.48, 1.26 / 2 * 32 = 20.16

            ContactShadeMath.SnapToGrid(Vector2.zero, new Vector2(0.001f, 0.001f), Ppu, out _, out var tiny);
            Assert.AreEqual(Vector2Int.one, tiny, "even a sliver of a footprint is at least one pixel");
        }

        [Test]
        public void TheQuadIsTheFootprintPlusTheMarginOnEverySide()
        {
            Vector2 q = ContactShadeMath.QuadSize(new Vector2Int(10, 4), 4, Ppu);
            Assert.AreEqual(28f / Ppu, q.x, Eps);
            Assert.AreEqual(16f / Ppu, q.y, Eps);
        }

        [Test]
        public void APropWithNothingElseUsesItsWidthAtTheFallbackDepth()
        {
            Assert.AreEqual(new Vector2(2f, 0.6f), ContactShadeMath.FallbackSize(2f, 0.3f));
            Assert.AreEqual(Vector2.zero, ContactShadeMath.FallbackSize(0f, 0.3f));
        }

        // ── the pixel grid and the tones ─────────────────────────────────────────────────────────────

        [Test]
        public void TheToneIsOneOfAFewFlatValuesNeverAGradient()
        {
            for (int tones = 1; tones <= 4; tones++)
            {
                var seen = new HashSet<float>();
                float last = 1f;
                for (float d = -4f; d <= 6f; d += 0.05f)
                {
                    float t = ContactShadeMath.ToneFraction(d, 3, tones);
                    Assert.LessOrEqual(t, last + Eps, "the ramp only ever steps DOWN going out");
                    last = t;
                    if (t > 0f) seen.Add(Mathf.Round(t * 1000f) / 1000f);
                }
                Assert.AreEqual(tones, seen.Count, $"{tones} tone(s): exactly that many flat values");
            }
            Assert.AreEqual(1f, ContactShadeMath.ToneFraction(-0.5f, 2, 2), Eps, "core under the footprint");
            Assert.AreEqual(0.5f, ContactShadeMath.ToneFraction(1.5f, 2, 2), Eps, "one lighter rim band");
            Assert.AreEqual(0f, ContactShadeMath.ToneFraction(2.5f, 2, 2), Eps, "nothing past the spread");
        }

        [Test]
        public void ThePatchIsWholePixelsSymmetricAndReachesExactlyTheSpreadPastTheFootprint()
        {
            var half = new Vector2Int(20, 6);
            const int spread = 2, tones = 2;
            Vector2 centre = new Vector2(10f, 4f);   // on a pixel corner
            int cx = Mathf.RoundToInt(centre.x * Ppu), cy = Mathf.RoundToInt(centre.y * Ppu);
            var alphas = new HashSet<float>();
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            for (int y = cy - 12; y < cy + 12; y++)
            for (int x = cx - 30; x < cx + 30; x++)
            {
                float a = ContactShadeMath.ShadeAlphaAt(new Vector2Int(x, y), centre, half, 0f, Vector2Int.zero,
                                                        Ppu, spread, tones, 0.4f, 1f, 1f);
                // mirror symmetry about the centre corner: cell x and cell (2cx - 1 - x) are twins
                float twin = ContactShadeMath.ShadeAlphaAt(new Vector2Int(2 * cx - 1 - x, 2 * cy - 1 - y), centre, half, 0f,
                                                           Vector2Int.zero, Ppu, spread, tones, 0.4f, 1f, 1f);
                Assert.AreEqual(a, twin, Eps, $"asymmetric at cell ({x},{y})");
                if (a <= 0f) continue;
                alphas.Add(Mathf.Round(a * 1e4f));
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
            Assert.AreEqual(tones, alphas.Count, "flat tones only");
            Assert.AreEqual(2 * (half.x + spread), maxX - minX + 1, "width = footprint + spread both sides, in whole pixels");
            Assert.AreEqual(2 * (half.y + spread), maxY - minY + 1, "depth = footprint + spread both sides");
        }

        [Test]
        public void RoundnessRoundsTheCornersAndNothingElse()
        {
            var half = new Vector2Int(20, 8);
            Vector2 centre = Vector2.zero;
            float Corner(float roundness) => ContactShadeMath.ShadeAlphaAt(new Vector2Int(19, 7), centre, half, roundness,
                                                                           Vector2Int.zero, Ppu, 0, 1, 1f, 1f, 1f);
            float Edge(float roundness) => ContactShadeMath.ShadeAlphaAt(new Vector2Int(0, 7), centre, half, roundness,
                                                                         Vector2Int.zero, Ppu, 0, 1, 1f, 1f, 1f);
            Assert.AreEqual(1f, Corner(0f), Eps, "square: the corner cell is shaded");
            Assert.AreEqual(0f, Corner(1f), Eps, "rounded: the corner cell is clear");
            Assert.AreEqual(1f, Edge(1f), Eps, "rounded: the middle of the long edge is still shaded");
        }

        // ── the light ────────────────────────────────────────────────────────────────────────────────

        [Test]
        public void TheShadeFadesWithTheLightButKeepsItsSkyOcclusionFloor()
        {
            Assert.AreEqual(1f, ContactShadeMath.LightFactor(1f, 0.45f, true), Eps, "clear noon: full");
            Assert.AreEqual(0.45f, ContactShadeMath.LightFactor(0f, 0.45f, true), Eps, "night / full overcast: the floor");
            float overcast = ContactShadeMath.LightFactor(0.15f, 0.45f, true);
            Assert.Greater(overcast, 0.45f); Assert.Less(overcast, 1f);
            Assert.AreEqual(1f, ContactShadeMath.LightFactor(0f, 0.45f, false), Eps, "no day cycle: drawn at full");
            Assert.IsFalse(ContactShadeMath.CycleRunning(Vector2.zero, 0f));
            Assert.IsTrue(ContactShadeMath.CycleRunning(new Vector2(0.3f, -0.9f), 0f));
        }

        [Test]
        public void ALowSunShiftsThePatchAWholePixelAwayFromIt()
        {
            Assert.AreEqual(Vector2Int.zero, ContactShadeMath.SunOffsetPx(new Vector2(0f, -1f), 1f, 2), "overhead: no shift");
            Assert.AreEqual(new Vector2Int(-2, 0), ContactShadeMath.SunOffsetPx(new Vector2(1f, 0f), 0f, 2),
                "sun in the east at the horizon: the patch moves west by the full offset");
            Assert.AreEqual(Vector2Int.zero, ContactShadeMath.SunOffsetPx(Vector2.zero, 0f, 2), "no sun, no shift");
            Assert.AreEqual(Vector2Int.zero, ContactShadeMath.SunOffsetPx(new Vector2(1f, 0f), 0f, 0), "offset off");
        }

        // ── the component ────────────────────────────────────────────────────────────────────────────

        [Test]
        public void TheShaderAndTheSharedMaterialShip()
        {
            var shader = Shader.Find(ContactShade.ShaderName);
            Assert.IsNotNull(shader, ContactShade.ShaderName);
            Assert.IsTrue(shader.isSupported, "the shader compiles on this device");
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Resources/ContactShade.mat");
            Assert.IsNotNull(mat);
            Assert.AreSame(shader, mat.shader);
        }

        [Test]
        public void AnAuthoredFootprintPosesOneGridSnappedQuadInTheContactShadeRung()
        {
            var go = Make("Crate");
            go.transform.position = new Vector3(10.013f, -3.021f, 0f);
            var cs = go.AddComponent<ContactShade>();
            cs.FootprintSize = new Vector2(1f, 0.5f);
            cs.FootprintCentre = new Vector2(0f, 0.1f);
            cs.Roundness = 0.25f;
            cs.Weight = 0.8f;
            cs.Repose();

            SpriteRenderer r = cs.ShadeRenderer;
            Assert.IsNotNull(r);
            Assert.AreEqual(SortingBands.ContactShade, r.sortingOrder);
            Assert.AreEqual(0, r.sortingLayerID, "the one sorting layer");
            Assert.AreSame(ContactShade.SharedMaterial, r.sharedMaterial);
            Assert.IsFalse(r.HasPropertyBlock(), "no property block: it would split the batch");
            Assert.AreEqual(0.25f, r.color.r, 1f / 255f, "roundness rides the renderer colour");
            Assert.AreEqual(0.8f, r.color.a, 1f / 255f, "weight rides the renderer colour");

            Vector3 p = r.transform.position;
            Assert.AreEqual(Mathf.Round(p.x * Ppu), p.x * Ppu, 1e-3f);
            Assert.AreEqual(Mathf.Round(p.y * Ppu), p.y * Ppu, 1e-3f);
            int margin = ContactShade.SharedProfile.MarginPx;
            Vector3 size = r.bounds.size;
            Assert.AreEqual((32 + 2 * margin) / Ppu, size.x, 1e-4f, "1 m footprint = 32 px + margin both sides");
            Assert.AreEqual((16 + 2 * margin) / Ppu, size.y, 1e-4f);
        }

        [Test]
        public void EveryShadeSharesOneMaterialAndOneTexture()
        {
            var a = Make("A").AddComponent<ContactShade>(); a.FootprintSize = Vector2.one; a.Repose();
            var b = Make("B").AddComponent<ContactShade>(); b.FootprintSize = new Vector2(3f, 1f); b.Repose();
            Assert.AreSame(a.ShadeRenderer.sharedMaterial, b.ShadeRenderer.sharedMaterial);
            Assert.AreSame(a.ShadeRenderer.sprite.texture, b.ShadeRenderer.sprite.texture);
            Assert.AreEqual(a.ShadeRenderer.sortingOrder, b.ShadeRenderer.sortingOrder);
        }

        [Test]
        public void WithNoFootprintTheColliderIsTheFootprint()
        {
            var go = Make("Tote");
            go.transform.position = new Vector3(2f, 1f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.5f, 0.6f);
            box.offset = new Vector2(0.25f, 0.1f);
            var cs = go.AddComponent<ContactShade>();
            cs.ResolveFootprint(ContactShade.SharedProfile, out var c, out var s);
            Assert.AreEqual(1.5f, s.x, 1e-4f);
            Assert.AreEqual(0.6f, s.y, 1e-4f);
            Assert.AreEqual(0.25f, c.x, 1e-4f);
            Assert.AreEqual(0.1f, c.y, 1e-4f);
        }

        [Test]
        public void WithNothingAtAllTheDrawnWidthIsUsedOnThePivot()
        {
            var go = Make("Barrel");
            var sr = go.AddComponent<SpriteRenderer>();
            var tex = new Texture2D(32, 48); _made.Add(tex);
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 48), new Vector2(0.5f, 0f), 32f);
            _made.Add(sr.sprite);
            var cs = go.AddComponent<ContactShade>();
            cs.ResolveFootprint(ContactShade.SharedProfile, out var c, out var s);
            Assert.AreEqual(1f, s.x, 1e-4f);
            Assert.AreEqual(ContactShade.SharedProfile.FallbackDepthRatio, s.y, 1e-4f);
            Assert.AreEqual(Vector2.zero, c, "centred on the pivot, the middle of a baked prop's footprint");
        }

        [Test]
        public void ALiftedPropHidesItsShade()
        {
            var cs = Make("Pallet").AddComponent<ContactShade>();
            cs.FootprintSize = Vector2.one;
            cs.Repose();
            cs.Grounded = false;
            Assert.IsFalse(cs.ShadeRenderer.enabled);
        }
    }
}
