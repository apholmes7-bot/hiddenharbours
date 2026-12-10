using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Plates of the player's own pot stacks at St Peters, driven through his real hands
    /// (<see cref="PotStackHands"/> on his <see cref="CarryHands"/>): he takes a pot off a stack into both arms and
    /// stacks it on his deck (empty, half, full), and builds a wharf stack pot by pot. The deck is a pot boat's
    /// (the Northumberland at Monique's berth, standing in for a boat of his own: his dory has no pot stowage);
    /// its load ledger weighs every pot he stacks, so she sits lower as he loads. GPU only; CI skips it.
    /// </summary>
    public sealed class PlayerPotStacksPlatePlayTests
    {
        private const string PlateDir = "player-pot-stacks";
        private const string Traps = "Assets/_Project/Data/Traps/";
        private const string Lobster = "trap.lobster";

        private WharfNightStage _stage;
        private bool _npcAutoWas, _autoWas;
        private PlayerPotStacksDef _def;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            PlayerPotStacks.State.Seed(null);
            PlayerPotStacksRuntime.End();
            if (_def != null) Object.Destroy(_def);
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _npcAutoWas;
            PlayerPotStacksRuntime.AutoBind = _autoWas;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator HeLoadsHisDeckPotByPot_EmptyHalfFull_AndSheSitsLower()
        {
            yield return Stage();
            PotStackHands hands = Hands();
            MooredBoat hull = Hull();
            PlayerDeckPotStack deck = MountDeck(hull);
            var source = new Loft(200);
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord(source.SpotId, Lobster, 200) });
            var ledger = hull.GetComponent<BoatLoadAboard>();
            Assert.IsNotNull(ledger, "her load ledger");
            int cap = deck.Capacity;
            Assert.Greater(cap, 0);
            Vector2 at = (Vector2)hull.transform.position + new Vector2(0f, 1.2f);
            foreach (int target in new[] { 0, cap / 2, cap })
            {
                while (deck.PotsAboard < target)
                {
                    Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(source), "a pot into his arms");
                    Assert.IsNotNull(hands.Carried, "carried");
                    Assert.IsTrue(HandSlots.NeedsBothHands(hands.Carried), "in both hands");
                    Assert.AreEqual(PotStackRefusal.None, hands.TryStackHeld(deck), $"pot {deck.PotsAboard + 1} aboard");
                }
                yield return null;
                yield return null;
                BoatLoadEffect e = ledger.Resolve();
                Debug.Log($"[{PlateDir}] deck {target}/{cap}: load {e.LoadKg:0} kg, speed x{e.SpeedFactor:0.000}, sink {e.SinkMeters:0.000} m");
                Assert.AreEqual(target, deck.PotsAboard);
                Assert.AreEqual(target * Trap().MassKg, e.LoadKg, 1e-2f, "every pot aboard weighs");
                yield return Frame(at);
                SaveCrop($"deck-{(target == 0 ? "0-empty" : target == cap ? "2-full" : "1-half")}.png", _stage.Capture(), at, 14f, 9f);
            }
            Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(source));
            Assert.AreEqual(PotStackRefusal.SpotFull, hands.TryStackHeld(deck), "a full deck takes no more");
            Assert.AreEqual(PotStackRefusal.None, hands.TryStackHeld(source), "back where it came from");
            Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(deck), "and he can take one back off his deck");
            Assert.AreEqual(cap - 1, deck.PotsAboard);
            Assert.AreEqual((cap - 1) * Trap().MassKg, ledger.Resolve().LoadKg, 1e-2f, "lighter by one pot");
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator HeBuildsAWharfStack_PotByPot()
        {
            yield return Stage();
            PotStackHands hands = Hands();
            var entry = new WharfPotStackSpotEntry
            {
                SpotId = "spot.plate_wharf",
                SceneName = "StPeters",
                Corner = new Vector2(209.9f, 3.87f),
                RowRunsToward = Vector2.left,
                RowsStepToward = Vector2.up,
                StacksPerRow = 8,
                Rows = 1,
                ReachMeters = 4f,
            };
            WharfPotStackSpot wharf = PlayerPotStacksRuntime.SpawnWharf(entry, NpcPotStacks.Pot, default);
            var view = wharf.GetComponent<PlayerPotStackPresenter>();
            var source = new Loft(60);
            PlayerPotStacks.State.Seed(new[] { new PotStackRecord(source.SpotId, Lobster, 60) });
            Assert.AreEqual(40, wharf.Capacity, "8 stacks of 5");
            Vector2 at = wharf.WorldPosition + new Vector2(0f, 0.6f);
            int frame = 0;
            foreach (int target in new[] { 3, 17, 40 })
            {
                while (PlayerPotStacks.State.CountAt(wharf.SpotId) < target)
                {
                    Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(source));
                    Assert.AreEqual(PotStackRefusal.None, hands.TryStackHeld(wharf));
                }
                if (target < 40)
                {
                    // He has the next one in his arms, standing at the stack.
                    Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(source));
                    hands.transform.position = wharf.WorldPosition + new Vector2(0.4f, -1.3f);
                }
                yield return null;
                yield return null;
                Assert.AreEqual(target, view.Shown, "drawn as counted");
                Debug.Log($"[{PlateDir}] wharf {target}/{wharf.Capacity}, carried {PlayerPotStacks.State.Carried}");
                yield return Frame(at);
                SaveCrop($"wharf-{frame++}-{target}.png", _stage.Capture(), at, 12f, 7f);
                if (target < 40) Assert.AreEqual(PotStackRefusal.None, hands.TryStackHeld(wharf));
            }
            Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(source));
            Assert.AreEqual(PotStackRefusal.SpotFull, hands.TryStackHeld(wharf));
            Assert.AreEqual(PotStackRefusal.None, hands.TryStackHeld(source));
            Assert.AreEqual(PotStackRefusal.None, hands.TryTakeOne(wharf), "and he can take one back off");
            Assert.AreEqual(39, PlayerPotStacks.State.CountAt(wharf.SpotId));
        }

        // ---- helpers --------------------------------------------------------------------------------------

        private IEnumerator Stage()
        {
            Assert.IsNotNull(NpcPotStacks.Pot, "bake the deck gear: no pot stack def in Resources");
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            Debug.Log($"[{PlateDir}] save in use: {SaveStore.ActivePath}");
            _npcAutoWas = NpcPotBoats.AutoBind;
            _autoWas = PlayerPotStacksRuntime.AutoBind;
            NpcPotBoats.AutoBind = false;
            PlayerPotStacksRuntime.AutoBind = false;
            _stage = new WharfNightStage("StPeters", PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(12f);
            PlayerPotStacksDef shipped = PlayerPotStacksRuntime.LoadDef();
            Assert.IsNotNull(shipped, "the player pot stacks data");
            _def = Object.Instantiate(shipped);
            PlayerPotStacksRuntime.Begin(_def);
        }

        private static PotStackHands Hands()
        {
            var carry = Object.FindFirstObjectByType<CarryHands>();
            Assert.IsNotNull(carry, "his hands");
            return PlayerPotStacksRuntime.EnsureHands(carry);
        }

        private static TrapDef Trap()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<TrapDef>(Traps + "LobsterTrap.asset");
#else
            return null;
#endif
        }

        private static MooredBoat Hull()
        {
#if UNITY_EDITOR
            var day = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(Traps + "StpLandryMoniquePotDay.asset");
#else
            NpcPotDayDef day = null;
#endif
            Assert.IsNotNull(day);
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == day.OwnerId) return m;
            Assert.Fail("no pot boat at her berth");
            return null;
        }

        private PlayerDeckPotStack MountDeck(MooredBoat hull)
        {
            BoatDeckDef deck = hull.Visual != null ? hull.Visual.Deck : null;
            Assert.IsNotNull(deck, "a deck with pot stowage");
            PlayerDeckPotStack stack = PlayerPotStacksRuntime.MountDeck(hull.gameObject, deck, hull.Owner.Boat, NpcPotStacks.Pot, Trap(), _def);
            Assert.IsNotNull(stack.Stowage);
            return stack;
        }

        /// <summary>Where the pots come from in the plates: a store nobody draws.</summary>
        private sealed class Loft : IPotStackSpot
        {
            public Loft(int capacity) { Capacity = capacity; }
            public string SpotId => "spot.plate_loft";
            public bool IsDeck => false;
            public int Capacity { get; }
            public Vector2 WorldPosition => Vector2.zero;
            public float ReachMeters => 0f;
            public bool IsLive => true;
        }

        private IEnumerator Frame(Vector2 at)
        {
            if (_stage.Camera == null) yield return _stage.FrameOn(at);
            else yield return _stage.ReFrameOn(at);
            for (int i = 0; i < 4; i++) yield return null;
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
