using System.Collections;
using System.Collections.Generic;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The tavern's front door, in play.</b> The tavern prefab stood on its own, at its hours of an evening; a stand-in
    /// player and a villager each walk up to the door, through it, and back out, with the frame loop driving the door
    /// (<see cref="DoorLeaf"/> in LateUpdate) and the building's own cutaway (<see cref="BuildingInterior"/>). The door is
    /// open as each crosses the threshold, never shuts on either, is not drawn while the player is inside (the cutaway
    /// has no front wall), and shuts again once both are clear. Edit-time only (the prefab is read from the asset
    /// database); no graphics device needed.
    /// </summary>
    public class TavernDoorLeafPlayTests
    {
        const float WalkSpeed = 1.4f;
        static readonly Vector3 Far = new Vector3(5000f, 5000f, 0f);

        GameObject _tavern, _player, _villager;
        readonly List<DoorLeafSwung> _heard = new List<DoorLeafSwung>();
        System.Action<DoorLeafSwung> _hear;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0;
            if (_hear != null) EventBus.Unsubscribe(_hear);
            _hear = null;
            if (_villager != null) Object.Destroy(_villager);
            if (_player != null) Object.Destroy(_player);
            if (_tavern != null) Object.Destroy(_tavern);
            _heard.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator APlayerAndAVillager_GoInAndOut_ThroughAnOpenDoor()
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null, StPetersTavern.PrefabPath);
            Time.captureFramerate = 60;   // steady game time, so a walk is a walk and not a sprint at the batch frame rate
            _player = new GameObject("player stand-in");
            _player.transform.position = Far + new Vector3(0f, -40f, 0f);
            _tavern = Object.Instantiate(prefab, Far, Quaternion.identity);
            var building = _tavern.GetComponent<BuildingInterior>();
            building.SetOccupant(_player.transform);
            var door = _tavern.GetComponent<DoorLeaf>();
            Assert.That(door, Is.Not.Null, "the tavern carries its DoorLeaf");
            var hours = _tavern.GetComponent<TavernDoor>();
            hours.ApplyHour(21f);
            Assert.That(hours.LetsInFromOutside, Is.True, "open at nine at night");
            _hear = _heard.Add;
            EventBus.Subscribe(_hear);
            yield return null;
            Assert.That(door.Openness, Is.EqualTo(0f), "shut with nobody at it");
            var canopy = CheckFrontage("Door canopy", door.Def.CanopyPixels);
            var lamp = CheckFrontage("Door fixture", door.Def.FrontFixturePixels);
            Assert.IsTrue(lamp.enabled);
            Assert.IsTrue(canopy.enabled);
            Assert.That(door.Leaf.enabled, Is.False);

            // The villager walks in, and the door is open as she crosses.
            _villager = new GameObject("villager");
            var routine = _villager.AddComponent<VillagerRoutine>();
            Vector3 Out(float along) => OutOf(building, along);
            _villager.transform.position = Out(5f);
            float atThreshold = float.NaN;
            yield return Walk(_villager.transform, building, 5f, -2.5f, o => atThreshold = o, door);
            Assert.That(atThreshold, Is.GreaterThanOrEqualTo(0.99f), "open as the villager crosses the threshold, going in");
            yield return Wait(door, 2f);
            Assert.That(door.Openness, Is.EqualTo(0f), "shut behind her");
            Assert.IsTrue(canopy.enabled, "the villager passed under the porch");

            // The player walks in: open as he crosses; once he is inside the cutaway draws the room and no leaf.
            float playerIn = float.NaN;
            yield return Walk(_player.transform, building, 5f, -2.5f, o => playerIn = o, door);
            Assert.That(playerIn, Is.GreaterThanOrEqualTo(0.99f), "open as the player crosses, going in");
            Assert.That(building.IsInside, Is.True, "the building took him in");
            Assert.That(door.Leaf.enabled, Is.False, "no leaf over the room's cutaway");
            Assert.IsFalse(lamp.enabled);
            Assert.IsFalse(canopy.enabled, "the porch clears the inside view");

            // Both out again, the villager first: someone leaving opens it too.
            float villagerOut = float.NaN, playerOut = float.NaN;
            yield return Walk(_villager.transform, building, -2.5f, 5f, o => villagerOut = o, door);
            Assert.That(villagerOut, Is.GreaterThanOrEqualTo(0.99f), "open as the villager steps out");
            yield return Walk(_player.transform, building, -2.5f, 5f, o => playerOut = o, door);
            Assert.That(playerOut, Is.GreaterThanOrEqualTo(0.99f), "open as the player steps out");
            Assert.That(building.IsInside, Is.False);
            yield return Wait(door, 2f);
            Assert.That(door.Openness, Is.EqualTo(0f), "shut once both are clear");
            Assert.IsTrue(canopy.enabled, "the porch returns with the shell");
            Assert.That(door.Leaf.enabled, Is.False);
            Assert.That(_heard.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(_heard[0].Opened, Is.True);
            Assert.That(_heard[_heard.Count - 1].Opened, Is.False, "the last word is that it shut");
            foreach (DoorLeafSwung h in _heard) Assert.That(h.BuildingId, Is.EqualTo(hours.Def.Id));
            Object.Destroy(routine);
#else
            Assert.Ignore("edit-time only");
            yield break;
#endif
        }

        Renderer CheckFrontage(string label, RectInt crop)
        {
            var shell = _tavern.GetComponent<SpriteRenderer>();
            var detail = _tavern.transform.Find(label).GetComponent<MeshRenderer>();
            Assert.AreSame(shell.sharedMaterial, detail.sharedMaterial, label);
            var source = new MaterialPropertyBlock();
            var copy = new MaterialPropertyBlock();
            shell.GetPropertyBlock(source);
            detail.GetPropertyBlock(copy);
            Assert.AreSame(shell.sprite.texture, copy.GetTexture("_MainTex"), label);
            foreach (string key in new[] { SpriteLightBinding.MaskProperty, SpriteLightBinding.NormalProperty,
                                           SpriteLightBinding.EmitProperty })
            {
                Assert.IsNotNull(source.GetTexture(key), key);
                Assert.AreSame(source.GetTexture(key), copy.GetTexture(key), label + " " + key);
            }
            Assert.AreEqual(1f, copy.GetFloat(SpriteLightBinding.ChannelsProperty), label);
            Assert.AreEqual(1f, copy.GetFloat(SpriteLightBinding.EmitChannelsProperty), label);
            var mesh = detail.GetComponent<MeshFilter>().sharedMesh;
            var size = new Vector2(shell.sprite.texture.width, shell.sprite.texture.height);
            for (int i = 0; i < 4; i++)
            {
                var pixel = (Vector2)mesh.vertices[i] * shell.sprite.pixelsPerUnit + shell.sprite.pivot;
                Assert.That(pixel.x, Is.EqualTo(i < 2 ? crop.xMin : crop.xMax).Within(0.001f));
                Assert.That(pixel.y, Is.EqualTo(i == 0 || i == 3 ? crop.yMin : crop.yMax).Within(0.001f));
                Assert.Less(Vector2.Distance(Vector2.Scale(mesh.uv[i], size), shell.sprite.rect.position + pixel), 0.001f);
            }
            return detail;
        }

        static Vector3 OutOf(BuildingInterior building, float along)
        {
            InteriorFootprint fp = building.Footprint;
            Vector2 door = fp.WorldToModel(building.DoorWorld);
            float outward = fp.DoorSign >= 0f ? 1f : -1f;
            return fp.ModelToWorld(door + new Vector2(0f, outward * along));
        }

        static IEnumerator Walk(Transform who, BuildingInterior building, float from, float to,
                                System.Action<float> crossed, DoorLeaf door)
        {
            float at = from, dir = Mathf.Sign(to - from);
            bool told = false;
            who.position = OutOf(building, at);
            yield return null;
            for (int guard = 0; guard < 2000 && (to - at) * dir > 0f; guard++)
            {
                float was = at;
                float step = WalkSpeed * Time.deltaTime;   // game time: a fixed 60 a second (captureFramerate), as a player sees it
                at = dir > 0f ? Mathf.Min(to, at + step) : Mathf.Max(to, at - step);
                who.position = OutOf(building, at);
                yield return null;   // the door looks at him in this frame's LateUpdate
                if (!told && Mathf.Sign(was) != Mathf.Sign(at)) { told = true; crossed(door.Openness); }
            }
        }

        static IEnumerator Wait(DoorLeaf door, float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }
    }
}
