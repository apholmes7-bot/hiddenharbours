using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The tavern's front door opens</b> (owner 2026-12-15: no wall fade, a real door that opens). The swing on its own
    /// (<see cref="DoorSwing"/>): someone arriving, lingering, two at once, someone in the way, closing time, leaving
    /// after closing, a player running at it. Then the door on the tavern prefab (<see cref="DoorLeaf"/>) with people
    /// walked up to it, and the shut door still the shell's own picture.
    /// </summary>
    public class TavernDoorLeafTests
    {
        const float Dt = 1f / 60f;

        static DoorLeafDef Numbers() => ScriptableObject.CreateInstance<DoorLeafDef>();

        static DoorCall At(float arrival = float.PositiveInfinity) =>
            new DoorCall { Wanted = true, SoonestArrivalSeconds = arrival };

        // ------------------------------------------------------------------------------------------- the swing

        [Test]
        public void SomeoneArriving_OpensItAtItsOwnPace_AndSaysSoOnce()
        {
            DoorLeafDef def = Numbers();
            var swing = new DoorSwing();
            var edges = new List<DoorSwing.Edge>();
            float t = 0f;
            while (swing.Openness < 1f && t < 5f) { edges.Add(swing.Step(Dt, At(), def)); t += Dt; }
            Assert.That(swing.Openness, Is.EqualTo(1f));
            Assert.That(t, Is.EqualTo(def.OpenSeconds).Within(2 * Dt), "open in its own time for someone walking up");
            Assert.That(edges.Count(e => e == DoorSwing.Edge.BeganOpening), Is.EqualTo(1));
            Assert.That(edges.Count(e => e == DoorSwing.Edge.Shut), Is.EqualTo(0));
            Object.DestroyImmediate(def);
        }

        [Test]
        public void SomeoneLingering_KeepsItOpen_AndItShutsAfterTheyAreClear()
        {
            DoorLeafDef def = Numbers();
            var swing = new DoorSwing();
            for (float t = 0f; t < 10f; t += Dt) Assert.That(swing.Step(Dt, At(), def), Is.Not.EqualTo(DoorSwing.Edge.Shut));
            Assert.That(swing.Openness, Is.EqualTo(1f), "stays open the whole time someone stands at it");

            float clear = 0f;
            DoorSwing.Edge edge = DoorSwing.Edge.None;
            while (edge != DoorSwing.Edge.Shut && clear < 5f)
            {
                edge = swing.Step(Dt, DoorCall.Nobody, def);
                clear += Dt;
                if (clear < def.LingerSeconds - Dt) Assert.That(swing.Openness, Is.EqualTo(1f), "it waits a moment first");
            }
            Assert.That(edge, Is.EqualTo(DoorSwing.Edge.Shut));
            Assert.That(clear, Is.EqualTo(def.LingerSeconds + def.CloseSeconds).Within(3 * Dt));
            Object.DestroyImmediate(def);
        }

        [Test]
        public void SomeoneInTheWay_IsNeverShutOn_EvenIfItWouldNotOpenForThem()
        {
            DoorLeafDef def = Numbers();
            var swing = new DoorSwing();
            for (float t = 0f; t < 1f; t += Dt) swing.Step(Dt, At(), def);
            var inTheWay = new DoorCall { InTheWay = true, SoonestArrivalSeconds = float.PositiveInfinity };
            for (float t = 0f; t < 10f; t += Dt) swing.Step(Dt, inTheWay, def);
            Assert.That(swing.Openness, Is.EqualTo(1f), "held open while anyone stands in the doorway or the sweep");

            var shut = new DoorSwing();
            for (float t = 0f; t < 1f; t += Dt) shut.Step(Dt, inTheWay, def);
            Assert.That(shut.Openness, Is.EqualTo(0f), "and someone it does not let in does not open it by standing there");
            Object.DestroyImmediate(def);
        }

        [Test]
        public void SomeoneComingBackAsItShuts_TurnsItRoundWhereItIs()
        {
            DoorLeafDef def = Numbers();
            var swing = new DoorSwing();
            for (float t = 0f; t < 1f; t += Dt) swing.Step(Dt, At(), def);
            for (float t = 0f; t < def.LingerSeconds + def.CloseSeconds * 0.5f; t += Dt) swing.Step(Dt, DoorCall.Nobody, def);
            float half = swing.Openness;
            Assert.That(half, Is.InRange(0.2f, 0.8f), "half shut");
            Assert.That(swing.Step(Dt, At(), def), Is.EqualTo(DoorSwing.Edge.None), "no second 'opened' while it never shut");
            Assert.That(swing.Openness, Is.GreaterThan(half), "opening again from where it was");
            Object.DestroyImmediate(def);
        }

        [Test]
        public void APlayerRunningAtIt_NeverWaitsForIt_ItJustOpensFaster()
        {
            DoorLeafDef def = Numbers();
            // He reaches the threshold in 0.15 s: the door must be fully open by then, faster than its own pace.
            var swing = new DoorSwing();
            float arrival = 0.15f, t = 0f;
            while (t < arrival - 1e-4f) { swing.Step(Dt, At(arrival - t), def); t += Dt; }
            Assert.That(swing.Openness, Is.EqualTo(1f).Within(1e-3f), "open as he gets there");
            Assert.That(arrival, Is.LessThan(def.OpenSeconds), "faster than a walker's door");

            // However fast he comes, never faster than the fastest swing.
            Assert.That(DoorSwing.OpenRate(0f, 0.001f, def), Is.EqualTo(1f / def.FastestOpenSeconds).Within(1e-4f));
            Assert.That(DoorSwing.OpenRate(0f, float.PositiveInfinity, def), Is.EqualTo(1f / def.OpenSeconds).Within(1e-4f));
            Assert.That(DoorSwing.OpenRate(0f, 10f, def), Is.EqualTo(1f / def.OpenSeconds).Within(1e-4f),
                        "never slower than its own pace for someone far off");
            Object.DestroyImmediate(def);
        }

        [Test]
        public void TheOpenPictures_RunInOrder_AndShutIsTheShellsOwn()
        {
            Assert.That(DoorSwing.FrameFor(0f, 4), Is.EqualTo(-1));
            Assert.That(DoorSwing.FrameFor(0.001f, 4), Is.EqualTo(0), "begun to open never still looks shut");
            Assert.That(DoorSwing.FrameFor(1f, 4), Is.EqualTo(3));
            int last = -1;
            for (float o = 0f; o <= 1f; o += 0.01f)
            {
                int f = DoorSwing.FrameFor(o, 4);
                Assert.That(f, Is.GreaterThanOrEqualTo(last));
                last = f;
            }
            Assert.That(DoorSwing.FrameFor(1f, 0), Is.EqualTo(-1), "no pictures, nothing drawn");
        }

        // -------------------------------------------------------------------------------- the door on the tavern

        sealed class Rig : IDisposable
        {
            public readonly GameObject Go;
            public readonly DoorLeaf Door;
            public readonly BuildingInterior Building;
            public readonly TavernDoor Hours;
            public readonly Transform Player;
            public readonly List<VillagerRoutine> Walkers = new List<VillagerRoutine>();
            public readonly List<DoorLeafSwung> Heard = new List<DoorLeafSwung>();
            readonly Action<DoorLeafSwung> _hear;

            public Rig()
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
                Assert.That(prefab, Is.Not.Null, StPetersTavern.PrefabPath);
                Go = Object.Instantiate(prefab);
                Go.transform.position = Vector3.zero;
                Door = Go.GetComponent<DoorLeaf>();
                Assert.That(Door, Is.Not.Null, "the tavern carries its DoorLeaf");
                Building = Go.GetComponent<BuildingInterior>();
                Hours = Go.GetComponent<TavernDoor>();
                Player = new GameObject("player stand-in").transform;
                Player.position = Out(40f);
                Building.SetOccupant(Player);
                Hours.ApplyHour(21f);
                _hear = Heard.Add;
                EventBus.Subscribe(_hear);
            }

            /// <summary>A world point <paramref name="along"/> metres out from the threshold (negative: into the room),
            /// <paramref name="across"/> along the wall.</summary>
            public Vector3 Out(float along, float across = 0f)
            {
                InteriorFootprint fp = Building.Footprint;
                Vector2 door = fp.WorldToModel(Building.DoorWorld);
                float outward = fp.DoorSign >= 0f ? 1f : -1f;
                return fp.ModelToWorld(door + new Vector2(across, outward * along));
            }

            public VillagerRoutine Walker(float along)
            {
                var v = new GameObject("villager " + Walkers.Count).AddComponent<VillagerRoutine>();
                v.transform.position = Out(along);
                WalkerRoster.Join(v);
                Walkers.Add(v);
                return v;
            }

            public void Dispose()
            {
                EventBus.Unsubscribe(_hear);
                foreach (VillagerRoutine v in Walkers) { WalkerRoster.Leave(v); Object.DestroyImmediate(v.gameObject); }
                Object.DestroyImmediate(Player.gameObject);
                Object.DestroyImmediate(Go);
            }

            /// <summary>Walk <paramref name="who"/> along the door's line from <paramref name="from"/> to
            /// <paramref name="to"/> metres out at <paramref name="speed"/>, ticking the door; returns the openness as
            /// they crossed the threshold.</summary>
            public float Walk(Transform who, float from, float to, float speed)
            {
                float at = from, crossed = float.NaN, dir = Mathf.Sign(to - from);
                who.position = Out(at);
                Door.Tick(Dt);
                while ((to - at) * dir > 0f)
                {
                    float was = at;
                    at = dir > 0f ? Mathf.Min(to, at + speed * Dt) : Mathf.Max(to, at - speed * Dt);
                    who.position = Out(at);
                    Door.Tick(Dt);
                    if (float.IsNaN(crossed) && Mathf.Sign(was) != Mathf.Sign(at)) crossed = Door.Openness;
                }
                return crossed;
            }

            public void Wait(float seconds) { for (float t = 0f; t < seconds; t += Dt) Door.Tick(Dt); }
        }

        [Test]
        public void ThePrefab_ShutAtRest_IsTheShellsOwnPicture_Unchanged()
        {
            using var rig = new Rig();
            rig.Door.Tick(Dt);
            Assert.That(rig.Door.Openness, Is.EqualTo(0f));
            Assert.That(rig.Door.Frame, Is.EqualTo(-1));
            Assert.That(rig.Door.Leaf.enabled, Is.False, "nothing is drawn over a shut door");
            var shell = rig.Go.GetComponent<SpriteRenderer>();
            Assert.That(shell.sprite.name, Is.EqualTo("Village_stPetersTavern_d" + StPetersTavern.ExteriorFacing));
            // The shell's four sheets are byte for byte the ones the game drew before the door could open
            // (bake_tavern_door.mjs proves the rig re-bakes them unchanged before it writes a frame).
            var pinned = new Dictionary<string, string>
            {
                [""] = "a63ad7ea6f28a9391b0fcf41888f2c159ae79ce168402529cc05a24a8ba7a411",   // 12-19: the doorstep planked; the door's own rect is untouched (bake_tavern_door.mjs --check)
                ["_mask"] = "feb55166cb01b73a49678f52f21292d482758664a21c68020bb470c0b4565220",
                ["_normal"] = "b19c6ee3412fdbfd07705f5b97c1de62257cb9fd3da2ac1448324c820059607a",
                ["_emit"] = "aac070ce9bda59ec209cee4db7e54da311bf61bfa63651464f6945ab052d0d05",
            };
            foreach (var kv in pinned)
            {
                string path = $"{StPetersTavern.ArtFolder}/Village_stPetersTavern{kv.Key}.png";
                using var sha = SHA256.Create();
                string hash = string.Concat(sha.ComputeHash(File.ReadAllBytes(path)).Select(b => b.ToString("x2")));
                Assert.That(hash, Is.EqualTo(kv.Value), path + " changed: the shut door would not look as it did");
            }
        }

        [Test]
        public void ThePrefab_LeafFrames_LandOnTheShellsDoor()
        {
            using var rig = new Rig();
            StPetersTavernDoor.Sidecar s = StPetersTavernDoor.ReadSidecar();
            var shell = rig.Go.GetComponent<SpriteRenderer>();
            Assert.That(rig.Door.Frames.Count, Is.EqualTo(s.frames));
            Assert.That(rig.Door.Leaf.transform.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(rig.Door.Leaf.sharedMaterial, Is.EqualTo(shell.sharedMaterial));
            Assert.That(rig.Door.Leaf.sortingOrder, Is.EqualTo(shell.sortingOrder + DoorLeaf.OrderAboveShell));
            // A frame's top-left, in the shell cell's pixels, is where the sidecar says the open door was cut from.
            Vector2 shellPivotFromTopLeft = new Vector2(shell.sprite.pivot.x, shell.sprite.rect.height - shell.sprite.pivot.y);
            foreach (Sprite f in rig.Door.Frames)
            {
                Assert.That(f.pixelsPerUnit, Is.EqualTo(shell.sprite.pixelsPerUnit));
                Vector2 pivotFromTopLeft = new Vector2(f.pivot.x, f.rect.height - f.pivot.y);
                Vector2 topLeftInCell = shellPivotFromTopLeft - pivotFromTopLeft;
                Assert.That(topLeftInCell.x, Is.EqualTo(shellPivotFromTopLeft.x - s.pivotX).Within(1e-3f));
                Assert.That(topLeftInCell.y, Is.EqualTo(shellPivotFromTopLeft.y - s.pivotY).Within(1e-3f));
                Assert.That(f.rect.width, Is.EqualTo(s.frameW));
                Assert.That(f.rect.height, Is.EqualTo(s.frameH));
            }
        }

        [Test]
        public void AVillagerWalkingIn_OpensIt_GoesThroughItOpen_AndItShutsBehindHer()
        {
            using var rig = new Rig();
            VillagerRoutine v = rig.Walker(5f);
            float atThreshold = rig.Walk(v.transform, 5f, -2.5f, 1.4f);
            Assert.That(atThreshold, Is.EqualTo(1f).Within(1e-3f), "wide open by the time she reaches it");
            rig.Wait(rig.Door.Def.LingerSeconds + rig.Door.Def.CloseSeconds + 0.2f);
            Assert.That(rig.Door.Openness, Is.EqualTo(0f), "shut behind her once she is clear");
            Assert.That(rig.Heard.Count(h => h.Opened), Is.EqualTo(1));
            Assert.That(rig.Heard.Count(h => !h.Opened), Is.EqualTo(1));
            Assert.That(rig.Heard[0].BuildingId, Is.EqualTo(rig.Hours.Def.Id));
            Assert.That(rig.Heard[0].Position, Is.EqualTo(rig.Building.DoorWorld));

            // ...and out again: someone leaving opens it too.
            float leaving = rig.Walk(v.transform, -2.5f, 5f, 1.4f);
            Assert.That(leaving, Is.EqualTo(1f).Within(1e-3f), "wide open as she steps out");
        }

        [Test]
        public void TwoPeople_ShareOneOpening_ItWaitsForTheSecond()
        {
            using var rig = new Rig();
            VillagerRoutine first = rig.Walker(4f), second = rig.Walker(1.0f);
            rig.Walk(first.transform, 4f, -2.5f, 1.4f);   // the second waits on the step behind her
            Assert.That(rig.Door.Openness, Is.EqualTo(1f), "held open for the one still on the step");
            float second_ = rig.Walk(second.transform, 1.0f, -2.5f, 1.4f);
            Assert.That(second_, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(rig.Heard.Count(h => h.Opened), Is.EqualTo(1), "one opening for both");
            rig.Wait(rig.Door.Def.LingerSeconds + rig.Door.Def.CloseSeconds + 0.2f);
            Assert.That(rig.Door.Openness, Is.EqualTo(0f));
            Assert.That(rig.Heard.Count(h => !h.Opened), Is.EqualTo(1));
        }

        [Test]
        public void SomeoneStandingInTheDoorway_IsNotShutOn()
        {
            using var rig = new Rig();
            VillagerRoutine v = rig.Walker(0f);
            rig.Wait(5f);
            Assert.That(rig.Door.Openness, Is.EqualTo(1f), "open while she stands on the threshold");
            v.transform.position = rig.Out(-0.6f);
            rig.Wait(5f);
            Assert.That(rig.Door.Openness, Is.EqualTo(1f), "and while she stands just inside, in the leaf's sweep");
        }

        [Test]
        public void ClosingTime_ThePlayerOutsideIsNotLetIn_ButTheKeeperIs_AndTheyCanLeave()
        {
            using var rig = new Rig();
            Assert.That(rig.Hours.ApplyHour(9f), Is.True, "shut at nine in the morning");
            Assert.That(rig.Hours.LetsInFromOutside, Is.False);
            rig.Walk(rig.Player, 5f, 0.6f, 3f);
            rig.Wait(2f);
            Assert.That(rig.Door.Openness, Is.EqualTo(0f), "it stays shut for the player outside its hours");

            rig.Player.position = rig.Out(40f);
            VillagerRoutine keeper = rig.Walker(5f);
            float keeperIn = rig.Walk(keeper.transform, 5f, -2.5f, 1.4f);
            Assert.That(keeperIn, Is.EqualTo(1f).Within(1e-3f), "a villager's day is her own: it opens for her after hours");
            rig.Wait(3f);
            Assert.That(rig.Door.Openness, Is.EqualTo(0f));

            // Whoever is in at closing can still walk out.
            PropertyInfo inside = typeof(BuildingInterior).GetProperty(nameof(BuildingInterior.IsInside));
            inside.GetSetMethod(true).Invoke(rig.Building, new object[] { true });
            Assert.That(rig.Hours.ApplyHour(0.5f), Is.False);
            float out_ = rig.Walk(rig.Player, -2.5f, 0.3f, 1.4f);
            Assert.That(out_, Is.EqualTo(1f).Within(1e-3f), "open for the player leaving after closing");
        }

        [Test]
        public void ThePlayerRunningAtIt_FindsItOpen()
        {
            using var rig = new Rig();
            float crossed = rig.Walk(rig.Player, 3f, -1.5f, 6f);
            Assert.That(crossed, Is.EqualTo(1f).Within(1e-3f), "open by the time he reaches the threshold at a run");
        }

        [Test]
        public void AWalker_SeesItSwing_AndItIsOpenByTheDoorway()
        {
            // Walking pace: the four open pictures each show while she walks, over about 0.35-0.5 s, and it is wide
            // open before her body reaches the doorway (the sweep's outer edge).
            using var rig = new Rig();
            VillagerRoutine v = rig.Walker(5f);
            float at = 5f, began = float.NaN, full = float.NaN, fullAt = float.NaN, t = 0f;
            var seen = new HashSet<int>();
            v.transform.position = rig.Out(at);
            rig.Door.Tick(Dt);
            while (at > 0f)
            {
                at -= 1.4f * Dt; t += Dt;
                v.transform.position = rig.Out(at);
                rig.Door.Tick(Dt);
                if (rig.Door.Frame >= 0) seen.Add(rig.Door.Frame);
                if (float.IsNaN(began) && rig.Door.Openness > 0f) began = t;
                if (float.IsNaN(full) && rig.Door.Openness >= 1f) { full = t; fullAt = at; }
            }
            Assert.That(seen.Count, Is.EqualTo(rig.Door.Frames.Count), "every open picture shows on the way");
            Assert.That(full - began, Is.InRange(0.33f, 0.52f), "the swing takes about 0.35-0.5 s at walking pace");
            Assert.That(fullAt, Is.GreaterThanOrEqualTo(rig.Door.Def.SweepOutMetres), "fully open before she reaches the doorway");
        }

        [Test]
        public void ASprintingPlayer_NeverMeetsAShutLeaf()
        {
            // The fastest the player goes on foot (sprint 5.5 m/s, with the fastest walking trait's lift on top) still
            // finds the door wide open at the threshold.
            using var rig = new Rig();
            float crossed = rig.Walk(rig.Player, 4f, -1.5f, 6.6f);
            Assert.That(crossed, Is.EqualTo(1f).Within(1e-3f), "wide open as he crosses at a sprint");
        }

        [Test]
        public void TheDoorwaysGlow_IsFlatBands_OnTheLeafAlone()
        {
            using var rig = new Rig();
            var shell = rig.Go.GetComponent<SpriteRenderer>();
            VillagerRoutine v = rig.Walker(0f);
            rig.Wait(1f);
            Assert.That(rig.Door.Leaf.enabled, Is.True);
            var block = new MaterialPropertyBlock();
            rig.Door.Leaf.GetPropertyBlock(block);
            Assert.That(block.HasVector(GlowUnevenness.Property), Is.True, "the leaf carries its own glow unevenness");
            Assert.That(GlowUnevenness.Read(rig.Door.Leaf), Is.EqualTo(rig.Door.Def.GlowUnevenness));
            Assert.That(rig.Door.Def.GlowUnevenness, Is.EqualTo(0f), "the tavern's doorway glows in flat bands");
            var shellBlock = new MaterialPropertyBlock();
            shell.GetPropertyBlock(shellBlock);
            Assert.That(shellBlock.HasVector(GlowUnevenness.Property), Is.False, "the shell's windows keep the published look");        }

        [Test]
        public void TheLeaf_CastsNoSunShadowOfItsOwn()
        {
            // The open door is part of the building's picture: the building's own shadow is its shadow. Given a sun
            // caster of its own by the installer (SunCasterInstaller), its sheared copy drew one order under it, over
            // the step, as a dark doorway-wide box by day for as long as the door stood open.
            using var rig = new Rig();
            var rules = Resources.Load<HiddenHarbours.Art.SunCasterRules>(nameof(HiddenHarbours.Art.SunCasterRules));
            Assert.That(rules, Is.Not.Null);
            VillagerRoutine v = rig.Walker(0f);
            rig.Wait(1f);
            Assert.That(rig.Door.Leaf.enabled, Is.True, "open, the leaf drawn");
            Assert.That(rules.IsExcludedObject(rig.Door.Leaf), Is.True, "the sun-caster rules name the leaf");
            Assert.That(rules.Qualifies(rig.Door.Leaf, out _), Is.False, "so the installer never gives it a caster");
            Assert.That(rig.Door.Leaf.GetComponent<HiddenHarbours.Art.SpriteShadow>(), Is.Null);
        }

        [Test]
        public void TavernHoldsForThreeWalkersASecondApart()
        {
            using var rig = new Rig();
            var walker = rig.Walker(0f);
            rig.Wait(1f);
            for (int gap = 0; gap < 2; gap++)
            {
                walker.transform.position = rig.Out(40f);
                for (int frame = 0; frame < 60; frame++)
                {
                    rig.Door.Tick(Dt);
                    Assert.AreEqual(1f, rig.Door.Openness, "the leaf dipped between walkers");
                }
                walker = rig.Walker(0f);
                rig.Door.Tick(Dt);
            }
            walker.transform.position = rig.Out(40f);
            rig.Wait(3f);
            Assert.AreEqual(0f, rig.Door.Openness);
        }

        [Test]
        public void TheLightThroughIt_IsOnOnlyWhileItIsOpen()
        {
            using var rig = new Rig();
            GameObject spill = rig.Door.Spill;
            Assert.That(spill, Is.Not.Null);
            Assert.That(spill.name, Is.EqualTo(StPetersTavernDoor.SpillLightName));
            var lamps = rig.Go.GetComponent<TavernLamps>();
            Assert.That(lamps.LitObjects, Does.Contain(spill.transform.parent.gameObject), "switched with the lamps");
            Assert.That(lamps.GlowsWithShell, Does.Contain(rig.Door.Leaf), "its doorway glows with the shell's ground floor");
            rig.Door.Tick(Dt);
            Assert.That(spill.activeSelf, Is.False, "dark while shut");
            VillagerRoutine v = rig.Walker(0f);
            rig.Door.Tick(Dt);
            Assert.IsTrue(spill.activeSelf, "light spills from the first motion");
            rig.Wait(1f);
            Assert.That(spill.activeSelf, Is.True, "on while open");
            v.transform.position = rig.Out(40f);
            rig.Wait(3f);
            Assert.That(spill.activeSelf, Is.False, "off again once shut");
        }
    }
}
