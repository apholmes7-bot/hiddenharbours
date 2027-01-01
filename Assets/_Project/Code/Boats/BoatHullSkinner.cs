using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>The ONE place a boat gets its directional skin.</b> Installs (or re-installs) the rig described
    /// by a <see cref="BoatVisualDef"/> onto a boat root: a screen-aligned visual child that snaps through
    /// the hull compass, the wave-coupled rock grid, and the baked per-side oar overlays.
    ///
    /// <para>Three call sites used to re-implement this rig by hand — the player-boat builder (with its
    /// art paths as <c>const string</c>), the ambient fleet presenter (whose comment read "the player's
    /// rig, verbatim"), and the rotation-test harness. They now converge here, so the rig can only be
    /// wrong in one place, and a hull's look is chosen by DATA (which <see cref="BoatVisualDef"/> the
    /// <see cref="BoatHullDef"/> points at), not by a compile-time flag.</para>
    ///
    /// <para><b>Runtime-callable on purpose.</b> This is not editor-only: <see cref="OwnedFleet"/> calls
    /// <see cref="ApplyHull"/> when a purchase or a save-restore swaps the hull, which is what closes the
    /// long-standing swap gap (the fleet used to write <c>.sprite</c> onto the base renderer that the skin
    /// had disabled, so buying a boat changed its feel, hold and camera while the picture stayed the
    /// dory). Uses no editor API and allocates only on an actual re-skin.</para>
    ///
    /// <para><b>Idempotent.</b> Applying twice reuses the existing child and components rather than
    /// stacking a second rig, so a re-skin is a swap, not a pile.</para>
    ///
    /// <para><b>Invariants it upholds</b> — break these and the boat breaks:
    /// bow = <c>transform.up</c>; the <see cref="DirectionalBoatSprite"/> lives on the PHYSICS ROOT and
    /// STOMPS the visual child's world rotation to identity every LateUpdate, so anything additive must
    /// route through <see cref="DirectionalBoatSprite.VisualTiltDegrees"/> and anything that must follow
    /// the bow must ride the ROOT (this once ate the boat spotlight). The visual child keeps the name
    /// <see cref="VisualChildName"/> because <c>BoatSpotlight</c> finds it BY NAME to read its rock
    /// without referencing the Boats module (rule 4) — renaming it silently kills the beam bounce.</para>
    /// </summary>
    public static class BoatHullSkinner
    {
        // The composition root can refit deck gear only after the new mesh host exists.
        public static event System.Action<BoatController> HullPresented;

        /// <summary>
        /// Name of the visual child the skin builds under the boat root. <b>Load-bearing:</b>
        /// <c>HiddenHarbours.Art.BoatSpotlight</c> looks this child up BY NAME to read the hull's wave
        /// rock for its beam bounce (Art must not reference Boats — rule 4), and the EditMode builder
        /// tests assert on it. Historic name from the #93/#94 pass when the skin was a fishing boat; kept
        /// deliberately, because renaming it buys nothing and breaks the spotlight silently.
        /// </summary>
        public const string VisualChildName = "FishingBoatVisual";

        /// <summary>Names of the two oar overlay children, layered over the hull picture.</summary>
        public const string PortOarChildName = "OarPort";
        /// <summary>Names of the two oar overlay children, layered over the hull picture.</summary>
        public const string StarOarChildName = "OarStar";

        /// <summary>Engine A's lower layer (leg + plate + skeg + prop). A = the PORT engine of a twin fit,
        /// or the only centreline engine of a single fit.</summary>
        public const string LowerMotorAChildName = "MotorLowerA";
        /// <summary>Engine A's upper layer (clamp bracket + cowl).</summary>
        public const string UpperMotorAChildName = "MotorUpperA";
        /// <summary>Engine B's lower layer — the STARBOARD engine. Twin fit only.</summary>
        public const string LowerMotorBChildName = "MotorLowerB";
        /// <summary>Engine B's upper layer. Twin fit only.</summary>
        public const string UpperMotorBChildName = "MotorUpperB";

        /// <summary>Fitting slots the MESH outboard takes (ADR 0022 phase 7) — one per clamp
        /// position, so a twin is "A" and "B" and a single fit is "A" alone. Named slots (rather than
        /// an index) because the presentation service re-configures a fitting IN PLACE by slot, so a
        /// re-skin swaps the engine instead of accumulating engines.</summary>
        public static readonly string[] MotorMeshSlotNames = { "MotorA", "MotorB" };

        /// <summary>Optional knobs a caller varies. Defaults are the player boat's rig, exactly.</summary>
        public struct Options
        {
            /// <summary>Name of the visual child. Null/empty = <see cref="VisualChildName"/>, which is what
            /// the PLAYER's boat must use (BoatSpotlight finds it by name). Decor rigs that no one looks up
            /// — the ambient fleet's "Visual" — pass their own historic name so converging on this installer
            /// doesn't silently rename their children.</summary>
            public string ChildName;

            /// <summary>Multiply-tint written ONCE onto the hull picture at install (rule 7 — no per-frame
            /// colour churn). The ambient fleet paints each fisher's identity colour through this; the
            /// player's boat leaves it clear. Default (a == 0) = untinted white.</summary>
            public Color Tint;

            /// <summary>
            /// <b>Her paint — the MESH path's answer to <see cref="Tint"/>.</b> A baked ramp table
            /// that stands in for the hull def's, so two boats off one mesh can lie at one wharf in
            /// two different colours (<see cref="HullPaintSchemeDef"/>).
            ///
            /// <para>Null (the default) = the def's own ramps, byte for byte — an unpainted boat
            /// renders exactly as she did before paint existed, which is the A/B contract and is
            /// pinned by test. Ignored on the SPRITE path, where colour is baked into the cells and
            /// <see cref="Tint"/> is all there is; a sprite-variant hull carrying a scheme is not an
            /// error, it just cannot show it.</para>
            /// </summary>
            public HullPaintSchemeDef PaintScheme;

            /// <summary>Install <see cref="BoatWaveMotion"/> so the hull rides the shared wave field
            /// (ADR 0018 B2). Default (false) installs it — the field is inverted so <c>default</c> is the
            /// shipped rig.</summary>
            public bool SkipWaveMotion;

            /// <summary>Skip the oar overlays even when the visual binds them. Default (false) draws them
            /// whenever <see cref="BoatVisualDef.HasOarSheets"/> and a controller are both present.</summary>
            public bool SkipOars;

            /// <summary>Draw the oars shipped on a boat with no controller to row her: one of the player's
            /// boats that is not in use. Default (false) leaves such a boat without them.</summary>
            public bool OarsAtRest;

            /// <summary>
            /// Force a rendering variant regardless of what <see cref="BoatVisualDef.Variant"/> says —
            /// the dev A/B toggle's channel (ADR 0022 phase 4: the lobster boat is the one hull with
            /// BOTH representations, and comparing them live is the point). Null (default) = the
            /// asset's own variant. Forcing <see cref="BoatHullVariant.Mesh"/> on a hull with no
            /// usable mesh def falls back to the sprite path exactly like an asset-declared mesh
            /// would. Never persisted — assets are not mutated at runtime.
            /// </summary>
            public BoatHullVariant? VariantOverride;

            /// <summary>
            /// <b>How the HULL being worn is driven</b> — set by <see cref="ApplyHull"/> from
            /// <see cref="BoatHullDef.Propulsion"/>, and the gate on whether her outboard is drawn.
            ///
            /// <para>It exists because the dory is the first boat whose ENGINE IS AN UPGRADE. D8's
            /// answer for M1 is a second hull asset (<c>boat.dory_outboard</c>, Propulsion = Engine)
            /// wearing the SAME visual, so the visual says what she CAN wear and the hull says
            /// whether she is wearing it. Without this, buying the outboard would change nothing and
            /// the rowed dory would tow an engine she has not bought.</para>
            ///
            /// <para>Null (the default) = the caller has no hull to speak for — the ambient fleet,
            /// the rotation rig — and the VISUAL decides, exactly as it did before this field
            /// existed. Every powered hull in the game carries an engine in its own visual, so no
            /// existing boat changes.</para>
            /// </summary>
            public PropulsionType? Propulsion;
        }

        /// <summary>
        /// What the skin built, handed back so a caller can layer onto it without re-deriving the rig by
        /// name or by <c>GetComponentInChildren</c>. <b>This is the seam a new overlay binds to</b> — the
        /// coming motor layer takes <see cref="Visual"/> as its parent, <see cref="Renderer"/> for the
        /// sorting layer + base order, and <see cref="Directional"/> for the drawn heading.
        /// </summary>
        public struct Rig
        {
            /// <summary>True when a directional skin is installed. False = the plain rotating hull stands.</summary>
            public bool Skinned;
            /// <summary>The screen-aligned visual child (<see cref="VisualChildName"/>). Overlays parent here.</summary>
            public Transform Visual;
            /// <summary>The hull picture's renderer. Overlays copy its sorting layer and take orders above it.</summary>
            public SpriteRenderer Renderer;
            /// <summary>The compass component on the ROOT. Read <c>DrawnHeadingDegrees()</c>; write additive
            /// rotation ONLY through <c>VisualTiltDegrees</c>.</summary>
            public DirectionalBoatSprite Directional;
            /// <summary>The wave rider, unless the caller skipped it.</summary>
            public BoatWaveMotion Wave;
            /// <summary>The oar overlay, when this visual binds oar sheets and a controller was supplied.</summary>
            public DoryOarLayer Oars;
            /// <summary>The outboard overlay, when this visual binds a complete pair of motor sheets.</summary>
            public OutboardMotorLayer Motor;

            /// <summary>
            /// <b>The hull-presenter seam (ADR 0022 phase 1).</b> The same rig, described through
            /// <see cref="IBoatHullPresenter"/> instead of as a concrete <see cref="DirectionalBoatSprite"/>
            /// — so that when <c>MeshHullPresenter</c> lands, this field is the ONLY thing that has to start
            /// returning something else.
            ///
            /// <para><b>Nothing reads it yet, on purpose.</b> Phase 1's contract is that behaviour does not
            /// change, so the overlays keep their concrete <see cref="Directional"/> reference and are
            /// untouched. This field exists so the seam has one real production wiring point (and so the
            /// tests exercise the thing the game actually builds, not a fixture). Null when the hull is
            /// unskinned, exactly like <see cref="Directional"/>.</para>
            /// </summary>
            public IBoatHullPresenter Presenter;
        }

        /// <summary>
        /// Skin a boat root for a HULL: the data-driven entry point. Chooses the directional skin when the
        /// hull's <see cref="BoatHullDef.Visual"/> binds a full compass, and otherwise falls back to the
        /// plain rotating <see cref="BoatHullDef.Sprite"/> on <paramref name="baseRenderer"/> — the
        /// pre-skin behaviour, preserved so a hull with no facings is never stranded picture-less.
        ///
        /// <para>Because it handles BOTH directions, this is safe to call on every hull swap: skinned →
        /// unskinned removes the compass child and brings the base renderer back with the new hull's
        /// sprite; unskinned → skinned hides the base renderer and installs the compass.</para>
        /// </summary>
        /// <param name="root">The boat's PHYSICS root (the Rigidbody2D that turns with the helm).</param>
        /// <param name="baseRenderer">The root's own hull renderer — the plain rotating picture. Disabled
        /// while a directional skin is worn, but its sprite ref is left intact.</param>
        /// <param name="hull">The hull being worn. Null = no-op.</param>
        /// <param name="boat">The controller the oar overlay animates from. Null = no oars.</param>
        public static Rig ApplyHull(GameObject root, SpriteRenderer baseRenderer, BoatHullDef hull,
                                    BoatController boat, Options options = default)
        {
            if (root == null || hull == null) return default;

            // A hull is skinnable when it has EITHER a full sprite compass OR a presentable mesh
            // (ADR 0022 phase 4) — the lobster boat has both, which is what the A/B toggle compares.
            var visual = hull.Visual;
            bool skinnable = visual != null && (visual.HasFullCompass() || ShouldPresentMesh(visual, options));
            if (!skinnable)
            {
                // No skin for this hull → the plain rotating hull picture, exactly as before skins existed.
                RemoveSkin(root);
                // …still one object among the scenery (ADR 0059 step 3): the plain picture is on the root.
                BoatSortingGroup.Install(root);
                // …and no measured deck either: an unskinned hull falls back to the walk's greybox
                // rectangle. Cleared rather than left stale, so a swap DOWN from a measured hull does
                // not leave the player clamped to the boat they just sold.
                BoatDeckAreas.Write(root, null);
                // …and nothing to tie to either (M2-38). Same clear-rather-than-stale reason: a rope must
                // never stay made fast to the cleats of a hull that is no longer worn.
                BoatCleats.Write(root, hull, null);
                if (baseRenderer != null)
                {
                    baseRenderer.enabled = true;
                    if (hull.Sprite != null) baseRenderer.sprite = hull.Sprite;   // null-safe: keep what's there
                }
                if (boat != null) HullPresented?.Invoke(boat);
                return default;
            }

            // Hide the plain hull PICTURE only — never clear its sprite ref, so falling back to it later
            // (an unskinned hull) still has something to draw.
            if (baseRenderer != null) baseRenderer.enabled = false;
            // The hull speaks for herself about her own propulsion: an engine that is an UPGRADE
            // (the dory's) is drawn only on the hull that bought it. Callers with no hull in hand
            // (Apply, below) leave it null and the visual decides, as it always did.
            options.Propulsion = hull.Propulsion;
            Rig rig = Apply(root, visual, boat, options);
            if (boat != null) HullPresented?.Invoke(boat);
            return rig;
        }

        /// <summary>
        /// Install a skin from a <see cref="BoatVisualDef"/> directly, for callers that carry facings as
        /// their own data rather than as a hull (the ambient fleet, the rotation-test harness). Prefer
        /// <see cref="ApplyHull"/> when a <see cref="BoatHullDef"/> is in hand — it also handles the
        /// unskinned fallback.
        /// </summary>
        public static Rig Apply(GameObject root, BoatVisualDef visual, BoatController boat,
                                Options options = default)
        {
            if (root == null || visual == null) return default;

            // SHE SORTS AS ONE OBJECT (ADR 0059 step 3), on both presentation paths: a root SortingGroup at
            // the decor band's Y-sort at her waterline pivot, one rung behind, so another boat, a pier, a rock
            // or the player ashore sorts against the whole boat by where she lies. Everything under the root
            // (the hull at visual.SortingOrder, its fittings, the deck, whoever is aboard) keeps its order
            // INSIDE the group, which is what those orders always meant.
            BoatSortingGroup.Install(root);

            // WHERE THE PLAYER MAY STAND, before either presentation branch: the walkable polygons are
            // hull geometry and belong to the hull whichever way she is DRAWN (M2-37's data half). Null
            // for an unmeasured hull, which is how the deck-walk knows to keep its greybox rectangle.
            BoatDeckAreas.Write(root, visual.Deck);

            // WHERE A ROPE MAY BE MADE FAST (M2-38), from the same imported sidecar and written at the
            // same moment, so the walkable area and the cleats can never come from different hulls. The
            // hull is needed for her draught — how far a fitting stands above the water she floats in.
            BoatCleats.Write(root, boat != null ? boat.Hull : null, visual.Deck);

            // THE VARIANT BRANCH (ADR 0022 phase 4). Mesh when the data says so AND the mesh is
            // actually presentable here (usable def + a registered presentation service); otherwise
            // the sprite compass, which stays the default for every other hull — and the fallback
            // for a mesh hull in a context with no mesh path (edit-time scene builders).
            if (ShouldPresentMesh(visual, options))
                return ApplyMesh(root, visual, boat, options);

            if (!visual.HasFullCompass()) return default;

            // (1) The visual CHILD: screen-aligned, carries the hull picture. Reused if a skin is already
            // worn, so a re-skin swaps the art instead of stacking a second rig.
            var child = GetOrMakeVisualChild(root, options);

            // A child coming back from the MESH path (the A/B toggle's other direction) still hosts
            // the facet renderer + driver; strip them or two hulls draw at once.
            RemoveMeshPresentation(root, child);

            var sr = child.GetComponent<SpriteRenderer>();
            if (sr == null) sr = child.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = visual.Facings[0];          // North until the first LateUpdate snaps to the heading
            sr.sortingOrder = visual.SortingOrder;
            // ONE colour write, at install time (rule 7). Multiply-tint shifts the WHOLE sprite, which is
            // why the ambient fleet's default strength is subtle. A default (zero-alpha) Tint = untinted.
            sr.color = options.Tint.a > 0f ? options.Tint : Color.white;

            // (2) The compass, on the ROOT (it counter-rotates the child back to screen-identity).
            var directional = root.GetComponent<DirectionalBoatSprite>();
            if (directional == null) directional = root.AddComponent<DirectionalBoatSprite>();
            directional.Configure(
                visual.Facings, sr,
                zeroHeadingDegrees: visual.ZeroHeadingDegrees,   // element 0 is the North-facing sprite
                smoothModeSprite: visual.Facings[0],             // unused in Snap; same art if toggled
                mode: DirectionalBoatSprite.RotationMode.SnapDirectional,
                // Per-ARTWORK, never global: the hand-exported iso sheets are baked CCW, while the
                // RigBaker outputs (cape, lobster) are genuinely CW.
                facingsAreCounterClockwise: visual.FacingsAreCounterClockwise,
                // Also per-artwork, and for the same reason: the iso kits were baked by a 40° camera, and
                // art baked by no camera at all is a plain plan view at 90°. Everything anchored to a
                // point ON the hull picture reads it
                // off here — this component is where an artwork's own facts live.
                bakeElevationDegrees: visual.ArtBakeElevationDegrees,
                // …and her flotation datum, the third per-artwork fact of the same family: how far up
                // this drawing the sea stands when she is at rest. This branch only ever runs for a
                // SPRITE hull, so the visual's own field is the right half of the resolution rule
                // (a mesh hull's waterline rides its def, through MeshHullDriver).
                designWaterlineMeters: visual.DesignWaterlineMeters);

            // (3) The rock grid: DirectionalBoatSprite draws rockGrid[heading·frames + RockFrame] instead
            // of the static facing, and BoatWaveMotion sets RockFrame from the wave phase under the hull —
            // so the rock is DRAWN from the real sea, not faked on the transform. Clearing it (a visual
            // with no grid) restores the static compass + the legacy transform rock.
            if (visual.HasRockGrid()) directional.ConfigureRock(visual.RockGrid, visual.RockFrameCount);
            else directional.ConfigureRock(null, 1);

            // (4) The presenter seam (ADR 0022) — built BEFORE the overlays now that they read
            // through it (the phase-4 repointing). A description of the rig being built, not a
            // second rig. The ONLY anchor the runtime has a real value for today is the motor mount
            // (BoatVisualDef.MotorMountLocalMeters, transcribed from the rig's MOUNT), so it is the
            // only one defined — an anchor with no authored point must MISS, not silently return the
            // origin.
            var anchors = new SpriteHullAnchors(directional, child);
            if (visual.HasMotor()) anchors.Define(BoatAnchorId.MotorMount, visual.MotorMountLocalMeters);
            var presenter = new SpriteHullPresenter(directional, anchors);
            WriteHost(root, presenter);

            // (5) The hull rides the shared wave field (ADR 0018 B2) — VISUAL only: roll/pitch/bob go to
            // the CHILD, and the roll routes through the presenter's VisualTiltDegrees because the
            // compass component stomps the child's world rotation every LateUpdate (a direct write is eaten).
            BoatWaveMotion wave = null;
            if (!options.SkipWaveMotion)
            {
                wave = root.GetComponent<BoatWaveMotion>();
                if (wave == null) wave = root.AddComponent<BoatWaveMotion>();
                MooredTug.Ensure(root, child);   // before the wave motion reads her resting line
                wave.Configure(child, presenter);
                EnsureTideRide(root);
            }

            // (6) The oars: baked per-side overlays, animated from the boat's REAL per-oar state.
            var oars = (!options.SkipOars && boat != null && visual.HasOarSheets())
                ? WireOars(root, child, sr, visual, boat, presenter)
                : RemoveOars(root, child);

            // (7) The outboard: the skiffs' remote-steer engine, swivelled from the boat's REAL helm. Same
            // shape as the oars — a complete pair of sheets, or nothing. Note this needs no controller to
            // INSTALL (an unmanned skiff still draws its engine, dead ahead); the layer's own manned-helm
            // gate handles the driving. Mutually exclusive with the oars: their sorting bands overlap, so a
            // visual binding both would z-fight — we drop the MOTOR and shout, because the oars are the
            // older, load-bearing rig and a rowboat that grew an engine is the authoring mistake.
            OutboardMotorLayer motor;
            if (visual.HasMotor() && visual.HasConflictingOverlays())
            {
                Debug.LogError($"[BoatHullSkinner] Visual '{visual.Id}' binds BOTH oar sheets and motor " +
                               "sheets. Their sorting bands overlap (oars hull+1/+2 vs the motor's lower " +
                               "layer hull+1/+2 when it draws over the hull), so the engine leg and the " +
                               "port oar would fight for the same order. The MOTOR is dropped. Author the " +
                               "hull as rowed OR powered, not both.");
                motor = RemoveMotor(root, child);
            }
            else
            {
                motor = visual.HasMotor()
                    ? WireMotor(root, child, sr, visual, boat, presenter)
                    : RemoveMotor(root, child);
            }

            return new Rig
            {
                Skinned = true, Visual = child, Renderer = sr,
                Directional = directional, Wave = wave, Oars = oars, Motor = motor,
                Presenter = presenter,
            };
        }

        // ---- the mesh path (ADR 0022 phase 4) ----------------------------------------------------

        /// <summary>
        /// True when <paramref name="visual"/> should be presented as a real-time mesh HERE AND NOW:
        /// the data asks for it (asset variant, or the dev A/B override), the baked def is usable,
        /// and a presentation service is registered (Art self-registers at runtime; edit-time
        /// builders have none, so built scenes always serialise the sprite rig and the mesh is
        /// chosen live per run).
        /// </summary>
        public static bool ShouldPresentMesh(BoatVisualDef visual, Options options = default)
        {
            if (visual == null) return false;
            var variant = options.VariantOverride ?? visual.Variant;
            if (variant != BoatHullVariant.Mesh) return false;
            if (!visual.HasHullMesh())
            {
                // Asked for a mesh it cannot draw — say so once per apply, then let the sprite stand.
                Debug.LogWarning($"[BoatHullSkinner] Visual '{visual.Id}' wants the MESH variant but its " +
                                 "HullMesh def is missing or unusable. Falling back to the sprite compass. " +
                                 "Re-run Hidden Harbours ▸ Dev ▸ 3D Hulls ▸ Bake for this rig.");
                return false;
            }
            return HullMeshPresentation.Service != null;
        }

        /// <summary>
        /// Install the MESH rig (ADR 0022 phase 4): the same screen-aligned visual child, hosting the
        /// facet renderer (installed through the Core seam — Boats never sees a URP type) instead of a
        /// SpriteRenderer, driven by <see cref="MeshHullDriver"/> on the ROOT. Continuous heading,
        /// continuous wave rock; sorts against sprites whole-object at the visual's own SortingOrder,
        /// exactly as the baked sprite would (a local order inside the boat's root group, ADR 0059). Sprite-only overlays (oars, outboard) cannot ride a mesh
        /// hull — their sheets are baked per facing cell — so a visual binding them here is refused
        /// loudly rather than drawn wrongly.
        /// </summary>
        private static Rig ApplyMesh(GameObject root, BoatVisualDef visual, BoatController boat,
                                     Options options)
        {
            var child = GetOrMakeVisualChild(root, options);

            // Tear the SPRITE rig off this child/root (the A/B toggle's other direction): the compass
            // component, the hull picture, and any overlay the previous hull wore.
            var directional = root.GetComponent<DirectionalBoatSprite>();
            if (directional != null)
            {
                directional.enabled = false;
                DestroyComponent(directional);
            }
            var srOld = child.GetComponent<SpriteRenderer>();
            if (srOld != null)
            {
                srOld.enabled = false;
                DestroyComponent(srOld);
            }
            RemoveOars(root, child);
            RemoveMotor(root, child);

            // ADR 0022 phase 7: a fitting the visual carries as a MESH is not "skipped", it is drawn —
            // so only warn about the sheets a mesh really cannot wear. The oars crossed over first,
            // the outboards followed, and between them that is every sprite overlay in the game.
            bool oarsGoMesh = visual.HasOarMeshes();
            bool motorGoesMesh = visual.HasMotorMesh() && EngineIsFitted(options);
            if ((visual.HasOarSheets() && !oarsGoMesh) || (visual.HasMotor() && !motorGoesMesh))
                Debug.LogWarning($"[BoatHullSkinner] Visual '{visual.Id}' binds oar/motor SHEETS but is " +
                                 "presented as a MESH hull — sprite overlays are baked per facing cell and " +
                                 "cannot ride a continuously-rotating mesh. They are skipped. Bake that " +
                                 "fitting as a mesh (Hidden Harbours ▸ Dev ▸ 3D Hulls ▸ Bake ALL hull " +
                                 "fittings) and wire it, as the dory's oars are.");

            // The facet renderer, through the Core seam. Install is idempotent (a re-skin reconfigures).
            var renderer = HullMeshPresentation.Service.Install(child.gameObject, visual.HullMesh,
                                                                options.PaintScheme);
            if (renderer == null)
            {
                // The service refused (unusable def caught late). Fall back to the sprite path if the
                // compass exists; otherwise stand down to the plain hull. Never leave an invisible boat.
                RemoveMeshPresentation(root, child);
                if (visual.HasFullCompass())
                {
                    var fallback = options;
                    fallback.VariantOverride = BoatHullVariant.Sprite;
                    return Apply(root, visual, boat, fallback);
                }
                return default;
            }
            renderer.SetSorting(SortingLayer.NameToID("Default"), visual.SortingOrder);

            // The driver on the ROOT (heading is a fact about the root), posing the renderer each
            // LateUpdate from the true heading + the wave phase, through the def's measured facts.
            var driver = root.GetComponent<MeshHullDriver>();
            if (driver == null) driver = root.AddComponent<MeshHullDriver>();
            driver.Configure(child, renderer, visual.HullMesh, visual.ZeroHeadingDegrees);
            driver.Wears(visual.HullMesh, options.PaintScheme);

            var meshAnchors = new MeshHullAnchors(driver);
            if (visual.HasMotor()) meshAnchors.Define(BoatAnchorId.MotorMount, visual.MotorMountLocalMeters);
            var presenter = new MeshHullPresenter(driver, meshAnchors);
            WriteHost(root, presenter);

            // The fittings (ADR 0022 phase 7). Attached AFTER the hull, because a fitting is parented
            // to the hull's posed mesh child and inherits heading, rock and heave from it — which is
            // what makes the sprite path's rock coupling, part split and draw-order rules unnecessary.
            //
            // THE ENGINE GOES ON FIRST, and the order is load-bearing now: a boat that is under power
            // ships her oars (§7.7 — "bind the motor mesh, ship the oars"), so the oar layer is handed
            // the motor layer and must be able to find it already standing.
            OutboardMotorMeshLayer motorLayer = null;
            // The outboard needs no controller to INSTALL — an unmanned boat still shows her engine,
            // dead ahead — exactly as on the sprite path. The layer's own manned-helm gate drives it.
            if (motorGoesMesh) motorLayer = WireMotorMeshes(root, child, visual, boat);
            else RemoveMotorMeshes(root, child);

            if (!options.SkipOars && (boat != null || options.OarsAtRest) && oarsGoMesh) WireOarMeshes(root, child, visual, boat, motorLayer);
            else RemoveOarMeshes(root, child);

            // Her helm bar (a jetski's handlebars) installs with no controller too: unmanned, dead ahead.
            if (visual.HasHelmBarMesh()) WireHelmBar(root, child, visual, boat);
            else RemoveHelmBar(root, child);

            // Her drawn sail, after the helm bar whose angle its tiller extension follows. No controller
            // needed: a boat nobody sails shows it rolled on the boom.
            if (visual.SailRig != null && visual.SailRig.IsUsable()) WireSail(root, child, visual, boat, driver);
            else RemoveSail(root, child);

            // The hull rides the SAME shared wave field as every sprite hull — the presenter's
            // continuous-rock capability just stops the phase being quantised to frames.
            BoatWaveMotion wave = null;
            if (!options.SkipWaveMotion)
            {
                wave = root.GetComponent<BoatWaveMotion>();
                if (wave == null) wave = root.AddComponent<BoatWaveMotion>();
                MooredTug.Ensure(root, child);   // before the wave motion reads her resting line
                wave.Configure(child, presenter);
                EnsureTideRide(root);
            }

            return new Rig
            {
                Skinned = true, Visual = child,
                Renderer = null,        // no SpriteRenderer on the mesh path — callers null-check (they did already)
                Directional = null,     // ...and no compass component: the presenter IS the description
                Wave = wave, Oars = null, Motor = null,
                Presenter = presenter,
            };
        }

        /// <summary>
        /// True when the hull being skinned actually HAS the engine her visual can draw.
        ///
        /// <para>The dory is the first boat where those differ: her outboard is a purchase (D8), so
        /// <c>visual.dory_iso</c> carries a motor fitting that only <c>boat.dory_outboard</c> wears.
        /// A caller that names no propulsion (the ambient fleet, the rotation rig) gets the old
        /// answer — the visual decides — because every other powered hull in the game carries her
        /// engine in her own visual and nothing about her changes.</para>
        /// </summary>
        private static bool EngineIsFitted(Options options) =>
            !options.Propulsion.HasValue ||
            BoatController.UsesEngineHelm(options.Propulsion.Value);

        /// <summary>
        /// Bolt both oar meshes to an installed mesh hull and hand them to
        /// <see cref="DoryOarMeshLayer"/>, which poses them from the same per-oar state the sprite
        /// oars animate from. Both or neither: if either fitting is refused by the service, the layer
        /// is removed rather than left rowing with one oar.
        ///
        /// <para><paramref name="motor"/> is this boat's outboard, when she has one: a dory under
        /// power stows her oars fore and aft in the boat (the visual's OarStow) rather than trailing them, and cutting the engine
        /// brings them back out. Null on a rowed hull, which is every hull that reaches here today
        /// except the dory with her kicker.</para>
        /// </summary>
        private static void WireOarMeshes(GameObject root, Transform child, BoatVisualDef visual,
                                          BoatController boat, OutboardMotorMeshLayer motor = null)
        {
            var service = HullMeshPresentation.Service;
            IHullPropRenderer port = service?.AttachProp(child.gameObject, visual.OarPortMesh, PortOarChildName);
            IHullPropRenderer star = service?.AttachProp(child.gameObject, visual.OarStarMesh, StarOarChildName);

            if (port == null || star == null)
            {
                Debug.LogError($"[BoatHullSkinner] Visual '{visual.Id}' is a MESH hull whose oar " +
                               "fittings could not be attached (the presentation service refused one " +
                               "or both). Removing the pair — a dory rowing with one oar is worse " +
                               "than the honest failure. Re-bake the fittings and check the defs load.");
                RemoveOarMeshes(root, child);
                return;
            }

            var layer = root.GetComponent<DoryOarMeshLayer>();
            if (layer == null) layer = root.AddComponent<DoryOarMeshLayer>();
            layer.Configure(port, star, boat, motor);
            // The rowing station: the rower's hands are put on these oars' handles, his hips on the
            // thwart and his feet on the boards (the hull's own Rowing data).
            layer.ConfigureStation(visual.OarPortMesh.PivotLocalMeters, visual.OarStarMesh.PivotLocalMeters,
                                   in visual.Rowing, visual.ResolveDesignWaterlineMeters());
            // Where the oars lie under power (owner 2026-11-22): stowed fore and aft in the boat.
            layer.ConfigureStow(in visual.OarStow, visual.OarPortMesh.PivotLocalMeters,
                                visual.OarStarMesh.PivotLocalMeters);

            // The oar splash (owner ruling 2026-11-13) rides the same wiring: it reads the poses this
            // layer draws and the hull driver's projection, so it exists exactly when rowed mesh oars
            // do and is re-pointed, never stacked, on a re-skin.
            var driver = root.GetComponent<MeshHullDriver>();
            var splash = root.GetComponent<DoryOarSplashEmitter>();
            if (driver == null)
            {
                if (splash != null) DestroyComponent(splash);
                return;
            }
            if (splash == null) splash = root.AddComponent<DoryOarSplashEmitter>();
            splash.Configure(layer, driver, boat, visual.OarPortMesh.PivotLocalMeters,
                             visual.OarStarMesh.PivotLocalMeters, in visual.OarSplash);
        }

        /// <summary>
        /// Bolt the MESH outboard to an installed mesh hull and hand it to
        /// <see cref="OutboardMotorMeshLayer"/>, which swivels it from the same helm-and-cadence state
        /// machine the sprite engine uses.
        ///
        /// <para><b>The twin is not a second asset.</b> It is this same fitting instantiated once per
        /// clamp position the def carries (±0.34 m), each posed by the same rotation and offset
        /// laterally — no second bake, and no draw-the-far-engine-first rule, because the two share
        /// the hull's depth buffer. A visual asking for a twin whose def declares no mounts falls back
        /// to one centreline engine and says so, rather than silently stacking two in the same place.</para>
        /// </summary>
        private static OutboardMotorMeshLayer WireMotorMeshes(GameObject root, Transform child,
                                                              BoatVisualDef visual, BoatController boat)
        {
            var service = HullMeshPresentation.Service;
            bool twin = visual.MotorFit == OutboardMotorLayer.MotorFit.Twin;
            float[] mounts = visual.MotorMesh.MountsForFit(twin);

            if (twin && mounts.Length < 2)
                Debug.LogError($"[BoatHullSkinner] Visual '{visual.Id}' asks for a TWIN outboard but " +
                               $"fitting '{visual.MotorMesh.Id}' declares no lateral mounts, so both " +
                               "engines would sit in the same place. Fitting ONE on the centreline " +
                               "instead. Re-bake the fitting — its rig states the spacing " +
                               "(MOTOR.mounts.dual).");

            if (mounts.Length > MotorMeshSlotNames.Length)
            {
                Debug.LogError($"[BoatHullSkinner] Visual '{visual.Id}': fitting " +
                               $"'{visual.MotorMesh.Id}' declares {mounts.Length} clamp positions but " +
                               $"only {MotorMeshSlotNames.Length} slots are named. Add slot names " +
                               "rather than reusing one — two engines in one slot is one engine.");
                RemoveMotorMeshes(root, child);
                return null;
            }

            var engines = new IHullPropRenderer[mounts.Length];
            for (int i = 0; i < mounts.Length; i++)
                engines[i] = service?.AttachProp(child.gameObject, visual.MotorMesh, MotorMeshSlotNames[i]);

            for (int i = 0; i < engines.Length; i++)
            {
                if (engines[i] != null) continue;
                Debug.LogError($"[BoatHullSkinner] Visual '{visual.Id}' is a MESH hull whose outboard " +
                               "could not be attached (the presentation service refused it). Removing " +
                               "the engine — a boat with half a twin is worse than the honest failure. " +
                               "Re-bake the fitting and check the def loads.");
                RemoveMotorMeshes(root, child);
                return null;
            }

            // THE BORROWED-FITTING SHIFT, written once at install (rule 7 — it is a fact of the fit,
            // not of the frame). Zero for every hull wearing her own engine; the dory's own kicker is
            // written but not yet baked, so she hangs the punt's and this is what puts it on HER
            // transom instead of leaving it where the punt's rig injected it.
            for (int i = 0; i < engines.Length; i++)
                engines[i].FitmentOffsetMeters = visual.MotorMeshFitmentOffsetMeters;

            // Any slot beyond this fit's engine count is a leftover from a TWIN hull worn before.
            for (int i = mounts.Length; i < MotorMeshSlotNames.Length; i++)
                service?.DetachProp(child.gameObject, MotorMeshSlotNames[i]);

            var layer = root.GetComponent<OutboardMotorMeshLayer>();
            if (layer == null) layer = root.AddComponent<OutboardMotorMeshLayer>();
            layer.Configure(engines, mounts, boat, visual.MotorColumnCount,
                            visual.MotorMaxSteerDegrees, visual.MotorMesh.MaxTiltDegrees);

            WireMotorFit(child, visual);
            WireTiller(root, visual, layer, boat);
            return layer;
        }

        /// <summary>The slot the motor fit (the dory's stern bench and motor board) hangs in.</summary>
        public const string MotorFitChildName = "MotorFit";

        /// <summary>
        /// Hang what a hull gains with her engine besides the engine itself (the dory's stern bench and
        /// transom motor board), only while the engine is fitted: the plain dory stays plain. A visual
        /// with no motor fit, or one the service refuses, simply goes without it.
        /// </summary>
        private static void WireMotorFit(Transform child, BoatVisualDef visual)
        {
            var service = HullMeshPresentation.Service;
            if (visual.MotorFitMesh == null)
            {
                service?.DetachProp(child.gameObject, MotorFitChildName);
                return;
            }
            if (service?.AttachProp(child.gameObject, visual.MotorFitMesh, MotorFitChildName) == null)
                Debug.LogError($"[BoatHullSkinner] Visual '{visual.Id}' names a motor fit that could not be " +
                               "attached (the presentation service refused it). Her engine hangs without its " +
                               "bench. Re-bake the fitting and check the def loads.");
        }

        /// <summary>
        /// The tiller seat (<see cref="OutboardTillerStation"/>) beside the engine it steers, when the
        /// visual's <see cref="BoatVisualDef.Tiller"/> is enabled; removed otherwise. Its grip turns with
        /// the FIRST engine, exactly as that engine's mesh is drawn (its pivot, clamp and borrowed-fitting
        /// shift).
        /// </summary>
        private static void WireTiller(GameObject root, BoatVisualDef visual, OutboardMotorMeshLayer motor,
                                       BoatController boat)
        {
            var station = root.GetComponent<OutboardTillerStation>();
            if (!visual.Tiller.Enabled || motor == null || motor.EngineCount == 0)
            {
                if (station != null) DestroyComponent(station);
                return;
            }
            if (station == null) station = root.AddComponent<OutboardTillerStation>();
            station.Configure(motor, boat, visual.MotorMesh.PivotLocalMeters,
                              HullPropFitment.Mount(motor.MountMeters(0), visual.MotorMeshFitmentOffsetMeters),
                              in visual.Tiller);
        }

        /// <summary>A hull that wears no oar meshes must not keep the previous hull's — and must not
        /// take her ENGINE off on the way past, which is why this detaches by slot.</summary>
        private static void RemoveOarMeshes(GameObject root, Transform child)
        {
            var layer = root != null ? root.GetComponent<DoryOarMeshLayer>() : null;
            if (layer != null) DestroyComponent(layer);
            var splash = root != null ? root.GetComponent<DoryOarSplashEmitter>() : null;
            if (splash != null) DestroyComponent(splash);
            if (child == null) return;
            HullMeshPresentation.Service?.DetachProp(child.gameObject, PortOarChildName);
            HullMeshPresentation.Service?.DetachProp(child.gameObject, StarOarChildName);
        }

        /// <summary>The slot the helm bar fitting hangs in.</summary>
        public const string HelmBarChildName = "HelmBar";

        private static void WireHelmBar(GameObject root, Transform child, BoatVisualDef visual, BoatController boat)
        {
            IHullPropRenderer bar = HullMeshPresentation.Service?.AttachProp(child.gameObject, visual.HelmBarMesh,
                                                                             HelmBarChildName);
            if (bar == null)
            {
                Debug.LogError($"[BoatHullSkinner] Visual '{visual.Id}' names a helm bar fitting that could " +
                               "not be attached (the presentation service refused it). She is drawn " +
                               "without it. Re-bake the fitting and check the def loads.");
                RemoveHelmBar(root, child);
                return;
            }
            var layer = root.GetComponent<HelmBarMeshLayer>();
            if (layer == null) layer = root.AddComponent<HelmBarMeshLayer>();
            layer.Configure(bar, boat, visual.HelmBarMesh.SteerAxisLocal, visual.HelmBarMesh.MaxSteerDegrees);
        }

        /// <summary>A hull that wears no helm bar must not keep the previous hull's.</summary>
        private static void RemoveHelmBar(GameObject root, Transform child)
        {
            var layer = root != null ? root.GetComponent<HelmBarMeshLayer>() : null;
            if (layer != null) DestroyComponent(layer);
            if (child != null) HullMeshPresentation.Service?.DetachProp(child.gameObject, HelmBarChildName);
        }

        /// <summary>The slot the drawn sail hangs in.</summary>
        public const string SailChildName = "Sail";

        private static void WireSail(GameObject root, Transform child, BoatVisualDef visual, BoatController boat,
                                     MeshHullDriver driver)
        {
            // Her own copy of the fitting: the sail's shape is laid per boat, never into the shared asset.
            HullPropMeshDef own = SailMeshLayer.MakeOwnFitting(visual.SailRig);
            IHullPropRenderer sail = HullMeshPresentation.Service?.AttachProp(child.gameObject, own, SailChildName);
            var layer = root.GetComponent<SailMeshLayer>();
            if (layer == null) layer = root.AddComponent<SailMeshLayer>();
            layer.Configure(visual.SailRig, own, sail, boat, driver);
            if (sail == null)
            {
                Debug.LogError($"[BoatHullSkinner] Visual '{visual.Id}' names a sail that could not be attached " +
                               "(the presentation service refused it). She is drawn without it.");
                RemoveSail(root, child);
                return;
            }
            var station = root.GetComponent<SailTillerStation>();
            if (!visual.Tiller.Enabled)
            {
                if (station != null) DestroyComponent(station);
                return;
            }
            if (station == null) station = root.AddComponent<SailTillerStation>();
            station.Configure(layer, boat, in visual.Tiller);
        }

        /// <summary>A hull with no drawn sail must not keep the previous hull's.</summary>
        private static void RemoveSail(GameObject root, Transform child)
        {
            var station = root != null ? root.GetComponent<SailTillerStation>() : null;
            if (station != null) DestroyComponent(station);
            var layer = root != null ? root.GetComponent<SailMeshLayer>() : null;
            if (layer != null) DestroyComponent(layer);
            if (child != null) HullMeshPresentation.Service?.DetachProp(child.gameObject, SailChildName);
        }

        /// <summary>A hull that wears no mesh outboard must not keep the previous hull's.</summary>
        private static void RemoveMotorMeshes(GameObject root, Transform child)
        {
            var layer = root != null ? root.GetComponent<OutboardMotorMeshLayer>() : null;
            if (layer != null) DestroyComponent(layer);
            var tiller = root != null ? root.GetComponent<OutboardTillerStation>() : null;
            if (tiller != null) DestroyComponent(tiller);
            if (child == null) return;
            for (int i = 0; i < MotorMeshSlotNames.Length; i++)
                HullMeshPresentation.Service?.DetachProp(child.gameObject, MotorMeshSlotNames[i]);
            HullMeshPresentation.Service?.DetachProp(child.gameObject, MotorFitChildName);
        }

        /// <summary>Strip the mesh presentation off a boat (renderer via the Art service, driver on the
        /// root). Safe when none is present, and safe with no service registered.</summary>
        private static void RemoveMeshPresentation(GameObject root, Transform child)
        {
            RemoveOarMeshes(root, child);
            RemoveMotorMeshes(root, child);
            RemoveHelmBar(root, child);
            RemoveSail(root, child);
            // A hull leaving the mesh path takes EVERY fitting with her, including any slot this
            // build does not know the name of.
            if (child != null) HullMeshPresentation.Service?.DetachProps(child.gameObject);
            if (child != null) HullMeshPresentation.Service?.Remove(child.gameObject);
            var driver = root != null ? root.GetComponent<MeshHullDriver>() : null;
            if (driver != null) DestroyComponent(driver);
        }

        /// <summary>The screen-aligned visual child both paths share (created or reused — a re-skin is
        /// a swap, not a pile). Same child, same load-bearing default name (BoatSpotlight finds it BY
        /// NAME), whichever path dresses it.</summary>
        private static Transform GetOrMakeVisualChild(GameObject root, Options options)
        {
            string childName = string.IsNullOrEmpty(options.ChildName) ? VisualChildName : options.ChildName;
            var child = root.transform.Find(childName);
            if (child == null)
            {
                var go = new GameObject(childName);
                go.transform.SetParent(root.transform, false);
                child = go.transform;
            }
            child.gameObject.SetActive(true);
            child.localPosition = Vector3.zero;
            return child;
        }

        /// <summary>Publish the presenter on the root's <see cref="BoatHullPresenterHost"/> so consumers
        /// that bind by GameObject (deck walk, deck containers, the wake) resolve the seam instead of a
        /// concrete component.</summary>
        private static void WriteHost(GameObject root, IBoatHullPresenter presenter)
        {
            var host = root.GetComponent<BoatHullPresenterHost>();
            if (host == null) host = root.AddComponent<BoatHullPresenterHost>();
            host.Presenter = presenter;
            // Every skinned hull is a deck things can be set down on (IDeckSetDown). Idempotent across
            // re-skins: what stands on her deck stays, re-drawn on the new hull from its deck spot.
            DeckSetDownHost.EnsureOn(root);
        }

        /// <summary>
        /// Strip a directional skin off a boat root (the skinned → unskinned half of a hull swap). Leaves
        /// the base hull renderer to the caller. Safe on a root that was never skinned.
        /// </summary>
        public static void RemoveSkin(GameObject root)
        {
            if (root == null) return;

            var directional = root.GetComponent<DirectionalBoatSprite>();
            if (directional != null) DestroyComponent(directional);

            // The mesh path's components (ADR 0022 phase 4): the driver on the root, the facet
            // renderer on the visual child (removed through the Art service), and the published
            // presenter. Safe no-ops on a boat that never wore a mesh.
            RemoveMeshPresentation(root, root.transform.Find(VisualChildName));
            var host = root.GetComponent<BoatHullPresenterHost>();
            if (host != null) host.Presenter = null;

            // BoatWaveMotion idles harmlessly with a null visual, but re-point it anyway so it can never
            // drive a destroyed transform.
            var wave = root.GetComponent<BoatWaveMotion>();
            if (wave != null) wave.Configure(null, (IBoatHullPresenter)null);

            var oars = root.GetComponent<DoryOarLayer>();
            if (oars != null) DestroyComponent(oars);

            var motor = root.GetComponent<OutboardMotorLayer>();
            if (motor != null) DestroyComponent(motor);

            // Destroying the visual child takes every overlay's renderer with it, so the layers above only
            // need their COMPONENTS stripped off the root — they'd otherwise idle pointing at dead renderers.
            var child = root.transform.Find(VisualChildName);
            if (child != null) DestroyObject(child.gameObject);
        }

        // ---- oars --------------------------------------------------------------------------------

        // Both oar renderers are CHILDREN of the hull's visual child, so they inherit the exact snap /
        // counter-rotation treatment the hull gets (they must never smooth-rotate while the hull snaps) and
        // register pixel-perfect on it — the sheets share the hull's cell + waterline pivot, so
        // localPosition is zero. Draw order follows the art README (hull → port oar → star oar) on the
        // hull's own sorting layer, so the oars always draw ON the hull and never against each other.
        private static DoryOarLayer WireOars(GameObject root, Transform visual, SpriteRenderer hullVisual,
                                             BoatVisualDef def, BoatController boat,
                                             IBoatHullPresenter hull)
        {
            var portSr = MakeOarRenderer(visual, PortOarChildName, hullVisual,
                                         def.OarPort[DoryOarMath.RestingColumn], hullVisual.sortingOrder + 1);
            var starSr = MakeOarRenderer(visual, StarOarChildName, hullVisual,
                                         def.OarStar[DoryOarMath.RestingColumn], hullVisual.sortingOrder + 2);

            var layer = root.GetComponent<DoryOarLayer>();
            if (layer == null) layer = root.AddComponent<DoryOarLayer>();
            layer.Configure(def.OarPort, def.OarStar, portSr, starSr, boat, hull,
                            def.HeadingCount, def.OarColumnCount);
            return layer;
        }

        /// <summary>
        /// ⭐ <b>EVERY HULL THAT FLOATS RIDES THE TIDE</b> (owner playtest 2026-09-06 — "boats dont ride
        /// the tide"). Installed here, beside the wave motion and behind the same gate, for the same
        /// reason that one is: a boat is put on the water in half a dozen places (a region's moored
        /// fleet, the review moorage, the intro's arrival, the player's own dory) and a ride wired per
        /// caller is a ride the next caller forgets. Whatever installs a hull that answers the sea now
        /// installs the whole of the sea she answers.
        ///
        /// <para>Idempotent, and it configures nothing: the component's own defaults are the honest
        /// reading — her picture is correct at the game's datum (where a builder's plain plan point puts
        /// her) and her draught is read live off the hull she is. A rig that knows better calls
        /// <see cref="HullTideRide.Configure"/>.</para>
        /// </summary>
        internal static void EnsureTideRide(GameObject root)
        {
            if (root.GetComponent<HullTideRide>() == null) root.AddComponent<HullTideRide>();
        }

        private static SpriteRenderer MakeOarRenderer(Transform visual, string name, SpriteRenderer hullVisual,
                                                      Sprite first, int sortingOrder)
        {
            var existing = visual.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(visual, false);
            go.SetActive(true);
            go.transform.localPosition = Vector3.zero;    // shared pivot ⇒ pixel-perfect registration

            var r = go.GetComponent<SpriteRenderer>();
            if (r == null) r = go.AddComponent<SpriteRenderer>();
            r.sprite = first;
            r.sortingLayerID = hullVisual.sortingLayerID; // same layer as the hull — only the order differs
            r.sortingOrder = sortingOrder;
            return r;
        }

        // A hull whose visual binds no oar sheets must not keep the previous hull's oars floating over it.
        private static DoryOarLayer RemoveOars(GameObject root, Transform visual)
        {
            var layer = root.GetComponent<DoryOarLayer>();
            if (layer != null) DestroyComponent(layer);
            if (visual != null)
            {
                var port = visual.Find(PortOarChildName);
                if (port != null) DestroyObject(port.gameObject);
                var star = visual.Find(StarOarChildName);
                if (star != null) DestroyObject(star.gameObject);
            }
            return null;
        }

        // ---- the outboard ------------------------------------------------------------------------

        // The four (or two) motor renderers are CHILDREN of the hull's visual child, exactly like the oars
        // and for exactly the same two reasons: they inherit the hull's snap / counter-rotation treatment
        // for free (DirectionalBoatSprite stomps that child's world rotation to screen-identity every
        // LateUpdate, so a sibling would have to re-derive it), and the motor cell shares the hull's pivot
        // (motor 272×216 pivot (136,120) vs hull 244×216 pivot (122,120) — both normalise to the same
        // origin), so localPosition zero registers pixel-perfect. Pin by PIVOT, never by corners.
        //
        // Sorting is NOT set here: OutboardMotorLayer re-decides each renderer's order every frame, because
        // the lower layer's band FLIPS under the hull across the stern-away headings (SE/S/SW). Handing it
        // a static order would be a lie that only shows up when the owner turns the boat.
        private static OutboardMotorLayer WireMotor(GameObject root, Transform visual, SpriteRenderer hullVisual,
                                                 BoatVisualDef def, BoatController boat,
                                                 IBoatHullPresenter hull)
        {
            bool twin = def.MotorFit == OutboardMotorLayer.MotorFit.Twin;
            int center = OutboardMotorMath.CenterColumn(def.MotorColumnCount);   // wake dead ahead, never hard-over

            var lowerA = MakeMotorRenderer(visual, LowerMotorAChildName, hullVisual, def.MotorLower[center]);
            var upperA = MakeMotorRenderer(visual, UpperMotorAChildName, hullVisual, def.MotorUpper[center]);
            var lowerB = twin ? MakeMotorRenderer(visual, LowerMotorBChildName, hullVisual, def.MotorLower[center]) : null;
            var upperB = twin ? MakeMotorRenderer(visual, UpperMotorBChildName, hullVisual, def.MotorUpper[center]) : null;

            // A Single fit must not keep a previous TWIN hull's second engine hanging off the transom.
            if (!twin) RemoveMotorEngineB(visual);

            var layer = root.GetComponent<OutboardMotorLayer>();
            if (layer == null) layer = root.AddComponent<OutboardMotorLayer>();
            layer.Configure(def.MotorLower, def.MotorUpper, lowerA, upperA, lowerB, upperB,
                            boat, hull, hullVisual, def.MotorVariant, def.MotorFit,
                            def.HeadingCount, def.MotorColumnCount, def.MotorMaxSteerDegrees);
            layer.ConfigureRock(def.MotorRockRollDegrees, def.MotorRockPitchDegrees,
                                def.MotorRockHeavePixels, def.RockFrameCount,
                                def.MotorMountLocalMeters, def.ArtBakeElevationDegrees);
            return layer;
        }

        private static SpriteRenderer MakeMotorRenderer(Transform visual, string name, SpriteRenderer hullVisual,
                                                        Sprite first)
        {
            var existing = visual.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(visual, false);
            go.SetActive(true);
            go.transform.localPosition = Vector3.zero;    // shared pivot ⇒ pixel-perfect registration

            var r = go.GetComponent<SpriteRenderer>();
            if (r == null) r = go.AddComponent<SpriteRenderer>();
            r.sprite = first;
            r.sortingLayerID = hullVisual.sortingLayerID; // same layer as the hull — the layer drives the order
            return r;
        }

        // A hull whose visual binds no motor must not keep the previous hull's engine bolted to its transom.
        private static OutboardMotorLayer RemoveMotor(GameObject root, Transform visual)
        {
            var layer = root.GetComponent<OutboardMotorLayer>();
            if (layer != null) DestroyComponent(layer);
            if (visual != null)
            {
                DestroyChild(visual, LowerMotorAChildName);
                DestroyChild(visual, UpperMotorAChildName);
                RemoveMotorEngineB(visual);
            }
            return null;
        }

        private static void RemoveMotorEngineB(Transform visual)
        {
            DestroyChild(visual, LowerMotorBChildName);
            DestroyChild(visual, UpperMotorBChildName);
        }

        private static void DestroyChild(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) DestroyObject(t.gameObject);
        }

        // ---- teardown ----------------------------------------------------------------------------

        // Destroy is deferred to end-of-frame in play mode but immediate in the editor; EditMode tests and
        // the scene builders run outside play mode, where Object.Destroy throws. One helper so every
        // teardown path picks the right one and a re-skin is not left half-torn-down.
        private static void DestroyObject(GameObject go)
        {
            // A replacement may render before deferred destruction finishes this frame.
            go.SetActive(false);
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }

        private static void DestroyComponent(Component c)
        {
            if (Application.isPlaying) Object.Destroy(c);
            else Object.DestroyImmediate(c);
        }
    }
}
