using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    public sealed partial class PlantField
    {
        // Every field in play, for PlantGiveRunner.
        internal static readonly List<PlantField> Fields = new List<PlantField>();

        /// <summary>How this field's plants give way; none, and they only know the wind.</summary>
        [NonSerialized] public PlantGiveDef Give;

        // How a chunk stands to a mover (GIVE_* in PlantGive.hlsl): not at all (weed under the sea),
        // lying under everything with only its nearer stalks drawn again over the feet, or standing and
        // drawn in two parts.
        const float Apart = 0f, Lies = 1f, Stands = 2f;
        const float GatherSlack = 0.5f, IndexCell = 3f;

        static readonly int GiveSwingId = Shader.PropertyToID("_GiveSwing"), GivePressId = Shader.PropertyToID("_GivePress");
        static readonly int GivePartId = Shader.PropertyToID("_GivePart");
        static readonly Comparison<Site> FarFirst = (a, b) => b.Y.CompareTo(a.Y);

        readonly Dictionary<(int, int), List<Site>> _index = new Dictionary<(int, int), List<Site>>();
        readonly List<Around> _around = new List<Around>();
        readonly List<Site> _picked = new List<Site>();
        readonly List<Vector3> _partVertices = new List<Vector3>(), _partUv = new List<Vector3>();
        readonly List<Vector4> _partRoots = new List<Vector4>();
        readonly List<int> _partTriangles = new List<int>();
        int _drawn; // bumped whenever a chunk is rebuilt, so the parts follow the tide and the seasons

        /// <summary>Draws added now for plants somebody stands in.</summary>
        public int PartDrawCount
        {
            get
            {
                int count = 0;
                foreach (var a in _around)
                    if (a.Shown) for (int i = 0; i < a.Used; i++) count += a.Runs[i].Back.enabled ? 2 : 1;
                return count;
            }
        }

        sealed class Run
        {
            public Mesh Mesh;
            public MeshRenderer Back, Front;
            public readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();
        }
        // What is drawn round one mover: the plants he shares, whole behind him and their nearer stalks before him.
        sealed class Around
        {
            public GameObject Root;
            public SortingGroup Back, Front;
            public readonly List<Run> Runs = new List<Run>();
            public int Used, Drawn = -1, Order = int.MinValue, Slot = -1;
            public float Shed;
            public bool Shown;
            public Vector2 At;
            public PlantMover Of;
        }

        static PlantGiveKind KindOf(Site s) => s.Kind;
        // DepthM is measured along the ground; the sheets draw it foreshortened.
        static float DepthOf(Site s) => s.Group != null ? s.Group.DepthM * Core.IsoGround.GroundDepthScale : 0f;
        float StandingOf(Site s, PlantGiveKind kind) =>
            kind == null || s.Order == SubmergedOrder ? Apart :
            s.Order == Core.SortingBands.UnderHulls ? Lies : Stands;
        int ColumnsOf(Site s) => Give != null && s.Group != null ? Mathf.Clamp(Give.PatchColumns, 1, 8) : 1;

        void WriteGive(MaterialPropertyBlock props, Site s, float part, int mover)
        {
            var kind = KindOf(s);
            props.SetVector(GiveSwingId, kind == null || s.Order == SubmergedOrder ? Vector4.zero : SwingOf(kind));
            // z: up the screen to the middle of the patch's own ground; w: undoes the wind scale in root.z.
            props.SetVector(GivePressId, new Vector4(kind == null ? 0f : kind.Press, kind != null ? kind.PressTime : 1f,
                DepthOf(s) * 0.5f, 1f / Mathf.Max(0.01f, s.Bend)));
            props.SetVector(GivePartId, new Vector4(part, mover, 0f, 0f));
        }

        static Vector4 SwingOf(PlantGiveKind kind) =>
            new Vector4(kind.Swing, 2f * Mathf.PI / Mathf.Max(0.1f, kind.Period), 1f / Mathf.Max(0.05f, kind.Settle), kind.Nod);

        void IndexSites()
        {
            foreach (var list in _index.Values) list.Clear();
            _drawn++;
            foreach (var s in _nearSites) Mark(s, false);
            _nearSites.Clear(); _nearAsked.Clear();
            foreach (var s in _sites) s.Kind = null;
            if (Give == null) { IndexThick(); PlantTrunks(); return; }
            var kinds = new Dictionary<PlantSpeciesDef, PlantGiveKind>();
            foreach (var s in _sites)
            {
                if (!kinds.TryGetValue(s.Def, out s.Kind)) kinds[s.Def] = s.Kind = Give.KindOf(s.Def);
                Index(s);
            }
            IndexThick(); PlantTrunks();
        }

        void Index(Site s)
        {
            if (s.Kind == null) return;
            var key = (Cell(s.X), Cell(s.Y));
            if (!_index.TryGetValue(key, out var list)) _index[key] = list = new List<Site>();
            list.Add(s);
        }

        // One plant comes back to ground that was laid out for something else, or goes from it: a plant that is not
        // grown stirs for nobody and slows nobody (ThinOut, once for all that went).
        void List(Site s)
        {
            s.Kind = Give != null ? Give.KindOf(s.Def) : null;
            Index(s); Thicken(s);
            _nearAsked.Clear();
        }

        void Unlist(Site s)
        {
            if (_index.TryGetValue((Cell(s.X), Cell(s.Y)), out var list)) list.Remove(s);
            s.Kind = null;
            if (_nearSites.Remove(s)) s.Near = false;
            _nearAsked.Clear();
        }

        void Pick(Vector2 min, Vector2 max)
        {
            _picked.Clear();
            for (int y = Mathf.FloorToInt(min.y / IndexCell); y <= Mathf.FloorToInt(max.y / IndexCell); y++)
                for (int x = Mathf.FloorToInt(min.x / IndexCell); x <= Mathf.FloorToInt(max.x / IndexCell); x++)
                {
                    if (!_index.TryGetValue((x, y), out var list)) continue;
                    foreach (var s in list)
                        if (s.Cell != null && !s.Cell.Dormant && s.X >= min.x && s.X <= max.x && s.Y >= min.y && s.Y <= max.y)
                            _picked.Add(s);
                }
        }

        internal void StandAround(List<PlantMover> movers, float now, float dt)
        {
            MarkNear(movers, now);
            for (int i = 0; i < _around.Count; i++)
                if (_around[i].Shown && (Give == null || i >= movers.Count)) Hide(_around[i]);
            if (Give == null || _index.Count == 0) return;
            PlantMover player = null;
            for (int i = 0; i < movers.Count; i++)
            {
                if (movers[i].Rank < 0f && player == null) player = movers[i];
                if (_around.Count == i) _around.Add(new Around());
                Stand(_around[i], movers[i], i);
                ShakeLeaves(_around[i], movers[i], now, dt);
            }
            DropLeaves(now);
            ShiftTrunks(player);
        }

        void Stand(Around a, PlantMover mover, int slot)
        {
            PlantBody b = mover.Body;
            if (a.Of != mover || a.Slot != slot || a.Drawn != _drawn || (b.Foot - a.At).sqrMagnitude > GatherSlack * GatherSlack * 0.8f)
            {
                a.Of = mover; a.Slot = slot; a.Drawn = _drawn; a.At = b.Foot;
                // A turning machine reaches further than she does now; a corner to corner box covers every way round.
                float half = Mathf.Max(b.HalfPicture, b.HalfLength + 0.2f) + PlantGiveMath.SiteHalfWidth + GatherSlack;
                float near = Mathf.Max(b.Near, b.HalfLength * Core.IsoGround.GroundDepthScale);
                Pick(new Vector2(b.Foot.x - half, b.Foot.y - near - PlantGiveMath.SiteDepth - GatherSlack),
                     new Vector2(b.Foot.x + half, Mathf.Max(b.SortY, b.Foot.y) + PlantGiveMath.SiteRung + GatherSlack));
                BuildRuns(a, slot);
            }
            bool show = a.Used > 0;
            if (a.Root != null && a.Shown != show) a.Root.SetActive(show);
            a.Shown = show;
            if (!show || a.Order == mover.Order) return;
            a.Order = mover.Order;
            a.Back.sortingOrder = a.Order - 1;
            // Over a machine's rider and load too: PlantGive.hlsl keeps these stalks below them.
            a.Front.sortingOrder = a.Order + (mover.IsMachine ? 3 : 1);
        }

        static void Hide(Around a) { a.Shown = false; a.Of = null; if (a.Root != null) a.Root.SetActive(false); }

        void BuildRuns(Around a, int slot)
        {
            a.Used = 0;
            for (int i = _picked.Count - 1; i >= 0; i--)
                if (StandingOf(_picked[i], KindOf(_picked[i])) == Apart) _picked.RemoveAt(i);
            _picked.Sort(FarFirst);
            int first = 0;
            while (first < _picked.Count)
            {
                Site s = _picked[first];
                float standing = StandingOf(s, KindOf(s));
                _partVertices.Clear(); _partUv.Clear(); _partRoots.Clear(); _partTriangles.Clear();
                int next = first;
                for (; next < _picked.Count; next++)
                {
                    Site t = _picked[next];
                    if (t.Sheet != s.Sheet || t.Cell.Page != s.Cell.Page || StandingOf(t, KindOf(t)) != standing) break;
                    AddSite(t, s.Pages[s.Cell.Page].Albedo, ColumnsOf(t), _partVertices, _partUv, null, _partRoots, _partTriangles);
                }
                Run run = RunAt(a, a.Used++);
                run.Mesh.Clear();
                run.Mesh.SetVertices(_partVertices); run.Mesh.SetUVs(0, _partUv); run.Mesh.SetUVs(1, _partRoots);
                run.Mesh.SetTriangles(_partTriangles, 0); run.Mesh.RecalculateBounds();
                var bounds = run.Mesh.bounds; bounds.Expand(WindMargin * 2); run.Mesh.bounds = bounds;
                WriteChunk(run.Properties, s);
                WriteGive(run.Properties, s, 1f, slot); run.Back.SetPropertyBlock(run.Properties);
                WriteGive(run.Properties, s, 2f, slot); run.Front.SetPropertyBlock(run.Properties);
                run.Back.enabled = standing == Stands; run.Front.enabled = true;
                run.Back.sharedMaterial = run.Front.sharedMaterial = NearMaterial;
                first = next;
            }
            for (int i = a.Used; i < a.Runs.Count; i++) a.Runs[i].Back.enabled = a.Runs[i].Front.enabled = false;
        }

        Run RunAt(Around a, int i)
        {
            if (a.Root == null)
            {
                a.Root = Child("PlantsRoundAMover", transform);
                a.Back = Child("Behind", a.Root.transform).AddComponent<SortingGroup>();
                a.Front = Child("InFront", a.Root.transform).AddComponent<SortingGroup>();
                a.Order = int.MinValue; a.Shown = true;
            }
            while (a.Runs.Count <= i)
            {
                int n = a.Runs.Count;
                var run = new Run { Mesh = new Mesh { name = "PlantPart", hideFlags = HideFlags.DontSave } };
                run.Mesh.MarkDynamic();
                run.Back = Part(run.Mesh, a.Back.transform, n); run.Front = Part(run.Mesh, a.Front.transform, n);
                a.Runs.Add(run);
            }
            return a.Runs[i];
        }

        MeshRenderer Part(Mesh mesh, Transform parent, int order)
        {
            var go = Child("PlantPart", parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Material; mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return mr;
        }

        static GameObject Child(string name, Transform parent)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return go;
        }

        void ClearGive()
        {
            foreach (var a in _around)
            {
                foreach (var run in a.Runs) Scrap(run.Mesh);
                Scrap(a.Root);
            }
            _around.Clear();
            ClearNear(); ClearLeaves(); ClearTrunks();
        }

        static void Scrap(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

#if UNITY_EDITOR
        /// <summary>For the counts: every plant's kind and root.</summary>
        public IEnumerable<(Vector2 root, PlantSpeciesDef species, PlantGroupDef group, PlantGiveKind kind)> GiveSites()
        {
            foreach (var s in _sites)
            {
                if (s.Cell == null || s.Cell.Dormant) continue;
                yield return (new Vector2(s.X, s.Y), s.Def, s.Group, KindOf(s));
            }
        }
#endif
    }
}
