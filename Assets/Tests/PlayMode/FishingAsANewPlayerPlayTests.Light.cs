using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed partial class FishingAsANewPlayerPlayTests
    {
        private const string LightShader = "Assets/_Project/Art/Shaders/HiddenHarboursInteractAffordance.shader";

        // The same shader without the one line that hides the light where the thing is hidden.
        private static Shader LightAsItWas()
        {
            const string Line = "if (HHHiddenOnDeck(IN.positionCS.xy, _HHDeckOccluderId, _HHDeckOccluderIdTop)) discard;";
            string source = File.ReadAllText(LightShader);
            StringAssert.Contains(Line, source);
            source = source.Replace(Line, "").Replace("#include \"Include/DeckFront.hlsl\"", "")
                           .Replace("Shader \"HiddenHarbours/InteractAffordance\"", "Shader \"Hidden/Tests/LightAsItWas\"");
            Shader was = ShaderUtil.CreateShaderAsset(source, true);
            Assert.IsFalse(ShaderUtil.ShaderHasError(was), "the shader as it was does not compile");
            return was;
        }

        // One moment, drawn with the light as it was, as it is, and with none.
        private void LightThreeWays(SpriteRenderer light, Shader was, out Color32[] before, out Color32[] after, out Color32[] none)
        {
            Material now = light.sharedMaterial;
            var old = new Material(was);
            old.CopyPropertiesFromMaterial(now);
            Shot();
            after = Shot();
            light.sharedMaterial = old;
            before = Shot();
            light.forceRenderingOff = true;
            none = Shot();
            light.forceRenderingOff = false;
            light.sharedMaterial = now;
            Object.Destroy(old);
        }

        private void KeepPicture(string name, Color32[] picture)
        {
            var tex = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
            tex.SetPixels32(picture);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(_out, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        private static int Different(Color32[] a, Color32[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++) if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b) n++;
            return n;
        }

        /// <summary>The light on a thing he can touch: ashore as it always was, to the point; on a deck it is not drawn
        /// over him or over the side of the boat, by day and by night, in a dory and in a punt.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_TheLightOnTheBox_IsHiddenWhereTheBoxIs([Values("Dory", "Punt")] string hull)
        {
            yield return Begin(onTheSlip: false);
            if (_rt == null) Assert.Ignore("no graphics here");
            Shader was = LightAsItWas();
            _close = CloseMeters;
            SpriteRenderer light = Object.FindFirstObjectByType<InteractAffordancePresenter>().GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "Affordance_Lift");
            Color32[] before, after, none;

            SupplyLocker.Add(_save.Current, Ice, 1);
            CarriableSupplyBag bag = CarriableSupplyBag.Create(SupplyBagDef.Of(Ice), _player.position + new Vector3(0.6f, -0.1f));
            yield return Frames(10);
            Assert.AreEqual(bag.Id, InteractVerb.CurrentCandidateId, "the bag on the ground is offered");
            Assert.IsTrue(light.enabled);
            LightThreeWays(light, was, out before, out after, out none);
            Say($"ashore: the light is on {Different(after, none)} points; as it was and as it is differ in {Different(before, after)}");
            Assert.Greater(Different(after, none), 100, "it is lit");
            Assert.AreEqual(0, Different(before, after), "ashore nothing has changed");
            Object.Destroy(bag.gameObject);

            GameObject.Find("Dory").GetComponent<BoatController>().SetHull(AssetDatabase.LoadAssetAtPath<BoatHullDef>($"Assets/_Project/Data/Boats/{hull}.asset"));
            yield return Frames(20);
            yield return BoardHer();
            DeckIceBox box = _player.GetComponentInParent<DeckIceBox>();
            var deck = _player.GetComponent<DeckWalkController>();
            Vector2 stands = box.GetComponent<ShipHold>().Hull.DeckContainerOffset;
            foreach (float hour in new[] { 13f, 23f })
            {
                yield return AtHour(1, hour);
                int most = 0;
                // On this side of it and that: somewhere he stands before it.
                foreach (Vector2 from in new[] { new Vector2(0.25f, 0.1f), new Vector2(-0.25f, 0.1f), new Vector2(0f, 0.5f), new Vector2(0f, -0.5f) })
                {
                    deck.SnapToDeckLocal(stands + from);
                    yield return Frames(20);
                    if (InteractVerb.CurrentCandidateId != box.Id || !light.enabled) continue;
                    LightThreeWays(light, was, out before, out after, out none);
                    int gone = Different(before, after), lit = Different(after, none);
                    Say($"{hull} at {hour}:00 from {from}: the light was on {Different(before, none)} points, is on {lit}");
                    for (int i = 0; i < after.Length; i++)
                        Assert.IsTrue(after[i].Equals(none[i]) || after[i].Equals(before[i]), "the light is as it was, or not there");
                    if (gone <= most) continue;
                    most = gone;
                    Assert.Greater(lit, 100, "the box he sees is lit still");
                    KeepPicture($"light-{hull}-{hour:00}-before", before);
                    KeepPicture($"light-{hull}-{hour:00}-after", after);
                }
                Assert.Greater(most, 200, "he stood before the box, and the light lay over him");
            }
        }
    }
}
