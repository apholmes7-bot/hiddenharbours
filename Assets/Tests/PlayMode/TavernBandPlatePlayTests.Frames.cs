#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class TavernBandPlatePlayTests
    {
        // Add -tavernFramePairs <temporary Assets path to the pre-kitchen hubert_rig13.asset>
        // to -tavernBandPlates <dir>. Optionally add -tavernPart <name> to omit just that
        // part from the furnished room. No picture readback or file I/O in the sample loop.
        enum Part { All, Oven, Steam, Stage, Kitchen, Hubert, Board }

        IEnumerator FramePairs(string output, string skinPath, HiddenHarbours.Environment.GameClock clock,
                               Vector2 ground, double downbeat, TavernBandDef band)
        {
            const int pairs = 80, settle = 8, frames = 30;
            var part = (Part)Enum.Parse(typeof(Part), Arg("-tavernPart") ?? "All");
            var oldSkin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(skinPath);
            Assert.IsNotNull(oldSkin, skinPath);
            Assert.AreEqual(1200, _stage.Width);
            Assert.AreEqual(900, _stage.Height);
            var cam = _stage.Camera.transform;
            cam.position = new Vector3(ground.x, ground.y, cam.position.z);
            clock.SeekTo(downbeat);
            yield return new WaitForSecondsRealtime(2f);
            TickLight();

            var keeper = Array.Find(Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None),
                v => v.Routine && v.Routine.Id == "routine.hubert_gaudet");
            var visual = keeper.GetComponent<NpcFigureStand>().FigureCharacter.Visual;
            var currentSkin = visual.Skin;
            Assert.AreEqual(currentSkin.Id, oldSkin.Id);
            Assert.AreNotSame(currentSkin, oldSkin);
            var room = GameObject.Find("band platform").transform.parent;
            var lamps = room.GetComponentInParent<TavernLamps>();
            var boardField = typeof(TavernLamps).GetField("_musicBoard", BindingFlags.NonPublic | BindingFlags.Instance);
            var board = (GameObject)boardField.GetValue(lamps);
            var height = band.StageHeightMetres;
            var platform = room.Find("band platform").gameObject;
            var stove = Array.Find(room.GetComponentsInChildren<Transform>(true),
                t => t.name == "Stove" && t.localPosition.x > 0f).Find("Art").GetComponent<SpriteRenderer>();
            var oven = room.Find("kitchen range/oven glow").gameObject;
            var pot = room.Find("chowder pot");
            var steam = pot.GetComponent<ChimneySmoke>();
            string[] stools = { "stage stool west", "stage stool middle", "stage stool east" };
            string[] oldPictures = { "workbench", "tool shelf" };
            string[] kitchen = { "prep counter", "kitchen stores", "kitchen range", "chowder pot", "kettle" };
            Assert.IsTrue(board.activeInHierarchy && oven.activeInHierarchy && height > 0);
            Assert.IsFalse(stove.enabled);

            void Switch(bool on)
            {
                bool Show(Part piece) => on || (part != Part.All && part != piece);
                bool raised = Show(Part.Stage);
                band.StageHeightMetres = raised ? height : 0f;
                platform.SetActive(raised);
                foreach (var name in stools)
                {
                    room.Find(name).GetComponent<SpriteRenderer>().enabled = !raised;
                    room.Find(name + " chair").gameObject.SetActive(raised);
                }
                bool fitted = Show(Part.Kitchen);
                stove.enabled = !fitted;
                foreach (var name in oldPictures) room.Find(name).GetComponent<SpriteRenderer>().enabled = !fitted;
                // Keep oven and steam independently switchable even when omitting the kitchen pictures.
                foreach (var name in kitchen)
                {
                    var item = room.Find(name);
                    if (part == Part.Kitchen) item.GetComponent<SpriteRenderer>().forceRenderingOff = !fitted;
                    else item.gameObject.SetActive(fitted);
                }
                oven.SetActive(Show(Part.Oven));
                steam.enabled = Show(Part.Steam);
                if (!steam.enabled)
                    foreach (Transform puff in pot) puff.gameObject.SetActive(false);
                visual.Skin = Show(Part.Hubert) ? currentSkin : oldSkin;
                // The hourly check would otherwise turn the board back on.
                boardField.SetValue(lamps, Show(Part.Board) ? board : null);
                board.SetActive(Show(Part.Board));
            }

            var samples = new (float ms, long draws, long passes, long vertices)[pairs, 2, frames];
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            try
            {
                // Warm both paths, then alternate AB and BA. Seek through the same half-second
                // every time, including the same eight lead-in frames as the original budget probe.
                for (int pair = -1; pair < pairs; pair++)
                    for (int half = 0; half < 2; half++)
                    {
                        int state = (pair & 1) ^ half;
                        Switch(state == 1);
                        for (int i = -settle; i < frames; i++)
                        {
                            MusicClocks.Current = Elsewhere;
                            clock.SeekTo(downbeat + (i + settle) / 60d);
                            yield return null;
                            if (i < 0 || pair < 0) continue;
                            samples[pair, state, i] = (Time.unscaledDeltaTime * 1000f,
                                draws.Valid && draws.LastValue > 0 ? draws.LastValue : UnityStats.drawCalls,
                                passes.Valid && passes.LastValue > 0 ? passes.LastValue : UnityStats.setPassCalls,
                                vertices.Valid && vertices.LastValue > 0 ? vertices.LastValue : UnityStats.vertices);
                        }
                        Assert.AreEqual(state == 1 || (part != Part.All && part != Part.Board), board.activeInHierarchy);
                        Assert.AreEqual(state == 1 || (part != Part.All && part != Part.Kitchen), !stove.enabled);
                    }
            }
            finally { Switch(true); }

            using var file = new StreamWriter(Path.Combine(output, part + ".csv"));
            file.WriteLine("pair,on,frame,ms,draws,passes,vertices");
            for (int pair = 0; pair < pairs; pair++)
                for (int state = 0; state < 2; state++)
                    for (int i = 0; i < frames; i++)
                    {
                        var s = samples[pair, state, i];
                        file.WriteLine(FormattableString.Invariant($"{pair},{state},{i},{s.ms:F5},{s.draws},{s.passes},{s.vertices}"));
                    }
            Debug.Log($"[tavern-pairs] {part} {pairs} pairs, hour {clock.HourOfDay:F3}, camera {cam.position}, {_stage.Width}x{_stage.Height}");
        }
    }
}
#endif
