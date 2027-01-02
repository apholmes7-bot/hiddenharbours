using System.Collections.Generic;
using System.Linq;
using System.Text;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The tide shuts nobody in on St Peters.</b> The whole island and its shore are walked on a quarter metre grid,
    /// past everything solid in the scene, at every ten centimetres of water from the lowest tide to the highest, and
    /// water deeper than a swimmer's is taken as closed. A place somebody can be in at one water and not leave at another is
    /// a trap when he still stands there, or when it is still shut at the highest tide. A bar out at sea that the water
    /// lifts him off before the tide is full is not.
    /// </summary>
    public sealed class ShoreWayHomeTests
    {
        const float Cell = .25f, Step = .1f, WalkerRadius = .35f;
        /// <summary>Smaller than this (m2) is a gap between two stones and no place to be.</summary>
        const float LeastTrap = 4f, LeastFooting = 1f;
        static readonly Rect Area = new Rect(-200f, -200f, 520f, 360f);
        /// <summary>The walker's collider lies this far from his own place, where the water is read (Player's foot circle).</summary>
        static readonly Vector2 Foot = new Vector2(0f, -.7f);
        /// <summary>The rock at the foot of the light's head, behind it and round to its north-east platform.</summary>
        static readonly Rect HeadFoot = new Rect(165f, 50f, 80f, 30f);
        /// <summary>The ground of a foreshore has its own small humps (m2); more than this is a place.</summary>
        const float LeastPlace = 5f;
        /// <summary>The lawn in the middle of the village.</summary>
        static readonly Vector2 Village = new Vector2(30f, 0f);

        [Test]
        public void FromEveryPlaceOnTheShore_AtEveryWater_ThereIsAWayToTheVillage()
        {
            List<string> traps = Traps();
            Assert.IsEmpty(traps, traps.Count + " places the tide shuts somebody in:\n" + string.Join("\n", traps));
        }

        /// <summary>Nobody need swim to get off the rock under the light: a place he walked to dry lets him walk home until
        /// the water drives him off it. Under this cliff there is no other way up than the steps.</summary>
        [Test]
        public void UnderTheLightsHead_WhoeverWalkedThereDry_WalksHomeDry()
        {
            Walk k = Read(); int n = k.Land.Length, w = k.W;
            var dry = new List<bool[]>(); var ever = new bool[n];
            foreach (float l in k.Levels)
            {
                var r = new bool[n];
                k.Spread(k.From, r, j => !k.Solid[j] && l - k.Land[j] <= k.Wade, j => ever[j] = true); dry.Add(r);
            }
            Assert.Greater(Enumerable.Range(0, n).Count(i => ever[i] && HeadFoot.Contains(k.At(i)) && k.Land[i] < 1f), 2000, "nobody gets to the rock at all");
            var cut = new List<string>();
            for (int q = 0; q < k.Levels.Count; q++)
            {
                float l = k.Levels[q]; bool[] r = dry[q]; var seen = new bool[n];
                bool Cut(int j) => ever[j] && !r[j] && l - k.Land[j] <= k.Wade && HeadFoot.Contains(k.At(j));
                for (int i = 0; i < n; i++)
                {
                    if (seen[i] || !Cut(i)) continue;
                    int cells = 0; Vector2 sum = Vector2.zero;
                    k.Spread(i, seen, Cut, j => { cells++; sum += k.At(j); });
                    if (cells * Cell * Cell >= LeastPlace) cut.Add($"water {l:0.00}: {cells * Cell * Cell:0.0} m2 round ({sum.x / cells:0.0}, {sum.y / cells:0.0})");
                }
            }
            Assert.IsEmpty(cut, cut.Count + " places cut off on foot:\n" + string.Join("\n", cut));
        }

        /// <summary>The island as somebody on foot meets it: the ground, what is solid, and every water.</summary>
        sealed class Walk
        {
            public int W, From; public float[] Land; public bool[] Solid; public float Wade, Swim, High; public List<float> Levels = new List<float>();
            readonly Stack<int> _stack = new Stack<int>();
            public Vector2 At(int i) => new Vector2(Area.xMin + (i % W + .5f) * Cell, Area.yMin + (i / W + .5f) * Cell);
            public void Spread(int start, bool[] seen, System.Func<int, bool> open, System.Action<int> each)
            {
                seen[start] = true; _stack.Push(start);
                void Try(int j) { if (!seen[j] && open(j)) { seen[j] = true; _stack.Push(j); } }
                while (_stack.Count > 0)
                {
                    int i = _stack.Pop(), x = i % W; each?.Invoke(i);
                    if (x > 0) Try(i - 1); if (x < W - 1) Try(i + 1); if (i >= W) Try(i - W); if (i < Land.Length - W) Try(i + W);
                }
            }
        }

        static Walk Read()
        {
            var ground = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(StPetersTerrainPlan.SeabedPath).Field;
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>("Assets/_Project/Data/Regions/StPeters.asset");
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:GameConfig").First()));
            float low = region.TideMeanLevel - region.TideAmplitude, high = region.TideMeanLevel + region.TideAmplitude;
            int w = Mathf.RoundToInt(Area.width / Cell), h = Mathf.RoundToInt(Area.height / Cell), n = w * h;
            var land = new float[n]; var solid = new bool[n];
            var k = new Walk { W = w, Land = land, Solid = solid, Wade = config.WadeDepth, Swim = config.SwimLimit, High = high };
            var scene = EditorSceneManager.OpenScene(StPetersTerrainPlan.ScenePath, OpenSceneMode.Additive);
            try
            {
                Physics2D.SyncTransforms();
                var filter = new ContactFilter2D { useTriggers = false, useLayerMask = false };
                var hits = new Collider2D[1];
                for (int i = 0; i < n; i++)
                {
                    land[i] = ground.ElevationAt(k.At(i));
                    solid[i] = low - land[i] <= k.Swim && Physics2D.OverlapCircle(k.At(i) + Foot, WalkerRadius, filter, hits) > 0;
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }

            int from = k.From = Mathf.FloorToInt((Village.y - Area.yMin) / Cell) * w + Mathf.FloorToInt((Village.x - Area.xMin) / Cell);
            Assert.IsFalse(solid[from], "the walk starts inside something");
            Assert.Greater(solid.Count(s => s), n / 400, "nothing solid in the scene: its colliders are not there");
            for (float l = low; l < high; l += Step) k.Levels.Add(l); k.Levels.Add(high);
            return k;
        }

        static List<string> Traps()
        {
            Walk k0 = Read(); float[] land = k0.Land; bool[] solid = k0.Solid; float wade = k0.Wade, swim = k0.Swim, high = k0.High;
            int n = land.Length, from = k0.From; List<float> levels = k0.Levels; Vector2 At(int i) => k0.At(i);
            void Spread(int start, bool[] seen, System.Func<int, bool> open, System.Action<int> each) => k0.Spread(start, seen, open, each);
            var home = new List<bool[]>(); var ever = new bool[n];
            foreach (float l in levels)
            {
                var r = new bool[n]; Spread(from, r, j => !solid[j] && l - land[j] <= swim, j => ever[j] = true); home.Add(r);
            }
            var traps = new List<string>();
            for (int k = 0; k < levels.Count; k++)
            {
                float l = levels[k]; bool[] r = home[k]; var seen = new bool[n];
                bool Shut(int j) => ever[j] && !r[j] && !solid[j] && l - land[j] <= swim;
                for (int i = 0; i < n; i++)
                {
                    if (seen[i] || !Shut(i)) continue;
                    int cells = 0, footing = 0; Vector2 sum = Vector2.zero;
                    Spread(i, seen, Shut, j => { cells++; sum += At(j); if (l - land[j] <= wade) footing++; });
                    float area = cells * Cell * Cell, dry = footing * Cell * Cell;
                    if (area < LeastTrap || dry < LeastFooting && l < high) continue;
                    traps.Add($"water {l:0.00}: {area:0} m2 round ({sum.x / cells:0.0}, {sum.y / cells:0.0}), {dry:0} m2 of it to stand on");
                }
            }
            return traps;
        }
    }
}
