using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The wind you notice ashore: washing on the line, flags on their staffs, and leaves blowing past. The pieces are
    /// the ones already standing in the scene, found by the sheet they are drawn from when a scene loads and given a
    /// cloth material; nothing is placed and no scene file is touched. They take the wind the grass takes
    /// (<c>_WindWorld</c>), each a little out of step. A picture only: nothing is saved, no game system reads it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillageWind : MonoBehaviour
    {
        private static readonly int FrameId = Shader.PropertyToID("_ClothFrame"), PinId = Shader.PropertyToID("_ClothPin"),
            PhaseId = Shader.PropertyToID("_ClothPhase");
        private const float FlagHz = 2f, TurnDegrees = 30f;

        private struct Leaf { public Vector2 At, From; public float Age, Life, Toss, Pace, Drop; public bool Alive; }
        private struct Flag { public SpriteRenderer On; public VillageWindDef.Piece Piece; public int Shown; public float Phase; }

        private static bool _installed;
        public static VillageWind Instance { get; private set; }

        private readonly List<Flag> _flags = new List<Flag>();
        private readonly List<SpriteRenderer> _taken = new List<SpriteRenderer>();
        private VillageWindDef _def;
        private MaterialPropertyBlock _block;
        private Leaf[] _leaves;
        private SpriteRenderer[] _drawn;
        private Sprite[] _shapes;
        private readonly List<SpriteRenderer> _trees = new List<SpriteRenderer>();
        private readonly List<Rect> _treesInView = new List<Rect>();
        private float _flagTimer, _treeTimer, _windRun, _carry;
        private int _born;

        /// <summary>How many pieces standing in the loaded scenes the wind has hold of, and how many leaves are up.</summary>
        public int Moving
        {
            get
            {
                _taken.RemoveAll(sr => sr == null);
                return _taken.Count;
            }
        }
        public int LeavesUp { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("VillageWind") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<VillageWind>();
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            _def = Resources.Load<VillageWindDef>(VillageWindDef.ResourcePath);
            _block = new MaterialPropertyBlock();
            if (_def == null) { enabled = false; return; }
            BuildLeaves();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        private void OnDisable() => SceneManager.sceneLoaded -= OnScene;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_shapes == null) return;
            foreach (Sprite s in _shapes) { if (s == null) continue; Texture2D t = s.texture; Destroy(s); Destroy(t); }
        }

        private void OnScene(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true)) Take(sr);
                foreach (TreeTrunkAnchor tree in root.GetComponentsInChildren<TreeTrunkAnchor>(true))
                    if (tree.HasWindMaps && !tree.WindMaps.Conifer) Shed(tree.GetComponent<SpriteRenderer>());
                foreach (TreeStateRenderer tree in root.GetComponentsInChildren<TreeStateRenderer>(true))
                    if (tree.Species != null && !tree.Species.Evergreen) Shed(tree.GetComponent<SpriteRenderer>());
            }
        }

        private void Shed(SpriteRenderer tree)
        {
            if (tree != null && !_trees.Contains(tree)) _trees.Add(tree);
        }

        /// <summary>The trees whose leaves can be seen from here, the ones just out of view to windward with them.</summary>
        private void TreesInView(Vector2 mid, float wide, float half)
        {
            _treesInView.Clear();
            for (int i = _trees.Count - 1; i >= 0; i--)
            {
                SpriteRenderer tree = _trees[i];
                if (tree == null) { _trees.RemoveAt(i); continue; }
                if (!tree.enabled || !tree.gameObject.activeInHierarchy) continue;
                Bounds b = tree.bounds;
                if (Mathf.Abs(b.center.x - mid.x) > wide + 4f || Mathf.Abs(b.center.y - mid.y) > half + 4f) continue;
                _treesInView.Add(new Rect(b.min, b.size));
            }
        }

        /// <summary>The gusts, 0 to 1: two slow waves that never quite fall together.</summary>
        public static float Gust01(float seconds, VillageWindDef def)
        {
            float turn = seconds * 2f * Mathf.PI / def.GustSeconds;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, 0.5f + 0.38f * Mathf.Sin(turn) + 0.2f * Mathf.Sin(turn * 0.43f + 1.3f)));
        }

        /// <summary>Give one drawn piece to the wind. False when it is none of the def's.</summary>
        public bool Take(SpriteRenderer sr)
        {
            if (_def == null || sr == null || sr.sprite == null) return false;
            if (MadeInPlay(sr)) return false;
            Texture2D sheet = sr.sprite.texture;
            foreach (VillageWindDef.Piece piece in _def.Pieces)
            {
                if (piece.Sheet == null || piece.Sheet != sheet) continue;
                if (_taken.Contains(sr)) return true;
                Vector2 at = sr.transform.position;
                float phase = AmbientParticleMath.Hash01(Mathf.RoundToInt(at.x * 8f), Mathf.RoundToInt(at.y * 8f)) * 20f;
                sr.sharedMaterial = _def.Cloth;
                Dress(sr, piece, phase);
                if (piece.Flag && piece.Headings.Length == 8) _flags.Add(new Flag { On = sr, Piece = piece, Shown = -1, Phase = phase });
                _taken.Add(sr);
                return true;
            }
            return false;
        }

        /// <summary>A sun shadow draws its caster's own sprite from a child made in play. It is no piece of the village,
        /// and which of the two hosts hears of a new scene first is not fixed.</summary>
        internal static bool MadeInPlay(SpriteRenderer sr) => (sr.gameObject.hideFlags & HideFlags.DontSaveInBuild) != 0;

        private void Dress(SpriteRenderer sr, VillageWindDef.Piece piece, float phase)
        {
            Rect r = sr.sprite.textureRect;
            Texture2D sheet = sr.sprite.texture;
            sr.GetPropertyBlock(_block);
            _block.SetVector(FrameId, new Vector4(r.x / sheet.width, r.y / sheet.height, r.width / sheet.width, r.height / sheet.height));
            // The pins are counted from the frame's own corner; a trimmed sprite starts further in.
            Vector2 trim = sr.sprite.textureRectOffset;
            _block.SetVector(PinId, piece.Flag
                ? new Vector4(piece.Pin - trim.x, piece.Span.x - trim.y, 0f, 1f)
                : new Vector4(piece.Pin - trim.y, piece.Span.x - trim.x, piece.Span.y - trim.x, 0f));
            _block.SetFloat(PhaseId, phase);
            sr.SetPropertyBlock(_block);
        }

        private void Update()
        {
            if (AmbientGlobals.GameHeld) return;
            float dt = WallFrame.DeltaSeconds;
            Vector2 wind = AmbientGlobals.Wind;
            _flagTimer -= dt;
            if (_flagTimer <= 0f)
            {
                _flagTimer = 1f / FlagHz;
                TurnFlags(wind);
            }
            BlowLeaves(wind, dt);
        }

        private void TurnFlags(Vector2 wind)
        {
            for (int i = _flags.Count - 1; i >= 0; i--)
            {
                Flag f = _flags[i];
                if (f.On == null) { _flags.RemoveAt(i); continue; }
                int k = HeadingFor(wind, f.Shown);
                if (k == f.Shown || k < 0) continue;
                f.On.sprite = f.Piece.Headings[k];
                Dress(f.On, f.Piece, f.Phase);
                f.Shown = k;
                _flags[i] = f;
            }
        }

        /// <summary>The drawn frame that flies down this wind: 6 east, 4 north, 2 west, 0 south. The two that stand edge on
        /// to the eye are passed over for the one beside them, and a wind that wanders does not flick it about.</summary>
        public static int HeadingFor(Vector2 wind, int held)
        {
            if (wind.sqrMagnitude < 0.01f) return held;
            float deg = Mathf.Atan2(wind.y, wind.x) * Mathf.Rad2Deg;
            if (held >= 0 && Mathf.Abs(Mathf.DeltaAngle(deg, (6 - held) * 45f)) < TurnDegrees) return held;
            int k = ((6 - Mathf.RoundToInt(deg / 45f)) % 8 + 8) % 8;
            if (k == 4) k = wind.x >= 0f ? 5 : 3;
            else if (k == 0) k = wind.x >= 0f ? 7 : 1;
            return k;
        }

        // ==== leaves ========================================================================================

        private void BuildLeaves()
        {
            _shapes = new[] { Shape("###....", ".#####.", "..####.", "....##."), Shape("...#...", "..###..", ".#####.", "..###.."), Shape("##...", "####.", ".####", "..##."), Shape(".#####.", "#######", ".......", ".......") };
            _leaves = new Leaf[_def.MostLeaves];
            _drawn = new SpriteRenderer[_leaves.Length];
            for (int i = 0; i < _drawn.Length; i++)
            {
                var go = new GameObject("leaf");
                go.transform.SetParent(transform, false);
                _drawn[i] = go.AddComponent<SpriteRenderer>();
                _drawn[i].sortingOrder = SortingBands.AboveDecor - 3;
                _drawn[i].color = _def.LeafColours[i % _def.LeafColours.Length];
                _drawn[i].enabled = false;
            }
        }

        private static Sprite Shape(params string[] rows)
        {
            int w = rows[0].Length, h = rows.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { name = "Leaf", filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : Color.clear);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32, 0, SpriteMeshType.FullRect);
        }

        /// <summary>How many leaves this wind keeps up.</summary>
        public static int LeavesFor(float speed, VillageWindDef def) =>
            Mathf.RoundToInt(def.MostLeaves * Mathf.Clamp01(Mathf.InverseLerp(def.LeafWind.x, def.LeafWind.y, speed)));

        private void BlowLeaves(Vector2 wind, float dt)
        {
            float calm = wind.magnitude, speed = calm + AmbientGlobals.Gale01;
            Camera cam = AmbientGlobals.ResolveCamera();
            int want = cam == null || PlayerStorey.Indoors ? 0 : LeavesFor(speed, _def);
            if (want == 0 && LeavesUp == 0) return;
            ITidalTerrain ground = GameServices.TidalTerrain;
            float water = ground != null && GameServices.Environment != null && GameServices.Clock != null
                ? GameServices.Environment.WaterLevelAt(GameServices.Clock.TotalSeconds) : 0f;
            Vector2 way = calm > 0.01f ? wind / calm : Vector2.right, across = new Vector2(-way.y, way.x);
            float half = cam != null ? cam.orthographicSize : 0f, wide = half * (cam != null ? cam.aspect : 1f);
            Vector2 mid = cam != null ? (Vector2)cam.transform.position : Vector2.zero;

            // They come off the broad-leaved trees in view, many in a gust and hardly one between.
            _treeTimer -= dt;
            if (_treeTimer <= 0f) { _treeTimer = 0.5f; TreesInView(mid, wide, half); }
            _windRun += dt;
            _carry += (_treesInView.Count == 0 ? 0f : want) * 0.9f * Mathf.Lerp(_def.LeavesBetweenGusts, 1f, Gust01(_windRun, _def)) * dt;
            LeavesUp = 0;
            for (int i = 0; i < _leaves.Length; i++)
            {
                ref Leaf leaf = ref _leaves[i];
                SpriteRenderer sr = _drawn[i];
                if (!leaf.Alive)
                {
                    if (_carry >= 1f && i < want && _treesInView.Count > 0)
                    {
                        _carry -= 1f;
                        int n = _born++;
                        Rect crown = _treesInView[(int)(AmbientParticleMath.Hash01(n, 7) * _treesInView.Count) % _treesInView.Count];
                        var foot = new Vector2(Mathf.Lerp(crown.xMin, crown.xMax, 0.2f + 0.6f * AmbientParticleMath.Hash01(n, 19)), crown.yMin);
                        leaf = new Leaf
                        {
                            Alive = true, At = foot, From = foot, Drop = crown.height * (0.25f + 0.4f * AmbientParticleMath.Hash01(n, 73)),
                            Life = 2.5f + 2.5f * AmbientParticleMath.Hash01(n, 31), Toss = AmbientParticleMath.Hash01(n, 43) * 6.28f,
                            Pace = 0.6f + 0.6f * AmbientParticleMath.Hash01(n, 59),
                        };
                        if (ground != null && ground.ElevationAt(leaf.At) - water < _def.LeafAboveWaterMetres) leaf.Alive = false;
                    }
                    if (!leaf.Alive) { if (sr.enabled) sr.enabled = false; continue; }
                }
                leaf.Age += dt;
                bool over = ground == null || ground.ElevationAt(leaf.At) - water >= 0f;
                float gone = Vector2.Distance(leaf.At, leaf.From);
                if (leaf.Age >= leaf.Life || !over || gone >= _def.LeafRangeMetres) { leaf.Alive = false; if (sr.enabled) sr.enabled = false; continue; }
                // It goes in rushes, slides across the wind a little, and is tossed up in the rush.
                float rush = 0.5f + 0.5f * Mathf.Sin(leaf.Age * 2.3f * leaf.Pace + leaf.Toss);
                leaf.At += (way * (speed * _def.LeafSpeed * leaf.Pace * (0.35f + 0.65f * rush)) + across * (Mathf.Sin(leaf.Age * 4f + leaf.Toss) * 0.8f)) * dt;
                float hop = Mathf.Abs(Mathf.Sin(leaf.Age * 3.1f * leaf.Pace + leaf.Toss)) * _def.LeafHopMetres * rush;
                float fall = Mathf.Clamp01(1f - leaf.Age / 1.6f);
                sr.transform.position = new Vector3(Mathf.Round(leaf.At.x * 32f) / 32f, Mathf.Round((leaf.At.y + hop + leaf.Drop * fall * (2f - fall)) * 32f) / 32f, -0.3f);
                sr.sprite = _shapes[(int)(leaf.Age * (4f + 7f * rush) + leaf.Toss) % _shapes.Length];
                Color c = sr.color;
                c.a = Mathf.Clamp01(leaf.Age * 4f) * Mathf.Clamp01((leaf.Life - leaf.Age) * 3f) * Mathf.Clamp01((_def.LeafRangeMetres - gone) * 0.5f);
                sr.color = c;
                if (!sr.enabled) sr.enabled = true;
                LeavesUp++;
            }
            _carry = Mathf.Min(_carry, 2f);
        }
    }
}
