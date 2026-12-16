using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode.Art
{
    /// <summary>
    /// The evening light's runtime arithmetic: the village recede (<see cref="VillageRecedeMath"/>, the shader's twin),
    /// the hearth's flickering pool (<see cref="SceneLight.PoolFlickers"/>, opt-in, every other lamp steady as before)
    /// and the pool-only light (<see cref="PreconfiguredLight.PoolOnly"/>), and the shipped dials in the profile.
    /// </summary>
    public class EveningLightTests
    {
        // ---- the village recedes ----------------------------------------------------------------------------

        [Test]
        public void TheRecede_AtStrengthZeroOrWeightZero_ChangesNoPixel()
        {
            Vector2 off = VillageRecedeMath.Amounts(1f, 0f, 0.5f, 0.5f);
            Assert.AreEqual(new Vector2(1f, 0f), off);
            Assert.IsFalse(VillageRecedeMath.Changes(off), "strength 0 is today's frame: the pass is not recorded");
            Vector2 resting = VillageRecedeMath.Amounts(0f, 1f, 0.5f, 0.5f);
            Assert.IsFalse(VillageRecedeMath.Changes(resting), "outdoors (weight 0) the pass is not recorded");
            var c = new Color(0.3f, 0.6f, 0.2f, 0.4f);
            Assert.AreEqual(c, VillageRecedeMath.Recede(c, off));
        }

        [Test]
        public void TheRecede_DimsAndGreysByTheStrength_AndKeepsAlpha()
        {
            Vector2 a = VillageRecedeMath.Amounts(1f, 0.5f, 0.5f, 0.6f);
            Assert.AreEqual(0.75f, a.x, 1e-6f, "half strength loses half of the dim at full");
            Assert.AreEqual(0.3f, a.y, 1e-6f);
            var c = new Color(1f, 0f, 0f, 0.875f);
            Color r = VillageRecedeMath.Recede(c, a);
            float l = 0.2126f;
            Assert.AreEqual(Mathf.Lerp(1f, l, 0.3f) * 0.75f, r.r, 1e-6f);
            Assert.AreEqual(Mathf.Lerp(0f, l, 0.3f) * 0.75f, r.g, 1e-6f);
            Assert.AreEqual(0.875f, r.a, "the calm mirror's pixel class rides alpha: kept");
            Color full = VillageRecedeMath.Recede(c, VillageRecedeMath.Amounts(1f, 1f, 0.5f, 1f));
            Assert.AreEqual(full.r, full.g, 1e-6f, "grey at full is grey");
        }

        [Test]
        public void TheRecede_EasesInAndOutAtOnePace_AndZeroSecondsIsACut()
        {
            float w = 0f;
            w = VillageRecedeMath.Ease(w, true, 0.1f, 0.4f);
            Assert.AreEqual(0.25f, w, 1e-6f);
            for (int i = 0; i < 10; i++) w = VillageRecedeMath.Ease(w, true, 0.1f, 0.4f);
            Assert.AreEqual(1f, w, "it arrives and holds");
            w = VillageRecedeMath.Ease(w, false, 0.2f, 0.4f);
            Assert.AreEqual(0.5f, w, 1e-6f, "and leaves at the same pace");
            Assert.AreEqual(1f, VillageRecedeMath.Ease(0f, true, 0.016f, 0f), "0 s is a cut");
            Assert.AreEqual(0f, VillageRecedeMath.Ease(1f, false, 0.016f, 0f));
        }

        [Test]
        public void TheShippedProfile_RecedesHalfway_WithAShortEase()
        {
            var p = Resources.Load<LampShadowProfile>("LampShadowProfile");
            Assert.IsNotNull(p);
            Assert.That(p.RoomRecedeStrength, Is.GreaterThan(0f).And.LessThan(1f), "a gentle step back, not a blackout");
            Assert.That(p.RoomRecedeDimAtFull, Is.InRange(0f, 1f));
            Assert.That(p.RoomRecedeGreyAtFull, Is.InRange(0f, 1f));
            Assert.That(p.RoomRecedeEaseSeconds, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.AreEqual(0.5f, LampShadowProfile.CreateDefault().RoomRecedeStrength, 1e-6f, "the code default matches the asset");
        }

        [Test]
        public void TheRecede_GathersOnlyRoomsWithASheet_AndStandsDownForOneWithout()
        {
            ShownRoofedRooms.Clear();
            var go = new GameObject("room sheet");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                var tex = new Texture2D(32, 32);
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
                Assert.IsFalse(VillageRecede.GatherRooms(), "no room shown: nothing recedes");
                var room = new FakeRoom { Sheet = sr };
                ShownRoofedRooms.Set(room, true);
                Assert.IsTrue(VillageRecede.GatherRooms());
                Assert.AreEqual(1, VillageRecede.MaskedRooms);
                var mesh = new FakeRoom { Sheet = null };
                ShownRoofedRooms.Set(mesh, true);
                Assert.IsFalse(VillageRecede.GatherRooms(), "a shown room with no sheet cannot be masked: no recede rather than dim the room");
                Object.DestroyImmediate(tex);
            }
            finally
            {
                ShownRoofedRooms.Clear();
                Object.DestroyImmediate(go);
            }
        }

        private sealed class FakeRoom : IRoofedRoom
        {
            public SpriteRenderer Sheet;
            public bool Covers(Vector2 world) => false;
            public SpriteRenderer ShownRoomSheet => Sheet;
        }

        // ---- the room sheet map (shared by the room light and the recede) ------------------------------------

        [Test]
        public void TheSheetMap_CoversTheSpritesRect_AndAFlipSwapsTheUvEnds()
        {
            var go = new GameObject("sheet");
            var tex = new Texture2D(64, 32);
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(tex, new Rect(32, 0, 32, 32), new Vector2(16f / 32f, 8f / 32f), 32f);
                go.transform.position = new Vector3(10f, 5f, 0f);
                RoomSheetMap.Local(sr.sprite, out Vector2 lo, out Vector2 hi, out Texture2D t, out Vector4 uv);
                Assert.AreSame(tex, t);
                Assert.AreEqual(new Vector2(-0.5f, -0.25f), lo);
                Assert.AreEqual(new Vector2(0.5f, 0.75f), hi);
                Assert.AreEqual(new Vector4(0.5f, 0f, 1f, 1f), uv);
                Bounds b = RoomSheetMap.World(sr, lo, hi, uv, out Vector4 now);
                Assert.AreEqual(9.5f, b.min.x, 1e-5f);
                Assert.AreEqual(5.75f, b.max.y, 1e-5f);
                Assert.AreEqual(uv, now);
                sr.flipX = true;
                RoomSheetMap.World(sr, lo, hi, uv, out Vector4 flipped);
                Assert.AreEqual(new Vector4(1f, 0f, 0.5f, 1f), flipped);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(tex);
            }
        }

        // ---- the hearth's pool flickers; nothing else's does -------------------------------------------------

        [Test]
        public void APool_IsSteadyUnlessItsLightOptsIn_ThenTakesItsOwnFlicker()
        {
            var go = new GameObject("lamp");
            try
            {
                var light = go.AddComponent<SceneLight>();
                light.FlickerAmount = 0.28f;
                Assert.IsFalse(light.PoolFlickers, "off by default: every lamp's pool stays as steady as it was");
                Assert.AreEqual(1f, light.PoolFlickerNow());
                light.PoolFlickers = true;
                float f = light.PoolFlickerNow();
                Assert.That(f, Is.InRange(1f - 0.28f, 1f), "within the light's own flicker band");
                light.FlickerAmount = 0f;
                Assert.AreEqual(1f, light.PoolFlickerNow(), "a steady light's pool is steady even opted in");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void APoolOnlyLight_DrawsNoBloom_AndTheLanternPresetKeepsItsFlicker()
        {
            var go = new GameObject("light.test.hearth");
            try
            {
                var light = go.AddComponent<SceneLight>();
                var preset = go.AddComponent<PreconfiguredLight>();
                preset.PoolOnly = false;
                preset.Preset = LightPresets.Kind.Lantern;
                Assert.IsTrue(light.DrawsBloom, "an ordinary lantern draws its glow");
                Assert.That(light.FlickerAmount, Is.GreaterThan(0f), "the Lantern preset is the one live flame");
                preset.PoolOnly = true;
                Assert.IsFalse(light.DrawsBloom, "pool only: the light is on the floor, no dot in the air");
                Assert.That(light.FlickerAmount, Is.GreaterThan(0f));
                preset.Preset = LightPresets.Kind.WindowGlow;
                Assert.IsFalse(light.DrawsBloom, "kept through a re-stamp");
                Assert.AreEqual(0f, light.FlickerAmount, "a window is electric light: steady");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
