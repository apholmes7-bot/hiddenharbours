using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class RoomExteriorMaskTests
    {
        sealed class Room : IRoofedRoom
        {
            public SpriteRenderer ShownRoomSheet { get; set; }
            public bool Covers(Vector2 world) => true;
        }

        [Test]
        public void OpeningClipsOnlyOverlappingStaticExteriorDecorAndClosingRestoresIt()
        {
            var root = new GameObject("cutaway test");
            var building = new GameObject("building");
            building.transform.SetParent(root.transform, false);
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f, 1f);
            SpriteRenderer Draw(Transform parent)
            {
                var part = new GameObject("prop");
                part.transform.SetParent(parent, false);
                var renderer = part.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                part.AddComponent<YSortSprite>();
                return renderer;
            }
            var room = new Room { ShownRoomSheet = Draw(building.transform) };
            try
            {
                var mask = root.AddComponent<RoomExteriorMask>();
                var table = Draw(building.transform);
                var flake = Draw(root.transform);
                var panel = Draw(root.transform);
                var strip = Draw(panel.transform);
                strip.gameObject.AddComponent<FenceStrip>();
                strip.forceRenderingOff = true;
                var far = Draw(root.transform);
                far.transform.localPosition = Vector3.right * 8;
                var walker = Draw(root.transform);
                walker.GetComponent<YSortSprite>().Dynamic = true;
                ShownRoofedRooms.Set(room, true);
                mask.Refresh();
                Assert.AreEqual(SpriteMaskInteraction.VisibleOutsideMask, flake.maskInteraction);
                Assert.AreEqual(SpriteMaskInteraction.VisibleOutsideMask, panel.maskInteraction);
                panel.forceRenderingOff = true;
                strip.forceRenderingOff = false;
                mask.Refresh();
                Assert.AreEqual(SpriteMaskInteraction.VisibleOutsideMask, strip.maskInteraction);
                Assert.AreEqual(SpriteMaskInteraction.None, table.maskInteraction);
                Assert.AreEqual(SpriteMaskInteraction.None, far.maskInteraction);
                Assert.AreEqual(SpriteMaskInteraction.None, walker.maskInteraction);
                ShownRoofedRooms.Set(room, false);
                mask.Refresh();
                Assert.AreEqual(SpriteMaskInteraction.None, flake.maskInteraction);
                Assert.AreEqual(SpriteMaskInteraction.None, panel.maskInteraction);
                Assert.AreEqual(SpriteMaskInteraction.None, strip.maskInteraction);
            }
            finally
            {
                ShownRoofedRooms.Set(room, false);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(sprite);
            }
        }
    }
}
