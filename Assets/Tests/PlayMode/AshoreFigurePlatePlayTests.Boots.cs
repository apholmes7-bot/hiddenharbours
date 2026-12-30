using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Environment;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// A working deck lies low: where the sea outside stood higher than the sole, it drew over the boots of
    /// whoever walked there, because the mask that keeps the sea out of a hull marked him as outside her. He is
    /// walked over each deck by the call the pot-hauling neighbours walk by, in a live sea, and shot with the sea
    /// and without it: the sea may not change a pixel of him.
    /// </summary>
    public partial class AshoreFigurePlatePlayTests
    {
        /// <summary>Low working decks, and one little open boat.</summary>
        static readonly string[] WalkedBoats =
            { "LobsterInshoreHardtopNewfoundland", "LobsterInshoreOpenFundy", "LobsterOffshoreHardtopNorthumberland", "CapeIslander", "Dory" };

        [UnityTest, Timeout(900000)]
        public IEnumerator Boots_TheSeaStaysOffWhoeverStandsAboard()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return Arrive(StPetersScene, 12f);
            yield return MakeTheSeaLive();
            var wrong = new List<string>();
            int stood = 0;
            EnvironmentService sea = Object.FindFirstObjectByType<EnvironmentService>();
            bool forced = sea.DevForceSeaState;
            float state = sea.DevSeaState01;
            try
            {
                foreach (string weather in new[] { "calm", "rough" })
                {
                    sea.DevForceSeaState = true;
                    sea.DevSeaState01 = weather == "calm" ? 0f : .6f;
                    Time.timeScale = 1f;
                    for (int f = 0; f < 240; f++) yield return null;
                    for (int b = 0; b < WalkedBoats.Length; b++)
                    {
                        yield return MoorForLight(WalkedBoats[b], b);
                        yield return WalkHerDecks(WalkedBoats[b], weather, (where, lost, his) =>
                        {
                            stood++;
                            if (lost > Mathf.Max(2, his / 100)) wrong.Add($"{weather}, {where}: the sea covers {lost} of his {his} pixels");
                        });
                    }
                }
            }
            finally
            {
                sea.DevForceSeaState = forced;
                sea.DevSeaState01 = state;
            }
            Assert.Greater(stood, 40, "he was hardly anywhere, so this shows nothing");
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>Three places along each deck of hers and two across, a moment of sea between them.</summary>
        IEnumerator WalkHerDecks(string key, string weather, System.Action<string, int, int> seen)
        {
            BoatDeckDef deck = _boat.Visual.Deck;
            if (deck == null || !deck.HasWalkableDeck()) yield break;
            yield return _stage.FrameOn((Vector2)_boat.transform.position, 900);
            _stage.Camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            foreach (DeckArea area in deck.Areas.Where(a => a.Kind == DeckAreaKind.Deck && a.Outline.Length > 2))
                foreach (float along in new[] { .08f, .5f, .92f })
                    foreach (float across in new[] { .25f, .75f })
                    {
                        float x0 = area.Outline.Min(p => p.x), x1 = area.Outline.Max(p => p.x);
                        float y0 = area.Outline.Min(p => p.y), y1 = area.Outline.Max(p => p.y);
                        int hint = 0;
                        Vector2 on = deck.ClampToWalkable(new Vector2(Mathf.Lerp(x0, x1, across), Mathf.Lerp(y0, y1, along)),
                                                          ref hint, out float height);
                        _boat.StandTheSkipperAt(new Vector3(on.x, on.y, height));
                        Time.timeScale = 1f;
                        for (int f = 0; f < 8; f++) yield return null;
                        IsoCharacterFigureRenderer man = CrewDrawn().FirstOrDefault();
                        if (man == null) continue;
                        if (along < .1f && across > .5f && height < 1.5f)
                            _stage.SavePlate($"boots-{key}-{weather}.png", _stage.Capture());
                        SeaOver(man, out int lost, out int his);
                        if (his >= 60) seen($"{key} {area.Id} at {on.x:0.0}, {on.y:0.0}, {height:0.00} up", lost, his);
                    }
        }

        void SeaOver(IsoCharacterFigureRenderer man, out int lost, out int his)
        {
            Renderer[] sea = Object.FindObjectsByType<DisplacedWaterSurface>(FindObjectsSortMode.None)
                .SelectMany(s => s.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
            Assert.IsNotEmpty(sea, "no live sea to test against");
            byte[] both = _stage.Capture();
            foreach (Renderer r in sea) r.forceRenderingOff = true;
            byte[] dry = _stage.Capture();
            man.Visible = false;
            byte[] gone = _stage.Capture();
            man.Visible = true;
            foreach (Renderer r in sea) r.forceRenderingOff = false;
            bool[] him = Erode(Changed(dry, gone), _stage.Width, _stage.Height, 1);
            his = Count(him);
            lost = Count(And(him, Changed(both, dry)));
        }
    }
}
