using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>Draws the oar splash</b> (owner ruling 2026-11-13: the dory's oars "MUST splash and
    /// foam"): droplets on the frame a rowing blade enters the water, and a short patch of foam
    /// left where the blade works, fading behind the boat. Since 2026-11-17 also the rest of the
    /// stroke: the flick and the turning puddle where the blade comes out, rings spreading from the
    /// catch and the release (drawn squashed by <c>sin(elevation)</c>, because they lie on the water),
    /// and drips falling from the blade tip on the recovery, each with a ring where it lands.
    ///
    /// <para><b>The timing is the oar's own.</b> Each frame this reads the pose
    /// <see cref="DoryOarMeshLayer"/> actually drew — the same sweep and dip the mesh was rotated
    /// to — and asks <see cref="DoryOarSplashMath"/> whether that blade is in the water. There is
    /// no second stroke clock, so the splash cannot land on a different frame from the blade.</para>
    ///
    /// <para><b>Where.</b> The blade's point on the waterline is projected through the same rig
    /// camera the hull's own anchors use (<see cref="MountedRockPoseMath.Project"/>), from the
    /// drawn hull's position, so the splash sits under the drawn blade on every heading.</para>
    ///
    /// <para><b>When not.</b> A shipped or trailing oar, a dory running on her outboard (the layer
    /// stows the oars), an empty helm and a boat aground all report "not rowing", and a blade that
    /// is not rowing never splashes.</para>
    ///
    /// <para><b>One foam (the owner, 2026-11-19).</b> With <see cref="FoamSheetSettings.Oar"/> on (the
    /// shipped config) the oars' FOAM is not drawn here at all: each blade's catch, pull and release is
    /// handed to <see cref="FoamSplashes"/> and the sea's foam buffer draws it with the wake's own lace,
    /// bands and ageing. Only the droplets and drips (water in the air) are sprites: hard flecks of one to
    /// three whole art pixels on the world's art grid (no mixels). The older puffs and rings survive only
    /// for an A/B with that dial at 0.</para>
    ///
    /// <para><b>Reuse and cost (rule 7).</b> The motes are the wake's <see cref="WakeParticleSystem"/>
    /// pools in the wake's sorting band. Fixed pools of sprite renderers built once at wiring; a
    /// frame with nothing alive and nobody rowing costs two bool reads. Installed and removed by
    /// <see cref="BoatHullSkinner"/> with the oar fittings themselves.</para>
    ///
    /// <para>Visual only: reads the drawn pose and the Core environment sample, writes nothing to
    /// the sim, saves nothing (rule 5).</para>
    /// </summary>
    [DisallowMultipleComponent]
    public class DoryOarSplashEmitter : MonoBehaviour
    {
        [Tooltip("The dials. Written by the skinner from the hull's BoatVisualDef (OarSplash) at " +
                 "every wiring — tune them on that asset, not here.")]
        [SerializeField] private OarSplashConfig _config = OarSplashConfig.Default;

        private DoryOarMeshLayer _oars;
        private MeshHullDriver _driver;
        private BoatController _boat;
        private Vector3 _portLock, _starLock;

        private DoryOarSplashSystem _system;
        private Transform _moteRoot;
        private SpriteRenderer[] _foamRenderers, _dropletRenderers;
        private bool _spritesBound;

        /// <summary>The logic this component draws — for tests and tooling.</summary>
        public DoryOarSplashSystem Logic => _system;

        /// <summary>True once the skinner has handed over the oars, the hull driver and the locks.</summary>
        public bool IsWired => _oars != null && _driver != null && _system != null;

        /// <summary>
        /// Wire the emitter — the skinner's path, called on every (re-)skin. The oarlocks are the
        /// fittings' own pivots in hull-rig metres (<c>HullPropMeshDef.PivotLocalMeters</c>).
        /// </summary>
        public void Configure(DoryOarMeshLayer oars, MeshHullDriver driver, BoatController boat,
                              Vector3 portLockLocalMeters, Vector3 starLockLocalMeters,
                              in OarSplashConfig config)
        {
            _oars = oars;
            _driver = driver;
            _boat = boat;
            _portLock = portLockLocalMeters;
            _starLock = starLockLocalMeters;
            _config = config;

            int foam = Mathf.Max(1, config.FoamPoolSize);
            int drops = Mathf.Max(1, config.DropletPoolSize);
            int rings = Mathf.Max(1, config.RipplePoolSize);
            int drips = Mathf.Max(1, config.DripPoolSize);
            if (_system == null || _system.Foam.Capacity != foam || _system.Droplets.Capacity != drops ||
                _system.Ripples.Capacity != rings || _system.Drips.Capacity != drips)
            {
                DestroyMotes();
                _system = new DoryOarSplashSystem(foam, drops, rings, drips);
            }
            else if (_ringRenderers != null && !RingPictureMatches(in config))
            {
                // A retuned band changes the ring picture: rebuild it on the next draw.
                DestroyMotes();
            }
            _system.ResetTracking();
        }

        private void OnDisable() => HideAll();

        private void OnDestroy() => DestroyMotes();

        private void LateUpdate()
        {
            if (!IsWired) return;

            bool live = _config.Enabled && _oars.isActiveAndEnabled && _oars.IsWired;
            bool afloat = _boat == null || !_boat.IsAground;
            bool portStroking = live && afloat && _oars.PortStroking;
            bool starStroking = live && afloat && _oars.StarboardStroking;

            // Nothing rowing and nothing left fading: the whole component is two bool reads.
            if (!portStroking && !starStroking && !_anyAlive)
            {
                // Keep the blade tracking honest across the idle stretch without doing the projection.
                if (live) _system.ResetTracking();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float elevation = _driver.ElevationDegrees * Mathf.Deg2Rad;
            float turntable = _driver.CurrentDirUnits * (Mathf.PI / 4f);
            Transform drawn = _driver.Visual != null ? _driver.Visual : transform;
            Vector2 origin = drawn.position;
            float waterline = _driver.DesignWaterlineMeters;

            Vector2 aft = Direction(new Vector3(0f, -1f, 0f), turntable, elevation);
            _groundSquash = Mathf.Sin(elevation);
            float heightToScreen = Mathf.Cos(elevation);
            var port = Frame(DoryOarMeshLayer.PortSide, _portLock, _oars.PortPose, portStroking,
                             _oars.PortOarState, origin, turntable, elevation, waterline, aft, heightToScreen);
            var star = Frame(DoryOarMeshLayer.StarboardSide, _starLock, _oars.StarboardPose, starStroking,
                             _oars.StarboardOarState, origin, turntable, elevation, waterline, aft, heightToScreen);

            Vector2 current = Vector2.zero;
            var env = GameServices.Environment;
            if (env != null) current = env.Sample().CurrentVector;
            float speed = _boat != null ? _boat.Velocity.magnitude : 0f;

            FoamSheetSettings sheet = GameServices.FoamSheet;
            _system.Step(in port, in star, speed, current, dt, in _config, in sheet);
            HandToSheet();
            Render();
        }

        /// <summary>
        /// The one foam (the owner, 2026-11-19): each blade's deposit this frame goes to the Core seam, and
        /// the foam buffer draws it with the wake's own lace, bands and ageing.
        /// </summary>
        private void HandToSheet()
        {
            for (int oar = DoryOarSplashSystem.Port; oar <= DoryOarSplashSystem.Starboard; oar++)
            {
                if (!_system.TryGetSheetDeposit(oar, out DoryOarSplashSystem.SheetDeposit d)) continue;
                FoamSplashes.Add(d.From, d.To, d.Radius, d.Amount, d.Vigour);
            }
            int owner = HullWaves.OwnerOf(_boat != null ? (Object)_boat.gameObject : gameObject);
            FoamSheetSettings sheet = GameServices.FoamSheet;
            SendWaveRings(_system, in sheet, owner);
            PublishBladeWater(_system, owner);
        }

        /// <summary>
        /// Each blade that went in or came out this frame is published as the Core
        /// <see cref="OarBladeWater"/> (the stroke's sound keys off it, so it lands on the splash's own
        /// frame). <paramref name="hullId"/> is the same for both oars of one boat. Returns how many were
        /// sent. Allocation-free (struct messages). Public for tests.
        /// </summary>
        public static int PublishBladeWater(DoryOarSplashSystem system, int hullId)
        {
            if (system == null) return 0;
            int n = system.BladeWaterCount;
            for (int i = 0; i < n; i++)
            {
                DoryOarSplashSystem.BladeWater b = system.GetBladeWater(i);
                EventBus.Publish(new OarBladeWater(b.Catch ? OarStrokePart.Catch : OarStrokePart.Release,
                                                   b.At, b.Strength01, hullId, b.Oar, b.Index));
            }
            return n;
        }

        /// <summary>
        /// Each water ring the step asked for goes to the hull-wave field as a real ripple (the sea draws
        /// it), laid under the dory's own owner id so she does not ride her own rings. Returns how many
        /// the field took. Public for tests.
        /// </summary>
        public static int SendWaveRings(DoryOarSplashSystem system, in FoamSheetSettings sheet, int owner)
        {
            if (system == null) return 0;
            float wavelength = sheet.OarRingWavelengthMetres;
            if (!(wavelength > 0f)) return 0;
            int sent = 0;
            for (int i = 0; i < system.WaveRingCount; i++)
            {
                DoryOarSplashSystem.WaveRing r = system.GetWaveRing(i);
                if (HullWaves.AddRipple(r.At, r.HeightMetres, wavelength, owner)) sent++;
            }
            return sent;
        }

        /// <summary>True when the oars draw foam pictures of their own (puffs and rings): only with the
        /// sheet's oar dial off, for an A/B. Joined to the sheet they draw droplets and drips alone.</summary>
        public static bool DrawsFoamPictures(in FoamSheetSettings sheet) => !sheet.OarJoinsSheet;

        private DoryOarSplashSystem.OarFrame Frame(int side, Vector3 lockLocal, in DoryOarMeshPose.Pose pose,
                                                   bool stroking, float oarState, Vector2 origin,
                                                   float turntable, float elevation, float waterline, Vector2 aft,
                                                   float heightToScreen)
        {
            // Where the shaft meets the water when the blade there is already under, else the splash reach.
            float splashReach = DoryOarSplashMath.SplashReachOnShaft(lockLocal.z - waterline, pose.DipDegrees,
                                                                     _config.SplashReachMeters);
            Vector3 blade = DoryOarSplashMath.BladeOnWaterLocal(lockLocal, side, in pose, splashReach, waterline);
            Vector3 tip = DoryOarSplashMath.BladeOnWaterLocal(lockLocal, side, in pose,
                                                              _config.BladeReachMeters, waterline);
            bool hasEntry = _config.CatchEntryReachMeters > 0f;
            Vector3 entry = DoryOarSplashMath.BladeOnWaterLocal(lockLocal, side, in pose,
                                                                Mathf.Min(_config.CatchEntryReachMeters, splashReach),
                                                                waterline);
            return new DoryOarSplashSystem.OarFrame
            {
                Stroking = stroking,
                BladeHeightMeters = DoryOarSplashMath.BladeHeightMeters(lockLocal.z - waterline,
                                                                        _config.BladeReachMeters, pose.DipDegrees),
                BladeWorld = origin + MountedRockPoseMath.Project(blade, turntable, 0f, 0f, elevation),
                Outboard = Direction(new Vector3(side, 0f, 0f), turntable, elevation),
                Aft = aft,
                Effort01 = Mathf.Clamp01(Mathf.Abs(oarState)),
                StrokeDirection = oarState < 0f ? -1f : 1f,
                TipOnWaterWorld = origin + MountedRockPoseMath.Project(tip, turntable, 0f, 0f, elevation),
                EntryWorld = origin + MountedRockPoseMath.Project(entry, turntable, 0f, 0f, elevation),
                HasEntry = hasEntry,
                GroundSquash = _groundSquash,
                HeightToScreen = heightToScreen,
            };
        }

        /// <summary>A hull-rig direction as a unit direction on screen (the projection is linear).</summary>
        private static Vector2 Direction(Vector3 rigDirection, float turntable, float elevation)
        {
            Vector2 d = MountedRockPoseMath.Project(rigDirection, turntable, 0f, 0f, elevation);
            return d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.zero;
        }

        // ==== drawing ======================================================================================

        private bool _anyAlive;
        private float _groundSquash = 1f;

        /// <summary>The ring picture's resolution (px across). An implementation size, not a look dial:
        /// the ring is scaled to its radius in metres, and the band's shape is <see cref="OarSplashConfig"/>'s.</summary>
        public const int RingTextureSize = 64;

        private void Render()
        {
            EnsureMotes(!_system.JoinsSheet);
            WakeConfig foamCfg = _config.FoamWakeConfig();
            WakeConfig dropCfg = _config.DropletWakeConfig();
            bool foamAlive = _foamRenderers != null &&
                             RenderPool(_system.Foam, _foamRenderers, in foamCfg, _config.FoamColor);
            bool dropsAlive = RenderDroplets(_system.Droplets, _dropletRenderers, in dropCfg, _config.DropletColor, _dotSprites);
            bool ringsAlive = _ringRenderers != null &&
                              RenderMarks(_system.Ripples, _ringRenderers, _config.RippleColor,
                                          _config.RippleSpreadEase, _config.RippleFadePower, _groundSquash);
            bool dripsAlive = RenderDrips(_system.Drips, _dripRenderers, _config.DropletColor, _dotSprites);
            _anyAlive = foamAlive || dropsAlive || ringsAlive || dripsAlive;
        }

        /// <summary>
        /// Draw the droplets as hard art pixels (no mixels, the owner 2026-11-26): each is a cluster of
        /// <see cref="DropletPixels"/> whole art pixels, its edges on the world's 1/32 m lattice
        /// (<see cref="ArtGridCorner"/>). Where, when and how long a droplet flies is the system's, untouched;
        /// only the picture is quantised, so the splash keeps its timing.
        /// </summary>
        private static bool RenderDroplets(WakeParticleSystem system, SpriteRenderer[] renderers,
                                           in WakeConfig cfg, Color tint, Sprite[] dots)
        {
            var pool = system.Pool;
            bool any = false;
            for (int i = 0; i < pool.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                ref readonly var p = ref pool[i];
                if (!p.Alive)
                {
                    if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                    continue;
                }

                any = true;
                float life = WakeParticleSystem.Life01(p.Age, p.Lifetime);
                float size = WakeParticleSystem.LifeSpread(p.BaseSize, life, in cfg);
                tint.a = WakeParticleSystem.LifeFade(life, in cfg) * p.BirthStrength;
                PlacePixelDot(sr, dots, p.Pos, size, tint);
            }
            return any;
        }

        /// <summary>The drips off the blade, drawn as the droplets are: whole art pixels on the lattice.</summary>
        private static bool RenderDrips(OarWaterMarkPool pool, SpriteRenderer[] renderers, Color tint, Sprite[] dots)
        {
            var marks = pool.Pool;
            bool any = false;
            for (int i = 0; i < marks.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                ref readonly var m = ref marks[i];
                if (m.Alive) any = true;
                if (!OarWaterMarkPool.IsShown(in m))
                {
                    if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                    continue;
                }
                tint.a = OarWaterMarkPool.Opacity(in m, 1f);
                PlacePixelDot(sr, dots, m.Pos, 2f * OarWaterMarkPool.Radius(in m, 1f), tint);
            }
            return any;
        }

        /// <summary>Draw one droplet as whole art pixels: the dot of its size, its corner on the lattice.
        /// Shared with the motored bow's droplets (<see cref="BoatWakeEmitter"/>), so every thrown fleck of
        /// water in the game is one picture.</summary>
        internal static void PlacePixelDot(SpriteRenderer sr, Sprite[] dots, Vector2 pos, float sizeMeters, Color tint)
        {
            int px = DropletPixels(sizeMeters);
            Sprite dot = dots != null && dots.Length >= px ? dots[px - 1] : null;
            if (dot == null) { if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false); return; }
            if (sr.sprite != dot) sr.sprite = dot;
            Vector2 at = ArtGridCorner(pos, px);
            Transform t = sr.transform;
            t.position = new Vector3(at.x, at.y, 0f);
            float scale = px * (float)FigurePixelGrid.ArtTexelMetres * SpriteScale(sr);
            t.localScale = new Vector3(scale, scale, 1f);
            sr.color = tint;
            if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
        }

        /// <summary>The largest droplet, in art pixels: the 3-pixel blob. A droplet is a fleck of water
        /// catching the light, never a ball (the reviewer's 1 to 3 art pixels).</summary>
        public const int MaxDropletPixels = 3;

        /// <summary>
        /// How many whole art pixels across a droplet of <paramref name="sizeMeters"/> is drawn: its size on
        /// the art's own 32 px/m grid, rounded, never under one pixel and never over
        /// <see cref="MaxDropletPixels"/>.
        /// </summary>
        public static int DropletPixels(float sizeMeters)
        {
            if (!(sizeMeters > 0f)) return 1;
            int px = Mathf.RoundToInt(sizeMeters * FigurePixelGrid.ArtPixelsPerMetre);
            return Mathf.Clamp(px, 1, MaxDropletPixels);
        }

        /// <summary>
        /// The lower-left CORNER a <paramref name="pixels"/>-wide dot is drawn from: a whole multiple of one
        /// art pixel (1/32 m) in the WORLD, the nearest one to where the dot's own centre would put it. The
        /// sea shades on this same lattice (its art-grid snap: cell <c>floor(xy*32)</c>, shaded at the
        /// centre), so a dot's edges are the foam's edges.
        /// <para>Why the corner and not the centre: the pixel-perfect camera snaps every SpriteRenderer's
        /// ORIGIN to the 1/32 m lattice. A centre pivot on an odd-width dot sits half a pixel off that
        /// lattice, and the snap then moved the whole dot half a pixel, off the sea's cells. The dot sprites
        /// pivot at their lower-left corner, so the snap has nothing to move.</para>
        /// </summary>
        public static Vector2 ArtGridCorner(Vector2 world, int pixels)
        {
            float ppm = FigurePixelGrid.ArtPixelsPerMetre;
            float half = 0.5f * Mathf.Max(1, pixels);
            return new Vector2(Mathf.Round(world.x * ppm - half) / ppm,
                               Mathf.Round(world.y * ppm - half) / ppm);
        }

        /// <summary>
        /// Draw a pool of water marks. A ring lies on the water, so it is squashed by
        /// <paramref name="ySquash"/> (<c>sin(elevation)</c>) into the ellipse the camera sees; a drip
        /// is a round mote (squash 1). A mark still waiting out its delay stays hidden.
        /// </summary>
        private static bool RenderMarks(OarWaterMarkPool pool, SpriteRenderer[] renderers, Color tint,
                                        float spreadEase, float fadePower, float ySquash)
        {
            var marks = pool.Pool;
            bool any = false;
            for (int i = 0; i < marks.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                ref readonly var m = ref marks[i];
                if (m.Alive) any = true;
                if (!OarWaterMarkPool.IsShown(in m) || sr.sprite == null)
                {
                    if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                    continue;
                }

                float diameter = 2f * OarWaterMarkPool.Radius(in m, spreadEase) * SpriteScale(sr);
                tint.a = OarWaterMarkPool.Opacity(in m, fadePower);
                Transform t = sr.transform;
                t.position = new Vector3(m.Pos.x, m.Pos.y, 0f);
                t.localScale = new Vector3(diameter, diameter * ySquash, 1f);
                sr.color = tint;
                if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
            }
            return any;
        }

        private static bool RenderPool(WakeParticleSystem system, SpriteRenderer[] renderers,
                                       in WakeConfig cfg, Color tint)
        {
            var pool = system.Pool;
            bool any = false;
            for (int i = 0; i < pool.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                ref readonly var p = ref pool[i];
                if (!p.Alive)
                {
                    if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                    continue;
                }

                any = true;
                float life = WakeParticleSystem.Life01(p.Age, p.Lifetime);
                float size = WakeParticleSystem.LifeSpread(p.BaseSize, life, in cfg);
                tint.a = WakeParticleSystem.LifeFade(life, in cfg) * p.BirthStrength;

                Transform t = sr.transform;
                t.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
                float scale = size * SpriteScale(sr);
                t.localScale = new Vector3(scale, scale, 1f);
                sr.color = tint;
                if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
            }
            return any;
        }

        /// <summary>Scale that makes this renderer's sprite one metre across, so a mote's size is in metres.</summary>
        private static float SpriteScale(SpriteRenderer sr)
        {
            Sprite s = sr.sprite;
            if (s == null) return 1f;
            float width = s.bounds.size.x;
            return width > 1e-4f ? 1f / width : 1f;
        }

        /// <summary>
        /// Build the two renderer pools once, and bind the wake's foam rafts as soon as the wake
        /// host has them. The motes live under their own unparented root: foam is laid on the
        /// WATER and must stay where it was laid while the boat rows on.
        /// </summary>
        private void EnsureMotes(bool foamPictures)
        {
            if (_moteRoot == null)
            {
                var root = new GameObject("[OarSplash]") { hideFlags = HideFlags.HideAndDontSave };
                if (Application.isPlaying) DontDestroyOnLoad(root);
                _moteRoot = root.transform;
                _dropletRenderers = BuildRenderers(_system.Droplets.Capacity, "oarDroplet");
                _dripRenderers = BuildRenderers(_system.Drips.Capacity, "oarDrip");
                _spritesBound = false;

                // Droplets and drips are water in the air: hard flecks of whole art pixels of their own,
                // never the wake's foam rafts (one foam, the owner 2026-11-19: no drawn foam blob beside
                // the sheet). One sprite per width; each frame picks the width the droplet's size rounds to.
                _dotSprites = BuildDotSprites();
                _dotSprite = _dotSprites[_dotSprites.Length - 1];
                for (int i = 0; i < _dropletRenderers.Length; i++) _dropletRenderers[i].sprite = _dotSprite;
                for (int i = 0; i < _dripRenderers.Length; i++) _dripRenderers[i].sprite = _dotSprite;
            }

            if (!foamPictures)
            {
                // Joined to the sheet: the older foam pictures are not drawn (and not built).
                Hide(_foamRenderers);
                Hide(_ringRenderers);
                return;
            }

            if (_ringRenderers == null)
            {
                // The A/B path only (the sheet's oar dial off): the older puffs and rings.
                _foamRenderers = BuildRenderers(_system.Foam.Capacity, "oarFoam");
                _ringRenderers = BuildRenderers(_system.Ripples.Capacity, "oarRipple");
                _ringSprite = BuildRingSprite(_config.RippleBandCentre, _config.RippleBandHalfWidth);
                _ringBandCentre = _config.RippleBandCentre;
                _ringBandHalfWidth = _config.RippleBandHalfWidth;
                for (int i = 0; i < _ringRenderers.Length; i++) _ringRenderers[i].sprite = _ringSprite;
                _spritesBound = false;
            }

            if (_spritesBound) return;
            Sprite[][] rafts = BoatWakeEmitter.SharedFoamRafts;
            if (rafts == null || rafts.Length == 0) return;   // no wake host yet: try again next frame
            BindSprites(_foamRenderers, rafts);
            _spritesBound = true;
        }

        /// <summary>The largest droplet picture's resolution: one texel per art pixel, so the biggest fleck
        /// is <see cref="MaxDropletPixels"/> art pixels across.</summary>
        public const int DotTextureSize = MaxDropletPixels;

        private Sprite _dotSprite;
        private Sprite[] _dotSprites;

        /// <summary>
        /// The droplet's picture, as numbers: <paramref name="size"/> texels across, each either fully on or
        /// fully off (white, the fleck in the alpha). One texel is one pixel, two a 2x2 block, three a 3x3
        /// with two OPPOSITE corners clear: a lopsided blob of water, not a square and not the plus sign all
        /// four clear corners made (the 12-17 review). Never a soft edge: a soft edge drawn at screen
        /// resolution is exactly the mixel the art forbids.
        /// </summary>
        public static float[] DotCoverage(int size)
        {
            int n = Mathf.Max(1, size);
            var a = new float[n * n];
            for (int i = 0; i < a.Length; i++) a[i] = 1f;
            if (n >= 3)
            {
                a[0] = 0f;              // lower-left
                a[n * n - 1] = 0f;      // upper-right
            }
            return a;
        }

        /// <summary>The droplet pictures, 1 to <see cref="MaxDropletPixels"/> art pixels; the caller frees
        /// them with <see cref="FreeDotSprites"/>.</summary>
        internal static Sprite[] BuildDotSprites()
        {
            var sprites = new Sprite[MaxDropletPixels];
            for (int k = 1; k <= MaxDropletPixels; k++) sprites[k - 1] = BuildDotSprite(k);
            return sprites;
        }

        private static Sprite BuildDotSprite(int n)
        {
            float[] a = DotCoverage(n);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, true)
            {
                name = "OarSplash.Droplet" + n,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32(255, 255, 255, a[i] > 0.5f ? (byte)255 : (byte)0);
            tex.SetPixels32(px);
            tex.Apply(false, false);
            // n texels per unit: the sprite is one metre across whatever its width, and is scaled to
            // n art pixels when drawn (PlacePixelDot). Pivot at the lower-left corner (ArtGridCorner).
            var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.zero, n);
            sprite.name = "OarSplash.Droplet" + n;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>Free what <see cref="BuildDotSprites"/> made: each sprite and its texture.</summary>
        internal static void FreeDotSprites(Sprite[] dots)
        {
            if (dots == null) return;
            foreach (Sprite dot in dots)
            {
                if (dot == null) continue;
                Texture2D tex = dot.texture;
                if (Application.isPlaying) { Destroy(dot); if (tex != null) Destroy(tex); }
                else { DestroyImmediate(dot); if (tex != null) DestroyImmediate(tex); }
            }
        }
        /// <summary>Every sprite the oars are drawing with right now, for tests: the droplet dot, and the
        /// older foam rafts and ring only on the A/B path.</summary>
        public void CollectSprites(System.Collections.Generic.List<Sprite> into)
        {
            Collect(_dropletRenderers, into);
            Collect(_dripRenderers, into);
            Collect(_foamRenderers, into);
            Collect(_ringRenderers, into);
        }

        private static void Collect(SpriteRenderer[] renderers, System.Collections.Generic.List<Sprite> into)
        {
            if (renderers == null || into == null) return;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null && renderers[i].sprite != null && !into.Contains(renderers[i].sprite))
                    into.Add(renderers[i].sprite);
        }

        private Sprite _ringSprite;
        private float _ringBandCentre, _ringBandHalfWidth;
        private SpriteRenderer[] _ringRenderers, _dripRenderers;

        private bool RingPictureMatches(in OarSplashConfig config)
            => Mathf.Approximately(_ringBandCentre, config.RippleBandCentre) &&
               Mathf.Approximately(_ringBandHalfWidth, config.RippleBandHalfWidth);

        private static Sprite BuildRingSprite(float bandCentre01, float bandHalfWidth01)
        {
            int n = RingTextureSize;
            float[] a = OarRippleTexture.RingCoverage(n, bandCentre01, bandHalfWidth01);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, true)
            {
                name = "OarRipple.Ring",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a[i]) * 255f));
            tex.SetPixels32(px);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private SpriteRenderer[] BuildRenderers(int count, string label)
        {
            var arr = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(label);
                go.transform.SetParent(_moteRoot, worldPositionStays: false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = _config.SortingOrder;
                go.SetActive(false);
                arr[i] = sr;
            }
            return arr;
        }

        private static void BindSprites(SpriteRenderer[] renderers, Sprite[][] rafts)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Sprite[] rungs = rafts[WakeFoamTexture.VariantForSlot(i) % rafts.Length];
                if (rungs == null || rungs.Length == 0) continue;
                renderers[i].sprite = rungs[0];
                WakeFoamTexture.MirrorForSlot(i, out bool flipX, out bool flipY);
                renderers[i].flipX = flipX;
                renderers[i].flipY = flipY;
            }
        }

        private void HideAll()
        {
            Hide(_foamRenderers);
            Hide(_dropletRenderers);
            Hide(_ringRenderers);
            Hide(_dripRenderers);
        }

        private static void Hide(SpriteRenderer[] renderers)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null && renderers[i].gameObject.activeSelf)
                    renderers[i].gameObject.SetActive(false);
        }

        private void DestroyMotes()
        {
            if (_moteRoot != null)
            {
                if (Application.isPlaying) Destroy(_moteRoot.gameObject);
                else DestroyImmediate(_moteRoot.gameObject);
            }
            if (_ringSprite != null)
            {
                Texture2D tex = _ringSprite.texture;
                if (Application.isPlaying) { Destroy(_ringSprite); if (tex != null) Destroy(tex); }
                else { DestroyImmediate(_ringSprite); if (tex != null) DestroyImmediate(tex); }
            }
            FreeDotSprites(_dotSprites);
            _dotSprites = null;
            _dotSprite = null;
            _ringSprite = null;
            _moteRoot = null;
            _foamRenderers = null;
            _dropletRenderers = null;
            _ringRenderers = null;
            _dripRenderers = null;
            _spritesBound = false;
            _anyAlive = false;
        }
    }
}
