using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// Where a thing lands when he sets it down ashore: in front of him, the way he is drawn facing, on
    /// ground that will hold it. If that spot will not do, the spots round it are tried in a fixed order
    /// (a little to each side, then beside him, then where he stands, then behind), and only when none
    /// will do is the press refused, in words. Aboard a boat the deck decides, as before.
    ///
    /// <para><see cref="TryPlace(ICarriable)"/> still means "exactly where he stands"; the press goes through
    /// <see cref="TryPlaceAhead"/>.</para>
    /// </summary>
    public sealed partial class CarryHands
    {
        [Header("Setting down ashore (rule 6)")]
        [Tooltip("How far in front of his feet (m) a thing is set down. He shifts the last of it as he bends (HandActs, PalmMeters).")]
        [SerializeField, Min(0f)] private float _setDownAheadMeters = 0.6f;

        [Tooltip("How much room (m, radius) a thing needs clear of walls, posts and anything else solid.")]
        [SerializeField, Min(0f)] private float _setDownRoomMeters = 0.12f;

        [Tooltip("How far apart (m) two loose things must lie, so neither is on top of the other.")]
        [SerializeField, Min(0f)] private float _setDownApartMeters = 0.35f;

        [Tooltip("How far (m) from the middle of a doorway a thing must be.")]
        [SerializeField, Min(0f)] private float _setDownDoorwayMeters = 0.5f;

        [Tooltip("The biggest step up or down (m) between his feet and the spot: a wharf edge is not a place " +
                 "to set a bucket on the beach below.")]
        [SerializeField, Min(0f)] private float _setDownStepMeters = 0.6f;

        // Degrees off the way he faces, in the order they are tried. Where he stands comes before behind him.
        private readonly float[] _setDownTurns = { 0f, 45f, -45f, 90f, -90f, float.NaN, 135f, -135f, 180f };

        private readonly System.Collections.Generic.List<Collider2D> _setDownSolids = new System.Collections.Generic.List<Collider2D>();
        private readonly System.Collections.Generic.List<RaycastHit2D> _setDownWalls = new System.Collections.Generic.List<RaycastHit2D>();

        /// <summary>Set <paramref name="thing"/> down in front of him (or as near to that as will hold it).</summary>
        public CarryRefusal TryPlaceAhead(ICarriable thing)
        {
            if (TryDeckUnderfoot(out _, out _, out _)) return TryPlace(thing);
            if (_slots.SideOf(thing) == CarryHandSide.None) return CarryRefusal.NothingCarried;
            if (thing is CarriableTrap) return CarryRefusal.GoesOnAStack;   // his pot leaves his arms only by the stacks
            CarryRefusal refusal = TryFindSetDownSpot(out Vector2 spot);
            return refusal == CarryRefusal.None ? PlaceAshore(thing, spot) : refusal;
        }

        /// <summary>A thing that was not in his hands (he had set it down aboard) laid at <paramref name="spot"/>, as if
        /// he had put it there himself. The caller found the spot good.</summary>
        public void LayAshore(ICarriable thing, Transform home, Vector2 spot)
        {
            Transform parent = home != null && home.gameObject.activeInHierarchy ? home : null;
            thing.Transform.SetParent(parent, worldPositionStays: false);
            if (parent == null) LeaveInThisRegion(thing.Transform.gameObject);
            thing.Transform.position = spot;
            thing.OnPlaced();
            NoteSetDownAshore(thing, spot, 0f);
            if (thing is CarriableCatch fish) NoteCatchSetDown(fish, spot);
        }

        /// <summary>The spot a thing set down now would land on; the refusal says why there is none.</summary>
        public CarryRefusal TryFindSetDownSpot(out Vector2 spot)
        {
            Vector2 feet = transform.position;
            float standing = StandingAt(feet);
            CarryRefusal why = CarryRefusal.NoGround;
            if (!PalmIsDown(out float heading, out spot)) heading = DrawnHeadingDegrees;
            else if (SpotRefusal(feet, spot, standing, false) == CarryRefusal.None) return CarryRefusal.None;
            foreach (float turn in _setDownTurns)
            {
                bool underfoot = float.IsNaN(turn);
                spot = underfoot ? feet : feet + CompassDirection(heading + turn) * _setDownAheadMeters;
                CarryRefusal here = SpotRefusal(feet, spot, standing, underfoot);
                if (here == CarryRefusal.None) return CarryRefusal.None;
                if (here != CarryRefusal.NoGround) why = here;
            }
            spot = feet;
            return why;
        }

        /// <summary>The same aboard, on the floor he stands on: ahead of him or as near to that as the deck allows.</summary>
        private DeckSetDownRefusal TryFindDeckSpot(IDeckSetDown deck, Vector3 feetRigLocal, out Vector3 spot)
        {
            spot = feetRigLocal;
            if (deck == null) return DeckSetDownRefusal.NoDeck;
            Vector2 feet = transform.position;
            if (!PalmIsDown(out float heading, out Vector2 under)) heading = DrawnHeadingDegrees;
            else if (deck.CanPlace(_deckWalk.ToDeck(under), out spot) == DeckSetDownRefusal.None) return DeckSetDownRefusal.None;
            foreach (float turn in _setDownTurns)
            {
                Vector2 at = float.IsNaN(turn) ? feet
                    : feet + Vector2.Scale(CompassDirection(heading + turn), new Vector2(1f, IsoGround.GroundDepthScale)) * _setDownAheadMeters;
                if (deck.CanPlace(_deckWalk.ToDeck(at), out spot) == DeckSetDownRefusal.None) return DeckSetDownRefusal.None;
            }
            return deck.CanPlace(feetRigLocal, out spot);
        }

        private static Vector2 CompassDirection(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        private CarryRefusal SpotRefusal(Vector2 feet, Vector2 spot, float standing, bool underfoot)
        {
            if (!TidalWalkability.IsWalkableNow(spot)) return CarryRefusal.NoGround;
            // Where he stands is open ground by the fact that he is standing on it.
            if (!underfoot)
            {
                if (Mathf.Abs(StandingAt(spot) - standing) > _setDownStepMeters) return CarryRefusal.NoGround;
                var solids = new ContactFilter2D { useTriggers = false };
                Physics2D.OverlapCircle(spot, _setDownRoomMeters, solids, _setDownSolids);
                for (int i = 0; i < _setDownSolids.Count; i++)
                    if (NotHis(_setDownSolids[i])) return CarryRefusal.SpotTaken;
                Physics2D.Linecast(feet, spot, solids, _setDownWalls);
                for (int i = 0; i < _setDownWalls.Count; i++)
                    if (NotHis(_setDownWalls[i].collider)) return CarryRefusal.SpotTaken;
            }
            if (RoomFixtureReach.InDoorway(spot, _setDownDoorwayMeters)) return CarryRefusal.InTheDoorway;
            return SomethingLiesAt(spot) ? CarryRefusal.SpotTaken : CarryRefusal.None;
        }

        private bool NotHis(Collider2D c) => c != null && !c.transform.IsChildOf(transform);

        private bool SomethingLiesAt(Vector2 spot)
        {
            var all = Interactables.Active;
            for (int i = 0; i < all.Count; i++)
            {
                if (!(all[i] is ICarriable loose) || (loose is Object o && o == null) || loose.Transform == null) continue;
                if (_slots.SideOf(loose) != CarryHandSide.None) continue;
                if (((Vector2)loose.Transform.position - spot).sqrMagnitude < _setDownApartMeters * _setDownApartMeters) return true;
            }
            return false;
        }

        private static float StandingAt(Vector2 at)
        {
            ITidalTerrain terrain = GameServices.TidalTerrain;
            return terrain != null ? StandableSurfaces.StandingElevationNow(terrain.ElevationAt(at), at) : 0f;
        }
    }
}
