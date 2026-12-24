using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Environment
{
    /// <summary>A matched pair of cells. The third sheet is linear height data at the same UV.
    /// Zero and Range are the metres encoded at red zero and across all 255 steps.</summary>
    [System.Serializable]
    public struct SwimFrame
    {
        public Sprite Above, Under;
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

        public SwimmerPicture(Transform parent, Material material, int key)
        {
            Back = Make("Swimmer back " + key, parent, material);
            Under = Make("Swimmer under " + key, parent, material);
            Under.sortingOrder = SortingBands.Sea + 2;
            Under.color = new Color32(255, 255, 255, 160);
        }

        static SpriteRenderer Make(string name, Transform parent, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = material;
            r.enabled = false;
            return r;
        }

        public void Hide()
        {
            Under.enabled = Back.enabled = false;
        }

        public static int Order(float planY) => Mathf.Clamp(
            Mathf.RoundToInt(SortingBands.DecorBase - planY * SortingBands.OrdersPerMetre),
            SortingBands.DecorFloor, SortingBands.DecorCeiling);

        public static float Shift(float depth, float axisDepth)
            => Mathf.Round(TidalRide.ScreenRise(axisDepth, depth) * 32) / 32;

        public void Draw(in SwimFrame frame, Vector2 plan, Vector2 ridingPivot, float depth)
        {
            if (frame.Under == null) { Hide(); return; }
            bool split = frame.Above != null && frame.Height != null && frame.Range > 0;
            ridingPivot.y += Shift(depth, frame.AxisDepth);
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
