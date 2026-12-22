using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class NpcPotBoatsPlayTests
    {
        void EnableSkipperMeshes()
        {
            Assert.IsNotNull(CharacterFigurePresentation.Service);
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.MeshCast = true;
            config.MeshCastAshore = true;
            _spawned.Add(config);
            GameServices.Config = config;
        }

        CharacterFigurePresenter DeckFigure => _hull.GetComponentInChildren<CharacterFigurePresenter>(true);

        static void AssertMesh(CharacterFigurePresenter figure, string state, bool ashore)
        {
            Assert.IsNotNull(figure);
            Assert.IsTrue(figure.DrawsInsteadOfSprite, figure.NotDrawingReason);
            Assert.IsTrue(figure.GetComponent<SpriteRenderer>().enabled);
            Assert.IsTrue(figure.GetComponent<SpriteRenderer>().forceRenderingOff);
            Assert.AreEqual(state, ashore ? figure.AshoreFigure.DrawnStateKey : figure.DrawnStateKey);
        }

        static void AssertDeckStancePose(CharacterFigurePresenter figure)
        {
            var hull = figure.Hull;
            var expected = new DeckStancePose(GameServices.Config.DeckStances, hull.RollDegrees,
                hull.RollPeakDegrees, hull.RollPhaseDegrees, figure.Stand.FigureDeckBearingDegrees, 1f);
            AssertMesh(figure, expected.State, false);
        }

        static void AssertSprite(CharacterFigurePresenter figure)
        {
            Assert.IsFalse(figure.DrawsInsteadOfSprite);
            var sprite = figure.GetComponent<SpriteRenderer>();
            Assert.IsTrue(sprite.enabled);
            Assert.IsFalse(sprite.forceRenderingOff);
            Assert.IsNotNull(sprite.sprite, "a fallback must have a real sprite to draw");
        }

        [UnityTest]
        public IEnumerator Landing_IsAMeshOnBothLadderLegsAndTheWharf_ThenReturnsAboard()
        {
            EnableSkipperMeshes();
            // Keep the fixture's working day, but give both presenters a winter reading.
            _clock.Season = Season.HardWinter;
            var coat = _hull.Owner.Skipper.WinterOutfit;
            Assert.IsNotNull(coat);
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            yield return At(_today.ReturnSeconds + 5.0);
            var plan = _boats.LandingOf(_def.Id);
            var walk = _boats.LandingWalkOf(_def.Id);
            var ashore = walk.FigureCharacter.GetComponent<CharacterFigurePresenter>();
            var aboard = DeckFigure;
            Assert.IsTrue(plan.HasLanding);
            Assert.AreSame(_hull.Owner.Skipper.Skin, walk.FigureCharacter.Visual.Skin);
            AssertDeckStancePose(aboard);

            double up = plan.StartSeconds + 2 * _def.DeckWalkSeconds + _def.CrateLiftSeconds + _def.CrateSetDownSeconds;
            yield return At(up - _def.CrateSetDownSeconds / 2);
            AssertMesh(aboard, "crateSetDown", false);
            Assert.AreSame(coat, aboard.Figure.Attire);
            double down = plan.EndSeconds - _def.DeckWalkSeconds - _def.LadderSeconds;
            foreach (double start in new[] { up, down })
            {
                foreach (double progress in new[] { 0.2, 0.5, 0.8 })
                {
                    double t = start + _def.LadderSeconds * progress;
                    yield return At(t);
                    var moment = plan.MomentAt(t);
                    Assert.IsTrue(moment.OnLadder);
                    Assert.AreSame(coat, ashore.AshoreFigure.Attire);
                    Assert.IsFalse(walk.InHands.enabled);
                    Assert.IsFalse(_boats.DeckOf(_def.Id).InHand.enabled);
                    Assert.AreEqual(start == up, walk.AtLadderTop.enabled);
                    if (start == up)
                    {
                        Assert.AreEqual(_def.LandingRoute[0].y, walk.AtLadderTop.transform.position.y, 0.001f);
                        Assert.Greater(walk.AtLadderTop.transform.position.x, _def.LandingRoute[0].x);
                    }
                    Assert.IsTrue(walk.IsAshore);
                    Assert.IsFalse(aboard.DrawsInsteadOfSprite, "only the ashore figure draws");
                    Assert.IsFalse(aboard.GetComponent<SpriteRenderer>().enabled);
                    // The leg: across from her rail to the ladder, a wait at its foot, the climb, the step off.
                    bool upward = moment.Step == NpcLandingStep.Climbing;
                    Assert.AreEqual(start == up, upward);
                    NpcLadderLeg leg = walk.LadderLeg();
                    NpcLadderLeg.Pose pose = leg.At(moment.Step01, upward);
                    Assert.AreEqual(pose.Climbing, walk.Climbing, $"progress {progress}: on the rungs");
                    if (pose.Climbing)
                    {
                        var expectedClip = upward ? CharacterClip.LadderUp : CharacterClip.LadderDown;
                        string key = CharacterClipStateMap.StateKeyFor(expectedClip);
                        AssertMesh(ashore, key, true);
                        Assert.IsTrue(walk.TryGetFigureClip(out var clip, out float clipProgress));
                        Assert.AreEqual(upward ? _def.LadderUpClip : CharacterClip.LadderDown, clip);
                        Assert.AreEqual(expectedClip, clip);
                        Assert.IsFalse(_def.LadderUpClipPlaysBackward);
                        int frames = walk.FigureCharacter.Visual.ClipFrameCount(clip);
                        double phase = System.Math.Floor(pose.Phase * frames + 1e-5) / frames;
                        Assert.That(clipProgress, Is.EqualTo(phase - System.Math.Floor(phase)).Within(0.0001f));
                        Assert.IsTrue(walk.FigureCharacter.Visual.Skin.TryGetClip(key, out var skinClip));
                        int expectedFrame = Mathf.Clamp(Mathf.FloorToInt(clipProgress * skinClip.FrameCount), 0, skinClip.FrameCount - 1);
                        Assert.AreEqual(expectedFrame, ashore.AshoreFigure.RequestedFrame);
                        // Her body rides the stair of the frame drawn: within one sheet frame of the plan's climb.
                        Vector2 climb = leg.ClimbAt(pose.Phase, upward);
                        Assert.That((walk.Position - climb).magnitude, Is.LessThan(leg.RungMetres));
                    }
                    else
                    {
                        Assert.IsFalse(walk.TryGetFigureClip(out _, out _), "off the rungs she walks or stands");
                        Assert.That((walk.Position - pose.Position).magnitude, Is.LessThan(0.01f));
                    }
                }
            }

            yield return At(up + _def.LadderSeconds + _def.CrateLiftSeconds / 2);
            AssertMesh(ashore, "crateLift", true);
            Assert.AreSame(coat, ashore.AshoreFigure.Attire);
            Assert.IsFalse(walk.AtLadderTop.enabled);
            Assert.IsTrue(walk.InHands.enabled);
            yield return At(up + _def.LadderSeconds + _def.CrateLiftSeconds + 1.0);
            AssertMesh(ashore, "carryCrateWalk", true);
            Assert.AreSame(coat, ashore.AshoreFigure.Attire);
            Assert.That(walk.FigureCharacter.Speed, Is.EqualTo(_def.LandingWalkSpeed).Within(0.001f));
            Assert.IsTrue(walk.InHands.enabled);
            Assert.AreSame(NpcPotDeck.CrateFacing(_def, walk.FigureCharacter.HeadingDegrees), walk.InHands.sprite);
            Assert.AreEqual(1, walk.InHands.GetComponents<SpriteRenderer>().Length);
            Assert.IsNull(walk.InHands.GetComponent<MeshRenderer>());
            Assert.IsFalse(_boats.DeckOf(_def.Id).InHand.enabled);

            yield return At(plan.SoldAtSeconds - _def.SaleSeconds * 0.5);
            AssertMesh(ashore, CharacterSkinStateMap.Idle, true);
            Assert.AreEqual(0f, walk.FigureCharacter.Speed);
            Assert.IsFalse(walk.InHands.enabled);

            yield return At(plan.EndSeconds + 1.0);
            Assert.IsFalse(walk.IsAshore);
            Assert.IsFalse(ashore.DrawsInsteadOfSprite);
            AssertDeckStancePose(aboard);
        }

        [UnityTest]
        public IEnumerator Deck_WalksWithItsRouteVelocity_AndIdlesAtTheRailAndHelm()
        {
            EnableSkipperMeshes();
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            double moving = _today.GaffStart[0] + _def.GaffSeconds * 0.25;
            yield return At(moving);
            var deck = _boats.DeckOf(_def.Id);
            var figure = DeckFigure;
            var character = figure.Stand.FigureCharacter;
            Vector2 delta = deck.RailDeckMeters - deck.HelmDeckMeters;
            float expectedSpeed = delta.magnitude / (_def.GaffSeconds * 0.5f);
            AssertMesh(figure, CharacterSkinStateMap.Walk, false);
            Assert.That(character.Speed, Is.EqualTo(expectedSpeed).Within(0.001f));
            float heading = _today.PoseAt(moving).HeadingDegrees + NpcPotDay.Bearing(Vector2.zero, delta, 0f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(character.HeadingDegrees, heading)), Is.LessThan(0.01f));
            Assert.That((deck.StandDeckMeters - (deck.HelmDeckMeters + deck.RailDeckMeters) * 0.5f).magnitude, Is.LessThan(0.01f));

            yield return At(_today.HaulStart[0] + 1.0);
            AssertDeckStancePose(figure);
            Assert.AreEqual(0f, character.Speed);

            yield return At(_today.DepartSeconds + 30.0);
            AssertDeckStancePose(figure);
            Assert.AreEqual(0f, character.Speed, "hull travel is not a footstep");
            yield return At(moving);
            AssertMesh(figure, CharacterSkinStateMap.Walk, false);
            Assert.That(character.Speed, Is.EqualTo(expectedSpeed).Within(0.001f), "seeking back needs no previous frame");
        }

        [UnityTest]
        public IEnumerator Skipper_MissingSkinRestoresSprites_AshoreAndAboard()
        {
            EnableSkipperMeshes();
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            yield return At(_today.HaulStart[0] + 1.0);
            var deck = DeckFigure;
            AssertDeckStancePose(deck);
            var visual = Object.Instantiate(_hull.Owner.Skipper);
            _spawned.Add(visual);
            visual.Skin = null;
            deck.Stand.FigureCharacter.Configure(visual);
            yield return At(_today.HaulStart[0] + 1.0);
            AssertSprite(deck);

            var plan = _boats.LandingOf(_def.Id);
            var walk = _boats.LandingWalkOf(_def.Id);
            double onWharf = plan.StartSeconds + 2 * _def.DeckWalkSeconds + _def.CrateLiftSeconds + _def.CrateSetDownSeconds + _def.LadderSeconds + _def.CrateLiftSeconds + 1.0;
            yield return At(onWharf);
            var ashore = walk.FigureCharacter.GetComponent<CharacterFigurePresenter>();
            AssertMesh(ashore, "carryCrateWalk", true);
            walk.FigureCharacter.Configure(visual);
            yield return At(onWharf);
            AssertSprite(ashore);
            Assert.IsFalse(deck.DrawsInsteadOfSprite);
        }

        [UnityTest]
        public IEnumerator Skipper_MissingWalkClipKeepsTheWalkingSprite_WithoutAnIdleMesh()
        {
            EnableSkipperMeshes();
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            var visual = Object.Instantiate(_hull.Owner.Skipper);
            var skin = Object.Instantiate(visual.Skin);
            _spawned.Add(visual);
            _spawned.Add(skin);
            skin.Clips = skin.Clips.Where(clip => clip.StateKey != CharacterSkinStateMap.Walk && clip.StateKey != "carryCrateWalk").ToArray();
            Assert.IsTrue(skin.IsUsable());
            Assert.IsTrue(skin.TryGetClip(CharacterSkinStateMap.Idle, out _), "idle is present but must not replace walking");
            visual.Skin = skin;
            DeckFigure.Stand.FigureCharacter.Configure(visual);
            yield return At(_today.GaffStart[0] + _def.GaffSeconds * 0.25);
            AssertSprite(DeckFigure);
            Assert.AreEqual(CharacterGait.Walk, DeckFigure.Stand.FigureCharacter.Gait);
            var plan = _boats.LandingOf(_def.Id);
            var walk = _boats.LandingWalkOf(_def.Id);
            walk.FigureCharacter.Configure(visual);
            yield return At(plan.StartSeconds + 2 * _def.DeckWalkSeconds + _def.CrateLiftSeconds + _def.CrateSetDownSeconds + _def.LadderSeconds + _def.CrateLiftSeconds + 1.0);
            AssertSprite(walk.FigureCharacter.GetComponent<CharacterFigurePresenter>());
            Assert.AreEqual(CharacterGait.Walk, walk.FigureCharacter.Gait);
        }

        [UnityTest]
        public IEnumerator Skipper_MissingIdleAndLadderClipsRestoreSprites_ThenRecover()
        {
            EnableSkipperMeshes();
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            var visual = Object.Instantiate(_hull.Owner.Skipper);
            var skin = Object.Instantiate(visual.Skin);
            _spawned.Add(visual);
            _spawned.Add(skin);
            skin.Clips = skin.Clips.Where(clip => clip.StateKey != CharacterSkinStateMap.Idle &&
                                                 clip.StateKey != CharacterClipStateMap.LadderUp).ToArray();
            Assert.IsTrue(skin.IsUsable(), "remove clips without poisoning the rest of the skin");
            visual.Skin = skin;
            DeckFigure.Stand.FigureCharacter.Configure(visual);
            yield return At(_today.HaulStart[0] + 1.0);
            AssertSprite(DeckFigure);
            var walk = _boats.LandingWalkOf(_def.Id);
            walk.FigureCharacter.Configure(visual);
            var plan = _boats.LandingOf(_def.Id);
            double ladder = plan.StartSeconds + 2 * _def.DeckWalkSeconds + _def.CrateLiftSeconds + _def.CrateSetDownSeconds + _def.LadderSeconds * 0.5;
            yield return At(ladder);
            var ashore = walk.FigureCharacter.GetComponent<CharacterFigurePresenter>();
            AssertSprite(ashore);
            walk.FigureCharacter.Configure(_hull.Owner.Skipper);
            yield return At(ladder);
            AssertMesh(ashore, CharacterClipStateMap.LadderUp, true);
        }
    }
}
