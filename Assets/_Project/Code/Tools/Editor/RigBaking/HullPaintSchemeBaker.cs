using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>Bakes a hull's paint schemes into <see cref="HullPaintSchemeDef"/> assets — ramp tables
    /// only, no geometry, no sheets.</b>
    ///
    /// <para><b>Why there is nothing to render here.</b> A rig mesh carries its material INDEX per
    /// vertex and resolves colour at draw time out of the def's ramp table, so a repaint is a table
    /// and the geometry never changes. MEASURED on the lobster boat's paint kit (V8 harness,
    /// 2026-08-12): her 676-face list is byte-identical with and without paint — every vertex to
    /// 1e-9 — and all 12 schemes share one alpha mask at every one of the 8 headings. The sheet road
    /// was priced before it was rejected: her sheet family is 30.6 M pixels, so a per-scheme re-bake
    /// is 116.9 MB of RGBA32 per paint job and 1.37 GB for twelve, against ~250 bytes each here.</para>
    ///
    /// <para><b>The table is READ from the rig, never transcribed.</b> Every ramp comes out of the
    /// rig's own resolver through the SAME JS expression <c>RigMeshExtractor.ReadMaterials</c> uses
    /// (<c>for (var k in MATS)</c>), so the key order — which is load-bearing, because ramps are
    /// matched to materials BY INDEX — is the rig's own enumeration order in both places. Reading a
    /// rig and declaring what its colours mean is precisely how this project has shipped miscoloured
    /// boats before; the one number typed in this file is the count it asserts.</para>
    ///
    /// <para><b>The default scheme is baked like any other, and that is the A/B control.</b>
    /// <c>gelcoat</c> goes through the same path as <c>harbour</c>, so
    /// <c>HullPaintSchemeBakeTests</c> can assert the baked gelcoat table equals the hull def's own
    /// ramps entry for entry. If that ever parts, "unset scheme = today's boat" has stopped being
    /// true and the bake says so instead of the game.</para>
    /// </summary>
    public static class HullPaintSchemeBaker
    {
        /// <summary>Where the baked tables live. One asset per scheme, one entity per file (rule 2).</summary>
        public const string SchemeFolder = "Assets/_Project/Data/Boats/PaintSchemes";

        /// <summary>
        /// A hull whose rig carries a paint axis. TWENTY-SEVEN of them now, across TWO different paint
        /// APIs — which is the design working harder than it was asked to: the second, third and
        /// fourth hulls cost a line each, and the twenty-one that arrived with the fleet rig pack
        /// cost two <see cref="Painted(LobsterVariant)"/> helpers and no new baker at all.
        /// (Four of the seven one-hull rows share one line verbatim and the two sloops share a
        /// FILTERED form of it; the lobster's differs only because her kit predates the small
        /// craft's and keeps its resolver private.)
        /// <see cref="AssetPrefix"/> keeps two hulls' tables from colliding on disk, and
        /// <see cref="IdPrefix"/> keeps their ids apart (ids are append-only and stable, CLAUDE.md §5).
        /// </summary>
        public readonly struct PaintedHull
        {
            public readonly string RigKey, HullMeshId, AssetPrefix, IdPrefix;

            /// <summary>Closure-private symbols this hull's resolver needs widened. Empty when the rig
            /// already exports everything (the punt and the console skiff export theirs).</summary>
            public readonly string[] ShimSymbols;

            /// <summary>
            /// JS returning ONE scheme's material table, with <c>{0}</c> replaced by the quoted
            /// scheme id. Parameterised because the two paint APIs in the repo differ and neither is
            /// wrong: the lobster kit resolves <c>matsFor(id).MATS</c>, while the 2026-07-25
            /// small-craft kit resolves <c>palette({{scheme:id}}).mats</c>. Adding a hull is then a
            /// line in <see cref="Fleet"/> rather than a second baker.
            /// </summary>
            public readonly string MatsExpr;

            /// <summary>JS returning the schemes in swatch order as <c>[id, label, note]</c> triples.
            /// One expression rather than an id list plus fallbacks, so a rig that labels its schemes
            /// differently needs no branch here.
            ///
            /// <para>⚠️ Only the HEAD of these expressions is prefixed with the rig's global. Inside a
            /// callback a bare <c>SCHEMES</c> is a reference to a global that does not exist — the rig
            /// keeps it in its closure — and the bake dies with <c>ReferenceError: SCHEMES is not
            /// defined</c>. Write <c>{G}</c> for the global name anywhere the expression needs to
            /// reach back into the rig's exports; <see cref="Expand"/> substitutes it.</para></summary>
            public readonly string SchemeListExpr;

            /// <summary>JS returning the rig's own default scheme id — the one the mesh bake is
            /// pinned to, and therefore the one whose table must equal the hull def's.</summary>
            public readonly string DefaultSchemeExpr;

            public PaintedHull(string rigKey, string hullMeshId, string assetPrefix, string idPrefix,
                               string matsExpr, string schemeListExpr, string defaultSchemeExpr,
                               string[] shimSymbols = null)
            {
                RigKey = rigKey; HullMeshId = hullMeshId; AssetPrefix = assetPrefix; IdPrefix = idPrefix;
                MatsExpr = matsExpr; SchemeListExpr = schemeListExpr; DefaultSchemeExpr = defaultSchemeExpr;
                ShimSymbols = shimSymbols ?? System.Array.Empty<string>();
            }
        }

        /// <summary>
        /// <b>The hulls whose rig file makes exactly one boat.</b> Kept as a list of its own for the
        /// reason <see cref="HullMeshFleet.OneHullPerRig"/> is: these are the CONTROL SET, the rows
        /// that were baked before the generators arrived, and their committed tables are what a
        /// regression in the generated rows would be measured against.
        ///
        /// <para>⚠️ Declared BEFORE <see cref="Fleet"/> on purpose — static field initialisers run in
        /// textual order, and <see cref="Fleet"/> reads this one.</para>
        /// </summary>
        public static readonly PaintedHull[] OneHullPerRig =
        {
            // 12 schemes over the first mesh hull in the game. The ids are hull-qualified because the
            // TABLE is hull-specific (arity and material order must match the hull's own), even
            // though the COLOUR is not — the variants rig paints its whole range from this same
            // OKLCH table. RigPaintId on the asset carries the shared colour identity, so a second
            // hull's 'harbour' can be recognised as the same navy without the ids having to collide.
            new PaintedHull("lobsterBoat", "hullmesh.lobster_boat_iso", "LobsterBoatIso", "paint.lobster_",
                            matsExpr: "matsFor({0}).MATS",
                            schemeListExpr: "PAINTS.map(function(p){return [p.id,p.label||'',p.note||''];})",
                            defaultSchemeExpr: "defaultPaint",
                            shimSymbols: new[] { "matsFor" }),

            // The two small craft, whose axis has existed since the 2026-07-25 kit and is only now
            // wired. They need NO shim: both export `SCHEMES`, `schemeIds`, `defaultScheme` and
            // `palette` from their own literal, which is why these are one line each.
            //
            // The second paint API in the repo, and the reason MatsExpr is a parameter: this kit
            // resolves `palette({scheme:id}).mats` where the lobster's resolves `matsFor(id).MATS`.
            // Both are the rig's OWN resolver at its own scheme — neither is a transcription.
            //
            // ⚠️ `palette({})` — the expression RigMeshSymbols.Reconstructions bakes the MESH from —
            // is the same call with no colourway, which each rig resolves to its own DEFAULT_SCHEME
            // ('harbour-white' on both). MEASURED equal to `palette({scheme:'harbour-white'}).mats`,
            // material for material and in the same KEY ORDER, which is what makes "unset scheme =
            // today's boat" a fact here as it is for the lobster. See the PR body's A/B tables.
            //
            // The label and note come from the rig's own SCHEMES block rather than being left blank —
            // they are the art director's words for what each colourway IS ("never finished, always
            // working"), and they are what an assignment gets argued from.
            new PaintedHull("punt", "hullmesh.punt_iso", "PuntIso", "paint.punt_",
                            matsExpr: "palette({scheme:{0}}).mats",
                            schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];" +
                                            "return [id,s.name||'',s.note||''];})",
                            defaultSchemeExpr: "defaultScheme"),

            // 'console', not 'skiff': the fleet holds THREE skiff rigs (console, sport, skiffMotor)
            // and this table is hull-specific, so a `paint.skiff_` id would be ambiguous the day the
            // sport skiff gets an axis — and ids are append-only, so it could not be fixed then.
            // Matches her every other identifier: consoleSkiff / ConsoleIso / hullmesh.console_iso.
            new PaintedHull("consoleSkiff", "hullmesh.console_iso", "ConsoleIso", "paint.console_",
                            matsExpr: "palette({scheme:{0}}).mats",
                            schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];" +
                                            "return [id,s.name||'',s.note||''];})",
                            defaultSchemeExpr: "defaultScheme"),

            // The Cape Islander, who until now had no paint axis at all — the last hull at Nine Mile
            // Creek that could gain one. She takes the small craft's API verbatim (she is their
            // sibling on this pipeline, and her rasteriser constants are theirs exactly), so this is
            // the third identical line and the design's own claim tested a third time: a new painted
            // hull costs a row, not a baker.
            //
            // 'cape' is hull-qualified like the rest even though there is only ONE Cape Islander rig.
            // Ids are append-only, so a prefix cannot be narrowed later — and her TABLE is
            // hull-specific (10 materials, where the punt and lobster hold 11 and the console 13),
            // which is the whole reason the prefixes exist.
            new PaintedHull("capeIslander", "hullmesh.cape_islander_iso", "CapeIslanderIso", "paint.cape_",
                            matsExpr: WalkMats("cape_islander"),
                            schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];" +
                                            "return [id,s.name||'',s.note||''];})",
                            defaultSchemeExpr: "defaultScheme"),

            // The sport skiff Mk2 — the fleet rig pack's one-hull rig, and the FOURTH line of the
            // small-craft API verbatim. She is not the sport skiff v1 repainted: the committed
            // hullmesh.sport_skiff_iso is a different hull that keeps her own look, and since her
            // rebuild to the hull layout her own schemes too (the 'paint.sport_skiff_' row below).
            //
            // 'sport_skiff_mk2', not 'skiff': the same reason the console skiff is not 'skiff'. The
            // fleet holds four skiff-shaped rigs and this table is hers alone (13 materials in her
            // own order), so a narrower prefix could not be fixed later — ids are append-only.
            new PaintedHull("sportSkiffMk2", "hullmesh.sport_skiff_mk2_iso", "SportSkiffMk2Iso",
                            "paint.sport_skiff_mk2_",
                            matsExpr: "palette({scheme:{0}}).mats",
                            schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];" +
                                            "return [id,s.name||'',s.note||''];})",
                            defaultSchemeExpr: "defaultScheme"),

            // The sail rig kit's two sloops (S1) — the small-craft API again, but FILTERED, for the
            // reason RigMeshExtractor's two sloop MATS reconstructions give: `palette({scheme:id}).mats`
            // is EIGHTEEN materials on the 30 and NINETEEN on the 88, and ReadMaterialTable throws
            // above the facet shader's 16. Her hull def is baked from that table filtered to the
            // materials her static face list names — FOURTEEN on both — so every scheme is filtered
            // the same way: off the rig's own `faces()`, in the rig's own key order. What the filter
            // drops is the sails' palette (canvas, sail, batten, moto; mast on the 88, whose spars
            // paint from `spar`), which nothing in `F` points at.
            //
            // ⚠️ Why it is a REDUCE: only the HEAD of a MatsExpr is prefixed with the global, and
            // ReadMaterialTable splices it into `var M=<G>.<expr>,o=[]` — so it must be ONE member
            // chain. An IIFE cannot take the prefix, and a comma would end the `var`.
            // `schemeIds.slice(0,1).reduce(fn,{})` is a member chain that calls `fn` exactly once, on
            // `{}`, and returns what `fn` returns; `{G}` reaches back into the rig from inside it.
            //
            // MEASURED in Node over both rigs on this base (2026-09-17), all eight schemes each: every
            // table is fourteen materials in the default scheme's key order, and the default scheme's
            // table equals the extractor's reconstruction name for name, offset for offset and ramp
            // for ramp — so "unset scheme = today's boat" holds here as it does for the rows above.
            //
            // 'sloop_30' / 'sloop_88', not 'sloop': the table is hull-specific and the 30's mesh id
            // (hullmesh.sloop_iso) does not say which sloop, so the prefix takes its number from her
            // BoatHullDef id (boat.sloop_30). Ids are append-only; a prefix cannot be narrowed later.
            new PaintedHull("sloop30", "hullmesh.sloop_iso", "SloopIso", "paint.sloop_30_",
                            matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                                      "var M={G}.palette({scheme:{0}}).mats,F={G}.faces(),u={};" +
                                      "for(var i=0;i<F.length;i++)u[F[i].mat]=1;" +
                                      "for(var k in M)if(u[k])t[k]=M[k];return t;},{})",
                            schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];" +
                                            "return [id,s.name||'',s.note||''];})",
                            defaultSchemeExpr: "defaultScheme"),

            new PaintedHull("sloop88", "hullmesh.sloop88_iso", "Sloop88Iso", "paint.sloop_88_",
                            matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                                      "var M={G}.palette({scheme:{0}}).mats,F={G}.faces(),u={};" +
                                      "for(var i=0;i<F.length;i++)u[F[i].mat]=1;" +
                                      "for(var k in M)if(u[k])t[k]=M[k];return t;},{})",
                            schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];" +
                                            "return [id,s.name||'',s.note||''];})",
                            defaultSchemeExpr: "defaultScheme"),
            // Published hull-layout paints: scheme-stable groups, exterior only, in mesh palette order.
            new PaintedHull("goFast", "hullmesh.go_fast_iso", "GoFastIso", "paint.go_fast_",
                matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                          "var H={G}.byId('go_fast'),D=H.matsFor().MATS,M=H.matsFor({0}).MATS," +
                          "A=H.schemeIds.map(function(s){return H.matsFor(s).MATS;})," +
                          "F=H.faceList({}).concat(H.doorFaces(0)),u={},g={},r={};" +
                          "F.forEach(function(f){u[f.mat]=1;});" +
                          "Object.keys(D).forEach(function(n){if(u[n]){" +
                          "var k=JSON.stringify(A.map(function(m){return [m[n].off||0,m[n].ramp,m[n].dith==null?1:m[n].dith];}));" +
                          "g[n]=k;if(!r[k])r[k]=n;}});" +
                          "F.forEach(function(f){var n=r[g[f.mat]];if(!t[n])t[n]=M[n];});return t;},{})",
                schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];return [id,s.name||'',s.note||''];})",
                defaultSchemeExpr: "defaultScheme"),

            // Published hull-layout paints: scheme-stable groups, exterior only, in mesh palette order.
            new PaintedHull("bowrider", "hullmesh.bowrider_iso", "BowriderIso", "paint.bowrider_",
                matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                          "var H={G}.byId('bowrider'),D=H.matsFor().MATS,M=H.matsFor({0}).MATS," +
                          "A=H.schemeIds.map(function(s){return H.matsFor(s).MATS;})," +
                          "F=H.faceList({}).concat(H.doorFaces(0)),u={},g={},r={};" +
                          "F.forEach(function(f){u[f.mat]=1;});" +
                          "Object.keys(D).forEach(function(n){if(u[n]){" +
                          "var k=JSON.stringify(A.map(function(m){return [m[n].off||0,m[n].ramp,m[n].dith==null?1:m[n].dith];}));" +
                          "g[n]=k;if(!r[k])r[k]=n;}});" +
                          "F.forEach(function(f){var n=r[g[f.mat]];if(!t[n])t[n]=M[n];});return t;},{})",
                schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];return [id,s.name||'',s.note||''];})",
                defaultSchemeExpr: "defaultScheme"),

            // Published hull-layout paints: scheme-stable groups, exterior only, in mesh palette order.
            new PaintedHull("jetSki", "hullmesh.jet_ski_iso", "JetSkiIso", "paint.jet_ski_",
                matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                          "var H={G}.byId('jet_ski'),D=H.matsFor().MATS,M=H.matsFor({0}).MATS," +
                          "A=H.schemeIds.map(function(s){return H.matsFor(s).MATS;})," +
                          "F=H.faceList({}).concat(H.doorFaces(0)),u={},g={},r={};" +
                          "F.forEach(function(f){u[f.mat]=1;});" +
                          "Object.keys(D).forEach(function(n){if(u[n]){" +
                          "var k=JSON.stringify(A.map(function(m){return [m[n].off||0,m[n].ramp,m[n].dith==null?1:m[n].dith];}));" +
                          "g[n]=k;if(!r[k])r[k]=n;}});" +
                          "F.forEach(function(f){var n=r[g[f.mat]];if(!t[n])t[n]=M[n];});return t;},{})",
                schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];return [id,s.name||'',s.note||''];})",
                defaultSchemeExpr: "defaultScheme"),

            // Published hull-layout paints: scheme-stable groups, exterior only, in mesh palette order.
            new PaintedHull("expressCruiser", "hullmesh.express_cruiser_iso", "ExpressCruiserIso", "paint.express_cruiser_",
                matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                          "var H={G}.byId('express_cruiser'),D=H.matsFor().MATS,M=H.matsFor({0}).MATS," +
                          "A=H.schemeIds.map(function(s){return H.matsFor(s).MATS;})," +
                          "F=H.faceList({}).concat(H.doorFaces(0)),u={},g={},r={};" +
                          "F.forEach(function(f){u[f.mat]=1;});" +
                          "Object.keys(D).forEach(function(n){if(u[n]){" +
                          "var k=JSON.stringify(A.map(function(m){return [m[n].off||0,m[n].ramp,m[n].dith==null?1:m[n].dith];}));" +
                          "g[n]=k;if(!r[k])r[k]=n;}});" +
                          "F.forEach(function(f){var n=r[g[f.mat]];if(!t[n])t[n]=M[n];});return t;},{})",
                schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];return [id,s.name||'',s.note||''];})",
                defaultSchemeExpr: "defaultScheme"),
            // The stern trawler publishes SCHEMES / schemeIds / defaultScheme and no PAINTS record,
            // so she takes the express cruiser's spelled-out row rather than PublishedWalkPaint.
            new PaintedHull("sternTrawler", "hullmesh.stern_trawler_iso", "SternTrawlerIso", "paint.stern_trawler_",
                matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                          "var H={G}.byId('stern_trawler'),D=H.matsFor().MATS,M=H.matsFor({0}).MATS," +
                          "A=H.schemeIds.map(function(s){return H.matsFor(s).MATS;})," +
                          "F=H.faceList({}).concat(H.doorFaces(0)),u={},g={},r={};" +
                          "F.forEach(function(f){u[f.mat]=1;});" +
                          "Object.keys(D).forEach(function(n){if(u[n]){" +
                          "var k=JSON.stringify(A.map(function(m){return [m[n].off||0,m[n].ramp,m[n].dith==null?1:m[n].dith];}));" +
                          "g[n]=k;if(!r[k])r[k]=n;}});" +
                          "F.forEach(function(f){var n=r[g[f.mat]];if(!t[n])t[n]=M[n];});return t;},{})",
                schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];return [id,s.name||'',s.note||''];})",
                defaultSchemeExpr: "defaultScheme"),
            // The Mk2 publishes the same three names as the Mk1 (SCHEMES / schemeIds / defaultScheme,
            // no PAINTS record), so she takes the same spelled-out row under her own scope and ids.
            new PaintedHull("sternTrawlerMk2", "hullmesh.stern_trawler_mk2_iso", "SternTrawlerMk2Iso", "paint.stern_trawler_mk2_",
                matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                          "var H={G}.byId('stern_trawler_mk2'),D=H.matsFor().MATS,M=H.matsFor({0}).MATS," +
                          "A=H.schemeIds.map(function(s){return H.matsFor(s).MATS;})," +
                          "F=H.faceList({}).concat(H.doorFaces(0)),u={},g={},r={};" +
                          "F.forEach(function(f){u[f.mat]=1;});" +
                          "Object.keys(D).forEach(function(n){if(u[n]){" +
                          "var k=JSON.stringify(A.map(function(m){return [m[n].off||0,m[n].ramp,m[n].dith==null?1:m[n].dith];}));" +
                          "g[n]=k;if(!r[k])r[k]=n;}});" +
                          "F.forEach(function(f){var n=r[g[f.mat]];if(!t[n])t[n]=M[n];});return t;},{})",
                schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];return [id,s.name||'',s.note||''];})",
                defaultSchemeExpr: "defaultScheme"),
            // The side dragger publishes the same three names as the stern trawlers (SCHEMES / schemeIds /
            // defaultScheme, no PAINTS record), so she takes the same spelled-out row under her own scope and ids.
            new PaintedHull("sideDragger", "hullmesh.side_dragger_iso", "SideDraggerIso", "paint.side_dragger_",
                matsExpr: "schemeIds.slice(0,1).reduce(function(t){" +
                          "var H={G}.byId('side_dragger'),D=H.matsFor().MATS,M=H.matsFor({0}).MATS," +
                          "A=H.schemeIds.map(function(s){return H.matsFor(s).MATS;})," +
                          "F=H.faceList({}).concat(H.doorFaces(0)),u={},g={},r={};" +
                          "F.forEach(function(f){u[f.mat]=1;});" +
                          "Object.keys(D).forEach(function(n){if(u[n]){" +
                          "var k=JSON.stringify(A.map(function(m){return [m[n].off||0,m[n].ramp,m[n].dith==null?1:m[n].dith];}));" +
                          "g[n]=k;if(!r[k])r[k]=n;}});" +
                          "F.forEach(function(f){var n=r[g[f.mat]];if(!t[n])t[n]=M[n];});return t;},{})",
                schemeListExpr: "schemeIds.map(function(id){var s={G}.SCHEMES[id];return [id,s.name||'',s.note||''];})",
                defaultSchemeExpr: "defaultScheme"),
            PublishedWalkPaint("expeditionYacht120", "hullmesh.expedition_yacht120_iso", "ExpeditionYacht120Iso",
                "paint.expedition_yacht120_", "expedition_yacht_120"),
            PublishedWalkPaint("yachtTender", "hullmesh.yacht_tender_iso", "YachtTenderIso",
                "paint.yacht_tender_", "yacht_tender"),
            PublishedWalkPaint("motorYacht84", "hullmesh.motor_yacht84_iso", "MotorYacht84Iso",
                "paint.motor_yacht84_", "motor_yacht_84"),
            // The sport skiff (v1), rebuilt to the hull layout: gelcoat, stripes and canvas by scheme.
            // Her ids sit beside the Mk2's ('paint.sport_skiff_mk2_') as the stern trawlers' do.
            PublishedWalkPaint("sportSkiff", "hullmesh.sport_skiff_iso", "SportSkiffIso",
                "paint.sport_skiff_", "sport_skiff_iso"),
            // The dory, redrawn on the hull layout: topsides, rail and stem, and the inside by scheme.
            // Her default ('pine-tar') is the oiled wood she has worn since pass 1.
            PublishedWalkPaint("dory", "hullmesh.dory_iso", "DoryIso",
                "paint.dory_", "dory_iso"),
            // New hulls, bake 1: each bakes her DEFAULT scheme only for now; the rest of her
            // schemes come in with her offer, when the paint choice means something to the player.
            DefaultWalkPaint("leaseScow", "hullmesh.lease_scow_iso", "LeaseScowIso",
                "paint.lease_scow_", "lease_scow"),
            DefaultWalkPaint("oysterSkiff", "hullmesh.oyster_skiff_iso", "OysterSkiffIso",
                "paint.oyster_skiff_", "oyster_skiff"),
            DefaultWalkPaint("musselBoat", "hullmesh.mussel_boat_iso", "MusselBoatIso",
                "paint.mussel_boat_", "mussel_boat"),
            DefaultWalkPaint("canoe", "hullmesh.canoe_iso", "CanoeIso",
                "paint.canoe_", "canoe"),
            DefaultWalkPaint("sailingDinghy", "hullmesh.sailing_dinghy_iso", "SailingDinghyIso",
                "paint.sailing_dinghy_", "sailing_dinghy"),
            DefaultWalkPaint("seaKayak", "hullmesh.sea_kayak_iso", "SeaKayakIso",
                "paint.sea_kayak_", "sea_kayak"),
            // New hulls, bake 3: the fishing and service hulls publish SCHEMES / schemeIds /
            // defaultScheme and no PAINTS record (the stern trawlers' way), so their default-only row
            // reads the scheme from SCHEMES.
            DefaultSchemesPaint("purseSeiner", "hullmesh.purse_seiner_iso", "PurseSeinerIso",
                "paint.purse_seiner_", "purse_seiner"),
            DefaultSchemesPaint("coastGuardLifeboat", "hullmesh.coast_guard_lifeboat_iso", "CoastGuardLifeboatIso",
                "paint.coast_guard_lifeboat_", "coast_guard_lifeboat"),
            DefaultSchemesPaint("scallopDragger", "hullmesh.scallop_dragger_iso", "ScallopDraggerIso",
                "paint.scallop_dragger_", "scallop_dragger"),
            DefaultSchemesPaint("lobsterCarrier", "hullmesh.lobster_carrier_iso", "LobsterCarrierIso",
                "paint.lobster_carrier_", "lobster_carrier"),
            DefaultSchemesPaint("deckBarge", "hullmesh.deck_barge_iso", "DeckBargeIso",
                "paint.deck_barge_", "deck_barge"),
            DefaultSchemesPaint("harbourTug", "hullmesh.harbour_tug_iso", "HarbourTugIso",
                "paint.harbour_tug_", "harbour_tug"),

        };

        /// <summary>
        /// <b>Every hull whose rig carries a paint axis</b> — the seven above, then the two GENERATOR
        /// families whose hulls share one palette between them.
        ///
        /// <para>Built rather than written out for the reason <see cref="HullMeshFleet.Hulls"/> is:
        /// the lobster generator alone is EIGHTEEN rows differing only in three axis words, and
        /// eighteen hand-typed rows is exactly the number where one mismatch between a mesh id and an
        /// id prefix survives review. Every name comes off <see cref="LobsterVariant"/> and
        /// <see cref="SportFisherHull"/>, which already derive the mesh and deck ids the same way.</para>
        ///
        /// <para><b>⚠️ The generators' hulls do not get their own COLOURS, and that is the finding
        /// this table encodes.</b> Measured in the repo's own V8 (2026-08-19): the lobster
        /// generator's twelve tables are identical to the hero lobster's — same twelve ids, same
        /// eleven materials, same key order <c>hull,boot,cream,deck,grip,glas,blue,steel,iron,blk,
        /// dark</c>, every ramp and every offset. So these 216 assets are 12 tables against 18 hull
        /// ids, and the duplication is structural: <see cref="HullPaintSchemeDef.HullMeshId"/> names
        /// ONE hull, deliberately, because the arity gate cannot tell two 11-material tables apart.
        /// Widening that field to a family is a Core contract change and is not made here.</para>
        /// </summary>
        public static readonly PaintedHull[] Fleet = BuildFleet();

        static PaintedHull[] BuildFleet()
        {
            var fleet = new List<PaintedHull>(OneHullPerRig);
            foreach (LobsterVariant v in LobsterVariantFleet.All) fleet.Add(Painted(v));
            foreach (SportFisherHull h in SportFisherFleet.All) fleet.Add(Painted(h));
            return fleet.ToArray();
        }

        /// <summary>
        /// One cell of the lobster generator, painted from the same kit her hero carries.
        ///
        /// <para>⚠️ <c>defaultSchemeExpr</c> is <c>resolve({}).paint</c>, not the hero's
        /// <c>defaultPaint</c>, because THIS RIG EXPORTS NO SUCH FIELD — and reaching for a literal
        /// <c>'gelcoat'</c> here would be exactly the transcription this pipeline refuses. Her
        /// default lives in her own <c>resolve()</c> (<c>PAINT_BY[v.paint] ? v.paint : 'gelcoat'</c>),
        /// so calling it with an empty descriptor asks the rig what her default is instead of telling
        /// it. That matters because the default is the A/B control: the mesh is baked from
        /// <c>matsFor('gelcoat').MATS</c>, and <c>DefaultSchemeIsTheHullsOwnTable</c> only proves
        /// "unset scheme = today's boat" while the two agree. Verified for all eighteen before the
        /// bake ran.</para>
        /// </summary>
        static PaintedHull Painted(LobsterVariant v) =>
            new PaintedHull(v.Key, v.MeshId, v.AssetName, v.PaintIdPrefix,
                            matsExpr: v.Redrawn ? WalkMats(v.HullId) : "matsFor({0}).MATS",
                            schemeListExpr: "PAINTS.map(function(p){return [p.id,p.label||'',p.note||''];})",
                            defaultSchemeExpr: "resolve({}).paint",
                            shimSymbols: v.Redrawn ? null : new[] { "matsFor" });

        /// <summary>Paints use the selected hull's public palette and the extractor's scheme-stable grouping.</summary>
        static PaintedHull Painted(SportFisherHull h) =>
            PublishedWalkPaint(h.Key, h.MeshId, h.AssetName, h.PaintIdPrefix, h.Hull);

        /// <summary>A hull-layout boat's paint table: one ramp per group of materials that no scheme tells
        /// apart, in the order her faces first use them (the mesh is packed the same way).</summary>
        static string WalkMats(string hull) =>
                "schemeIds.slice(0,1).reduce(function(t){" +
                          "var H={G}.byId('" + hull + "'),D=H.matsFor().MATS,M=H.matsFor({0}).MATS," +
                          "A=H.schemeIds.map(function(s){return H.matsFor(s).MATS;})," +
                          "F=H" + HullWalkRigExtractor.BodyFaces(hull) + ".concat(H.doorFaces(0)),u={},g={},r={};" +
                          "F.forEach(function(f){u[f.mat]=1;});" +
                          "Object.keys(D).forEach(function(n){if(u[n]){" +
                          "var k=JSON.stringify(A.map(function(m){return [m[n].off||0,m[n].ramp];}));" +
                          "g[n]=k;if(!r[k])r[k]=n;}});" +
                          "F.forEach(function(f){var n=r[g[f.mat]];if(!t[n])t[n]=M[n];});return t;},{})";

        static PaintedHull PublishedWalkPaint(string key, string meshId, string asset, string prefix, string hull) =>
            new PaintedHull(key, meshId, asset, prefix,
                matsExpr: WalkMats(hull),
                schemeListExpr: "byId('" + hull + "').PAINTS.map(function(p){return [p.id,p.label,p.note||''];})",
                defaultSchemeExpr: "byId('" + hull + "').defaultScheme");

        /// <summary>A published walk hull that bakes only her default scheme: the same faces and
        /// materials as <see cref="PublishedWalkPaint"/>, with the scheme list cut to the one the rig
        /// names as its default.</summary>
        static PaintedHull DefaultWalkPaint(string key, string meshId, string asset, string prefix, string hull)
        {
            PaintedHull all = PublishedWalkPaint(key, meshId, asset, prefix, hull);
            return new PaintedHull(key, meshId, asset, prefix, all.MatsExpr,
                schemeListExpr: "byId('" + hull + "').PAINTS.filter(function(p){return p.id==={G}.byId('" +
                                hull + "').defaultScheme;}).map(function(p){return [p.id,p.label,p.note||''];})",
                defaultSchemeExpr: all.DefaultSchemeExpr);
        }

        /// <summary>A walk hull that publishes <c>SCHEMES</c> / <c>schemeIds</c> / <c>defaultScheme</c>
        /// and no <c>PAINTS</c> record, baking only her default scheme: the same faces and materials as
        /// <see cref="PublishedWalkPaint"/>, with the scheme list read off <c>SCHEMES</c>.</summary>
        static PaintedHull DefaultSchemesPaint(string key, string meshId, string asset, string prefix, string hull)
        {
            PaintedHull all = PublishedWalkPaint(key, meshId, asset, prefix, hull);
            return new PaintedHull(key, meshId, asset, prefix, all.MatsExpr,
                schemeListExpr: "schemeIds.filter(function(id){return id==={G}.byId('" + hull +
                                "').defaultScheme;}).map(function(id){var s={G}.SCHEMES[id];" +
                                "return [id,s.name||'',s.note||''];})",
                defaultSchemeExpr: all.DefaultSchemeExpr);
        }

        /// <summary>
        /// <b>Hull rigs this baker deliberately does NOT paint, each with the reason</b> — the paint
        /// side of <see cref="HullMeshFleet.NotHulls"/>, and it exists for exactly that reason: a rig
        /// that GAINS a paint axis must not be able to arrive unnoticed. The mesh side has had this
        /// guard since the fleet pack; the paint side did not, which is how twenty-one hulls sat
        /// unpainted through three merged art drops with nothing going red.
        ///
        /// <para><b>Every one of these is an upstream ART ASK, not an omission here.</b> The recipe
        /// for adding an axis to a rig that never had one is the Cape Islander's (#508): author it
        /// the small craft's way (<c>SCHEMES</c> / <c>schemeIds</c> / <c>defaultScheme</c> /
        /// <c>palette</c>), keep the pre-paint key order verbatim, and carry the pass-1 ramps as
        /// literals on the DEFAULT scheme so the A/B stays byte-identical.</para>
        ///
        /// <para>MEASURED 2026-08-19 in the repo's own V8 — run, not grepped: each of these rigs was
        /// executed and probed for BOTH paint APIs. None exposes <c>PAINTS</c>/<c>matsFor</c> or
        /// <c>SCHEMES</c>/<c>palette</c>, and none declares either privately.
        /// <c>UnpaintedRigsReallyHaveNoAxis</c> keeps that true.</para>
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> UnpaintedRigs =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["coastalPacketIsoRig.js"] =
                    "Coastal packet (T6) — no paint axis. The first merchant hull, and the tier where a " +
                    "livery starts to mean a COMPANY rather than a keeper — worth an art conversation " +
                    "before an axis, not after.",

                ["tankerIsoRig.js"] =
                    "Tanker (T7) — no paint axis.",

                ["zodiacIsoRig.js"] =
                    "Both zodiac builds — no paint axis. ⚠️ If she gains one, it needs the SAME used-materials " +
                    "reconstruction RigMeshSymbols already applies to her mesh: she declares EIGHTEEN " +
                    "materials against the facet shader's sixteen, and only fourteen are referenced by " +
                    "any face. A plain table off her MATS would be refused by IsUsableFor on arity, " +
                    "and no hull-side change could fix it.",
            };

        [MenuItem("Hidden Harbours/Dev/3D Hulls/Bake hull PAINT SCHEMES…", priority = 41)]
        public static void BakeAll()
        {
            var log = new StringBuilder();
            int total = 0;
            try
            {
                foreach (var hull in Fleet) total += Bake(hull, log);
            }
            catch (Exception e)
            {
                Debug.LogError($"[HullPaintSchemeBaker] FAILED\n{log}\n{e}");
                throw;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HullPaintSchemeBaker] {total} scheme(s) baked.\n{log}");
        }

        /// <summary>
        /// The fleet entry whose MESH these schemes repaint — and therefore the rig they must be
        /// read from.
        ///
        /// <para>⚠️ Resolved through <see cref="HullMeshFleet"/>, NOT <see cref="RigCatalog"/>, and
        /// that is load-bearing. <c>RigMeshAssetBaker</c> bakes the hull mesh from
        /// <c>FleetHull.ScriptPath</c>/<c>GlobalName</c>; if the paint bake read a different table
        /// the two could point at different files and "unset scheme = today's boat" would be
        /// comparing a scheme against a mesh baked from something else. One table, so they cannot
        /// drift. (It is also the only table the console skiff is in — she has no
        /// <see cref="RigCatalog"/> entry, because the catalog registers rigs that need an azimuth
        /// DECLARATION and her mesh bake never needed one.)</para>
        /// </summary>
        public static FleetHull RigFor(in PaintedHull hull)
        {
            // Copied out of the `in` parameter first: a readonly-ref cannot be captured by the lambda.
            string rigKey = hull.RigKey, meshId = hull.HullMeshId;

            var fleet = HullMeshFleet.Hulls.FirstOrDefault(h => h.Key == rigKey);
            if (string.IsNullOrEmpty(fleet.Key))
                throw new ArgumentException(
                    $"No hull '{rigKey}' in HullMeshFleet. Known: " +
                    $"{string.Join(", ", HullMeshFleet.Hulls.Select(h => h.Key))}.");

            if (fleet.MeshId != meshId)
                throw new InvalidOperationException(
                    $"'{rigKey}' says it repaints '{meshId}' but HullMeshFleet bakes " +
                    $"'{fleet.MeshId}' from that rig. A scheme table is matched to a hull BY INDEX, " +
                    "so pointing these two at different meshes recolours the wrong materials.");
            return fleet;
        }

        /// <summary>
        /// Bakes every scheme the hull's rig declares. Returns how many assets were written.
        /// </summary>
        public static int Bake(in PaintedHull hull, StringBuilder log)
        {
            if (!Directory.Exists(SchemeFolder)) Directory.CreateDirectory(SchemeFolder);

            var fleet = RigFor(hull);
            string g = fleet.GlobalName;

            using IRigScriptHost host = RigScriptHostFactory.Create();

            // The lobster rig exports PAINTS and paintRamps but keeps its resolver private, so widen
            // exactly the symbols this hull declares — the same in-memory, never-written shim the mesh
            // extractor uses. (The punt and the console export theirs and declare none.)
            // Reading paintRamps and rebuilding the material table here would be a transcription of
            // the rig's role mapping — which ramp is 'hull', which is 'blue', where the negative
            // offsets go — and that is the class of claim this pipeline does not make.
            string source = ReadRigSource(fleet.ScriptPath);
            host.Execute(hull.ShimSymbols.Length == 0
                ? source
                : RigMeshExtractor.WidenExportedLiteral(source, g, hull.ShimSymbols, fleet.ScriptPath));

            if (!host.EvaluateBool($"typeof {g} === 'object' && {g} !== null"))
                throw new InvalidOperationException(
                    $"Rig '{fleet.ScriptPath}' ran but did not install globalThis.{g}.");

            var schemes = ReadPaintList(host, g, hull);
            string defaultPaint = host.EvaluateString($"String({g}.{hull.DefaultSchemeExpr} || '')");
            if (string.IsNullOrEmpty(defaultPaint))
                throw new InvalidOperationException(
                    $"'{fleet.ScriptPath}' declares no default scheme ({hull.DefaultSchemeExpr}). The " +
                    "default is what the mesh bake is pinned to, so without it 'unset scheme = " +
                    "today's boat' cannot be checked.");

            log.AppendLine($"{hull.RigKey}: {schemes.Count} schemes from {fleet.ScriptPath} " +
                           $"(default '{defaultPaint}')");

            int written = 0;
            foreach (var s in schemes)
            {
                var ramps = ReadMaterialTable(host, g, hull, s.Id);
                string path = $"{SchemeFolder}/{hull.AssetPrefix}_{Pascal(s.Id)}.asset";

                // ⚠️ Load-or-create, then ALWAYS overwrite the baked fields. An initialise-only path
                // would leave a shipped asset frozen at its first bake and report success — the
                // failure mode that has bitten this repo before.
                var def = AssetDatabase.LoadAssetAtPath<HullPaintSchemeDef>(path);
                bool fresh = def == null;
                if (fresh) def = ScriptableObject.CreateInstance<HullPaintSchemeDef>();

                def.Id = hull.IdPrefix + Snake(s.Id);
                def.Label = s.Label;
                def.Note = s.Note;
                def.HullMeshId = hull.HullMeshId;
                def.SourceRigPath = fleet.ScriptPath;
                def.RigPaintId = s.Id;
                def.Ramps = ramps;

                if (fresh) AssetDatabase.CreateAsset(def, path);
                else EditorUtility.SetDirty(def);

                written++;
                log.AppendLine($"  {def.Id,-24} {ramps.Length} ramps, " +
                               $"{ramps.Sum(r => r.Colors.Length)} colours -> {Path.GetFileName(path)}" +
                               (s.Id == defaultPaint ? "   [DEFAULT — the A/B control]" : ""));
            }

            return written;
        }

        // ---- reading the rig -------------------------------------------------------------------

        public readonly struct PaintListing
        {
            public readonly string Id, Label, Note;
            public PaintListing(string id, string label, string note) { Id = id; Label = label; Note = note; }
        }

        /// <summary>The rig's scheme table, in its own swatch order.</summary>
        public static List<PaintListing> ReadPaintList(IRigScriptHost host, string g, in PaintedHull hull)
        {
            // Unit separator between fields, record separator between entries — a label or note is
            // free text ("PEARL & GOLD", notes with commas and dashes) and must not need escaping.
            string blob = host.EvaluateString(
                $"(function(){{var L={g}.{Expand(hull.SchemeListExpr, g)};" +
                "return L.map(function(t){return [t[0],t[1]||'',t[2]||''].join('\\u001f');})" +
                ".join('\\u001e');})()");

            // Escapes, not literals: an invisible separator in source is exactly what an
            // editorconfig trim sweep eats, and it would fail as a silent mis-split.
            const char RS = '', US = '';
            var outp = new List<PaintListing>();
            foreach (string rec in blob.Split(RS))
            {
                if (rec.Length == 0) continue;
                string[] f = rec.Split(US);
                if (f.Length != 3)
                    throw new InvalidOperationException(
                        $"{g}.{Expand(hull.SchemeListExpr, g)} entry '{rec}' is not id/label/note.");
                outp.Add(new PaintListing(f[0], f[1], f[2]));
            }
            if (outp.Count == 0)
                throw new InvalidOperationException($"{g}.{Expand(hull.SchemeListExpr, g)} is empty.");
            return outp;
        }

        /// <summary>
        /// One scheme's material table, in the rig's own key order.
        ///
        /// <para>⚠️ The JS below is <c>RigMeshExtractor.ReadMaterials</c>'s expression with
        /// <c>MATS</c> swapped for the hull's own <see cref="PaintedHull.MatsExpr"/>
        /// (<c>matsFor(id).MATS</c>, or <c>palette({scheme:id}).mats</c>). Keeping the two the same shape is what
        /// makes the baked scheme table index-compatible with the hull def's — ramps are matched to
        /// materials positionally, so an order that differed by one would repaint the glass with the
        /// boot-top. <c>HullPaintSchemeBakeTests</c> pins the two orders against each other.</para>
        /// </summary>
        public static HullMeshDef.Ramp[] ReadMaterialTable(IRigScriptHost host, string g,
                                                           in PaintedHull hull, string paintId)
        {
            string blob = host.EvaluateString(
                $"(function(){{var M={g}.{Mats(hull, paintId, g)},o=[];for(var k in M)" +
                "o.push(k+'|'+(M[k].off||0)+'|'+M[k].ramp.join(',')+'|'+" +
                "(M[k].dith==null?1:M[k].dith));return o.join(';');})()");

            var ramps = new List<HullMeshDef.Ramp>();
            foreach (string part in blob.Split(';'))
            {
                string[] f = part.Split('|');
                if (f.Length != 4)
                    throw new InvalidOperationException(
                        $"{g}.{Mats(hull, paintId, g)} entry '{part}' is not name|off|ramp|dith.");
                string[] hex = f[2].Split(',');
                ramps.Add(new HullMeshDef.Ramp
                {
                    Colors = Array.ConvertAll(hex, ParseHex),
                    Offset = int.Parse(f[1], CultureInfo.InvariantCulture),
                    DitherWeight = float.Parse(f[3], CultureInfo.InvariantCulture),
                });
            }

            if (ramps.Count == 0)
                throw new InvalidOperationException($"{g}.{Mats(hull, paintId, g)} is empty.");
            if (ramps.Count > 16)
                throw new InvalidOperationException(
                    $"{g}.{Mats(hull, paintId, g)} has {ramps.Count} materials; the facet shader's " +
                    "_RampMeta holds 16.");
            return ramps.ToArray();
        }

        /// <summary>The material NAMES of a scheme's table, in the rig's key order — for the test
        /// that pins scheme order against the hull def's.</summary>
        public static string[] ReadMaterialNames(IRigScriptHost host, string g,
                                                 in PaintedHull hull, string paintId)
        {
            string blob = host.EvaluateString(
                $"(function(){{var M={g}.{Mats(hull, paintId, g)},o=[];for(var k in M)" +
                "o.push(k);return o.join(',');})()");
            return blob.Split(',');
        }

        /// <summary>The hull's material-table expression with the scheme id substituted in, quoted.</summary>
        static string Mats(in PaintedHull hull, string paintId, string g) =>
            Expand(hull.MatsExpr.Replace("{0}", Quote(paintId)), g);

        /// <summary>Substitutes the rig's global name for <c>{G}</c>. Needed because only the HEAD of
        /// a hull's expression is prefixed with the global — anything inside a callback has to name it
        /// itself, and a bare closure symbol there is a <c>ReferenceError</c> at bake time.</summary>
        static string Expand(string expr, string g) => expr.Replace("{G}", g);

        /// <summary>The rig source, UNMODIFIED (ADR 0021 §5) — the same read
        /// <see cref="RigCatalog.ReadSource"/> does, by path, because a hull's rig is named by
        /// <see cref="HullMeshFleet"/> rather than by a catalog entry.</summary>
        public static string ReadRigSource(string scriptPath)
        {
            string full = Path.Combine(RigCatalog.RepoRoot, scriptPath);
            if (!File.Exists(full))
                throw new FileNotFoundException(
                    $"Rig source missing at {full}. The rigs are committed under docs/art/rigs/.", full);
            return File.ReadAllText(full);
        }

        // ---- small helpers ---------------------------------------------------------------------

        static Color32 ParseHex(string hex)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#')
                throw new FormatException($"'{hex}' is not a #rrggbb colour.");
            return new Color32(
                Convert.ToByte(hex.Substring(1, 2), 16),
                Convert.ToByte(hex.Substring(3, 2), 16),
                Convert.ToByte(hex.Substring(5, 2), 16),
                255);
        }

        static string Quote(string s) => "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";

        /// <summary>'tarblack' -> 'Tarblack' for the file name. The rig's ids are single lower-case
        /// words today; a compound one would come through with its separators dropped, which is why
        /// the ASSET ID uses <see cref="Snake"/> and only the file name uses this.</summary>
        static string Pascal(string id)
        {
            var sb = new StringBuilder();
            bool up = true;
            foreach (char c in id)
            {
                if (c == '_' || c == '-' || c == ' ') { up = true; continue; }
                sb.Append(up ? char.ToUpperInvariant(c) : c);
                up = false;
            }
            return sb.ToString();
        }

        static string Snake(string id)
        {
            var sb = new StringBuilder();
            foreach (char c in id)
                sb.Append(c == '-' || c == ' ' ? '_' : char.ToLowerInvariant(c));
            return sb.ToString();
        }
    }
}
