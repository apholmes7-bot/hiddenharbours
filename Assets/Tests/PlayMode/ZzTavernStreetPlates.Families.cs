using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The St Peters households, batch 1, in play.</b> An evidence run only, by name, into <c>HH_MEDIA_DIR</c>, on the
    /// tavern street's harness (the save is never written). Each household at home in the morning and the evening at the
    /// game lens, the households out in the village by day and in the evening, and a sheet of each new person parked
    /// beside the villagers whose body or face they share.
    /// </summary>
    public partial class ZzTavernStreetPlates
    {
        /// <summary>Each house: its name, where the lens sits, the morning and evening hours its people are on the step.</summary>
        static readonly (string name, Vector2 cam, float morning, float evening)[] Households =
        {
            ("cream-saltbox-gillis", new Vector2(28.5f, 32.5f), 6.75f, 19.75f),
            ("white-gable-landry", new Vector2(53f, 32f), 6.75f, 19.75f),
            ("harbour-gable-macneil-chiasson", new Vector2(-6.25f, 43f), 6.1f, 20.25f),
            ("farmhouse-poirier", new Vector2(17f, 22f), 7.5f, 17.5f),
            ("store-comeau", new Vector2(2.5f, 31f), 6.75f, 14.75f),
        };

        /// <summary>Out in the village: the wharf stage in the morning, the west garden, the green and the tavern.</summary>
        static readonly (string name, Vector2 cam, float hour)[] Village =
        {
            ("wharf-stage", new Vector2(195f, 5.5f), 9f),
            ("west-garden", new Vector2(-12f, 18.5f), 10.75f),
            ("store-noon", new Vector2(2.5f, 31f), 12.4f),
            ("green-evening", new Vector2(1.5f, 7f), 19.5f),
            ("tavern-front-evening", new Vector2(-7.25f, 7f), 20.6f),
        };

        /// <summary>Each new person and the villagers in this scene who share their body or face.</summary>
        static readonly (string who, string[] alike)[] LookAlikes =
        {
            ("FernandComeau", new[] { "AngusGillis", "AlbanDoucet" }),
            ("RaymondPoirier", new[] { "PaulLandry", "ReneChiasson" }),
            ("GiselePoirier", new[] { "MargueriteLeBlanc", "TheresaGillis", "OdileMarchand" }),
            ("MoniqueLandry", new[] { "TheresaGillis", "RoseMacIsaac" }),
            ("DougieMacNeil", new[] { "JuniorPoirier", "BasilSamson" }),
        };

        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_Families_AtHome_InTheVillage_AndLookAlikes()
        {
            yield return Begin();
            foreach (var (name, cam, morning, evening) in Households)
                foreach (float h in new[] { morning, evening })
                {
                    yield return Frame(cam, h, new Vector2(60f, 30f), true);
                    yield return Settle();
                    string png = $"home-{name}_{Tag(h)}_{_tag}.png";
                    SaveFrame(Path.Combine(_dir, png));
                    Note($"{png}: view {ViewRect()}; in view {WhoIsInView()}");
                }
            foreach (var (name, cam, h) in Village)
            {
                yield return Frame(cam, h, new Vector2(60f, 30f), true);
                yield return Settle();
                string png = $"village-{name}_{Tag(h)}_{_tag}.png";
                SaveFrame(Path.Combine(_dir, png));
                Note($"{png}: view {ViewRect()}; in view {WhoIsInView()}");
            }

            // The look-alike sheet: one row per new person, parked on open ground on the green's south side at 13:00,
            // the person first and the villagers who share a body or face beside them, half the game lens.
            var people = new Dictionary<string, GameObject>();
            foreach (IsoCharacterSprite s in Object.FindObjectsByType<IsoCharacterSprite>(FindObjectsSortMode.None))
                if (!people.ContainsKey(s.gameObject.name)) people[s.gameObject.name] = s.gameObject;
            Vector2 origin = new Vector2(-1.5f, 1.5f);
            int row = 0;
            foreach (var (who, alike) in LookAlikes)
            {
                var line = new List<string> { who };
                line.AddRange(alike);
                yield return Frame(origin + new Vector2(1.6f, 0.3f), 13f, new Vector2(60f, 30f), true);
                yield return Camera(origin + new Vector2(1.6f, 0.3f), GameLens * 0.4f);
                var parked = new List<(VillagerRoutine r, GameObject go, Vector3 was)>();
                for (int i = 0; i < line.Count; i++)
                {
                    if (!people.TryGetValue(line[i], out GameObject go)) { Note($"sheet {who}: {line[i]} is not in this scene"); continue; }
                    VillagerRoutine r = go.GetComponent<VillagerRoutine>();
                    if (r != null) r.enabled = false;
                    parked.Add((r, go, go.transform.position));
                }
                for (int f = 0; f < 30; f++)
                {
                    int k = 0;
                    foreach (var (r, go, _) in parked)
                    {
                        Vector2 at = origin + new Vector2(1.1f * k++, 0f);
                        go.transform.position = new Vector3(at.x, at.y, go.transform.position.z);
                        foreach (Renderer rr in go.GetComponentsInChildren<Renderer>(true)) rr.enabled = true;
                    }
                    yield return null;
                    ForceHidden();
                }
                string png = $"lookalikes-{row++}-{who}_{_tag}.png";
                SaveFrame(Path.Combine(_dir, png));
                Note($"{png}: left to right {string.Join(", ", line)}");
                foreach (var (r, go, was) in parked)
                {
                    go.transform.position = was;
                    if (r != null) r.enabled = true;
                }
            }
            Flush();
        }
    }
}
