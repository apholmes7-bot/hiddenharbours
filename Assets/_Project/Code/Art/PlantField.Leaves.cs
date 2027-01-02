using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    // A few leaves shaken off a bush somebody pushes through. Each is a scrap of the bush's own picture, three or
    // four of its art pixels wide, so its colour is the season's and nothing new is drawn. They fall, lie a moment
    // and are gone, all in whole art pixels.
    public sealed partial class PlantField
    {
        const int MostLeaves = 48;
        sealed class Shower
        {
            public GameObject Go;
            public UnityEngine.Rendering.SortingGroup Group;
            public Mesh Mesh;
            public MeshRenderer Renderer;
            public (int sheet, int page) Of;
            public float Ends;
            public readonly List<Leaf> Leaves = new List<Leaf>();
        }
        struct Leaf { public Vector2 From, Push; public Rect Uv; public float Born, Falls, Tone, Phase; }
        readonly List<Shower> _showers = new List<Shower>();
        readonly List<Vector2> _leafUv = new List<Vector2>();
        int _shaken;

        /// <summary>Leaves in the air or just fallen.</summary>
        public int LeafCount { get { int n = 0; foreach (var s in _showers) n += s.Leaves.Count; return n; } }

        void ShakeLeaves(Around a, PlantMover mover, float now, float dt)
        {
            Vector2 at = mover.Body.Foot;
            float share = Thickest(at, mover.IsMachine, out Site bush);
            if (share <= 0f || bush == null || bush.Kind.LeavesPerMetre <= 0f) { a.Shed = 0.5f; return; }
            a.Shed += mover.Speed * dt * bush.Kind.LeavesPerMetre * (mover.IsMachine ? 1.5f : 1f);
            while (a.Shed >= 1f) { a.Shed -= 1f; if (LeafCount < MostLeaves) Shed(bush, mover, now); }
        }

        void Shed(Site s, PlantMover mover, float now)
        {
            var cell = s.Cell; var page = s.Pages[cell.Page];
            int n = _shaken++;
            float Any(int salt) => (float)PlantFieldScatter.Hash(n, salt, Seed, 7);
            // Somewhere on the bush beside him, between a third and nine tenths of the way up.
            float x = mover.Body.Foot.x + (Any(1) - 0.5f) * 2f * (mover.Body.HalfWidth + 0.35f);
            float w = 3 + (int)(Any(2) * 1.99f), h = 2 + (int)(Any(3) * 1.99f);
            float cx = Mathf.Clamp(Mathf.Round((x - s.X) * PlantPixelsPerMetre + cell.Pivot.x), 0, cell.Rect.width - w);
            float top = cell.Rect.height - cell.Pivot.y;
            float cy = Mathf.Min(cell.Pivot.y + Mathf.Round(Mathf.Min(top, 1.5f * PlantPixelsPerMetre) * (0.35f + 0.55f * Any(4))), cell.Rect.height - h);
            var from = new Vector2(s.X + (cx - cell.Pivot.x) / PlantPixelsPerMetre, s.Y + s.Z * HeightProjection + (cy - cell.Pivot.y) / PlantPixelsPerMetre);
            float ground = mover.Body.Foot.y + (Any(5) - 0.5f) * 0.4f;
            var shower = ShowerFor(s);
            shower.Group.sortingOrder = mover.Order + 4;
            shower.Leaves.Add(new Leaf
            {
                From = from, Born = now, Falls = Mathf.Max(0.1f, from.y - ground), Tone = 1 + 2 * s.Tone, Phase = Any(6) * 6.28f,
                Push = new Vector2((Any(7) - 0.5f) * 1.6f, 0.5f + 0.7f * Any(8)),
                Uv = new Rect((cell.Rect.x + cx) / page.Albedo.width, (cell.Rect.y + cy) / page.Albedo.height, w / page.Albedo.width, h / page.Albedo.height)
            });
        }

        Shower ShowerFor(Site s)
        {
            var of = (s.Sheet, s.Cell.Page);
            Shower free = null;
            foreach (var each in _showers) { if (each.Leaves.Count == 0) free = each; else if (each.Of == of) return each; }
            if (free == null)
            {
                free = new Shower { Mesh = new Mesh { name = "ShakenLeaves", hideFlags = HideFlags.DontSave } };
                free.Mesh.MarkDynamic();
                free.Go = Child("ShakenLeaves", transform);
                free.Group = free.Go.AddComponent<UnityEngine.Rendering.SortingGroup>();
                free.Renderer = Part(free.Mesh, free.Go.transform, 0);
                _showers.Add(free);
            }
            free.Of = of;
            s_block ??= new MaterialPropertyBlock();
            s_block.Clear(); WriteChunk(s_block, s); free.Renderer.SetPropertyBlock(s_block);
            free.Renderer.sharedMaterial = Material;
            free.Go.SetActive(true);
            return free;
        }

        void DropLeaves(float now)
        {
            foreach (var shower in _showers)
            {
                if (shower.Leaves.Count == 0) continue;
                s_vertices.Clear(); _leafUv.Clear(); s_roots.Clear(); s_triangles.Clear();
                for (int i = shower.Leaves.Count - 1; i >= 0; i--)
                {
                    Leaf l = shower.Leaves[i];
                    float age = now - l.Born;
                    // Up a little, then down at a leaf's own even pace, rocking from side to side.
                    float rise = l.Push.y * 0.18f * (1f - Mathf.Exp(-age / 0.18f)), down = 0.95f * Mathf.Max(0f, age - 0.12f);
                    float air = Mathf.Min(age, (l.Falls + rise) / 0.95f + 0.12f);
                    if (age > air + 0.7f) { shower.Leaves.RemoveAt(i); continue; }
                    float x = l.From.x + l.Push.x * (1f - Mathf.Exp(-air / 0.4f)) * 0.5f + Mathf.Sin(air * 7f + l.Phase) * 0.07f;
                    float y = Mathf.Max(l.From.y + rise - down, l.From.y - l.Falls);
                    x = Mathf.Round(x * PlantPixelsPerMetre) / PlantPixelsPerMetre; y = Mathf.Round(y * PlantPixelsPerMetre) / PlantPixelsPerMetre;
                    bool turned = Mathf.Sin(air * 11f + l.Phase) < 0f;
                    int first = s_vertices.Count;
                    float width = l.Uv.width * TexelsWide(shower) / PlantPixelsPerMetre, height = l.Uv.height * TexelsHigh(shower) / PlantPixelsPerMetre;
                    for (int k = 0; k < 4; k++)
                    {
                        int right = k & 1, up = k >> 1;
                        s_vertices.Add(new Vector3(x + right * width, y + up * height, 0f));
                        _leafUv.Add(new Vector2(l.Uv.x + (turned ? 1 - right : right) * l.Uv.width, l.Uv.y + up * l.Uv.height));
                        s_roots.Add(new Vector4(x, y - 1f, 0f, l.Tone)); // never buried by the snow line
                    }
                    s_triangles.Add(first); s_triangles.Add(first + 2); s_triangles.Add(first + 1);
                    s_triangles.Add(first + 1); s_triangles.Add(first + 2); s_triangles.Add(first + 3);
                }
                shower.Mesh.Clear();
                if (s_vertices.Count == 0) { shower.Go.SetActive(false); continue; }
                shower.Mesh.SetVertices(s_vertices); shower.Mesh.SetUVs(0, _leafUv); shower.Mesh.SetUVs(1, s_roots);
                shower.Mesh.SetTriangles(s_triangles, 0);
            }
        }

        PlantSheetPage PageOf(Shower s) => s.Of.sheet < _codes.Length ? _codes[s.Of.sheet].Pages[s.Of.page] : Definition.Groups[s.Of.sheet - _codes.Length].Pages[s.Of.page];
        float TexelsWide(Shower s) => PageOf(s).Albedo.width;
        float TexelsHigh(Shower s) => PageOf(s).Albedo.height;

        void ClearLeaves()
        {
            foreach (var s in _showers) { Scrap(s.Mesh); Scrap(s.Go); }
            _showers.Clear();
        }
    }
}
