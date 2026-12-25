using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The live set of mesh hulls (ADR 0022 phase 3), and of the skinned figures drawn through the
    /// facet pass with no hull under them (ADR 0044, ashore). Exists for two narrow reasons:
    ///
    /// <list type="number">
    /// <item><b>The zero-cost guarantee.</b> <see cref="IsoFacetHullFeature"/> is on the project's
    /// 2D renderer for EVERY camera; it consults <see cref="Count"/> and <see cref="FigureCount"/>
    /// and enqueues nothing at all when neither a hull nor an ashore figure is alive, so scenes
    /// without them pay nothing (CLAUDE.md rule 7).</item>
    /// <item><b>Facet ids.</b> Every hull carries a stable id in [1, 255] written into the facet
    /// buffer's alpha channel, so each hull's screen overlay re-composes only ITS OWN pixels —
    /// two overlapping hulls must not paint each other's image at each other's sorting position.
    /// An ashore figure carries one the same way, from the same 8-bit pool. 0 is reserved for
    /// "nothing here".</item>
    /// </list>
    ///
    /// <para><b>A figure is not a hull and is not counted as one.</b> <see cref="Count"/> stays the
    /// number of boats; <see cref="FigureCount"/> is kept apart so nothing that budgets off the
    /// fleet (the fore blocks, the hull arithmetic) starts counting people.</para>
    ///
    /// <para><b>The id space is a budget (ADR 0056).</b> A hull holds 1 id while enabled and a
    /// 12-wide fore block only while something stands on her deck; a cast figure ashore holds 1; the
    /// top <c>GameConfig.PlayerFigureIdReserve</c> ids below 255 are the players' alone. The measured
    /// counts per region are in <c>docs/architecture/facet-id-budget.md</c>.</para>
    /// </summary>
    public static class IsoFacetHullRegistry
    {
        static readonly List<IsoFacetHullRenderer> s_Hulls = new List<IsoFacetHullRenderer>();
        static readonly HashSet<int> s_FigureIds = new HashSet<int>();
        // Built on first use, not at class load, so the player reserve is read from the config the
        // game actually published (GameConfig.PlayerFigureIdReserve) rather than from whatever was
        // live when the type was first touched. Read ONCE per domain: a reserve that moved under
        // ids already handed out could put a hull on a player's number.
        static IsoFacetIdPool s_Pool;
        static Texture2D s_ClearFallback;
        static Texture2D s_GuardFallback;

        static IsoFacetIdPool Pool =>
            s_Pool ??= new IsoFacetIdPool(HiddenHarbours.Core.GameServices.PlayerFigureIdReserve);

        /// <summary>How many hulls are live. Half of the renderer feature's cheap gate.</summary>
        public static int Count => s_Hulls.Count;

        // Same eight-bit ownership index as the resolved image, including fore bands.
        // An ashore figure or a released id must never punch a hole in the quay.
        static readonly Vector4[] BerthRows = new Vector4[256];
        static readonly int BerthRowsId = Shader.PropertyToID("_HHBerthRows");
        internal static void PublishBerthRows()
        {
            System.Array.Clear(BerthRows, 0, BerthRows.Length);
            foreach (var hull in s_Hulls)
            {
                if (!hull || hull.HullId <= 0 || !hull.PosedMesh) continue;
                var row = new Vector4(hull.transform.position.y, 0, 0, 1);
                BerthRows[hull.HullId] = row;
                for (int band = hull.ForeHullId; band > 0 && band <= hull.ForeHullIdTop; band++)
                    BerthRows[band] = row;
            }
            Shader.SetGlobalVectorArray(BerthRowsId, BerthRows);
        }

        /// <summary>How many figures hold a facet id with no hull under them (ashore). The other
        /// half of the renderer feature's gate; never folded into <see cref="Count"/>.</summary>
        public static int FigureCount => s_FigureIds.Count;

        internal static int Register(IsoFacetHullRenderer hull)
        {
            s_Hulls.Add(hull);
            EnsureFallbackBound();
            return Pool.TakeId();
        }

        /// <summary>
        /// A hull's FORE BLOCK — <paramref name="count"/> CONTIGUOUS ids reserved for the
        /// deck-occupant split (owner playtest 2026-08-07), one per occupancy band. Returns the base
        /// of the block, or <b>0</b> when the pool cannot spare one. Taken from the same pool as the
        /// hull's own id, because they live in the same 8-bit alpha channel and must not be able to
        /// collide with another boat's.
        ///
        /// <para><b>Why contiguous.</b> The facet pass writes <c>base + band</c>, where the band is
        /// how many occupants a pixel is in front of; consecutive ids are what let an occupant's
        /// hiding region be one RANGE test in the sprite shader instead of one compare per band.
        /// Nothing else needs them adjacent, and nothing may assume the base is stable across a
        /// re-registration.</para>
        ///
        /// <para>It does NOT add the hull to <see cref="Count"/>: that number is the render feature's
        /// zero-cost gate ("is there anything to draw?"), and one boat is one boat however many ids
        /// she wears. Counting her twice would be harmless today and wrong the first time anything
        /// budgeted off it.</para>
        ///
        /// <para><b>The budget is the real cost of the slot count, so the block is LAZY</b> (ADR 0056,
        /// the owner's ruling on <c>docs/architecture/facet-id-budget.md</c>). A hull
        /// takes her block on her first deck-slot claim and gives it back on her last release, so a
        /// boat nobody stands on costs ONE id, not thirteen. Held eagerly, the twelve slots allowed
        /// <c>255 / 13</c> = 19 simultaneous mesh hulls, and Nine Mile Creek alone wanted more.
        /// Returning 0 rather than collapsing onto a shared block is deliberate: a shared FORE block
        /// would make one boat's crew discard against another boat's planking, which is a wrong
        /// picture, where 0 is merely the pre-split one.</para>
        /// </summary>
        internal static int RegisterForeBlock(int count) => Pool.TakeIdBlock(count);

        /// <summary>Could a fore block be handed out right now? Takes nothing and logs nothing — a
        /// hull refused once asks this on later claims instead of re-logging the refusal.</summary>
        internal static bool CanSpareForeBlock(int count) => Pool.CanTakeBlock(count);

        internal static void Unregister(IsoFacetHullRenderer hull, int id)
        {
            if (s_Hulls.Remove(hull))
                Pool.FreeId(id);
        }

        /// <summary>Give a FORE block back. Not paired with the hull list — the hull's own
        /// <see cref="Unregister"/> owns that; this only returns the numbers.</summary>
        internal static void UnregisterForeBlock(int baseId, int count) => Pool.FreeBlock(baseId, count);

        /// <summary>
        /// <b>One facet id for a figure with no hull under her</b> (ADR 0044, ashore), or <b>0</b>
        /// when the pool cannot spare one — in which case NOTHING is counted and the caller keeps
        /// her sprite. A non-zero return raises <see cref="FigureCount"/>, which opens the facet
        /// gate exactly as a hull does.
        ///
        /// <para><b>Two rules, each held by a named guard.</b> A figure takes a SINGLE id and never
        /// touches the fore-block stack in either direction (<see cref="IsoFacetIdPool.TakeFigureId"/>),
        /// because freed blocks are recycled whole and their width is not recorded: a one-wide take
        /// from that stack would later be handed to a hull asking for twelve. And a figure REFUSES
        /// at exhaustion where a hull shares id 255: a hull sharing 255 composites over another hull,
        /// a figure sharing it would be re-composed by every surplus hull's overlay.</para>
        /// </summary>
        internal static int RegisterFigure() => Admit(Pool.TakeFigureId());

        /// <summary>
        /// <b>One facet id for a PLAYER's figure ashore</b> (ADR 0056) — the player's, or a co-op
        /// friend's. The same bookkeeping as <see cref="RegisterFigure"/>, but taken from the player
        /// reserve first, which no hull, fore block or cast figure can ever be handed: so the harbour's
        /// fleet cannot refuse her. Only past the reserve (more players ashore than
        /// <c>GameConfig.PlayerFigureIdReserve</c>) does she queue for a general single like anyone
        /// else, and only then can she be refused (0, logged).
        /// </summary>
        internal static int RegisterPlayerFigure() => Admit(Pool.TakePlayerFigureId());

        static int Admit(int id)
        {
            if (id == 0) return 0;
            s_FigureIds.Add(id);
            EnsureFallbackBound();
            return id;
        }

        /// <summary>Give a figure's id back, to the stack it came from (a reserved player id to the
        /// reserve). Only an id this registry handed to a figure and has not already taken back is
        /// freed, so a double release cannot push one id onto a free stack twice.</summary>
        internal static void UnregisterFigure(int id)
        {
            if (s_FigureIds.Remove(id))
                Pool.FreeFigureId(id);
        }

        /// <summary>
        /// TEST SEAM. Swap the id pool and return the old one, so a guard can drive a pool to
        /// exhaustion without starving every hull the rest of the domain registers (the live pool's
        /// next id never rewinds). The caller restores the old pool in a <c>finally</c>.
        /// </summary>
        internal static IsoFacetIdPool SwapIdPoolForTests(IsoFacetIdPool pool)
        {
            IsoFacetIdPool old = Pool;
            s_Pool = pool ?? throw new System.ArgumentNullException(nameof(pool));
            return old;
        }

        /// <summary>TEST and MEASUREMENT seam: the live pool, read-only use only (its counters are
        /// what the budget note's measured run reports).</summary>
        internal static IsoFacetIdPool PoolForMeasurement => Pool;

        /// <summary>
        /// Bind a fully-transparent 1×1 as the global hull-screen texture so an overlay quad that
        /// renders before the feature has ever run (or with the feature disabled) discards every
        /// pixel instead of sampling Unity's grey unbound-texture placeholder.
        /// </summary>
        static void EnsureFallbackBound()
        {
            if (s_ClearFallback != null) return;
            s_ClearFallback = new Texture2D(1, 1, TextureFormat.RGBA32, false, false)
            {
                name = "HHHullTexFallback",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
            };
            s_ClearFallback.SetPixel(0, 0, Color.clear);
            s_ClearFallback.Apply(false, true);
            Shader.SetGlobalTexture(IsoFacetShaderIds.HullScreenTex, s_ClearFallback);
            EnsureGuardFallbackBound();
        }

        /// <summary>
        /// Bind a 1×1 <b>BLACK</b> texture as the global interior-guard so the displaced water's
        /// discard reads "exterior everywhere" before the guard pass has ever run.
        ///
        /// <para>⚠️ <b>Black, not clear, and this is load-bearing.</b> The water fragment discards
        /// where the guard reads <c>&gt; 0.5</c>. An UNBOUND sampler returns Unity's grey
        /// placeholder — approximately 0.5 — so leaving it unbound makes "does the entire sea
        /// disappear this frame?" a coin flip decided by a driver's rounding. A clear (alpha-0)
        /// texture is no safer: the guard is single-channel and only .r is read, and clear's red
        /// IS 0, but naming it black is what keeps the next reader from "tidying" it to a
        /// transparent white.</para>
        /// </summary>
        static void EnsureGuardFallbackBound()
        {
            if (s_GuardFallback != null) return;
            s_GuardFallback = new Texture2D(1, 1, TextureFormat.RGBA32, false, false)
            {
                name = "HHHullGuardFallback",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
            };
            s_GuardFallback.SetPixel(0, 0, Color.black);
            s_GuardFallback.Apply(false, true);
            Shader.SetGlobalTexture(IsoFacetShaderIds.GuardTex, s_GuardFallback);
        }
    }

    /// <summary>
    /// The 8-bit facet id space shared by hull ids, their fore blocks and ashore figures: one alpha
    /// channel, 1..255, 0 = nothing. Held apart from <see cref="IsoFacetHullRegistry"/> only so a
    /// guard can exhaust a pool of its own; the hull arithmetic is the registry's, moved unchanged.
    ///
    /// <para><b>Singles and blocks never cross.</b> <see cref="TakeId"/> and
    /// <see cref="TakeFigureId"/> pop only the singles stack; <see cref="TakeIdBlock"/> pops only the
    /// block stack. A freed single can therefore never become a block base, and a freed block can
    /// never be handed out as a single.</para>
    ///
    /// <para><b>The PLAYER RESERVE (ADR 0056).</b> The top <see cref="PlayerReserve"/> ids below 255
    /// are held back for the players' own figures ashore (<see cref="TakePlayerFigureId"/>): no hull,
    /// no fore block and no cast figure can ever be handed one, so a player standing ashore is never
    /// refused her mesh because the harbour's boats spent the pool. Everything else is handed out
    /// from <c>1 .. </c><see cref="GeneralTop"/>, and 255 stays the id surplus hulls share. A pool
    /// built with no reserve (<c>new IsoFacetIdPool()</c>) is the pool as it was before the reserve,
    /// id for id.</para>
    /// </summary>
    internal sealed class IsoFacetIdPool
    {
        /// <summary>The top of the 8-bit alpha channel, and the id surplus hulls SHARE at exhaustion.
        /// Never handed to a figure, never pooled.</summary>
        internal const int MaxId = 255;

        readonly Stack<int> _freeIds = new Stack<int>();
        readonly Stack<int> _freeForeBlocks = new Stack<int>();
        readonly Stack<int> _freePlayerIds = new Stack<int>();
        readonly int _playerReserve;
        readonly int _generalTop;
        int _nextId = 1;

        /// <summary>A pool with no player reserve: every id below 255 is general, exactly the pool
        /// that shipped before ADR 0056. The guards that exhaust a pool of their own build this.</summary>
        internal IsoFacetIdPool() : this(0) { }

        /// <summary>
        /// A pool that holds the top <paramref name="playerFigureReserve"/> ids below 255 back for the
        /// players' figures. Clamped so at least one general id is left: the reserve can starve the
        /// fleet, never the arithmetic.
        /// </summary>
        internal IsoFacetIdPool(int playerFigureReserve)
        {
            _playerReserve = Mathf.Clamp(playerFigureReserve, 0, MaxId - 2);
            _generalTop = MaxId - 1 - _playerReserve;
            // Pushed top-down so the LOWEST reserved id pops first: with the default two, the player
            // is 253 and the friend 254, the same every session.
            for (int id = MaxId - 1; id > _generalTop; id--) _freePlayerIds.Push(id);
        }

        /// <summary>How many ids are held back for players' figures.</summary>
        internal int PlayerReserve => _playerReserve;

        /// <summary>The highest id the general pool (hulls, fore blocks, the cast) can hand out. Ids
        /// above it, bar 255, are the player reserve.</summary>
        internal int GeneralTop => _generalTop;

        /// <summary>How many reserved player ids are free right now.</summary>
        internal int FreePlayerIds => _freePlayerIds.Count;

        /// <summary>The general pool's high-water mark: the highest general id ever handed out
        /// fresh (0 for a fresh pool). Recycled ids do not raise it.</summary>
        internal int HighWater => Mathf.Min(_nextId - 1, _generalTop);

        /// <summary>General ids that can still be handed out as SINGLES: never-issued ones plus freed
        /// singles. Freed blocks are not counted; they are only ever handed out as blocks.</summary>
        internal int FreeSingles => Mathf.Max(0, _generalTop - (_nextId - 1)) + _freeIds.Count;

        /// <summary>Freed fore blocks waiting to be reused whole.</summary>
        internal int FreeBlocks => _freeForeBlocks.Count;

        /// <summary>True when <paramref name="id"/> is one of the reserved player ids.</summary>
        internal bool IsPlayerReserveId(int id) => id > _generalTop && id < MaxId;

        /// <summary>A hull's own id. At exhaustion it SHARES 255, as it always has.</summary>
        internal int TakeId()
        {
            if (_freeIds.Count > 0) return _freeIds.Pop();
            if (_nextId <= _generalTop) return _nextId++;
            if (_nextId == _generalTop + 1)
            {
                // The first hull past the general ids holds 255 alone, as the 255th hull always did;
                // it is the next one that starts sharing it. The reserve is jumped, never touched.
                _nextId = MaxId + 1;
                return MaxId;
            }
            // 255 ids — shared between hull ids and their fore blocks — would be a fleet nobody
            // budgeted for; collapsing onto id 255 degrades overlap separation for the surplus,
            // nothing worse.
            Debug.LogWarning("[IsoFacetHullRegistry] Facet hull ids exhausted (255 in use); " +
                             "further hulls share id 255 and may composite over one another.");
            return MaxId;
        }

        /// <summary>
        /// A CAST figure's id ashore, or 0. <b>Never 255 and never shared:</b> 255 is the id hulls
        /// collapse onto at exhaustion, so a figure holding it would be re-composed by every surplus
        /// hull's overlay. Refusing costs one figure her mesh (she keeps her sprite); sharing would
        /// cost a wrong picture. <b>Never a reserved player id either</b>: the cast queues with the
        /// fleet.
        /// </summary>
        internal int TakeFigureId()
        {
            if (_freeIds.Count > 0) return _freeIds.Pop();
            if (_nextId > _generalTop)
            {
                Debug.LogWarning(
                    $"[IsoFacetHullRegistry] Facet ids exhausted ({HighWater} general ids in use, " +
                    $"{_playerReserve} held for players); this figure gets NO facet id and keeps her " +
                    "sprite. A figure never shares id 255.");
                return 0;
            }
            return _nextId++;
        }

        /// <summary>
        /// A PLAYER's figure id ashore (ADR 0056): a reserved id while one is free, so no number of
        /// hulls can refuse her; past the reserve (more players ashore than it was sized for) a general
        /// single exactly as a cast figure would take one, and 0 when that is gone too. Never 255.
        /// </summary>
        internal int TakePlayerFigureId()
        {
            if (_freePlayerIds.Count > 0) return _freePlayerIds.Pop();
            return TakeFigureId();
        }

        /// <summary>
        /// <paramref name="count"/> contiguous ids, or 0 if the pool cannot spare them.
        ///
        /// <para>Freed blocks are reused whole, never split: every block this hands out is the same
        /// size, so a returned one always fits the next request exactly and the pool cannot
        /// fragment. A block never reaches into the player reserve, nor onto 255: a block holding the
        /// overflow id would accept every surplus hull's pixels as its own fore band.</para>
        /// </summary>
        internal int TakeIdBlock(int count)
        {
            if (count < 1) return 0;
            if (_freeForeBlocks.Count > 0) return _freeForeBlocks.Pop();
            if (_nextId + count - 1 > _generalTop)
            {
                Debug.LogWarning(
                    $"[IsoFacetHullRegistry] Facet hull ids exhausted ({HighWater} general ids in use, " +
                    $"{_playerReserve} held for players); this hull gets NO deck-occupant block ({count} " +
                    "contiguous ids needed). Anything standing on her deck will draw over her cabins " +
                    "instead of behind them until a block frees; she asks again at her next deck claim. " +
                    "A hull holds 1 id, and " + count + " more only while somebody stands on her deck.");
                return 0;
            }
            int baseId = _nextId;
            _nextId += count;
            return baseId;
        }

        /// <summary>Would <see cref="TakeIdBlock"/> succeed right now? Asks, takes nothing and logs
        /// nothing: what lets a hull refused once retry on every claim without a warning per frame.</summary>
        internal bool CanTakeBlock(int count)
            => count >= 1 && (_freeForeBlocks.Count > 0 || _nextId + count - 1 <= _generalTop);

        /// <summary>Return a single id. 0, the reserved player ids and 255 (the shared overflow id)
        /// are never pushed onto the general singles.</summary>
        internal void FreeId(int id)
        {
            if (id >= 1 && id <= _generalTop)
                _freeIds.Push(id);
        }

        /// <summary>Return a figure's id to whichever stack it came from: a reserved id goes back to
        /// the player reserve, anything else to the general singles.</summary>
        internal void FreeFigureId(int id)
        {
            if (IsPlayerReserveId(id)) _freePlayerIds.Push(id);
            else FreeId(id);
        }

        /// <summary>Return a fore block whole.</summary>
        internal void FreeBlock(int baseId, int count)
        {
            if (baseId >= 1 && count >= 1 && baseId + count - 1 <= _generalTop)
                _freeForeBlocks.Push(baseId);
        }
    }

    /// <summary>Shader property ids shared by the component, the feature and the shaders.</summary>
    public static class IsoFacetShaderIds
    {
        public static readonly int HullScreenTex = Shader.PropertyToID("_HHHullScreenTex");
        /// <summary>The hull pass's own depth (world z, metres, unsheared — the facet MRT's target 3), kept
        /// per camera past the resolve so the lamp pools can rebuild each hull pixel's 3D point and face
        /// (ADR 0016, "lamps light what they can see").</summary>
        public static readonly int HullDepthTex = Shader.PropertyToID("_HHHullDepthTex");
        /// <summary>1 while THIS camera's resolve has published <see cref="HullDepthTex"/> and
        /// <see cref="HullScreenTex"/> for this frame, 0 everywhere else (lowered at the top of every camera).</summary>
        public static readonly int HullDepthLive = Shader.PropertyToID("_HHHullDepthLive");
        /// <summary>1 while THIS camera's facet pass has published <see cref="HullCausticTex"/> for this frame: its
        /// alpha is under 0.5 on a figure's pixels and 0.5 or more on a hull's.</summary>
        public static readonly int HullMarksLive = Shader.PropertyToID("_HHHullMarksLive");
        /// <summary>The displaced water surface's resolved screen texture (ADR 0023 phase 2) —
        /// written by the feature's water pass, sampled by the in-scene WaterOverlay quad.</summary>
        public static readonly int WaterScreenTex = Shader.PropertyToID("_HHWaterScreenTex");
        /// <summary>The ground's underwater clip flag (W4-4a): 1 while THIS camera's water pass has drawn
        /// its coverage into <see cref="WaterScreenTex"/> and the clip is switched on
        /// (<c>GameServices.TerrainUnderwaterClip</c>), 0 everywhere else. The feature lowers it at the
        /// top of every camera and raises it only inside the water pass; the terrain shader discards
        /// where that coverage is opaque, which is exactly where the overlay replaces the ground.</summary>
        public static readonly int TerrainUnderwaterClip = Shader.PropertyToID("_HHTerrainUnderwaterClip");
        /// <summary>The per-pixel INTERIOR GUARD (ADR 0023, the per-face interior mask): 1 where the
        /// nearest hull surface at that pixel is an open interior, 0 everywhere else. Written by the
        /// facet shader's HHHullGuard pass into its own depth buffer, read by the displaced water's
        /// fragment, which discards against it — so the sea can never draw inside a boat, at any
        /// heading, with no footprint scan and no duplicated wave maths.</summary>
        public static readonly int GuardTex = Shader.PropertyToID("_HHHullGuardTex");
        public static readonly int FacetTex = Shader.PropertyToID("_HHFacetTex");
        public static readonly int DarkTex = Shader.PropertyToID("_HHDarkTex");
        public static readonly int HullCausticTex = Shader.PropertyToID("_HHHullCausticTex");
        public static readonly int KeyTex = Shader.PropertyToID("_HHKeyTex");
        public static readonly int DepthTex = Shader.PropertyToID("_HHDepthTex");
        /// <summary>The keyline gate (ADR 0031 — the keyline retirement): 1 = the resolve floods the
        /// legacy 1 px outline (its rule 2), 0 = the flood is retired and empty pixels STAY empty.
        /// Gates ONLY the flood — the depth-edge darkening (rule 1) never reads it. Written per frame
        /// by <see cref="IsoFacetKeylineGate.Apply"/> from <c>GameServices.HullKeylineFlood</c>; the
        /// shader property defaults to 0 so a bypassed write fails to the SHIPPED (outline-free)
        /// style, never back to outlines.</summary>
        public static readonly int KeylineFlood = Shader.PropertyToID("_HHKeylineFlood");

        public static readonly int RampTex = Shader.PropertyToID("_RampTex");
        public static readonly int DarkRampTex = Shader.PropertyToID("_DarkRampTex");
        public static readonly int RampMeta = Shader.PropertyToID("_RampMeta");

        /// <summary>The INTERIOR's own ramp table and its two palette textures — read only inside
        /// <c>HH_LEVEL_GATE</c>, and only by faces the bake flagged interior. A second table rather
        /// than a wider <c>_RampMeta</c>: measured, the fleet would need 33 slots in one table
        /// (tanker), and widening the hull's 16 re-opens a cap three bake suites guard.</summary>
        public static readonly int RampMetaInterior = Shader.PropertyToID("_RampMetaInterior");
        public static readonly int RampTexInterior = Shader.PropertyToID("_RampTexInterior");
        public static readonly int DarkRampTexInterior = Shader.PropertyToID("_DarkRampTexInterior");
        public static readonly int Bayer = Shader.PropertyToID("_Bayer");
        public static readonly int LightN = Shader.PropertyToID("_LN");
        public static readonly int Gain = Shader.PropertyToID("_Gain");
        public static readonly int Bias = Shader.PropertyToID("_Bias");
        public static readonly int KeyColor = Shader.PropertyToID("_KeyColor");
        public static readonly int HullOrigin = Shader.PropertyToID("_HullOrigin");
        public static readonly int PivotPx = Shader.PropertyToID("_PivotPx");
        public static readonly int PixelsPerMetre = Shader.PropertyToID("_PixelsPerMetre");
        public static readonly int HullId = Shader.PropertyToID("_HullId");

        /// <summary>THE CUTAWAY (owner ruling 2026-08-26): which of this hull's levels the occupant is
        /// inside, as a TexCoord1.x tag from her own <c>HullMeshDef.LevelTags</c>. 0 = draw her whole
        /// exterior, which is the shipped picture and every hull's resting state. Written PER DRAW
        /// through the property block and never as a global — sister ships share a def, so a global
        /// would cut every lobster boat in the creek open the moment one of them was boarded. Read
        /// only inside <c>HH_LEVEL_GATE</c>, which the renderer enables on its own instance material
        /// and only on a hull whose mesh actually carries tags.</summary>
        public static readonly int LevelShown = Shader.PropertyToID("_HHLevelShown");

        /// <summary>THE LID (coordinator ruling 2026-08-27): the level whose faces are the ceiling of
        /// the one the occupant is inside, and which comes off with it. 0 = none. Written per draw
        /// beside <see cref="LevelShown"/> and for the same reason.</summary>
        public static readonly int LiftLevels = Shader.PropertyToID("_HHLiftLevels");
        public static readonly int ShownRoles = Shader.PropertyToID("_HHShownRoles");
        public static readonly int RoleLiftMasks = Shader.PropertyToID("_HHRoleLiftMasks");

        /// <summary>The facet shader's cutaway keyword. <c>_local</c>, so it lives PER MATERIAL and
        /// <c>Shader.EnableKeyword</c> does not reach it — the renderer writes its own instance
        /// material (never <c>sharedMaterial</c> off an asset, which would dirty the asset).</summary>
        public const string LevelGateKeyword = "HH_LEVEL_GATE";

        /// <summary>ADR 0033 — the hull frame's y→z shear: x = <c>g = cos(elev)(1−sin(elev))/sin(elev)</c>,
        /// y = the world y it is referenced to (the water's <see cref="WaterIsoDepthFrame.ReferenceY"/>).
        /// Written every frame by <c>IsoFacetHullRenderer.ApplyPose</c> and copied onto every bolted-on
        /// fitting by <c>IsoFacetPropRenderer</c>, so hull and fittings shear as one body. All-zero —
        /// which is what a material nobody wrote to carries, and what every hull carries while no
        /// displaced sea is live — leaves the depth byte-identical to before ADR 0033.</summary>
        public static readonly int HullShear = Shader.PropertyToID("_HullShear");

        /// <summary>The flat sea's cut for a laden hull: xyz = the cut's normal in the drawn mesh's own
        /// frame (unit while live), w = the height along it below which the facet pass discards. Read
        /// only by the <see cref="FlatSeaCutKeyword"/> variant (see
        /// <c>IHullMeshRenderer.FlatSeaCutMeters</c>).</summary>
        public static readonly int HullFlatSeaCut = Shader.PropertyToID("_HullFlatSeaCut");

        /// <summary>The facet shader's flat-sea-cut keyword. <c>_local</c> and per instance material,
        /// like <see cref="LevelGateKeyword"/>: turned on only while a cut is above 0 (a laden hull on
        /// the flat sea, and her fittings with her), so every other hull runs the program without the
        /// discard or its varying and keeps early depth rejection.</summary>
        public const string FlatSeaCutKeyword = "HH_FLAT_SEA_CUT";

        /// <summary>Turn the flat-sea-cut variant on or off on one instance material, writing only on a
        /// change. Null-safe.</summary>
        public static void SetFlatSeaCut(Material material, bool on)
        {
            if (material == null || material.IsKeywordEnabled(FlatSeaCutKeyword) == on) return;
            if (on) material.EnableKeyword(FlatSeaCutKeyword);
            else material.DisableKeyword(FlatSeaCutKeyword);
        }

        /// <summary>The BASE of a hull's contiguous FORE BLOCK (already /255) — the deck-occupant
        /// split. Geometry nearer the camera than the occupants standing on her deck is written with
        /// <c>base + band - 1</c> instead of <see cref="HullId"/>, the band being how many of them
        /// that pixel is in front of, so their own shaders can discard behind it. The overlay
        /// composes the WHOLE block, so the boat's own picture is unchanged. 0 = no split.</summary>
        public static readonly int HullIdFore = Shader.PropertyToID("_HullIdFore");

        /// <summary>How many ids that fore block holds — what the overlay needs to accept all of a
        /// hull's bands as hers with one range test. 1 reproduces the single-plane split exactly.</summary>
        public static readonly int HullIdForeSpan = Shader.PropertyToID("_HullIdForeSpan");

        /// <summary>The occupant SLOTS: one float4 each, x = that occupant's view depth in the same
        /// world z the facet fragment carries, w = 1 only while the slot is claimed and standing.
        /// Always written full-length — a shorter array would leave the tail of a previous hull's
        /// values live on the GPU.</summary>
        public static readonly int DeckOccupant = Shader.PropertyToID("_DeckOccupant");

        /// <summary>How many slots are live. 0 — every hull with nobody aboard — is the early-out
        /// that leaves the facet alpha byte-identical to before the split existed, and it is why the
        /// slot loop costs nothing on the hulls that are nearly all of them.</summary>
        public static readonly int DeckOccupantCount = Shader.PropertyToID("_DeckOccupantCount");

        /// <summary>Per RENDERER on an occludable sprite: the LOWEST id that hides it — the fore id
        /// of its own occupancy rank on the hull it stands on — already /255. 0 = nothing occludes
        /// this sprite, which is every sprite in the game bar those on a deck.</summary>
        public static readonly int DeckOccluderId = Shader.PropertyToID("_HHDeckOccluderId");

        /// <summary>Per RENDERER on an occludable sprite: the TOP of that hull's fore block, /255.
        /// Bounds the discard range to the hull the sprite is actually standing on — without it a
        /// fisher could be cut out by another boat's id.</summary>
        public static readonly int DeckOccluderIdTop = Shader.PropertyToID("_HHDeckOccluderIdTop");
    }
}
