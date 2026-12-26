#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;                // ITidalTerrain — the deck height is MEASURED off the terrain
using HiddenHarbours.Art;                 // SpriteShadow — the standing fittings cast (sun and lamp)
using HiddenHarbours.Art.Editor;          // WharfKitCatalog — the kit's published semantic map
using HiddenHarbours.Tools.RigBaking;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>St Peters' one dock</b> — the modest finger pier that dresses the ratified berth on the island's
    /// east end (§5.1a: <i>"There is one dock on the far end of the island opposite the sandbar. It's
    /// modest, but can take powerboats there."</i>). Geometry and the auto-tile decisions are pure and
    /// public so a test can assert the pier without a scene; <see cref="Place"/> does the Unity work.
    ///
    /// <para><b>The picture is the pass-two pier.</b> The scoped recipe bakes one sprite with the rig's
    /// own pivot and a retained height channel. The visual origin is the board's context at the rig's
    /// chart-datum offset. Under-pier tide occlusion is not yet consumed; it is a declared look finding.
    /// The legacy cell geometry and variant/sort helpers remain the physical footprint contract and
    /// the reference for the plate fixture's OFF reconstruction.</para>
    ///
    /// <para><b>The deck is FLOOR, not dressing.</b> It used to be dressing only: <c>TidalWalkability</c>
    /// answered purely from (terrain elevation vs water level), so the simulation saw 4.5 m of open water
    /// over the dredged −1.0 m slip at the ratified disembark point for most of every tide, and sailing home
    /// meant swimming across your own pier. The deck now registers a <see cref="StandablePlatform"/> — the
    /// Core standable-structure seam — so the on-foot sim reads the PLANKS as the standing surface
    /// (<see cref="DeckFootprint"/> + <see cref="DeckElevationFrom"/>). The seabed under the pier is
    /// untouched: the slip is dredged BY DESIGN and a boat still floats in exactly the water the terrain
    /// authored.</para>
    /// </summary>
    public static class StPetersWharf
    {
        /// <summary>The root every piece of the dock hangs under.</summary>
        public const string RootName = "StPetersWharf";

        // --- THE PIER, sized off the ratified berth (do not re-derive these from feel) ----------------
        // The berth is a dredged slip along (240, 0) → (190, 0) at half-width 8 and a −1.0 m bed
        // (StPetersBuilder / §5.1a — re-sited by the 2026-07-30 island shrink; the depths and the whole
        // arrangement are unchanged). Its head stops one metre short of the mooring at (215, 0) so the
        // boat lies just off the planks, and the ratified disembark at (213, 0) lands ON the deck rather
        // than beside it.
        //
        // ⭐ 2026-08-19: a SECOND cut now runs the same line — StPetersBuilder.ApproachFrom/To, the
        // dredged channel and berth pocket that keeps water alongside this pier head at every tide.
        // It is deliberately kept 15 m clear of RootCellX (its shoulder dies out at x = 198), so
        // every measured number below — the root's +5.35 m, and the deck elevation taken from it —
        // is UNMOVED. StPetersEastBerthTests asserts that rather than leaving it to this comment.
        //
        // ⚠ THE ROOT IS MEASURED, NOT ESTIMATED. The carve reaches PAST the slip's shoreward end — it
        // falls off smoothly over the half-width, so it is still pulling the ground down several metres
        // inland of x = 190. Rooting the pier just two cells further east, at 185, puts the bed at
        // **+3.15 m** — flooded at every spring high water, the exact failure the pre-shrink pier's first
        // attempt shipped at its own scale. 183 measures +5.35 m, comfortably dry at every tide (the
        // carve profile is the same shape as before the shrink, so the measured numbers carry over).
        // The margin is thin enough that this is asserted against the terrain (StPetersVillageTests)
        // rather than trusted to a comment — which is exactly how the original error was caught.

        /// <summary>Westmost deck column — the pier root, on the last ground that is dry at EVERY tide.</summary>
        public const int RootCellX = 183;

        /// <summary>Eastmost deck column — the pier head, just short of the mooring at x = 215.</summary>
        public const int HeadCellX = 213;

        /// <summary>Half-width in whole metres: cells −3..2, so 6 m of deck centred on the slip's
        /// centre-line. Wide enough to walk two abreast and land a catch, narrow enough to read as the
        /// modest community wharf §5.1a asks for rather than a commercial quay.</summary>
        public const int HalfWidthCells = 3;

        public static int MinCellY => -HalfWidthCells;
        public static int MaxCellY => HalfWidthCells - 1;
        public static int LengthCells => HeadCellX - RootCellX + 1;
        public static int WidthCells => MaxCellY - MinCellY + 1;

        /// <summary>
        /// The deck material. <c>lowpier</c> — timber on piles, the third rung of the kit's age/means
        /// gradient below <c>quay</c> (concrete) and above nothing. A small island community builds crib
        /// and timber; sheet pile and concrete are "what money and machinery look like"
        /// (<see cref="WharfKitCatalog.ArmourTypes"/>'s own note), and St Peters has neither.
        /// Deliberately NOT <c>float</c>: a floating dock animates (four bob frames) and would need a
        /// driver, and this is a fixed timber pier on a coast that works one.
        ///
        /// <para>⚠ The second half of that reason EXPIRED on 2026-08-19. It used to read "and the
        /// slip DRIES near spring low — a float would sit on the mud", which was true of
        /// <see cref="StPetersBuilder.BerthBedElevation"/> and is still true of the beach slip; it is
        /// no longer true alongside the pier head, where
        /// <see cref="StPetersBuilder.ApproachBedElevation"/> now holds 1.80 m at the lowest water. A
        /// float is therefore POSSIBLE here now. It is still not chosen — that wants the driver, and
        /// it wants the owner — but the reason is means and taste, not mud.</para>
        /// </summary>
        public const string DeckMaterial = "lowpier";

        // --- SORTING (the back-to-front rule, as numbers) ---------------------------------------------
        // The deck must sit ABOVE the Sea plane (−5) because a pier stands over water, and BELOW the
        // on-foot characters (YSortSprite's band starts at 2). That leaves −4..1, which is exactly six
        // orders for six rows — so the whole pier fits the band with one order per row and the southern
        // row draws last.
        public const int SortingOrderMin = -4;
        public const int SortingOrderMax = 1;
        public const int BakedDeckSortingOrder = 0;

        /// <summary>
        /// Sorting order for a deck row. North (high Y) draws FIRST/behind, south draws LAST/in front —
        /// the kit's back-to-front rule expressed as the only thing a sprite renderer understands.
        /// </summary>
        public static int SortingOrderFor(int cellY) =>
            Mathf.Clamp(-cellY - 2, SortingOrderMin, SortingOrderMax);

        /// <summary>
        /// Which auto-tile variant a deck cell takes. An "open" side is one that drops to water
        /// (<see cref="WharfKitCatalog.DeckVariants"/>) — so the pier's four outside edges are open and its
        /// interior is centre. The WEST end counts as open too: it meets sand rather than more deck, and a
        /// curb where planks meet a beach is right.
        ///
        /// <para>Only <c>ctr</c>, the four edges and the four outer corners are ever returned. A plain
        /// rectangle six cells wide never needs an end CAP (three sides open at once) or a 45° DIAGONAL,
        /// and reaching for one would mean the pier had stopped being a rectangle.</para>
        /// </summary>
        public static string DeckVariantAt(int cellX, int cellY)
        {
            bool w = cellX == RootCellX;
            bool e = cellX == HeadCellX;
            bool s = cellY == MinCellY;
            bool n = cellY == MaxCellY;

            if (n && w) return "coNW";
            if (n && e) return "coNE";
            if (s && w) return "coSW";
            if (s && e) return "coSE";
            if (n) return "edN";
            if (s) return "edS";
            if (e) return "edE";
            if (w) return "edW";
            return "ctr";
        }

        /// <summary>Every deck cell of the pier, in BACK-TO-FRONT order (north rows first). The order is
        /// the contract, not a convenience: a caller that iterates this and places as it goes gets the
        /// kit's draw rule for free.</summary>
        public static IEnumerable<Vector2Int> DeckCellsBackToFront()
        {
            for (int y = MaxCellY; y >= MinCellY; y--)
            for (int x = RootCellX; x <= HeadCellX; x++)
                yield return new Vector2Int(x, y);
        }

        // --- THE DECK AS FLOOR (the standable-structure registration) ----------------------------------

        /// <summary>Stable id of the structure this pier registers as a standable surface.</summary>
        public const string SurfaceId = "wharf.st_peters";
        /// <summary>The mooring edge is the footprint's southern face.</summary>
        public const float MooringFaceHeadingDegrees = 180f;

        /// <summary>
        /// The deck's world-space footprint — the rectangle of planks the on-foot sim treats as floor.
        /// Derived from the same cell constants the sprites are placed from (never a second copy of the
        /// geometry): cells <c>[RootCellX, HeadCellX]</c> × <c>[MinCellY, MaxCellY]</c>, each one metre, so
        /// the rect spans <c>HeadCellX + 1</c> and <c>MaxCellY + 1</c> at its far edges.
        /// </summary>
        // The atlas grid is retained for the OFF fixture. The active walking top is measured data.
        public static Rect DeckFootprint() => StPetersLandingLayout.Floor;

        /// <summary>
        /// The deck's standing height (m above chart datum), <b>MEASURED off the terrain</b> at the pier
        /// root — never a literal. A wharf's planks are level with the ground they launch from, so the deck
        /// is exactly the elevation at the root cell (+5.35 m: see the root's own note above, and the
        /// berth carve is still pulling the ground down there, which is why this is measured). That puts it
        /// ~3.15 m clear of spring high water (+2.2 m since the 2026-08-01 pacing ruling; it was ~1.85 m
        /// clear of +3.5 m), so the pier is dry at every tide — and if a terrain edit ever lowered the
        /// root, the deck follows it instead of silently lying.
        ///
        /// <para>One number for the whole deck because a deck is LEVEL. The root centre-line is the sample
        /// point because it is the one place where the planks meet walkable ground.</para>
        /// </summary>
        public static float DeckElevationFrom(ITidalTerrain terrain)
            => terrain.ElevationAt(StPetersLandingLayout.Datum);

        // --- FITTINGS ---------------------------------------------------------------------------------
        // Modest, and each one earns its place: you moor to the bollards, you climb the ladder from a
        // dinghy at low water, the tyres are what stops a hull rubbing, the pileheads are the pier's own
        // structure showing at its head. No gangway (that is a float's fitting) and no dolphin (that is a
        // commercial berth's).
        //
        // ⚠ Fitting pivots mean DIFFERENT things and were measured, not assumed, when the kit landed:
        // standers (bollard/pilehead) sit 1 px above their base; hangers (ladder/tyre) pivot at the TOP and
        // fall away from what they attach to. So a stander is placed at the deck point it stands on, and a
        // hanger at the deck EDGE it hangs from — which is why the table below carries both kinds and the
        // placer does not try to be clever about either.

        /// <summary>
        /// The pier's long axis as a unit vector pointing <b>INWARD</b> — from the head toward the root.
        /// The deck's cells run along X from <see cref="RootCellX"/> to <see cref="HeadCellX"/> by
        /// construction, so this reads the axis off the same two constants the planks are placed from.
        ///
        /// <para>⭐ It exists so that "which way does a boat lie here" has ONE answer. A hull moored
        /// alongside lies PARALLEL TO THE FACE she is tied to — not down the channel she came up, which
        /// is a different line the moment either of them moves. Re-site the pier and the arrival turns
        /// with it.</para>
        /// </summary>
        public static Vector2 AxisInward() =>
            new Vector2(DeckFootprint().xMin - DeckFootprint().xMax, 0f).normalized;

        /// <summary>
        /// The deck edge a hull ties up against: the <b>SOUTH</b> lip.
        ///
        /// <para>Not a taste — it is where the gear is. Every fitting this pier carries (see
        /// <see cref="Fittings"/>) is on the south edge, because that is the side the camera sees and
        /// the side whose tall face the kit actually draws. You berth where the bollards, the fenders
        /// and the ladder are.</para>
        /// </summary>
        public static float MooringFaceY => DeckFootprint().yMin;

        /// <summary>The island lobster boat that lies at the landing's own berth, under the landing ladder.</summary>
        public const string LandingBerthPotDayPath = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";

        /// <summary>How far a hull lying at the landing may rise above her still waterline on the harbour's swell,
        /// in metres: the berth's sheltered ride is about 0.12 m peak to peak (±0.06 m), with room for a breeze.</summary>
        public const float FittingWaterlineHeaveAllowanceMetres = 0.1f;

        /// <summary>
        /// The datum a hung ladder or fender string at <paramref name="x"/> on this pier is cut from, metres above
        /// chart datum (<see cref="StPetersLayerRefresh.FittingsWaterlineStep"/>).
        ///
        /// <para>Every hung fitting is cut at the live tide by its own height map, read down from a datum. Read from
        /// the deck (<paramref name="deckElevation"/>) it runs down to the foot of the face, where the water meets
        /// the piles. The island lobster boat at the landing lies on a line 2.4 rows below the lip and rides the tide
        /// by the same rule, so behind her those last rows were drawn below her waterline: over the water and
        /// through her cut hull, at every tide. A fitting within her length of her berth is read from her line
        /// instead (less <see cref="FittingWaterlineHeaveAllowanceMetres"/>, so she may rise on the swell): it stops
        /// where she meets the water. Every other fitting (the player's ladder and strings on the extension, whose
        /// boats lie clear of the face) keeps the deck's datum, so it still reaches the water.</para>
        /// </summary>
        public static float HungFittingDatumMetres(float x, float deckElevation)
        {
            var berth = LandingBerth();
            if (Mathf.Abs(x - berth.position.x) > berth.halfLength) return deckElevation;
            return (MooringFaceY - berth.position.y) / IsoGround.HeightScale - FittingWaterlineHeaveAllowanceMetres;
        }

        /// <summary>The landing berth's hull: where she lies and half her length, read off her pot day and her boat.</summary>
        public static (Vector2 position, float halfLength) LandingBerth()
        {
            var day = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Fishing.NpcPotDayDef>(LandingBerthPotDayPath)
                      ?? throw new System.InvalidOperationException("[StPetersWharf] no landing pot day at " + LandingBerthPotDayPath);
            HiddenHarbours.Boats.BoatOwnerDef owner = null;
            foreach (string guid in AssetDatabase.FindAssets("t:BoatOwnerDef"))
            {
                var o = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Boats.BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (o != null && o.Id == day.OwnerId) { owner = o; break; }
            }
            if (owner == null || owner.Boat == null)
                throw new System.InvalidOperationException($"[StPetersWharf] {day.Id}: no boat for owner {day.OwnerId}");
            return (day.BerthPosition, owner.Boat.LengthMeters * 0.5f);
        }

        /// <summary>
        /// The deck's other lip — the <b>NORTH</b> one, the back of the pier.
        ///
        /// <para>⚠ <b>Not a second mooring face, and it must not become one by accident.</b> Every
        /// fitting is on the south edge for the reasons <see cref="MooringFaceY"/> gives, and a working
        /// hull belongs where the bollards are. The one thing this pier carries on its north side is the
        /// head <c>pilehead</c> (see <see cref="Fittings"/>), and that is exactly as much as the north
        /// face is good for: something small, tied up out of the way of the berth. That is what the
        /// starting dory uses it for (<c>StPetersBuilder.DoryMooredPos</c>, 2026-09-02).</para>
        /// </summary>
        public static float NorthFaceY => DeckFootprint().yMax;

        /// <summary>
        /// Where the ladder hangs, read out of <see cref="Fittings"/> rather than re-derived — the one
        /// fitting on this pier whose whole job is getting a person between a boat and the planks, and
        /// therefore the point a hull lying alongside is berthed abreast of.
        /// </summary>
        public static Vector2 LadderPosition()
        {
            foreach (var f in Fittings())
                if (f.Name == "ladder") return f.Position;
            // Unreachable while Fittings() places one; loud rather than silently berthing at the origin.
            Debug.LogError("[StPetersWharf] the pier carries no ladder fitting — the alongside berth is " +
                           "derived from it, so it has nothing to be abreast of.");
            return new Vector2(HeadCellX + 0.5f, MinCellY);
        }

        // --- THE EXTENSION -----------------------------------------------------------------------------
        // The pier carried on east of the landing's head, from a second bake of the same rig recipe. Its south face
        // is the player's berth; the landing's own ladder berth is the island lobster boat's. The landing's footprint
        // and its ladder do not move; the dory moves with the head, to the extension's north face.

        /// <summary>Stable id of the extension's standable surface.</summary>
        public const string ExtensionSurfaceId = SurfaceId + ".extension";

        /// <summary>The extension's walking top: the landing's own lips and width, from the landing's head for the
        /// extension recipe's length. Read from data, never typed.</summary>
        public static Rect ExtensionFootprint()
        {
            Rect deck = DeckFootprint();
            float length = StPetersLandingDeckBaker.ReadRecipe(StPetersLandingDeckBaker.Extension).length;
            return new Rect(deck.xMax, deck.yMin, length, deck.height);
        }

        /// <summary>Both decks as one walking rectangle (they share their lips): what a hull lying off either face
        /// is sorted behind.</summary>
        public static Rect WholeFootprint()
        {
            Rect deck = DeckFootprint(), ext = ExtensionFootprint();
            return Rect.MinMaxRect(deck.xMin, deck.yMin, ext.xMax, deck.yMax);
        }

        /// <summary>The player's ladder: on the extension's south face, the landing's ladder inset back from its head.
        /// The player's alongside berth lies abreast of it.</summary>
        public static Vector2 PlayerLadderPosition()
        {
            foreach (var f in ExtensionFittings())
                if (f.Name == "ladder") return f.Position;
            throw new System.InvalidOperationException("[StPetersWharf] the extension carries no ladder.");
        }

        /// <summary>The extension's south face fender run: where its strings hang (data).</summary>
        public const string ExtensionFenderRunPath = "Assets/_Project/Data/Regions/Fenders/FenderRun_StPetersExtensionSouth.asset";

        public static HiddenHarbours.World.WharfFenderRunDef ExtensionFenderRun() =>
            AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.WharfFenderRunDef>(ExtensionFenderRunPath)
            ?? throw new System.InvalidOperationException("[StPetersWharf] no fender run at " + ExtensionFenderRunPath);

        /// <summary>The extension's fittings, on the landing's rules: bollards every <see cref="BollardSpacing"/> m
        /// back from its head, its own fender strings, a ladder and a cleat by it, pileheads at the head corners.</summary>
        public static List<Fitting> ExtensionFittings()
        {
            var list = new List<Fitting>();
            Rect deck = ExtensionFootprint();
            float southEdge = deck.yMin;
            float inset = StPetersLandingLayout.StandingInset;
            for (float x = deck.xMax - 1.5f; x > deck.xMin + 1f; x -= BollardSpacing)
                list.Add(new Fitting { Name = "bollard", Position = new Vector2(x, southEdge + inset) });
            foreach (float x in ExtensionFenderRun().HangerXs)
                list.Add(new Fitting { Name = "tyre", Position = new Vector2(x, southEdge) });
            list.Add(new Fitting { Name = "ladder", Position = new Vector2(deck.xMax - StPetersLandingLayout.LadderInset, southEdge) });
            list.Add(new Fitting { Name = "pilehead", Position = new Vector2(deck.xMax - inset, southEdge + inset) });
            list.Add(new Fitting { Name = "pilehead", Position = new Vector2(deck.xMax - inset, deck.yMax - inset) });
            list.Add(new Fitting { Name = "cleat", Position = new Vector2(deck.xMax - StPetersLandingLayout.CleatInset, southEdge + inset) });
            return list;
        }

        /// <summary>The extension's tie-offs, by the kit's own rule.</summary>
        public static IEnumerable<Fitting> ExtensionMooringFittings()
            => ExtensionFittings().Where(f => WharfKitCatalog.IsMooringFitting(f.Name));

        /// <summary>The extension's lamp: on the lamp row, abreast of the player's ladder.</summary>
        public static IReadOnlyList<LampPosts.Site> ExtensionLampPostSites() => new[]
        {
            LampPosts.OnDeck(LampPosts.DecorFamily, LampPosts.LanternPost,
                new Vector2(PlayerLadderPosition().x, LampRowY), MooringFaceHeadingDegrees, ExtensionFootprint(),
                "the extension's head: it lights the ladder the player climbs and the bollards abreast of it"),
        };

        /// <summary>
        /// The two lanterns between the ends. The pier used to be dark in its middle on purpose; a player walking
        /// out to a boat at night could not see the edge there, so the run is lit from root to head.
        /// </summary>
        public static IReadOnlyList<LampPosts.Site> MiddleLampPostSites() => new[]
        {
            LampPosts.OnDeck(LampPosts.DecorFamily, LampPosts.LanternPost,
                new Vector2(MiddleLampX, LampRowY), MooringFaceHeadingDegrees, DeckFootprint(),
                "the middle of the landing: the planks and the edge between the root lamp and the head lamp"),
            LampPosts.OnDeck(LampPosts.DecorFamily, LampPosts.LanternPost,
                new Vector2(ExtensionMiddleLampX, LampRowY), MooringFaceHeadingDegrees, ExtensionFootprint(),
                "the middle of the extension: the walk out to the player's own ladder"),
        };

        // Clear of the landing's totes, cart and bait barrel, which stand on the same row.
        const float MiddleLampX = 201.6f, ExtensionMiddleLampX = 221.7f;

        /// <summary>Every lantern on the pier, in the order their names count: head, root, the extension's, the middle two.</summary>
        public static List<LampPosts.Site> AllLampPostSites() =>
            LampPostSites().Concat(ExtensionLampPostSites()).Concat(MiddleLampPostSites()).ToList();

        /// <summary>One placed fitting: which kit slice, and where on the deck it goes.</summary>
        public struct Fitting
        {
            public string Name;
            public Vector2 Position;
        }

        /// <summary>Spacing (m) between bollards down the mooring edge — far enough apart to read as a
        /// working wharf, close enough that a 5 m dory and a 13 m Cape Islander both find one.</summary>
        public const int BollardSpacing = 9;

        /// <summary>
        /// The fittings that STAND on the deck and therefore cast a shadow from their base — the
        /// bollards and the pileheads. The hangers (ladder, tyre) pivot at the top; the cleat and the
        /// ring lie flat on the planks. Hoisted so the budget test counts the same set the placer wires.
        /// </summary>
        public static bool IsStandingFitting(string fitting) => fitting == "bollard" || fitting == "pilehead";

        /// <summary>
        /// The pier's fittings. All on the SOUTH edge, because that is the side the camera sees and the
        /// side whose tall face the kit actually draws — fittings on the north curb would be hidden behind
        /// the deck they stand on.
        /// </summary>
        public static List<Fitting> Fittings()
        {
            var list = new List<Fitting>();
            Rect deck = DeckFootprint();
            float southEdge = deck.yMin;
            float inset = StPetersLandingLayout.StandingInset;

            // Bollards down the mooring edge, from the head back toward the shore.
            for (float x = deck.xMax - 1.5f; x > deck.xMin + 1f; x -= BollardSpacing)
                list.Add(new Fitting { Name = "bollard", Position = new Vector2(x, southEdge + inset) });

            // Fender strings down the mooring face, one per hanger in the face's fender run (data): each is
            // a timber bolted to a pile from the lip to below spring low, tyres across the rub band.
            foreach (float x in FenderRun().HangerXs)
                list.Add(new Fitting { Name = "tyre", Position = new Vector2(x, southEdge) });

            // A ladder at the head — how you get aboard a shallow boat at low water, and the one fitting
            // the "modest but takes powerboats" brief genuinely requires.
            list.Add(new Fitting { Name = "ladder", Position = new Vector2(deck.xMax - StPetersLandingLayout.LadderInset, southEdge) });

            // The pier's own structure showing at the exposed corners.
            list.Add(new Fitting { Name = "pilehead", Position = new Vector2(deck.xMax - inset, southEdge + inset) });
            list.Add(new Fitting { Name = "pilehead", Position = new Vector2(deck.xMax - inset, deck.yMax - inset) });

            // One cleat by the ladder, for a painter line.
            list.Add(new Fitting { Name = "cleat", Position = new Vector2(deck.xMax - StPetersLandingLayout.CleatInset, southEdge + inset) });

            return list;
        }

        // --- THE LAMPS ---------------------------------------------------------------------------------

        /// <summary>
        /// The deck row the lamp posts stand on: <b>as far back as the pool can afford</b>.
        ///
        /// <para>Derived, not chosen. A lamp must reach the fitting row on the mooring lip — that is what
        /// a wharf lamp is FOR — so its row can be no further north than <c>(fitting row + the lamp's
        /// reach)</c>. Of the deck rows that satisfy that, it takes the northernmost, which is the one
        /// furthest out of the way of the working edge. Widen the <see cref="LightPresets.Kind.Lightpost"/>
        /// pool and the lamps step back on their own; narrow it and they come forward.</para>
        ///
        /// <para><b>⚠ REACH, not the bloom radius — and on 2026-09-04 those stopped being the same
        /// number.</b> This used to read <c>For(Lightpost).Range</c>, which was then the pool. Since the
        /// bloom came down to the size of the lit lantern, <c>Range</c> is 0.40 m and reading it here would
        /// march both lamps onto the mooring lip, among the bollards, to chase a glow that was never the
        /// light. <see cref="LightPresets.ReachMetres"/> still says 3.6 m — the plate-tuned pool — so this
        /// row is bit-for-bit the row that shipped, and a test pins it.</para>
        /// </summary>
        public static float LampRowY
        {
            get
            {
                float fittingRow = DeckFootprint().yMin + StPetersLandingLayout.StandingInset;
                float reach = LightPresets.ReachMetres(LightPresets.Kind.Lightpost);
                float furthestNorth = fittingRow + reach;
                // Deck rows are cell centres; take the northernmost that is still within reach.
                float row = DeckFootprint().yMax - StPetersLandingLayout.StandingInset;
                while (row > furthestNorth && row > fittingRow) row -= 1f;
                return row;
            }
        }

        /// <summary>
        /// The pier's lamp posts — <b>on the north half, and the pool's own reach is what says which row.</b>
        ///
        /// <para>Every fitting this pier carries is on the south lip because that is the mooring face
        /// (<see cref="MooringFaceY"/>), and a post standing among the bollards is a post in the way of a
        /// line. <see cref="NorthFaceY"/> already says what the back of the pier is good for — <i>something
        /// small, out of the way of the berth</i> — and a lamp is exactly that.</para>
        ///
        /// <para><b>⭐ But NOT the northernmost row.</b> The first draft put them on the back row at
        /// y = 2.5. The bollards stand at y = −2.5, five metres away, and the pool did not reach them — so
        /// the lamps lit the planks they stood on and left the mooring edge, the one place a rope is worked
        /// in the dark, outside the light. Measured on a 02:00 plate: the whole pier lit, and not one lamp
        /// shadow off a bollard. <see cref="LampRowY"/> derives the row from the reach instead of choosing
        /// it, so the lamps sit as far back as they can while still covering the working edge.</para>
        ///
        /// <para><b>Two, not a run.</b> The pier is 31 m and a pool is 3.6 m across its radius, so the
        /// middle stays dark — deliberately. <c>docs/design/municipal-infrastructure.md</c> §3.4's
        /// acceptance test is NEGATIVE: <i>if the island reads REGULAR at night the slice is wrong</i>. Two
        /// lit ends and a dark middle is a community wharf; a lamp every nine metres is a container
        /// terminal.</para>
        ///
        /// <para>The head lamp takes the <b>ladder's own x</b> rather than a chosen one, so the lit patch
        /// covers the place a person is actually in the dark here: the ladder she climbs
        /// (<see cref="LadderPosition"/>) and the bollards abreast of it. Re-site the ladder and the lamp
        /// follows. ⚠ It does NOT reach the dory on the north face (4.25 m off a 3.6 m pool) — a lamp far
        /// enough north to cover her is one that no longer covers the mooring edge, and she carries her own
        /// anchor light.</para>
        /// </summary>
        public static IReadOnlyList<LampPosts.Site> LampPostSites()
        {
            Rect deck = DeckFootprint();
            float row = LampRowY;
            const float LooksAtTheDeck = 180f;   // south, across the planks it lights

            return new[]
            {
                LampPosts.OnDeck(LampPosts.DecorFamily, LampPosts.LanternPost,
                    new Vector2(LadderPosition().x, row), LooksAtTheDeck, deck,
                    "the head: it lights the ladder you climb at low water, the bollards abreast of it, " +
                    "and across the planks the pilehead the dory lies against"),

                LampPosts.OnDeck(LampPosts.DecorFamily, LampPosts.LanternPost,
                    new Vector2(deck.xMin + StPetersLandingLayout.LampRootInset, row), LooksAtTheDeck, deck,
                    "the root: where the planks meet the shore, so the pier can be found from the beach " +
                    "in the dark"),
            };
        }

        /// <summary>
        /// The fittings on this pier that are <b>TIE-OFFS</b> — the kit decides which, not this file
        /// (<see cref="WharfKitCatalog.IsMooringFitting"/>: a tyre is a fender and a ladder is a way
        /// aboard, neither is something you make a line fast to).
        ///
        /// <para>Hoisted out of <see cref="PlaceMooringCleats"/> so the placement and anything that needs
        /// to know WHERE a boat can tie up read the same list — Nine Mile Creek's
        /// <c>MooringFittingCount</c> is hoisted for the same reason. It is what lets a test register the
        /// pier's own cleats without rebuilding the wharf's art.</para>
        /// </summary>
        public static IEnumerable<Fitting> MooringFittings()
            => Fittings().Where(f => WharfKitCatalog.IsMooringFitting(f.Name));

        // =====================================================================================
        //  PLACEMENT
        // =====================================================================================

        /// <summary>
        /// Build the pier into the open scene. Returns the number of deck tiles placed (0 if the kit is not
        /// imported — it warns and places nothing rather than half a wharf).
        /// </summary>
        /// <param name="terrain">The region's authored terrain, used to MEASURE the deck height at the pier
        /// root (<see cref="DeckElevationFrom"/>). Required: a wharf whose deck height was guessed rather
        /// than measured is a wharf that floods without anything failing.</param>
        public static int Place(ITidalTerrain terrain)
        {
            Sprite deck = AssetDatabase.LoadAssetAtPath<Sprite>(StPetersLandingDeckBaker.SheetPath);
            if (deck == null)
            {
                Debug.LogWarning("[StPetersWharf] the landing's pass-two pier has not been baked/imported.");
                return 0;
            }

            var root = new GameObject(RootName);
            var deckRoot = new GameObject("Deck");
            deckRoot.transform.SetParent(root.transform, worldPositionStays: false);

            // THE DECK IS FLOOR: register the planks as a standable surface so the on-foot sim stands on
            // them rather than in the dredged slip beneath (Core's StandableSurfaces seam). This goes on the
            // pier's own root, so it lives and dies with the pier and needs no builder wiring elsewhere.
            var floor = root.AddComponent<HiddenHarbours.World.StandablePlatform>();
            float deckElevation = DeckElevationFrom(terrain);
            floor.Configure(SurfaceId, DeckFootprint(), deckElevation);

            var contract = StPetersLandingDeckBaker.ReadContract();
            var deckVisual = new GameObject(StPetersLayerRefresh.LandingDeckVisualName);
            deckVisual.transform.SetParent(deckRoot.transform, worldPositionStays: false);
            deckVisual.transform.position = new Vector3(contract.originX, contract.originY, 0);
            var deckRenderer = deckVisual.AddComponent<SpriteRenderer>();
            deckRenderer.sprite = deck;
            deckRenderer.sortingOrder = BakedDeckSortingOrder;
            deckVisual.AddComponent<TidalFaceWaterline>().ConfigureHeight(
                AssetDatabase.LoadAssetAtPath<Texture2D>(StPetersLandingDeckBaker.HeightPath),
                contract.heightMinRigZ, contract.heightRange, contract.datumShift);
            int placed = 1;

            // Fittings, on their own root and one order above the southernmost deck row so a bollard is
            // never swallowed by the planks it stands on.
            var fittingSprites = LoadNamedSheet(WharfKitCatalog.OverlaysPath);
            if (fittingSprites.Count > 0)
            {
                var fittingRoot = new GameObject("Fittings");
                fittingRoot.transform.SetParent(root.transform, worldPositionStays: false);
                foreach (var f in Fittings())
                {
                    string slice = WharfKitCatalog.FittingSlice(f.Name);
                    if (!fittingSprites.TryGetValue(slice, out Sprite sprite) || sprite == null) continue;

                    var go = new GameObject($"Fitting_{f.Name}");
                    go.transform.SetParent(fittingRoot.transform, worldPositionStays: false);
                    go.transform.position = new Vector3(f.Position.x, f.Position.y, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingOrder = SortingOrderMax + 1;
                    // The kit's ladder slice is 0.63 m long on a 5.35 m deck: draw the full-length landing
                    // ladder instead, cut at the waterline by the same rule as the pier face it hangs on.
                    if (f.Name == "ladder") DressFullLengthLadder(go, sr, f.Position.y, deckElevation, HungFittingDatumMetres(f.Position.x, deckElevation));
                    // The kit's tyre slice hangs at the lip, where no hull reaches: draw the fender string.
                    if (f.Name == "tyre") DressFenderString(go, sr, f.Position.y, deckElevation, HungFittingDatumMetres(f.Position.x, deckElevation));
                    // The STANDERS cast (ADR 0016, lights PR B — the searchlight raking the wharf wants
                    // pilings to throw). Their pivot is their base, which is where a shadow anchors
                    // (ADR 0026); the hangers (ladder, tyre) pivot at the TOP and would throw from the
                    // wrong end, so they do not cast.
                    if (IsStandingFitting(f.Name)) go.AddComponent<SpriteShadow>();
                }
            }
            else
            {
                Debug.LogWarning($"[StPetersWharf] no fitting slices at {WharfKitCatalog.OverlaysPath} — " +
                                 "the deck is bare (no bollards, ladder or fenders).");
            }

            // WHERE A ROPE MAY BE MADE FAST (M2-38). Placed from the SAME fittings table that positions
            // the sprites, so the bollard you tie to is the bollard you can see — never a second copy of
            // the geometry to drift out of step. Deliberately OUTSIDE the sprite branch above: the kit's
            // overlay sheet is art, and whether a wharf can be moored to must not depend on whether that
            // art has been imported.
            int cleats = PlaceMooringCleats(root, deckElevation);
            PlaceLadders(root, deckElevation);

            // THE LAMPS. Deck posts, so they are checked against the PLANKS and not against the terrain —
            // the slip beneath this pier is dredged to -1.0 m and a dryness check would reject a perfectly
            // good lamp for standing in water it is six metres above.
            var lampRoot = new GameObject("Lamps");
            lampRoot.transform.SetParent(root.transform, worldPositionStays: false);
            int lamps = LampPosts.Place(lampRoot.transform, LampPostSites(), terrain,
                                        StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude,
                                        "[StPetersWharf]");

            Debug.Log($"[StPetersWharf] Built the one dock: {placed} pass-two pier sprite over " +
                      $"{LengthCells} x {WidthCells} m at the ratified berth, plus " +
                      $"{Fittings().Count} fittings ({cleats} of them mooring cleats). The deck is FLOOR: " +
                      $"registered as standable surface '{SurfaceId}' with its deck measured at " +
                      $"{deckElevation:0.00} m above datum, so the on-foot sim stands on the planks and " +
                      $"not in the -1.0 m slip beneath them. {lamps} lamp post(s) on the north row, root to head.");
            return placed;
        }

        /// <summary>
        /// Give every mooring fitting on the pier a <see cref="ShoreCleat"/> — the Core-side tie-off point
        /// M2-38's ropes are made fast to. Derived from <see cref="Fittings"/> so placement has exactly one
        /// source, and filtered by <see cref="WharfKitCatalog.IsMooringFitting"/> so the kit decides what
        /// counts as a tie-off (a tyre is a fender, not a cleat).
        ///
        /// <para>The elevation is the pier's own MEASURED deck height, passed in rather than re-derived:
        /// a bollard is bolted to the planks, and this is the fixed end every mooring line is worked
        /// against as the tide moves the other one.</para>
        /// </summary>
        static int PlaceMooringCleats(GameObject root, float deckElevation)
        {
            var cleatRoot = new GameObject("MooringCleats");
            cleatRoot.transform.SetParent(root.transform, worldPositionStays: false);

            int n = 0;
            foreach (var f in MooringFittings())
            {
                var go = new GameObject($"Cleat_{f.Name}_{n}");
                go.transform.SetParent(cleatRoot.transform, worldPositionStays: false);
                go.transform.position = new Vector3(f.Position.x, f.Position.y, 0f);
                go.AddComponent<HiddenHarbours.World.ShoreCleat>()
                  .Configure($"{SurfaceId}.{f.Name}_{n}", deckElevation);
                n++;
            }
            return n;
        }

        // Runtime boarding uses the same fitting and measured deck as the picture and mooring.
        // Like the cleats, the climb remains available when overlay art has not been imported.
        static void PlaceLadders(GameObject root, float deckElevation)
        {
            var ladderRoot = new GameObject("Ladders");
            ladderRoot.transform.SetParent(root.transform, worldPositionStays: false);
            int n = 0;
            foreach (var f in Fittings())
            {
                if (!string.Equals(f.Name, "ladder", System.StringComparison.Ordinal)) continue;
                var go = new GameObject($"Ladder_{n}");
                go.transform.SetParent(ladderRoot.transform, worldPositionStays: false);
                go.transform.position = new Vector3(f.Position.x, f.Position.y, 0f);
                var climb = go.AddComponent<HiddenHarbours.World.WharfLadder>();
                climb.Configure($"{SurfaceId}.ladder_{n++}", deckElevation, MooringFaceHeadingDegrees);
                climb.ConfigureKind(AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.WharfLadderDef>(LadderKindPath),
                                    FullLengthLadderMetres());
            }
        }

        /// <summary>The ladder kind this pier's ladder is built to.</summary>
        public const string LadderKindPath = "Assets/_Project/Data/Regions/Ladders/WharfLadder_Galvanised.asset";

        /// <summary>The full-length landing ladder's art (deck to below spring low, wet and weeded).</summary>
        public const string LandingLadderArtPath = "Assets/_Project/Data/SetPieces/SetPiece_landingLadder.asset";

        /// <summary>The landing ladder's per-pixel rig height map and its decode contract.</summary>
        public const string LandingLadderHeightContractPath =
            "Assets/_Project/Art/Sprites/StPeters/LandingProps/stpLandingProps.height-contract.json";

        /// <summary>The frame that looks along heading 180 (out over the south water, toward the camera).</summary>
        public const int LandingLadderFacingFrame = 4;

        [System.Serializable] sealed class LadderBake { public float height; }
        [System.Serializable] sealed class LadderHeightMap { public string key, path; public float minimumLocalZ, maximumLocalZ; }
        [System.Serializable] sealed class LadderHeightContract { public LadderHeightMap[] maps; }

        /// <summary>The drawn length of the landing ladder, read from its own bake options.</summary>
        public static float FullLengthLadderMetres()
        {
            var art = AssetDatabase.LoadAssetAtPath<SetPieceDef>(LandingLadderArtPath);
            return art != null ? JsonUtility.FromJson<LadderBake>(art.BakedOptionsJson).height : 0f;
        }

        static void DressFullLengthLadder(GameObject go, SpriteRenderer sr, float lipWorldY, float deckElevation, float datum)
        {
            var art = AssetDatabase.LoadAssetAtPath<SetPieceDef>(LandingLadderArtPath);
            Sprite frame = art != null ? art.SpriteFor(LandingLadderFacingFrame) : null;
            if (frame == null)
            {
                Debug.LogWarning($"[StPetersWharf] no landing ladder art at {LandingLadderArtPath}; the kit slice stays.");
                return;
            }
            sr.sprite = frame;
            var contract = JsonUtility.FromJson<LadderHeightContract>(
                System.IO.File.ReadAllText(LandingLadderHeightContractPath));
            LadderHeightMap map = System.Array.Find(contract.maps, m => m.key == "landingLadder");
            var face = go.AddComponent<TidalFaceWaterline>();
            face.Configure(lipWorldY, deckElevation);
            face.ConfigureHeight(AssetDatabase.LoadAssetAtPath<Texture2D>(map.path), map.minimumLocalZ,
                                 map.maximumLocalZ - map.minimumLocalZ, -datum);
        }

        /// <summary>The pier's south (mooring) face fender run: where its strings hang.</summary>
        public const string FenderRunPath = "Assets/_Project/Data/Regions/Fenders/FenderRun_StPetersSouth.asset";

        public static HiddenHarbours.World.WharfFenderRunDef FenderRun() =>
            AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.WharfFenderRunDef>(FenderRunPath)
            ?? throw new System.InvalidOperationException("[StPetersWharf] no fender run at " + FenderRunPath);

        static void DressFenderString(GameObject go, SpriteRenderer sr, float lipWorldY, float deckElevation, float datum)
        {
            var art = HiddenHarbours.Tools.RigBaking.WharfFenderBaker.FaceArtFor(FenderRun().ArtKey);
            sr.sprite = art.Sprite;
            var face = go.AddComponent<TidalFaceWaterline>();
            face.Configure(lipWorldY, deckElevation);
            face.ConfigureHeight(art.Height, art.MinimumLocalZ, art.HeightRange, -datum);
        }

        /// <summary>A sliced sheet's sub-sprites keyed by their trailing slice INDEX (the slicer names them
        /// <c>&lt;stem&gt;_&lt;index&gt;</c>, row-major from the top-left).</summary>
        static Dictionary<int, Sprite> LoadSheet(string path, string stem)
        {
            var byIndex = new Dictionary<int, Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(obj is Sprite s)) continue;
                int u = s.name.LastIndexOf('_');
                if (u >= 0 && int.TryParse(s.name.Substring(u + 1), out int n)) byIndex[n] = s;
            }
            return byIndex;
        }

        /// <summary>A sidecar-sliced sheet's sub-sprites keyed by their full slice NAME (the overlays are
        /// named, not indexed, because each fitting has its own rect and its own kind of pivot).</summary>
        static Dictionary<string, Sprite> LoadNamedSheet(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                         .GroupBy(s => s.name).ToDictionary(g => g.Key, g => g.First());
    }
}
#endif
