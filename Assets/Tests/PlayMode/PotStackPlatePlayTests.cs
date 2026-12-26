using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Plates of pot stacks, shown by the test alone (no gameplay draws a stack yet): a block five high on the St
    /// Peters wharf beside the player for scale; a fully loaded Inshore (St Peters), Standard and Cape Islander
    /// (Nine Mile Creek) deck at two headings by day and at sunset; a half-set deck; and the far block. Each deck's
    /// load is one merged mesh bolted to her hull as one fitting. GPU only; CI skips it. Crops land under the
    /// temporary cache path (pot-stacks/) and are never committed.
    /// </summary>
    public sealed class PotStackPlatePlayTests
    {
        private const string PlateDir = "pot-stacks";
        private const float SunsetHour = 19.25f;
        private const float NoonHour = 12f;
        private const float SecondHeadingTurn = 135f;
        private const float CropWidthMeters = 13f, CropHeightMeters = 9f;
        private const string Slot = "PotStackTest";
        private const string StowageFolder = "Assets/_Project/Data/Boats/DeckGear/PotStowage";

        private WharfNightStage _stage;
        private bool _autoBindWas;
        private readonly List<(MooredBoat hull, Quaternion was)> _turned = new List<(MooredBoat, Quaternion)>();
        private readonly List<GameObject> _hosts = new List<GameObject>();
        private readonly List<Object> _made = new List<Object>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            IHullMeshPresentationService service = HullMeshPresentation.Service;
            foreach (GameObject h in _hosts) if (h != null && service != null) service.DetachProp(h, Slot);
            _hosts.Clear();
            foreach ((MooredBoat hull, Quaternion was) in _turned) if (hull != null) hull.transform.rotation = was;
            _turned.Clear();
            foreach (Object o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _autoBindWas;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator StPeters_TheWharfBlockAndAnInshoreDeck()
        {
            PotStackDef pot = LoadStackDef();
            yield return Open("StPeters");

            // The block on the wharf, beside the player.
            var walk = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk, "no player walking in St Peters");
            Vector2 feet = walk.transform.position;
            Vector2 blockAt = feet + new Vector2(1.7f, 0.2f);
            GameObject block = WharfBlock(pot, blockAt);
            Debug.Log($"[{PlateDir}] player at {feet}, block at {blockAt}");

            MooredBoat hull = HullOf("owner.landry_monique");
            float h1 = hull.HeadingDegrees, h2 = h1 + SecondHeadingTurn;
            DeckLoad(hull, pot, out List<PotColumn> cols, out DeckPotStowageDef stowage);

            foreach ((string light, float hour) in new[] { ("day", NoonHour), ("sunset", SunsetHour) })
            {
                yield return _stage.SetNight(hour);
                yield return Frame(feet + new Vector2(0.8f, 0f));
                byte[] frame = _stage.Capture();
                SaveCrop($"wharf-{light}.png", frame, feet + new Vector2(0.8f, 0.6f), 7f, 5f);
                SaveCrop($"wharf-close-{light}.png", frame, blockAt + new Vector2(0f, 0.9f), 3.2f, 3.2f);

                int full = DeckPotPacker.Capacity(cols);
                Bolt(hull, pot, cols, DeckPotPacker.Fill(cols, stowage.HaulerLocalMeters, full), far: false, $"inshore-full-{light}");
                foreach ((string tag, float heading) in new[] { ("h1", h1), ("h2", h2) })
                {
                    Turn(hull, heading);
                    yield return Frame(hull.transform.position);
                    SaveCrop($"inshore-full-{tag}-{light}.png", _stage.Capture(), hull.transform.position, CropWidthMeters, CropHeightMeters);
                }
                if (light == "day")
                {
                    Bolt(hull, pot, cols, DeckPotPacker.Fill(cols, stowage.HaulerLocalMeters, full / 2), far: false, "inshore-half");
                    Turn(hull, h1);
                    yield return Frame(hull.transform.position);
                    SaveCrop("inshore-half-h1-day.png", _stage.Capture(), hull.transform.position, CropWidthMeters, CropHeightMeters);
                }
                Turn(hull, h1);
            }
            Assert.IsNotNull(block);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator NineMileCreek_AStandardAndACapeIslanderDeck()
        {
            PotStackDef pot = LoadStackDef();
            yield return Open("NineMileCreek");
            foreach ((string owner, string tag) in new[] { ("owner.arsenault_leo", "standard"), ("owner.gallant_marie", "cape") })
            {
                MooredBoat hull = HullOf(owner);
                float h1 = hull.HeadingDegrees, h2 = h1 + SecondHeadingTurn;
                DeckLoad(hull, pot, out List<PotColumn> cols, out DeckPotStowageDef stowage);
                int full = DeckPotPacker.Capacity(cols);
                foreach ((string light, float hour) in new[] { ("day", NoonHour), ("sunset", SunsetHour) })
                {
                    yield return _stage.SetNight(hour);
                    Bolt(hull, pot, cols, DeckPotPacker.Fill(cols, stowage.HaulerLocalMeters, full), far: false, $"{tag}-full-{light}");
                    foreach ((string ht, float heading) in new[] { ("h1", h1), ("h2", h2) })
                    {
                        Turn(hull, heading);
                        yield return Frame(hull.transform.position);
                        SaveCrop($"{tag}-full-{ht}-{light}.png", _stage.Capture(), hull.transform.position, CropWidthMeters, CropHeightMeters);
                    }
                    if (light == "day" && tag == "standard")
                    {
                        Bolt(hull, pot, cols, DeckPotPacker.Fill(cols, stowage.HaulerLocalMeters, full), far: true, $"{tag}-far");
                        Turn(hull, h1);
                        yield return Frame(hull.transform.position);
                        SaveCrop($"{tag}-far-h1-day.png", _stage.Capture(), hull.transform.position, CropWidthMeters, CropHeightMeters);
                    }
                    Turn(hull, h1);
                }
                IHullMeshPresentationService service = HullMeshPresentation.Service;
                GameObject host = HostOf(hull);
                if (service != null && host != null) service.DetachProp(host, Slot);
            }
        }

        /// <summary>The Cape's full deck from four sides by day: as she was loaded through her engine casing, and as now.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator NineMileCreek_TheCapesFullDeck_BeforeAndNow()
        {
            PotStackDef pot = LoadStackDef();
            yield return Open("NineMileCreek");
            MooredBoat hull = HullOf("owner.gallant_marie");
            float berth = hull.HeadingDegrees;
            DeckLoad(hull, pot, out List<PotColumn> now, out DeckPotStowageDef stowage);
            BoatDeckDef uncased = Object.Instantiate(hull.Visual.Deck);
            _made.Add(uncased);
            uncased.Casings = System.Array.Empty<DeckCasing>();
            List<PotColumn> before = DeckPotPacker.Pack(uncased, stowage, pot);
            foreach ((string tag, List<PotColumn> cols) in new[] { ("before", before), ("now", now) })
            {
                int full = DeckPotPacker.Capacity(cols);
                Bolt(hull, pot, cols, DeckPotPacker.Fill(cols, stowage.HaulerLocalMeters, full), far: false, $"cape-{tag}");
                foreach (float heading in new[] { 0f, 90f, 180f, 270f })
                {
                    Turn(hull, heading);
                    yield return Frame(hull.transform.position);
                    SaveCrop($"cape-{tag}-{heading:000}.png", _stage.Capture(), hull.transform.position, 15f, 15f);
                }
            }
            // The lid stack by itself, so the casing under it is seen, and an empty deck beside it.
            var lid = now.FindAll(c => c.OnLid);
            Assert.AreEqual(1, lid.Count);
            Bolt(hull, pot, lid, new[] { lid[0].MaxTiers }, far: false, "cape-lid");
            foreach (float heading in new[] { 0f, 90f, 270f })
            {
                Turn(hull, heading);
                yield return Frame(hull.transform.position);
                SaveCrop($"cape-lid-{heading:000}.png", _stage.Capture(), hull.transform.position, 6f, 5f);
            }
            Turn(hull, berth);
            HullMeshPresentation.Service.DetachProp(HostOf(hull), Slot);
        }

        // ---- staging --------------------------------------------------------------------------------------

        private IEnumerator Open(string scene)
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            Debug.Log($"[{PlateDir}] save in use: {SaveStore.ActivePath}");
            _autoBindWas = NpcPotBoats.AutoBind;
            NpcPotBoats.AutoBind = false;   // her boat stays at her berth, where the test turns her
            _stage = new WharfNightStage(scene, PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(NoonHour);
        }

        private IEnumerator Frame(Vector2 at)
        {
            if (_stage.Camera == null) yield return _stage.FrameOn(at);
            else yield return _stage.ReFrameOn(at);
            for (int i = 0; i < 4; i++) yield return null;
        }

        private static PotStackDef LoadStackDef()
        {
#if UNITY_EDITOR
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<PotStackDef>("Assets/_Project/Data/Resources/Catalog/Boats/LobsterPotStack.asset");
            Assert.IsNotNull(def, "bake the deck gear: no pot stack def");
            Assert.IsTrue(def.HasMeshes(), "bake the deck gear: the pot stack def is missing a mesh");
            return def;
#else
            Assert.Ignore("editor only");
            return null;
#endif
        }

        private static DeckPotStowageDef StowageFor(BoatDeckDef deck)
        {
#if UNITY_EDITOR
            foreach (string g in UnityEditor.AssetDatabase.FindAssets("t:DeckPotStowageDef", new[] { StowageFolder }))
            {
                var s = UnityEditor.AssetDatabase.LoadAssetAtPath<DeckPotStowageDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(g));
                if (s != null && s.Deck == deck) return s;
            }
#endif
            return null;
        }

        private static MooredBoat HullOf(string ownerId)
        {
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == ownerId) return m;
            Assert.Fail($"the scene has no moored boat for {ownerId}");
            return null;
        }

        private static GameObject HostOf(MooredBoat hull)
        {
            IBoatHullPresenter p = BoatHullPresenterHost.Resolve(hull.gameObject);
            if (p == null || p.Visual == null || p.DeckOccupants == null || p.DeckOccupants.Capacity <= 0) return null;
            return p.Visual.gameObject;
        }

        private void DeckLoad(MooredBoat hull, PotStackDef pot, out List<PotColumn> cols, out DeckPotStowageDef stowage)
        {
            BoatDeckDef deck = hull.Visual != null ? hull.Visual.Deck : null;
            Assert.IsNotNull(deck, $"{hull.Owner.Id} has no deck");
            stowage = StowageFor(deck);
            Assert.IsNotNull(stowage, $"{deck.name} has no pot stowage");
            cols = DeckPotPacker.Pack(deck, stowage, pot);
            Debug.Log($"[{PlateDir}] {hull.Owner.Id} on {deck.name}: {cols.Count} stacks, {DeckPotPacker.Capacity(cols)} pots");
        }

        private void Turn(MooredBoat hull, float heading)
        {
            bool known = false;
            foreach ((MooredBoat h, Quaternion _) in _turned) known |= h == hull;
            if (!known) _turned.Add((hull, hull.transform.rotation));
            hull.transform.rotation = Quaternion.Euler(0f, 0f, -heading);
        }

        /// <summary>Her whole load as one merged mesh, bolted to her hull as one fitting.</summary>
        private void Bolt(MooredBoat hull, PotStackDef pot, List<PotColumn> cols, int[] tiers, bool far, string label)
        {
            GameObject host = HostOf(hull);
            Assert.IsNotNull(host, $"{hull.Owner.Id} is not a mesh hull here");
            IHullMeshPresentationService service = HullMeshPresentation.Service;
            Assert.IsNotNull(service, "no hull mesh service");
            PotStackMeshStats s;
            Mesh mesh = far ? PotStackMeshBuilder.BuildFar(pot, cols, tiers, out s)
                            : PotStackMeshBuilder.BuildNear(pot, cols, tiers, wet: false, rigged: true, out s);
            HullPropMeshDef def = PotStackMeshBuilder.CreateRuntimeDef(pot.PotMesh, mesh, "hullprop.pot_stack_plate");
            _made.Add(mesh);
            _made.Add(def);
            IHullPropRenderer r = service.AttachProp(host, def, Slot);
            Assert.IsNotNull(r, "the stack was refused as a fitting");
            r.Visible = true;
            if (!_hosts.Contains(host)) _hosts.Add(host);
            int renderers = 0;
            foreach (MeshRenderer mr in host.GetComponentsInChildren<MeshRenderer>(true))
                if (mr.GetComponent<MeshFilter>() != null && mr.GetComponent<MeshFilter>().sharedMesh == mesh) renderers++;
            Debug.Log($"[{PlateDir}] {label}: {s.Pots} pots in {s.Columns} stacks, {s.Triangles} tris ({s.TrianglesUnculled} unculled), " +
                      $"{s.Vertices} verts, {renderers} renderer(s) for the load");
        }

        /// <summary>A block of four stacks five high standing on the ground at <paramref name="at"/>, drawn by the same
        /// facet renderer the wharf's vehicles use and sorted by where it stands.</summary>
        private GameObject WharfBlock(PotStackDef pot, Vector2 at)
        {
            // Round ends to the camera: each pot's length runs north-south.
            Vector2 plan = new Vector2(pot.FootprintMeters.y, pot.FootprintMeters.x);
            var cols = new List<PotColumn>();
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++)
                    cols.Add(new PotColumn
                    {
                        BaseLocalMeters = new Vector3((i - 0.5f) * (plan.x + 0.04f), (j - 0.5f) * (plan.y + 0.04f), 0f),
                        AlongHull = true,
                        MaxTiers = pot.MaxTiersDeck,
                        Surface = DeckStackSurface.Deck,
                        HalfExtentsMeters = 0.5f * plan,
                    });
            GameObject go = NpcPotStacks.GroundBlock(pot, cols, new[] { 5, 5, 5, 5 }, at, "PotStackWharfBlock", _made, out PotStackMeshStats s);
            Assert.IsNotNull(go, "the wharf block was refused");
            Debug.Log($"[{PlateDir}] wharf block: {s.Pots} pots, {s.Triangles} tris ({s.TrianglesUnculled} unculled), {s.Vertices} verts");
            return go;
        }

        private void SaveCrop(string name, byte[] frame, Vector2 at, float wMeters, float hMeters)
        {
            Camera cam = _stage.Camera;
            int w = _stage.Width, h = _stage.Height;
            float ppm = h / (2f * cam.orthographicSize);
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(at.x, at.y, 0f));
            int cw = Mathf.Min(w, Mathf.RoundToInt(wMeters * ppm));
            int ch = Mathf.Min(h, Mathf.RoundToInt(hMeters * ppm));
            int x0 = Mathf.Clamp(Mathf.RoundToInt(vp.x * w) - cw / 2, 0, w - cw);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(vp.y * h) - ch / 2, 0, h - ch);
            var crop = new byte[cw * ch * 4];
            for (int y = 0; y < ch; y++)
                System.Array.Copy(frame, ((y0 + y) * w + x0) * 4, crop, y * cw * 4, cw * 4);
            var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(crop);
            tex.Apply();
            string dir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[{PlateDir}] crop written: {path} ({cw}x{ch}, {ppm:0.0} px/m)");
        }
    }
}
