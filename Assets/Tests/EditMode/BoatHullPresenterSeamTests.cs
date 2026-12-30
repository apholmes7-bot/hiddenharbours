using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Boats;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The hull-presenter seam (ADR 0022 phase 1).</b> These guard the two things phase 1 can actually
    /// get wrong, because it adds no behaviour:
    ///
    /// <list type="number">
    ///   <item><b>The enum-default trap.</b> A committed <c>.asset</c> deserialises a field it has never
    ///   heard of to <c>default</c>. For an enum that is the member numbered 0 — NOT the C# initialiser.
    ///   If <see cref="BoatHullVariant.Mesh"/> were 0, every boat already in the game would silently
    ///   become a mesh hull. The tests below assert the numbering AND then go and read the real committed
    ///   assets off disk, because the numbering is only a proxy for the thing that matters.</item>
    ///   <item><b>Forwarding drift.</b> <see cref="SpriteHullPresenter"/> must be a pane of glass. Every
    ///   member is asserted to agree with the <see cref="DirectionalBoatSprite"/> behind it — so the day
    ///   someone "helpfully" adds a rule to a getter, this goes red.</item>
    /// </list>
    /// </summary>
    public class BoatHullPresenterSeamTests
    {
        private const string DataBoats = "Assets/_Project/Data/Boats";

        // ---- (1) the enum-default trap ---------------------------------------------------------

        [Test]
        public void Variant_DefaultIsSprite_SoEveryCommittedAssetKeepsItsSkin()
        {
            // THE TRAP. Unity gives a missing serialized field default(T); for an enum that is member 0.
            Assert.AreEqual(BoatHullVariant.Sprite, default(BoatHullVariant),
                "default(BoatHullVariant) MUST be Sprite — every BoatVisualDef asset committed before this " +
                "field existed deserialises to it. If this is Mesh, every boat in the game loses its skin.");
        }

        [Test]
        public void Variant_SpriteIsNumberedZero_AndMeshIsNot()
        {
            Assert.AreEqual(0, (int)BoatHullVariant.Sprite, "Sprite must be the ZERO value");
            Assert.AreNotEqual(0, (int)BoatHullVariant.Mesh, "Mesh must never be the zero value");
        }

        [Test]
        public void Variant_NumberingIsAppendOnly_SoNoAssetSilentlyChangesMeaning()
        {
            // The variant is not persisted as a string — it is persisted as an INT. Renumbering an existing
            // member re-points every asset that stored the old number. Pin the wire values explicitly.
            Assert.AreEqual(0, (int)BoatHullVariant.Sprite, "Sprite is wire value 0 — append-only");
            Assert.AreEqual(1, (int)BoatHullVariant.Mesh, "Mesh is wire value 1 — append-only");
        }

        /// <summary>
        /// The hulls ALLOWED (and required) to be the mesh variant — the ADR 0022 rollout: the lobster
        /// boat (phase 4's end-to-end hull), the side dragger (phase 5, the 25 m hull that motivated
        /// the ADR), and as of phase 6 the rest of the fleet, on the owner's "all boats will need to be
        /// a mesh". <b>This list is the gate, and it is meant to be edited slowly:</b> every hull added
        /// here must arrive with a committed, usable <c>HullMeshDef</c> and its own measured acceptance.
        /// Everything else must still deserialise to Sprite.
        ///
        /// <para><b>Kept hand-written on purpose.</b> <c>HullMeshFleet</c> now knows which hulls are
        /// mesh, and deriving this list from it would be tidier and worth nothing — the catalog would
        /// be asserting about itself. The value here is that a human wrote the id down twice.</para>
        ///
        /// <para>The one visual deliberately NOT here is <c>visual.fishing_boat</c>: the legacy 8-dir
        /// fishing skiff has no rig behind her, so there is nothing to extract a mesh from and she
        /// stays a sprite hull.</para>
        /// </summary>
        private static readonly string[] MeshVariantHulls =
        {
            // phase 4 / phase 5
            "visual.lobster_boat_iso",
            "visual.side_dragger_iso",
            // phase 6 — converted from a baked sheet, compass deliberately kept (the V-key A/B).
            // She was the ONLY sheeted hull phase 6 could flip: the dory (oars) and the punt/console/
            // sport skiffs (outboards) wear sprite overlays that are baked per facing cell and cannot
            // ride a rotating mesh, so their meshes were baked and wired but their variant stayed Sprite.
            "visual.cape_islander_iso",
            // phase 7 — the first hull whose OVERLAY crossed over rather than being dropped. Her oars
            // are HullPropMeshDefs now, posed through IHullPropRenderer from the same stroke state the
            // sprite oars animate from, and adjudicated against the rig's own renderOars to a half
            // degree of blade feather (DoryOarPropMeshAcceptanceTests). She keeps her sheets AND her
            // compass, so the owner's V key still A/Bs the whole boat, oars included.
            "visual.dory_iso",
            // phase 7, the rest — the OUTBOARDS crossed over too, so the last four boats that were
            // held on the sprite compass by a per-facing overlay come with them. Two rigs and four
            // paint builds: puntIsoRig's own tiller engine (basic/upgraded, ±32°) and skiffMotorRig's
            // remote-steer four-stroke (work/sport, ±30°) fitting BOTH skiff hulls. Each is posed
            // through IHullPropRenderer from the same helm-and-cadence state machine the sprite
            // engine used, read CONTINUOUSLY, and adjudicated against its rig's own renderMotor to a
            // quarter degree of swivel (OutboardPropMeshAcceptanceTests). All four keep their sheets
            // and their compasses, so the V-key A/B still covers the whole boat.
            "visual.punt_iso_basic",
            "visual.punt_iso_upgraded",
            "visual.console_skiff",
            "visual.sport_skiff_single",
            // …and the twin, which needed no extra art: the same fitting instantiated at the ±0.34 m
            // its rig declares, sorted by the shared depth buffer rather than by a draw-order rule.
            "visual.sport_skiff_twin",
            // phase 6 — mesh-only: never had a sheet, and none was ever possible
            "visual.stern_trawler_iso",
            "visual.stern_trawler_mk2_iso",
            "visual.coastal_packet_iso",
            "visual.tanker_iso",

            // ---- phase 8 — the lobster generator's EIGHTEEN, mesh-only ------------------------
            // One rig file, eighteen boats: 3 sizes × 2 styles × 3 regions, all three axes geometry
            // (18 of 18 distinct by face fingerprint, and face COUNT is not an oracle — two of them
            // are both 637 faces and are different hulls). No sheet was ever baked for any of them,
            // so like the four above they carry no compass and the mesh is the whole picture.
            //
            // Their acceptance: IsoFacetLobsterVariantAcceptanceTests renders the committed def
            // through the real IsoFacetHullRenderer on the GPU and compares against the rig's own
            // render of THAT variant — with a sabotage arm that swaps in a sister hull's def, so the
            // check is known to be able to tell the eighteen apart. Their conventions are measured
            // twice over (RigMeshAssetBaker.MeasureAzimuth): the pixel bow-taper heuristic is FOOLED
            // on this family and says Clockwise, and the rig's own abeam anchors say CounterClockwise
            // at exactly −90.00°, which is what shipped.
            //
            // Written out rather than looped from LobsterVariantFleet, per this list's own rule: the
            // value is that a human wrote the id down twice.
            "visual.lobster_inshore_open_northumberland_iso",
            "visual.lobster_inshore_hardtop_northumberland_iso",
            "visual.lobster_inshore_open_fundy_iso",
            "visual.lobster_inshore_hardtop_fundy_iso",
            "visual.lobster_inshore_open_newfoundland_iso",
            "visual.lobster_inshore_hardtop_newfoundland_iso",
            "visual.lobster_standard_open_northumberland_iso",
            "visual.lobster_standard_hardtop_northumberland_iso",
            "visual.lobster_standard_open_fundy_iso",
            "visual.lobster_standard_hardtop_fundy_iso",
            "visual.lobster_standard_open_newfoundland_iso",
            "visual.lobster_standard_hardtop_newfoundland_iso",
            "visual.lobster_offshore_open_northumberland_iso",
            "visual.lobster_offshore_hardtop_northumberland_iso",
            "visual.lobster_offshore_open_fundy_iso",
            "visual.lobster_offshore_hardtop_fundy_iso",
            "visual.lobster_offshore_open_newfoundland_iso",
            "visual.lobster_offshore_hardtop_newfoundland_iso",

            // ---- phase 8, the second half — the fleet pack's last five, mesh-only --------------
            // Three more rig SHAPES, none of which had ever been in Unity. The zodiac builds two
            // hulls in ONE cell off a module-level assembler; the sport fisher is a REGISTRY whose
            // two hulls carry their own cell, camera, rock and nav mounts (her global carries none);
            // the sport skiff Mk2 is one hull per rig, a SECOND 7 m skiff under a new id — the
            // shipped visual.sport_skiff_single/_twin above are a different, still-sailing boat.
            //
            // Their acceptance: IsoFacetFleetPackAcceptanceTests, same shape as the eighteen's —
            // committed def through the real IsoFacetHullRenderer, eight views, against each rig's
            // own render, with a sabotage arm that draws the Mk2 as the shipped v1 (identical cell,
            // 88.81% differing, cluster 13,944) and each zodiac build as her sister (~63%).
            //
            // ⚠⚠ TWO OF THESE FIVE ARE NOT HELD TO THE FLEET'S PIXEL FLOOR, and a reader of this
            // list deserves to know which. The Mk2 and both zodiac builds are pass-2 rigs carrying a
            // per-material `dith` weight the mesh path does not model, so their crisp banded paint
            // renders dithered: 22–27% of inked pixels differ where the sport fishers manage
            // 2.7–4.0% and the shipped v1 skiff CONTROL manages 5.43% at the Mk2's identical cell.
            // That gap is PRE-EXISTING (RigMeshSymbols.Reconstructions has recorded it since the
            // pass-2 small craft landed; the shipped console skiff carries it too) and closing it is
            // an ADR-level call. They are on this list because their meshes are committed, usable and
            // proven to be the RIGHT BOAT — not because their colours are proven.
            "visual.zodiac_hurricane_iso",
            "visual.zodiac_frc_iso",
            "visual.sport_skiff_mk2_iso",
            "visual.sport_fisher_convertible_iso",
            "visual.sport_fisher_skybridge_iso",
            "visual.expedition_yacht120_iso",
            "visual.yacht_tender_iso",
            "visual.motor_yacht84_iso",
            // New hulls, bake 1 (mesh-only; acceptance: HullMeshFleetTests extraction parity and the
            // review plate of each afloat beside the dory).
            "visual.lease_scow_iso",
            "visual.sea_kayak_iso",
            "visual.oyster_skiff_iso",
            "visual.canoe_iso",
            // Her rudder and tiller and her sail are fittings on the same pose (SailingDinghyTests).
            "visual.sailing_dinghy_iso",
            "visual.purse_seiner_iso",
            "visual.coast_guard_lifeboat_iso",
            "visual.scallop_dragger_iso",
            "visual.mussel_boat_iso",
            "visual.lobster_carrier_iso",
            "visual.deck_barge_iso",
            "visual.harbour_tug_iso",

            // ---- S1 — the sail rig kit's two sloops (feat/sloops-on-the-dev-key), mesh-only ------------
            // The first hulls on this list whose mesh is deliberately NOT the whole boat: her static body,
            // bare-poled, every face in her rig's static `F`. The boom, the running rigging and the sails
            // are the rig's dynamicFaces, and drawing them is the SailRigDef's job (the #743 seam ruling).
            //
            // ⚠️ Their acceptance is weaker, and says so: extraction parity (HullMeshFleetTests re-extracts
            // both against the committed defs) plus plates at the play camera after an F-swap at St Peters.
            // There is NO rig-vs-mesh pixel fixture like IsoFacetFleetPackAcceptanceTests' — the rig's own
            // render always carries its dynamicFaces (`sails:false` hides the canvas but still draws the
            // boom), so such a fixture would measure exactly what the mesh rightly leaves out. That fixture
            // belongs to the SailRigDef.
            "visual.sloop_iso",
            "visual.sloop88_iso",

            // Recreation intake: mesh-only, with native pixel acceptance and plates still required.
            "visual.go_fast_iso",
            "visual.bowrider_iso",
            "visual.express_cruiser_iso",
            // The jetski: mesh-only from her first bake.
            "visual.jet_ski_iso",
        };

        [Test]
        public void Variant_CommittedAssets_AreSprite_ExceptTheMeshRollout()
        {
            // The test with the teeth: not the enum's algebra, but the actual .asset files on disk.
            // Every pre-phase-4 asset has no Variant key and must come back Sprite; the rollout hulls
            // are the deliberate flips — and if one reads Mesh, it must also be drawable as one.
            var all = AssetDatabase.FindAssets($"t:{nameof(BoatVisualDef)}", new[] { DataBoats })
                                   .Select(AssetDatabase.GUIDToAssetPath)
                                   .Select(AssetDatabase.LoadAssetAtPath<BoatVisualDef>)
                                   .Where(v => v != null)
                                   .ToList();

            Assert.IsNotEmpty(all, "no BoatVisualDefs found — the search path is wrong, so this test is vacuous");
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var v in all)
            {
                if (System.Array.IndexOf(MeshVariantHulls, v.Id) >= 0)
                {
                    seen.Add(v.Id);
                    Assert.AreEqual(BoatHullVariant.Mesh, v.Variant,
                        $"'{v.Id}' is one of ADR 0022's mesh hulls — if this reverted, the owner's " +
                        "'all boats will need to be a mesh' mandate quietly un-shipped");
                    Assert.IsTrue(v.HasHullMesh(),
                        $"'{v.Id}' is a committed Mesh variant and MUST carry a usable HullMesh def, " +
                        "or the skinner falls back to sprite forever and the variant is a lie");
                    continue;
                }
                Assert.AreEqual(BoatHullVariant.Sprite, v.Variant,
                    $"'{v.Id}' ({AssetDatabase.GetAssetPath(v)}) must still be a Sprite hull — only the " +
                    "hulls on the mesh rollout list have a baked mesh def; a Mesh here would fall back " +
                    "with a warning every apply. If this hull HAS been baked, add her id to " +
                    $"{nameof(MeshVariantHulls)} deliberately, with her acceptance.");
            }

            CollectionAssert.AreEquivalent(MeshVariantHulls, seen,
                "a hull on the mesh rollout list is missing from Data/Boats — its exception above is " +
                "vacuous, and something that was shipped as a mesh has gone.");
        }

        [Test]
        public void Variant_FieldInitialiserIsSprite_TheGuardThatActuallyProtectsShippedAssets()
        {
            // MEASURED, not assumed. Inverting the enum numbering (Sprite=1, Mesh=0) does NOT flip the
            // committed assets: Unity constructs the managed object — running field initialisers — and
            // only then overlays the YAML, so a key absent from the file leaves the initialiser standing.
            // The initialiser is therefore the first line of defence and deserves its own test; the
            // numbering above is the second, for every path where no initialiser runs.
            var fresh = ScriptableObject.CreateInstance<BoatVisualDef>();
            try
            {
                Assert.AreEqual(BoatHullVariant.Sprite, fresh.Variant,
                    "BoatVisualDef.Variant must be INITIALISED to Sprite, not merely numbered 0 — " +
                    "deleting the initialiser silently removes the protection the shipped assets rely on");
            }
            finally { Object.DestroyImmediate(fresh); }
        }

        [Test]
        public void Variant_RuntimeVisual_IsAlsoSprite()
        {
            // CreateRuntime builds a def in memory (the ambient fleet, the rotation harness). It goes
            // through CreateInstance, not deserialisation, so it takes the C# initialiser — assert the two
            // paths agree rather than assuming they do.
            var def = BoatVisualDef.CreateRuntime(new Sprite[] { null });
            Assert.AreEqual(BoatHullVariant.Sprite, def.Variant, "an in-memory runtime visual is a sprite hull");
            Object.DestroyImmediate(def);
        }

        // ---- (2) the presenter is a pane of glass ----------------------------------------------

        private static GameObject MakeBoat(int facingCount, bool ccw, float bakeElevation,
                                           out DirectionalBoatSprite directional)
        {
            var root = new GameObject("Boat");
            var childGo = new GameObject("Visual");
            childGo.transform.SetParent(root.transform, false);
            var sr = childGo.AddComponent<SpriteRenderer>();

            // Null sprites are fine: every member under test is derived from the CONFIGURED array's length
            // and the transform, never from the sprite pixels. Keeps this a pure EditMode test with no art
            // dependency and no rendering (CI has no graphics device).
            directional = root.AddComponent<DirectionalBoatSprite>();
            directional.Configure(new Sprite[facingCount], sr,
                                  zeroHeadingDegrees: 0f,
                                  facingsAreCounterClockwise: ccw,
                                  bakeElevationDegrees: bakeElevation);
            return root;
        }

        [Test]
        public void Presenter_ReportsSpriteVariant()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                Assert.AreEqual(BoatHullVariant.Sprite, new SpriteHullPresenter(directional).Variant);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Presenter_ForwardsEveryArtFact_Unchanged()
        {
            var root = MakeBoat(32, true, 40f, out var directional);
            try
            {
                var p = new SpriteHullPresenter(directional);

                Assert.AreEqual(32, p.FacingCount, "facing count is forwarded");
                Assert.IsTrue(p.FacingsAreCounterClockwise,
                    "FacingsAreCounterClockwise is per-ARTWORK and load-bearing — it must survive the seam");
                Assert.AreEqual(40f, p.BakeElevationDegrees, 1e-4f, "bake elevation is forwarded");
                Assert.AreEqual(directional.HasRockGrid, p.HasRockGrid, "rock-grid gate is forwarded");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Presenter_DrawnHeading_MatchesTheComponent_AcrossTheFullCircle()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                var p = new SpriteHullPresenter(directional);
                for (float deg = 0f; deg < 360f; deg += 7f)
                {
                    root.transform.rotation = Quaternion.Euler(0f, 0f, -deg);   // z-CCW, bow = up
                    Assert.AreEqual(directional.DrawnHeadingDegrees(), p.DrawnHeadingDegrees(), 1e-4f,
                        $"the presenter must not re-derive the drawn heading (at {deg})");
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Presenter_FacingCell_AgreesWithHowTheOverlayLayersPickTheirRow()
        {
            // The overlays (DoryOarLayer, OutboardMotorLayer) go DrawnHeadingDegrees() ->
            // HeadingToFacingIndex. The presenter goes straight from the raw heading. Those are only the
            // same because the snap is idempotent under the index — assert it, for CCW art especially,
            // because a disagreement here puts the engine on the bow.
            foreach (bool ccw in new[] { false, true })
            {
                var root = MakeBoat(8, ccw, 40f, out var directional);
                try
                {
                    var p = new SpriteHullPresenter(directional);
                    for (float deg = 0f; deg < 360f; deg += 3f)
                    {
                        root.transform.rotation = Quaternion.Euler(0f, 0f, -deg);
                        int overlayRow = DirectionalBoatSprite.HeadingToFacingIndex(
                            directional.DrawnHeadingDegrees(), 8, 0f, ccw);
                        Assert.AreEqual(overlayRow, p.FacingCellIndex,
                            $"presenter cell must equal the overlay's row (ccw={ccw}, heading {deg})");
                        Assert.That(p.FacingCellIndex, Is.InRange(0, 7), "cell in range");
                    }
                }
                finally { Object.DestroyImmediate(root); }
            }
        }

        [Test]
        public void Presenter_RockFrameAndTilt_WriteThrough_NotIntoTheAdapter()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                var p = new SpriteHullPresenter(directional);

                Assert.AreEqual(-1, p.RockFrame, "-1 (level) is the default, as on the component");

                p.RockFrame = 5;
                Assert.AreEqual(5, directional.RockFrame,
                    "the presenter must WRITE THROUGH to the component — BoatWaveMotion's rock would " +
                    "otherwise vanish into the adapter and the hull would stop rocking");
                Assert.AreEqual(5, p.RockFrame, "and read back");

                p.VisualTiltDegrees = 3.5f;
                Assert.AreEqual(3.5f, directional.VisualTiltDegrees, 1e-4f,
                    "the tilt hook must write through — it is the ONLY supported additive rotation, " +
                    "because the component stomps the visual's rotation every LateUpdate");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Presenter_SurvivesADestroyedComponent_ReportingUnskinnedDefaults()
        {
            // BoatHullSkinner.RemoveSkin destroys the DirectionalBoatSprite on a hull swap. A caller
            // holding a stale presenter must degrade, not throw mid-frame.
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                var p = new SpriteHullPresenter(directional);
                Object.DestroyImmediate(directional);

                Assert.DoesNotThrow(() =>
                {
                    Assert.AreEqual(0f, p.DrawnHeadingDegrees(), 1e-4f);
                    Assert.AreEqual(0, p.FacingCount);
                    Assert.AreEqual(0, p.FacingCellIndex);
                    Assert.IsFalse(p.FacingsAreCounterClockwise);
                    Assert.AreEqual(90f, p.BakeElevationDegrees, 1e-4f, "90 = plan view, the unskinned default");
                    Assert.AreEqual(-1, p.RockFrame);
                    p.RockFrame = 4;                 // a write must be swallowed, not thrown
                    p.VisualTiltDegrees = 1f;
                });
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Presenter_AnchorsAreNeverNull()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                Assert.IsNotNull(new SpriteHullPresenter(directional).Anchors,
                    "a caller must be able to ask for an anchor without a null check");
                Assert.IsNotNull(new SpriteHullPresenter(null).Anchors,
                    "even with no component behind it");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---- (3) the anchor contract -----------------------------------------------------------

        [Test]
        public void Anchors_UndefinedAnchor_MissesAndLeavesTheListUntouched()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                var anchors = new SpriteHullAnchors(directional);
                var into = new List<Vector2> { new Vector2(9f, 9f) };

                Assert.IsFalse(anchors.Has(BoatAnchorId.HaulerMount), "nothing defined it");
                Assert.IsFalse(anchors.TryGetPoints(BoatAnchorId.HaulerMount, into), "a miss returns false");
                Assert.AreEqual(1, into.Count, "a miss must not touch the caller's list");
                Assert.AreEqual(new Vector2(9f, 9f), into[0], "…nor rewrite what was already in it");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Anchors_NullList_IsAMiss_NotAThrow()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                var anchors = new SpriteHullAnchors(directional);
                anchors.Define(BoatAnchorId.HelmSeat, new Vector3(0f, 1f, 0.5f));
                Assert.IsFalse(anchors.TryGetPoints(BoatAnchorId.HelmSeat, null));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Anchors_SinglePoint_IsTheRigProjection_ForTheDRAWNCELL()
        {
            // The load-bearing assertion: the anchor is projected in CELL space (θ = cell·2π/count), NOT
            // in compass-heading space. For counter-clockwise art those differ, and getting it wrong puts
            // every anchored thing on the wrong side of the boat — the mirrored-art class of bug.
            const int Count = 8;
            var mount = new Vector3(0f, -3.53f, 0.72f);

            foreach (bool ccw in new[] { false, true })
            {
                var root = MakeBoat(Count, ccw, 40f, out var directional);
                try
                {
                    var anchors = new SpriteHullAnchors(directional);
                    anchors.Define(BoatAnchorId.MotorMount, mount);
                    Assert.IsTrue(anchors.Has(BoatAnchorId.MotorMount));

                    var into = new List<Vector2>();
                    for (float deg = 0f; deg < 360f; deg += 15f)
                    {
                        root.transform.rotation = Quaternion.Euler(0f, 0f, -deg);
                        into.Clear();

                        Assert.IsTrue(anchors.TryGetPoints(BoatAnchorId.MotorMount, into));
                        Assert.AreEqual(1, into.Count, "a single-point anchor appends exactly one point");

                        int cell = directional.CurrentFacingIndex;
                        Vector2 expected = MountedRockPoseMath.Project(
                            mount,
                            headingRadians: cell * 2f * Mathf.PI / Count,
                            rollRadians: 0f, pitchRadians: 0f,
                            elevationRadians: 40f * Mathf.Deg2Rad);

                        Assert.AreEqual(expected.x, into[0].x, 1e-4f, $"anchor x (ccw={ccw}, {deg}°)");
                        Assert.AreEqual(expected.y, into[0].y, 1e-4f, $"anchor y (ccw={ccw}, {deg}°)");
                    }
                }
                finally { Object.DestroyImmediate(root); }
            }
        }

        [Test]
        public void Anchors_MultiPoint_AppendsEveryPointInRigOrder()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                var anchors = new SpriteHullAnchors(directional);
                var tubs = new[]
                {
                    new Vector3(-0.8f, 0.4f, 0.3f),
                    new Vector3( 0.8f, 0.4f, 0.3f),
                    new Vector3( 0.0f, 1.2f, 0.3f),
                };
                anchors.Define(BoatAnchorId.TubMounts, tubs);

                var into = new List<Vector2>();
                Assert.IsTrue(anchors.TryGetPoints(BoatAnchorId.TubMounts, into));
                Assert.AreEqual(tubs.Length, into.Count, "every tub is appended");

                // Order is the rig's own, and it is observable: at heading North the three tubs have
                // distinct x, in the order they were defined.
                Assert.Less(into[0].x, into[1].x, "port tub is left of starboard — rig order preserved");
                Assert.AreEqual(0f, into[2].x, 1e-4f, "the centreline tub is on the centreline");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Anchors_AppendToANonEmptyList_DoNotClearIt()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                var anchors = new SpriteHullAnchors(directional);
                anchors.Define(BoatAnchorId.HelmSeat, new Vector3(0f, 1f, 0.5f));

                var into = new List<Vector2> { Vector2.one };
                Assert.IsTrue(anchors.TryGetPoints(BoatAnchorId.HelmSeat, into));
                Assert.AreEqual(2, into.Count, "the contract is APPEND — the caller owns the list");
                Assert.AreEqual(Vector2.one, into[0], "the caller's existing entry is untouched");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Anchors_DefineNull_ClearsTheAnchor()
        {
            var root = MakeBoat(8, false, 40f, out var directional);
            try
            {
                var anchors = new SpriteHullAnchors(directional);
                anchors.Define(BoatAnchorId.PilotStand, new Vector3(0f, 0.5f, 0.4f));
                Assert.IsTrue(anchors.Has(BoatAnchorId.PilotStand));

                anchors.Define(BoatAnchorId.PilotStand, null);
                Assert.IsFalse(anchors.Has(BoatAnchorId.PilotStand),
                    "clearing must MISS, not return a stale point — a hull swap re-defines the table");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---- (4) the skinner actually builds one ------------------------------------------------

        private readonly List<Object> _spawned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        private Sprite MakeSprite()
        {
            var tex = new Texture2D(4, 4);
            _spawned.Add(tex);
            var spr = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            _spawned.Add(spr);
            return spr;
        }

        private BoatVisualDef MakeVisual()
        {
            var v = ScriptableObject.CreateInstance<BoatVisualDef>();
            _spawned.Add(v);
            v.Id = "visual.seam_test";
            var facings = new Sprite[8];
            for (int i = 0; i < facings.Length; i++) facings[i] = MakeSprite();
            v.Facings = facings;
            v.FacingsAreCounterClockwise = true;      // the iso-boat convention
            v.ArtBakeElevationDegrees = 40f;
            return v;
        }

        [Test]
        public void Skinner_HandsBackAPresenter_ThatDescribesTheRigItJustBuilt()
        {
            var visual = MakeVisual();
            var root = new GameObject("Boat");
            _spawned.Add(root);

            var rig = BoatHullSkinner.Apply(root, visual, boat: null);

            Assert.IsTrue(rig.Skinned, "the fixture must actually skin, or this test is vacuous");
            Assert.IsNotNull(rig.Presenter, "a skinned hull hands back a presenter");
            Assert.AreEqual(BoatHullVariant.Sprite, rig.Presenter.Variant);
            Assert.AreSame(rig.Visual, rig.Presenter.Visual, "the presenter points at the rig's own visual child");
            Assert.AreEqual(8, rig.Presenter.FacingCount);
            Assert.IsTrue(rig.Presenter.FacingsAreCounterClockwise,
                "the per-artwork CCW fact must reach the presenter — it is how overlays pick their row");
            Assert.AreEqual(40f, rig.Presenter.BakeElevationDegrees, 1e-4f);
            Assert.AreEqual(rig.Directional.DrawnHeadingDegrees(), rig.Presenter.DrawnHeadingDegrees(), 1e-4f);
        }

        [Test]
        public void Skinner_UnskinnedHull_HasNoPresenter()
        {
            var visual = ScriptableObject.CreateInstance<BoatVisualDef>();
            _spawned.Add(visual);
            visual.Facings = System.Array.Empty<Sprite>();     // no compass ⇒ no skin

            var root = new GameObject("Boat");
            _spawned.Add(root);

            var rig = BoatHullSkinner.Apply(root, visual, boat: null);
            Assert.IsFalse(rig.Skinned);
            Assert.IsNull(rig.Presenter, "no skin, no presenter — matching Directional's own contract");
        }

        [Test]
        public void Skinner_AHullWithNoMotor_DefinesNoMotorAnchor()
        {
            // An anchor with no authored point must MISS. Returning the origin would silently pin
            // everything to the boat's centre and look almost right.
            var visual = MakeVisual();
            var root = new GameObject("Boat");
            _spawned.Add(root);

            var rig = BoatHullSkinner.Apply(root, visual, boat: null);
            Assert.IsFalse(rig.Presenter.Anchors.Has(BoatAnchorId.MotorMount),
                "this visual binds no motor sheets, so it has no motor mount");
        }

        [Test]
        public void Anchors_EveryBakedAnchorFunctionHasAnId()
        {
            // RigBaker.AnchorFunctions is the art director's set. If the baker grows one and the enum does
            // not, a mesh hull will silently be unable to express an anchor a sprite hull already bakes.
            var names = System.Enum.GetNames(typeof(BoatAnchorId));
            foreach (var baked in new[] { "motorMount", "tubMounts", "helmSeat", "tillerGrip",
                                          "haulerMount", "navMounts", "pilotStand" })
            {
                string pascal = char.ToUpperInvariant(baked[0]) + baked.Substring(1);
                Assert.Contains(pascal, names,
                    $"the baker writes anchor '{baked}' but BoatAnchorId has no member for it");
            }
        }
    }
}
