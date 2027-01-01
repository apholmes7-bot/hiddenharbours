using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>One of the player's boats, lying where he is not using her.</b> The game has one boat he can board and
    /// sail; this is the drawing of any other, by the same path that draws that one, with everything that lies in
    /// and on her: her hold's catch, what stands on her deck, her ice. When he comes back to her the two change
    /// places (<c>PlayerBoats</c>), so nothing of hers is lost and nothing is seen to move.
    ///
    /// <para>What is kept over a save: the deck's things under her own deck key, as they are for the boat in use,
    /// the catch in the general storage list under <see cref="HoldKeyOf"/>, and the ice in a row of her own
    /// (<see cref="DeckIceBox"/>), as the boat in use has.</para>
    /// </summary>
    public sealed class LaidUpBoat : MonoBehaviour
    {
        /// <summary>The storage key her hold's catch is saved under while she is not in use.</summary>
        public static string HoldKeyOf(string boatId) => StorageIds.Prefix + "boat_at_rest." + boatId;

        /// <summary>The boat drawn here.</summary>
        public BoatHullDef Hull { get; private set; }

        /// <summary>False while she only lies here to be sold: nothing of the player's is aboard her.</summary>
        public bool IsHis { get; private set; }

        /// <summary>Her hold, or null while she is not his.</summary>
        public ShipHold Hold { get; private set; }

        /// <summary>What stands on her deck.</summary>
        public DeckSetDownHost Deck { get; private set; }

        /// <summary>Her outline on the water.</summary>
        public HullPresence Presence { get; private set; }

        private BoatMooring _line;
        private BoatAnchor _anchor;

        /// <summary>Draw <paramref name="hull"/> lying as <paramref name="place"/> says. <paramref name="outline"/>
        /// is the solid shape of the boat in use, which she takes over; null leaves her without one.</summary>
        public static LaidUpBoat Stand(BoatHullDef hull, BoatPlaceDto place, float depthZ = 0f, CapsuleCollider2D outline = null)
        {
            var go = new GameObject("LaidUp_" + hull.Id);
            go.transform.SetPositionAndRotation(new Vector3(place.X, place.Y, depthZ), Quaternion.Euler(0f, 0f, -place.Heading));
            var boat = go.AddComponent<LaidUpBoat>();
            boat.Hull = hull;
            BoatHullSkinner.ApplyHull(go, null, hull, boat: null, new BoatHullSkinner.Options { OarsAtRest = true });
            if (go.TryGetComponent(out BoatWaveMotion motion)) motion.RideAs(hull);
            LayOars(go);
            // She keeps her cleats for the line she lies to, but off the list: nobody makes another fast to her.
            var cleats = go.GetComponent<BoatCleats>();
            if (cleats != null) cleats.enabled = false;
            boat.Presence = HullPresence.Install(go, hull);
            var ride = go.GetComponent<HullTideRide>();
            if (ride != null) ride.Configure(ride.BakedWaterlineElevation, hull.DraughtMeters);
            boat.Deck = DeckSetDownHost.EnsureOn(go);
            boat.Deck.ConfigureDeckKey(hull.Id);
            boat.LieStill(place, outline);
            return boat;
        }

        // Solid as the boat in use is, held by nothing that could move her, and drawn with her line or her anchor.
        // Neither of those runs: no wind, swing or parting line reaches a boat nobody is using.
        private void LieStill(BoatPlaceDto place, CapsuleCollider2D outline)
        {
            var body = GetComponent<Rigidbody2D>();
            if (body == null) body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            if (outline != null)
            {
                gameObject.layer = outline.gameObject.layer;
                var mine = gameObject.AddComponent<CapsuleCollider2D>();
                mine.direction = outline.direction;
                mine.size = outline.size;
                mine.offset = outline.offset;
                mine.sharedMaterial = outline.sharedMaterial;
                mine.isTrigger = outline.isTrigger;
            }
            _line = gameObject.AddComponent<BoatMooring>();
            _line.enabled = false;
            _anchor = gameObject.AddComponent<BoatAnchor>();
            _anchor.enabled = false;
            _line.RestoreLie(place);
            _anchor.RestoreLie(place);
        }

        private void LateUpdate()
        {
            if (_line != null && _line.HasLineOut) _line.RedrawLine();
            if (_anchor != null && _anchor.IsDown) _anchor.RedrawLine();
        }

        /// <summary>She is the player's: from here on she keeps his things.</summary>
        public void MakeHis()
        {
            if (IsHis) return;
            IsHis = true;
            Hold = gameObject.AddComponent<ShipHold>();
            Hold.LayUp(HoldKeyOf(Hull.Id), Hull);
        }

        /// <summary>Put back aboard her what the save says lay there.</summary>
        public void RestoreFromSave(SaveData save)
        {
            if (!IsHis || save == null) return;
            Deck.RestoreFromSave(save);
            Hold.RestoreLaidUp(save);
            ShowHold(gameObject);
        }

        /// <summary>Everything in and on <paramref name="from"/> goes to <paramref name="to"/>, place by place.
        /// Both must already be drawn as the same boat.</summary>
        public static void MoveThings(GameObject from, GameObject to)
        {
            var fromDeck = from.GetComponent<DeckSetDownHost>();
            if (fromDeck != null) fromDeck.HandAllTo(DeckSetDownHost.EnsureOn(to));

            var fromHold = from.GetComponent<ShipHold>();
            var toHold = to.GetComponent<ShipHold>();
            if (fromHold != null && toHold != null)
            {
                var catchAboard = new List<CatchItem>(toHold.Items);
                catchAboard.AddRange(fromHold.Items);
                fromHold.Clear();
                toHold.ReplaceAll(catchAboard);
            }

            var fromIce = from.GetComponent<DeckIceBox>();
            var toIce = to.GetComponent<DeckIceBox>();
            if (toIce != null) toIce.TakeOver(fromIce);
            if (to.TryGetComponent(out BoatWaveMotion sea)) sea.TakeOver(from.GetComponent<BoatWaveMotion>());
            LayOars(to);
            ShowHold(from);
            ShowHold(to);
        }

        /// <summary>Nobody has just let go of her oars: they are drawn at rest at once, with no swing.</summary>
        public static void LayOars(GameObject boat)
        {
            if (boat.TryGetComponent(out DoryOarMeshLayer oars)) oars.LieAtRest();
        }

        private static void ShowHold(GameObject boat)
        {
            var tray = boat.GetComponent<DeckContainerPresenter>();
            if (tray != null) tray.Refresh();
        }
    }
}
