using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Environment
{
    /// <summary>A matched pair of cells. The third sheet is linear height data at the same UV.
    /// Zero and Range are the metres encoded at red zero and across all 255 steps.</summary>
    [System.Serializable]
    public struct SwimFrame
    {
        public Sprite Above, Under, Deep;
        public Texture2D Height;
        public float Zero, Range, AxisDepth;
    }

    public sealed class SwimmerPicture
    {
        static readonly int Height = Shader.PropertyToID("_HeightTex");
        static readonly int Cut = Shader.PropertyToID("_Cut");
        static readonly int Above = Shader.PropertyToID("_Above");
        readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        public SpriteRenderer Back { get; }
        public SpriteRenderer Under { get; }
        public bool HasRing => _ring.enabled;
        /// <summary>Where on the plan the last ring spreads. It lies there while the water lifts it.</summary>
        public Vector2 RingPlan { get; private set; }

        readonly SpriteRenderer _wake, _ring;

        /// <summary>Everything it is drawn with, its foam and rings too, after the first <paramref name="count"/>.</summary>
        public int CopyTo(Renderer[] into, int count)
        {
            if (count + 4 > into.Length) return count;
            into[count++] = Back;
            into[count++] = Under;
            into[count++] = _wake;
            into[count++] = _ring;
            return count;
        }
        double _lastFin = double.NegativeInfinity;
        double _faint;
        bool _shown;

        public SwimmerPicture(Transform parent, Material material, int key)
        {
            Back = Make("Swimmer back " + key, parent, material);
            Under = Make("Swimmer under " + key, parent, material);
            _wake = Make("Swimmer wake " + key, parent, null);
            _ring = Make("Swimmer ring " + key, parent, null);
            _wake.sortingOrder = _ring.sortingOrder = SortingBands.Sea + 4;
            Under.sortingOrder = SortingBands.Sea + 2;
            Under.color = Tint(0);
        }

        static Color32 Tint(double faint) => new Color32(255, 255, 255, (byte)(160 * (1 - faint)));

        static SpriteRenderer Make(string name, Transform parent, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            if (material != null) r.sharedMaterial = material;
            r.enabled = false;
            return r;
        }

        public void Hide()
        {
            if (!_shown) return;
            _shown = false;
            Under.enabled = Back.enabled = _wake.enabled = _ring.enabled = false;
            _lastFin = double.NegativeInfinity;
        }

        public static int Order(float planY) => Mathf.Clamp(
            Mathf.RoundToInt(SortingBands.DecorBase - planY * SortingBands.OrdersPerMetre),
            SortingBands.DecorFloor, SortingBands.DecorCeiling);

        public static float Shift(float depth, float axisDepth)
            => Mathf.Round(TidalRide.ScreenRise(axisDepth, depth) * 32) / 32;

        public void DrawAnimal(SeaMammalDef species, in SwimPose pose, Vector2 pivot, double flow)
        {
            SwimClip clip = species.Clip(pose.Stroke);
            SwimFrame cell = clip.Picture(pose.Heading, pose.Frame);
            if (cell.Deep != null && pose.Depth >= (species.Deep + species.Travel.Depth[0]) * .5)
                cell.Under = cell.Deep;
            Draw(cell, pose.Position.World, pivot, (float)pose.Depth);
            if (cell.Under == null) return;
            if (_faint != pose.Faint) Under.color = Tint(_faint = pose.Faint);

            // The wake follows the fin. Leave the last ring at the point of submergence.
            bool fin = pose.Surface && clip.FinHeight[pose.Frame] > pose.Depth - cell.AxisDepth;
            _wake.enabled = fin;
            if (fin)
            {
                _lastFin = flow;
                RingPlan = pose.Position.World;
                _wake.sprite = species.Wake.At(pose.Heading, clip.Seconds - pose.Left, true);
                _wake.transform.position = pivot + SwimPoint.Forward(pose.Heading).World * (float)clip.FinAhead[pose.Frame];
            }
            _ring.sprite = fin || double.IsNegativeInfinity(_lastFin) ? null : species.Ring.At(0, flow - _lastFin, false);
            _ring.enabled = _ring.sprite != null;
            if (_ring.enabled) LiftRing(pivot.y - pose.Position.World.y);
        }

        public void LiftRing(float rise) => _ring.transform.position = RingPlan + Vector2.up * rise;

        public void Draw(in SwimFrame frame, Vector2 plan, Vector2 ridingPivot, float depth)
        {
            if (frame.Under == null) { Hide(); return; }
            bool split = frame.Above != null && frame.Height != null && frame.Range > 0;
            ridingPivot.y += Shift(depth, frame.AxisDepth);
            _shown = true;
            Under.transform.position = ridingPivot;
            Under.sprite = frame.Under;
            Under.enabled = true;
            _properties.SetTexture(Height, split ? frame.Height : Texture2D.blackTexture);
            _properties.SetFloat(Cut, split ? (depth - frame.AxisDepth - frame.Zero) / frame.Range : 2);
            _properties.SetFloat(Above, 0);
            Under.SetPropertyBlock(_properties);
            Back.enabled = split;
            if (!split) return;
            Back.transform.position = ridingPivot;
            Back.sprite = frame.Above;
            Back.sortingOrder = Order(plan.y);
            _properties.SetFloat(Above, 1);
            Back.SetPropertyBlock(_properties);
        }
    }
}
