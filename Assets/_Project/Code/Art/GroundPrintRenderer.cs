using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Draws every footprint and tyre mark in the active region as ONE mesh: one draw call.</b>
    ///
    /// <para><b>Why one dynamic mesh, not an accumulation texture.</b> A per-region print texture fine
    /// enough for a 0.28 m boot at the game's pixel density would cost megabytes of texture memory per
    /// region (St Peters is ~760 x 520 m), would need a render-to-texture pass per print, and could not
    /// age each print on its own clock. A fixed ring of quads costs four vertices a print
    /// (<see cref="GroundPrintSettings.Capacity"/> 8192 = 32768 vertices, ~800 KB), one tiny generated
    /// texture, one draw call, and fades for free because strength is a function of the clock.
    /// Mobile-safe: no RT, no instancing requirement, no per-frame allocation.</para>
    ///
    /// <para><b>No scene wiring.</b> A <see cref="RuntimeInitializeOnLoadMethod"/> hook subscribes to
    /// <see cref="GroundPrintMade"/> at boot; the hidden host is created only when the first print is
    /// actually kept, so a scene where nobody walks on sand never gets one.</para>
    ///
    /// <para><b>Cosmetic, never saved.</b> Prints live only in memory; a region change clears them.
    /// (Synthesising the prints the villagers' routines would have left is the next slice.)</para>
    /// </summary>
    [DefaultExecutionOrder(100)]   // after the movers have published this frame
    public sealed class GroundPrintRenderer : MonoBehaviour
    {
        private static GroundPrintRenderer s_instance;
        private static bool s_hooked;
        private static readonly LiveGroundPrintGround s_ground = new LiveGroundPrintGround();

        private GroundPrintLayer _layer;
        private Mesh _mesh;
        private Material _material;
        private Texture2D _texture;
        private MeshRenderer _renderer;
        private Corner[] _corners;
        private Bounds _drawn;
        private bool _anyDrawn;
        private string _regionId;
        private int _redrawAt;   // the slow tick's pass over the whole layer, so far
        private float _nextSlowTick;
        private float _shapeHalfTexel;
        private bool _linearColourSpace;
        private int _atlasColumns = 1;

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct Corner
        {
            public Vector3 At; public Color32 Colour; public Vector2 Uv;
            public Corner(Vector2 at, Color32 colour, Vector2 uv) { At = at; Colour = colour; Uv = uv; }
        }
        private const MeshUpdateFlags NoChecks = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

        /// <summary>The live host, or null until the first print is kept.</summary>
        public static GroundPrintRenderer Instance => s_instance;

        /// <summary>The layer this host draws (for diagnostics and PlayMode probes).</summary>
        public GroundPrintLayer Layer => _layer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            EventBus.Unsubscribe<GroundPrintMade>(OnPrint);
            s_hooked = false;
            s_instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            if (s_hooked) return;
            EventBus.Subscribe<GroundPrintMade>(OnPrint);
            s_hooked = true;
        }

        private static void OnPrint(GroundPrintMade m)
        {
            GroundPrintSettings s = GroundPrintSettings.Current;
            if (!s.Enabled) return;
            if (s_instance == null)
            {
                // Only build the host for a print that would actually be kept.
                // (A region with no registered ground, such as one without a zone source, never gets one.)
                if (s_ground.SurfaceAt(m.Position) == GroundSurface.None) return;
                var go = new GameObject("[GroundPrints]");
                DontDestroyOnLoad(go);
                s_instance = go.AddComponent<GroundPrintRenderer>();
                if (!s_instance.Build(s)) { Destroy(go); s_instance = null; return; }
            }
            s_instance.Accept(m);
        }

        private bool Build(in GroundPrintSettings s)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogWarning("[GroundPrints] Sprites/Default shader not found; prints are off.");
                return false;
            }

            int capacity = Mathf.Max(1, s.Capacity);
            _layer = new GroundPrintLayer(capacity);
            _corners = new Corner[capacity * 4];
            _redrawAt = capacity;
            var indices = new int[capacity * 6];
            for (int q = 0; q < capacity; q++)
            {
                int v = q * 4, i = q * 6;
                indices[i] = v; indices[i + 1] = v + 1; indices[i + 2] = v + 2;
                indices[i + 3] = v; indices[i + 4] = v + 2; indices[i + 5] = v + 3;
            }

            _mesh = new Mesh { name = "GroundPrints", hideFlags = HideFlags.DontSave };
            _mesh.indexFormat = capacity * 4 > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(capacity * 4, new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            Upload(0, capacity);
            _mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);

            // One atlas column per ground style (its breakup baked in), read once here: an edit to a
            // style's breakup shows on the next host (region change or play), its colour at once.
            _texture = GroundPrintShapes.BuildTexture(s.ShapeTexturePixels, s.Surfaces);
            _atlasColumns = s.Surfaces != null && s.Surfaces.Length > 0 ? s.Surfaces.Length : 1;
            _shapeHalfTexel = 0.5f / _texture.width;
            _linearColourSpace = QualitySettings.activeColorSpace == ColorSpace.Linear;
            _material = new Material(shader) { name = "GroundPrints", hideFlags = HideFlags.DontSave, mainTexture = _texture };

            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            // Mesh renderers only compete with sprites by order inside a SortingGroup (TerrainSplatSurface).
            _renderer.sortingOrder = s.SortingOrder;
            gameObject.AddComponent<SortingGroup>().sortingOrder = s.SortingOrder;
            _regionId = GameServices.CurrentRegionId;
            return true;
        }

        private void Accept(in GroundPrintMade m)
        {
            CheckRegion();
            _layer.Accept(m, s_ground);
        }

        private void CheckRegion()
        {
            string region = GameServices.CurrentRegionId;
            if (string.Equals(region, _regionId, System.StringComparison.Ordinal)) return;
            _regionId = region;
            _layer.Clear();
            System.Array.Clear(_corners, 0, _corners.Length);
            Upload(0, _layer.Ring.Capacity);
            _redrawAt = _layer.Ring.Capacity;
            _anyDrawn = false;
        }

        private void LateUpdate()
        {
            IGameClock clock = GameServices.Clock;
            if (_layer == null || clock == null) return;
            GroundPrintSettings s = GroundPrintSettings.Current;
            _renderer.enabled = s.Enabled;
            if (!s.Enabled) return;

            double now = clock.TotalSeconds;
            double lifetime = s.LifetimeSeconds(GameServices.SecondsPerDay);
            if (Time.unscaledTime >= _nextSlowTick)
            {
                _nextSlowTick = Time.unscaledTime + s.SlowTickRealSeconds;
                CheckRegion();
                _layer.Sweep(now, lifetime, s_ground, s.TideChecksPerTick);
                if (_redrawAt >= _layer.Ring.Capacity) _redrawAt = 0;   // the fade steps are re-read from the clock
            }

            // What was laid, grown or washed away since the last frame, at once; the fade of all the rest a slice at a time.
            float pixel = GameServices.WorldUnitsPerRenderedPixel;
            if (_layer.ChangedOverflow) _redrawAt = 0;
            for (int i = 0, n = Mathf.Min(_layer.ChangedCount, _layer.ChangedKept); i < n; i++)
            {
                int slot = _layer.ChangedSlot(i);
                Redraw(slot, now, lifetime, pixel, s);
                Upload(slot, 1);
            }
            bool changed = _layer.ChangedCount > 0;
            _layer.TakeChanges();
            if (_redrawAt < _layer.Ring.Written)
            {
                int first = _redrawAt, last = Mathf.Min(_layer.Ring.Written, first + Mathf.Max(1, s.RedrawnPerFrame));
                for (int slot = first; slot < last; slot++) Redraw(slot, now, lifetime, pixel, s);
                Upload(first, last - first);
                _redrawAt = last;
            }
            else _redrawAt = _layer.Ring.Capacity;
            if (changed) _mesh.bounds = _drawn;
        }

        private void Redraw(int slot, double now, double lifetime, float pixel, in GroundPrintSettings s)
        {
            GroundPrintRing ring = _layer.Ring;
            int v = slot * 4;
            ref GroundPrint p = ref ring[slot];
            float strength = 0f;
            GroundPrintSurfaceStyle style = default;
            int column = 0;
            if (slot < ring.Written && p.Alive && s.TryGetStyle(p.Surface, out style, out column))
                strength = GroundPrintMath.StyledStrength(p.MadeAt, now, lifetime, s.FadeExponent, s.FadeSteps, style.StartStrengthFor(p.Kind));
            if (strength <= 0f)
            {
                for (int k = 0; k < 4; k++) _corners[v + k] = default;
                return;
            }
            WriteQuad(v, p, strength, style.TintFor(p.Kind), Mathf.Min(column, _atlasColumns - 1), pixel, s);
        }

        private void WriteQuad(int v, in GroundPrint p, float strength, Color tint, int column, float pixel, in GroundPrintSettings s)
        {
            bool wheel = p.Kind == GroundPrintKind.Tire;
            Vector2 from, to, acrossFrom, acrossTo;
            if (wheel)
            {
                // Drawn from place to place, not on the pixel grid: the pieces of one trail meet, and the last one meets the tyre.
                Vector2 r = new Vector2(p.Heading.y, -p.Heading.x);
                from = p.From + Vector2.up * p.RiseFrom; to = p.To + Vector2.up * p.RiseTo;
                acrossFrom = r * (p.WidthFrom * 0.5f); acrossTo = r * (p.WidthMetres * 0.5f);
            }
            else
            {
                Vector2 f = GroundPrintMath.SnapHeading(p.Heading, s.HeadingSteps);
                Vector2 c = GroundPrintMath.SnapToPixel(p.Position, pixel);
                Vector2 along = f * (p.LengthMetres * 0.5f);
                from = c - along; to = c + along;
                acrossFrom = acrossTo = new Vector2(f.y, -f.x) * (p.WidthMetres * 0.5f);
            }

            // The tint is sRGB data; a raw mesh's vertex colour is not converted for a linear project.
            var colour = (Color32)GroundPrintMath.InkColour(tint, strength, _linearColourSpace);

            // This ground's atlas column: boot in its left half, tread in its right half; in the second set of columns the
            // narrow knobbly tyre and the scraping one.
            float colW = 0.5f / _atlasColumns, colU = column * colW, v0 = 0f, v1 = 1f;
            bool right = p.Kind == GroundPrintKind.TirePair;
            if (wheel)
            {
                bool knobby = !p.Torn && p.WidthMetres <= s.KnobbyTireMetres;
                right = !knobby;
                if (knobby || p.Torn) colU += 0.5f;
            }
            float u0 = colU + (right ? colW * 0.5f : 0f) + _shapeHalfTexel, u1 = colU + (right ? colW : colW * 0.5f) - _shapeHalfTexel;
            if (GroundPrintSurfaceStyle.IsTire(p.Kind) && s.TreadRepeatMetres > 0f)
            {
                v0 = wheel ? Mathf.Repeat(p.Along, s.TreadRepeatMetres) / s.TreadRepeatMetres : 0f;
                v1 = v0 + p.LengthMetres / s.TreadRepeatMetres;
            }
            if (p.Kind == GroundPrintKind.FootLeft) { float t = u0; u0 = u1; u1 = t; }   // mirror the left boot
            _corners[v] = new Corner(from - acrossFrom, colour, new Vector2(u0, v0));
            _corners[v + 1] = new Corner(to - acrossTo, colour, new Vector2(u0, v1));
            _corners[v + 2] = new Corner(to + acrossTo, colour, new Vector2(u1, v1));
            _corners[v + 3] = new Corner(from + acrossFrom, colour, new Vector2(u1, v0));
            Vector2 middle = (from + to) * 0.5f;
            float reach = p.LengthMetres + p.WidthMetres + p.WidthFrom;
            var box = new Bounds(middle, new Vector3(reach, reach, 0f));
            if (_anyDrawn) _drawn.Encapsulate(box); else { _drawn = box; _anyDrawn = true; }
        }

        private void Upload(int firstSlot, int slots) =>
            _mesh.SetVertexBufferData(_corners, firstSlot * 4, firstSlot * 4, slots * 4, 0, NoChecks);

        private void OnDestroy()
        {
            if (s_instance == this) s_instance = null;
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
            if (_texture != null) Destroy(_texture);
        }
    }
}
