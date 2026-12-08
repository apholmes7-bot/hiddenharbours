using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The keel-up dory yard prop: the sprite's import lock, the bake's stamps against the two rigs, the prefab
    /// (one sprite at scale 1, sorted on her pivot, the kit's footprint as one solid polygon), the site Def's id, and
    /// the St Peters step that would stand her: planned twice it gives the same patch, the scene file is untouched,
    /// and the island yard's own step is not changed by her.
    /// </summary>
    public class KeelUpDoryTests
    {
        const string DoryRig = "docs/art/rigs/doryIsoRig.js";
        const string KeelUpRig = "docs/art/rigs/dory-keel-up-kit/doryKeelUpRig.js";
        static readonly Regex IdShape = new Regex(@"\A[a-z]+\.[a-z0-9_]+\z");

        static string Sha256(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
        }

        /// <summary>sha256 with CRLF folded to LF: rigs are pinned on their bytes as written.</summary>
        static string Lf256(string path)
        {
            byte[] raw = File.ReadAllBytes(path);
            var lf = new System.Collections.Generic.List<byte>(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] == (byte)'\r' && i + 1 < raw.Length && raw[i + 1] == (byte)'\n') continue;
                lf.Add(raw[i]);
            }
            return Sha256(lf.ToArray());
        }

        static Sprite TheSprite() =>
            AssetDatabase.LoadAllAssetsAtPath(StPetersKeelUpDoryBuilder.SpritePath).OfType<Sprite>().Single();

        static void SkipIfPointer()
        {
            byte[] head = File.ReadAllBytes(StPetersKeelUpDoryBuilder.SpritePath).Take(8).ToArray();
            if (!head.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                Assert.Ignore("SKIPPED, NOT VERIFIED: the sprite is an LFS pointer in this checkout.");
        }

        // ---- the import lock ---------------------------------------------------------------------------

        [Test]
        public void TheSprite_ImportsAtTheLock_Ppu32_Point_Uncompressed_NoMips_OneSpriteAtTheBakedPivot()
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(StPetersKeelUpDoryBuilder.SpritePath);
            Assert.IsNotNull(imp, StPetersKeelUpDoryBuilder.SpritePath);
            Assert.AreEqual(TextureImporterType.Sprite, imp.textureType);
            Assert.AreEqual(SpriteImportMode.Single, imp.spriteImportMode);
            Assert.AreEqual(32f, imp.spritePixelsPerUnit, "32 px = 1 m");
            Assert.AreEqual(FilterMode.Point, imp.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, imp.textureCompression);
            Assert.IsFalse(imp.mipmapEnabled);
            Assert.AreEqual(TextureImporterNPOTScale.None, imp.npotScale, "no resampling to a power of two");
            foreach (string platform in StPetersKeelUpDoryBuilder.PlatformsWritten)
            {
                var p = imp.GetPlatformTextureSettings(platform);
                Assert.IsTrue(!p.overridden || p.textureCompression == TextureImporterCompression.Uncompressed, platform);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, p.textureCompression, platform);
            }
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            Assert.AreEqual((int)SpriteAlignment.Custom, s.spriteAlignment);
            var bake = StPetersKeelUpDoryBuilder.ReadBake();
            Vector2 want = StPetersKeelUpDoryBuilder.NormalisedPivot(bake);
            Assert.AreEqual(want.x, s.spritePivot.x, 1e-5f);
            Assert.AreEqual(want.y, s.spritePivot.y, 1e-5f);

            SkipIfPointer();
            Sprite sprite = TheSprite();
            Assert.AreEqual(32f, sprite.pixelsPerUnit);
            Assert.AreEqual(bake.sprite.w, Mathf.RoundToInt(sprite.rect.width));
            Assert.AreEqual(bake.sprite.h, Mathf.RoundToInt(sprite.rect.height));
            Assert.AreEqual(bake.sprite.pivotPx[0], sprite.pivot.x, 1e-3f, "the pivot lands on a whole pixel");
            Assert.AreEqual(bake.sprite.h - bake.sprite.pivotPx[1], sprite.pivot.y, 1e-3f);
        }

        // ---- the bake ----------------------------------------------------------------------------------

        [Test]
        public void TheBake_IsStampedWithBothRigs_AndThePngItWrote()
        {
            var bake = StPetersKeelUpDoryBuilder.ReadBake();
            Assert.AreEqual(StPetersKeelUpDoryBuilder.PropId, bake.id);
            object record = DeckSidecarJson.Parse(File.ReadAllText(StPetersKeelUpDoryBuilder.BakeRecordPath));
            object stamps = DeckSidecarJson.Member(record, "rigSha256Lf");
            Assert.AreEqual(Lf256(DoryRig), DeckSidecarJson.String(DeckSidecarJson.Member(stamps, DoryRig)),
                "the dory rig moved since the bake: re-run node tools/rig-recipes/dory-keel-up.mjs");
            Assert.AreEqual(Lf256(KeelUpRig), DeckSidecarJson.String(DeckSidecarJson.Member(stamps, KeelUpRig)),
                "the keel-up rig moved since the bake: re-run node tools/rig-recipes/dory-keel-up.mjs");
            Assert.AreEqual(false, DeckSidecarJson.Member(DeckSidecarJson.Member(record, "options"), "ground"),
                "baked without the kit's painted shade and tufts");

            object kit = DeckSidecarJson.Parse(File.ReadAllText(StPetersKeelUpDoryBuilder.KitSidecarPath));
            Assert.AreEqual(bake.id, DeckSidecarJson.String(DeckSidecarJson.Member(kit, "id")));
            Assert.AreEqual(bake.key, DeckSidecarJson.String(DeckSidecarJson.Member(kit, "key")));
            Assert.AreEqual(Lf256(KeelUpRig), DeckSidecarJson.String(DeckSidecarJson.Member(kit, "derivedFromRigSha256")),
                "the kit's own sidecar is stamped with the same rig");

            SkipIfPointer();
            Assert.AreEqual(DeckSidecarJson.String(DeckSidecarJson.Member(DeckSidecarJson.Member(record, "sprite"), "sha256")),
                Sha256(File.ReadAllBytes(StPetersKeelUpDoryBuilder.SpritePath)), "the PNG is the one the bake wrote");
        }

        // ---- the prefab --------------------------------------------------------------------------------

        [Test]
        public void ThePrefab_IsOneSpriteAtScaleOne_SortedOnItsPivot_WithTheKitsFootprint()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersKeelUpDoryBuilder.PrefabPath);
            Assert.IsNotNull(prefab, StPetersKeelUpDoryBuilder.PrefabPath);
            Assert.AreEqual(0, prefab.transform.childCount, "one piece, no children");
            Assert.AreEqual(Vector3.one, prefab.transform.localScale, "never scaled: no mixels");
            Assert.AreEqual(Quaternion.identity, prefab.transform.localRotation);

            var sr = prefab.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr);
            Assert.AreEqual(StPetersKeelUpDoryBuilder.SpritePath, AssetDatabase.GetAssetPath(sr.sprite));
            Assert.AreEqual(SpriteDrawMode.Simple, sr.drawMode, "drawn at its own pixel size");
            Assert.IsFalse(sr.flipX || sr.flipY);

            var sort = prefab.GetComponent<YSortSprite>();
            Assert.IsNotNull(sort, "sorted by its ground line with the player");
            Assert.IsFalse(sort.Dynamic, "static decor");
            Assert.AreEqual(0f, sort.SortPivotYOffset, "sorts on her pivot, amidships");

            Assert.IsNull(prefab.GetComponentInChildren<SpriteShadow>(true), "the yard pieces carry no game shadow; none is painted");
            var colliders = prefab.GetComponentsInChildren<Collider2D>(true);
            Assert.AreEqual(1, colliders.Length, "one footprint");
            var poly = colliders[0] as PolygonCollider2D;
            Assert.IsNotNull(poly);
            Assert.IsFalse(poly.isTrigger, "the footprint blocks");
            Assert.AreEqual(Vector2.zero, poly.offset);
            Assert.AreEqual(1, poly.pathCount);

            var bake = StPetersKeelUpDoryBuilder.ReadBake();
            Vector2[] want = StPetersKeelUpDoryBuilder.FootprintScreen(bake.dir);
            Vector2[] got = poly.GetPath(0);
            Assert.AreEqual(want.Length, got.Length);
            for (int i = 0; i < want.Length; i++)
                Assert.That(Vector2.Distance(want[i], got[i]), Is.LessThan(1e-4f), $"point {i}");

            // Baked side-on, the owner's ruling: the kit's broadside (rig 1.2.0 VIEWS.broadside: dir 2, bow W), and
            // the footprint is the kit's 1.65 x 4.51 m one (beam x length, prop metres) before it is turned.
            object kit = DeckSidecarJson.Parse(File.ReadAllText(StPetersKeelUpDoryBuilder.KitSidecarPath));
            int broadside = Mathf.RoundToInt(DeckSidecarJson.Float(DeckSidecarJson.Member(DeckSidecarJson.Member(kit, "views"), "broadside")));
            Assert.AreEqual(broadside, bake.dir, "the bake stands her at the kit's VIEWS.broadside facing");
            Assert.AreEqual(2, bake.dir, "side-on to the camera, her bow to the west");
            float[] ys = got.Select(p => p.y).ToArray();
            Assert.AreEqual(-ys.Min(), ys.Max(), 0.002f, "side-on, the footprint is level about her sort line");
            Vector2[] plan = StPetersKeelUpDoryBuilder.FootprintPlan();
            Assert.AreEqual(1.654f, plan.Max(p => p.x) - plan.Min(p => p.x), 0.01f, "her beam over the cribs");
            Assert.AreEqual(4.513f, plan.Max(p => p.y) - plan.Min(p => p.y), 0.01f, "her length");
            Assert.That(got.Min(p => p.y), Is.LessThan(0f));
            Assert.That(got.Max(p => p.y), Is.GreaterThan(0f), "the sort line runs inside the footprint");
            Assert.IsTrue(Inside(got, Vector2.zero), "her pivot, where she sorts, is inside her footprint");
        }

        [Test]
        public void ThePrefab_CarriesAContactShade_SizedByItsFootprintCollider_RoundedLikeAHull()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersKeelUpDoryBuilder.PrefabPath);
            Assert.IsNotNull(prefab, StPetersKeelUpDoryBuilder.PrefabPath);
            var shades = prefab.GetComponentsInChildren<ContactShade>(true);
            Assert.AreEqual(1, shades.Length, "one contact shade, on her root, so she does not hover on the grass");
            ContactShade shade = shades[0];
            Assert.AreSame(prefab, shade.gameObject);
            Assert.AreEqual(Vector2.zero, shade.FootprintSize, "no authored footprint: the shade takes her polygon collider, the kit's footprint");
            Assert.IsNotNull(prefab.GetComponent<PolygonCollider2D>(), "the footprint the shade is sized from");
            Assert.AreEqual(1f, shade.Roundness, "a hull: fully rounded ends");
            Assert.AreEqual(1f, shade.Weight, "solid on the grass, not on legs");
            Assert.AreEqual(0, prefab.transform.childCount, "the shade's renderer is made at run time, never saved in the prefab");
        }

        /// <summary>Even-odd point in polygon.</summary>
        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        // ---- the site and its id -----------------------------------------------------------------------

        [Test]
        public void TheSite_HasAStableId_ThePrefab_AndAReason_AndStaysOutOfTheIslandYardStep()
        {
            var site = AssetDatabase.LoadAssetAtPath<IslandYardSiteDef>(StPetersKeelUpDoryBuilder.SitePath);
            Assert.IsNotNull(site, StPetersKeelUpDoryBuilder.SitePath);
            Assert.AreEqual("yardsite.st_peters_dory_keel_up", site.Id);
            Assert.That(IdShape.IsMatch(site.Id), site.Id + " is type.snake_case");
            Assert.That(IdShape.IsMatch(StPetersKeelUpDoryBuilder.PropId), "the kit's prop id is type.snake_case");
            Assert.AreEqual(StPetersIslandYardBuilder.RegionId, site.RegionId);
            Assert.AreEqual("dory_keel_up", site.ObjectName);
            Assert.AreEqual(StPetersKeelUpDoryBuilder.PrefabPath, AssetDatabase.GetAssetPath(site.Prefab));
            Assert.AreEqual(StPetersKeelUpDoryBuilder.SiteAt, site.Position);
            // Clear of the yard's ferns and shrubs, the cliff walk and the cottage's drawn box (the plate test's
            // site search); the huckleberry under her hull is left as it is and the reason says so.
            Assert.AreEqual(new Vector2(164.3f, -35.35f), site.Position, "the site in the cottage yard");
            Assert.That(site.Why, Is.Not.Null.And.Length.GreaterThan(40));
            StringAssert.Contains("huckleberry", site.Why);

            CollectionAssert.AreEqual(new[] { site.Id }, StPetersLayerRefresh.PlacedKeelUpDorySites().Select(s => s.Id));
            Assert.IsFalse(StPetersLayerRefresh.PlacedIslandYardSites().Any(s => s.Id == site.Id),
                "the island yard step does not pick her up: its committed scene plans nothing");
        }

        // ---- the step's dry run ------------------------------------------------------------------------

        [Test]
        public void TheStep_IsApplied_TheCommittedSceneCarriesHerOnce_AndASecondRunPlansNothing()
        {
            string path = StPetersLayerRefresh.ScenePath;
            string hashBefore = Sha256(File.ReadAllBytes(path));
            System.DateTime writtenBefore = File.GetLastWriteTimeUtc(path);
            string text = File.ReadAllText(path).Replace("\r\n", "\n");

            // Placed by the step (KeelUpDory, applied once): her root and her one prefab instance, named for her site.
            Assert.AreEqual(1, Regex.Matches(text, "m_Name: " + Regex.Escape(StPetersLayerRefresh.KeelUpDoryRootName) + "\n").Count,
                "one root for her");
            Assert.AreEqual(1, Regex.Matches(text, "propertyPath: m_Name\n      value: " +
                Regex.Escape(StPetersKeelUpDoryBuilder.SceneName) + "\n").Count, "one instance of her prefab");

            var first = StPetersLayerRefresh.PlanKeelUpDory(text);
            var second = StPetersLayerRefresh.PlanKeelUpDory(text);
            Assert.AreEqual(first.ToYaml(), second.ToYaml(), "planned twice, the same patch");
            Assert.IsTrue(first.IsEmpty, "the step over the committed scene changes nothing: it is idempotent");
            Assert.AreEqual(text, first.ApplyTo(text));

            Assert.AreEqual(hashBefore, Sha256(File.ReadAllBytes(path)), "planning wrote nothing to the scene");
            Assert.AreEqual(writtenBefore, File.GetLastWriteTimeUtc(path));
            Assert.IsTrue(StPetersLayerRefresh.IslandYard(StPetersLayerRefresh.SceneYaml.Parse(text),
                StPetersLayerRefresh.IslandYardPieces(StPetersLayerRefresh.PlacedIslandYardSites())).IsEmpty,
                "standing her leaves the island yard's own step with nothing to do");
        }
    }
}
