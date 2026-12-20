using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// A diagonal fence crosses several decor rows. Keep the authored panel for collisions and
    /// casting one shadow, but draw each contiguous run of pixel columns at its own ground row.
    /// Both yard sheets and the light station's individual bays use centre-of-run placement.
    /// </summary>
    public sealed class FenceStrip : MonoBehaviour
    {
        Sprite _slice;

        void OnDestroy()
        {
            if (_slice != null) Destroy(_slice);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "StPeters") return;
            var host = new GameObject("Fence sorting");
            SceneManager.MoveGameObjectToScene(host, scene);
            var sorting = host.AddComponent<FenceStripSorting>();
            var sprites = new List<SpriteRenderer>();
            foreach (var root in scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, sprites);
                foreach (var source in sprites)
                {
                    if (!source.enabled || source.forceRenderingOff || source.sprite == null) continue;
                    float slope = GroundSlope(source.sprite.name);
                    if (slope != 0f) sorting.Add(source, Split(source, slope));
                }
            }
        }

        /// <summary>Screen Y per metre across the sprite, before the renderer mirrors it.
        /// Yard cells are 45 degree steps. Light station angles are plan degrees from east.</summary>
        public static float GroundSlope(string cell)
        {
            if (string.IsNullOrEmpty(cell)) return 0f;
            if (cell.StartsWith("Yard_", StringComparison.Ordinal))
            {
                int suffix = cell.Length - 3;
                if (suffix < 5 || cell[suffix] != '_' || cell[suffix + 1] != 'd') return 0f;
                switch (cell.Substring(5, suffix - 5))
                {
                    case "picketPanel": case "picketGate": case "postRail": case "splitRail":
                    case "wireFence": case "hedgeRun": case "stoneWall":
                        switch (cell[suffix + 2])
                        {
                            case '1': case '5': return -IsoGround.GroundDepthScale;
                            case '3': case '7': return IsoGround.GroundDepthScale;
                        }
                        break;
                }
            }
            else if (cell.StartsWith("PicketPanel_", StringComparison.Ordinal) ||
                     cell.StartsWith("PicketGate_", StringComparison.Ordinal))
            {
                int a = cell.LastIndexOf("_a", StringComparison.Ordinal);
                if (a >= 0 && int.TryParse(cell.Substring(a + 2), out int angle) && angle > 0 && angle < 90)
                    return Mathf.Tan(angle * Mathf.Deg2Rad) * IsoGround.GroundDepthScale;
            }
            return 0f;
        }

        public static int ColumnOrder(float centreY, float x, float slope)
        {
            // Give a walker or bloom on the same step the foreground half of the step.
            float y = centreY + x * slope + 0.5f / SortingBands.OrdersPerMetre;
            return YSortSprite.OrderFor(y, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
        }

        static List<SpriteRenderer> Split(SpriteRenderer source, float slope)
        {
            var strips = new List<SpriteRenderer>();
            var sprite = source.sprite;
            var rect = sprite.rect;
            int width = Mathf.RoundToInt(rect.width);
            float ppu = sprite.pixelsPerUnit;
            float centre = source.transform.position.y;
            slope *= source.transform.lossyScale.y * (source.flipY ? -1f : 1f);
            // Work in source columns. A horizontal flip mirrors both the pixels and their foot.
            for (int start = 0; start < width;)
            {
                int Order(int col) => ColumnOrder(centre, (col + 0.5f - sprite.pivot.x) / ppu, slope);
                int order = Order(start);
                int end = start + 1;
                while (end < width && Order(end) == order) end++;
                var part = new GameObject("Fence strip") { layer = source.gameObject.layer };
                part.transform.SetParent(source.transform, false);
                // All boundaries must go through the same transform. Translating independent
                // small quads can round a shared edge to opposite sides of a screen pixel.
                var owner = part.AddComponent<FenceStrip>();
                owner._slice = Instantiate(sprite);
                owner._slice.OverrideGeometry(new[]
                {
                    new Vector2(start, 0), new Vector2(start, rect.height),
                    new Vector2(end, rect.height), new Vector2(end, 0)
                }, new ushort[] { 0, 1, 2, 0, 2, 3 });
                var draw = part.AddComponent<SpriteRenderer>();
                draw.sprite = owner._slice;
                draw.sharedMaterial = source.sharedMaterial;
                draw.color = source.color;
                draw.flipX = source.flipX;
                draw.flipY = source.flipY;
                draw.sortingLayerID = source.sortingLayerID;
                draw.sortingOrder = order;
                draw.forceRenderingOff = true;
                strips.Add(draw);
                start = end;
            }
            return strips;
        }
    }
}
