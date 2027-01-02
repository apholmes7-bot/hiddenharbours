using System;
using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>The player's boats, each where he left her</b> (save v36, ADR 0072).
    ///
    /// <para>One hull in the world can be boarded and sailed: the boat in use. Every other boat of his is a
    /// <see cref="LaidUpBoat"/>, drawn where she lies with all that is in and on her. When he walks up to one of
    /// those, the two change places in one frame: the hull he can board becomes her, exactly where she lies, and
    /// the drawing becomes the one he left. Nothing is seen to move, and boarding, prompts and lines need no
    /// second way of working. She is not yet his boat to a buyer, a shop or the save: that changes when he steps
    /// aboard or takes her line.</para>
    ///
    /// <para><b>Places are kept at each rest and only then</b>, all boats together, and a load puts them back as
    /// they lay: he wakes in the bed he slept in, with his boats where they were that morning. A boat with no kept
    /// place, or one that cannot be used, is at her home (<see cref="BoatHomeDef"/>).</para>
    /// </summary>
    public sealed class PlayerBoats : MonoBehaviour
    {
        /// <summary>Another boat of his must be this much nearer than the one in use before they change, so that
        /// standing between two boats does not change them back and forth.</summary>
        public const float NearerByMetres = 0.5f;

        /// <summary>A kept place whose ground is this far above the highest water never saw her afloat.</summary>
        public const float AboveTheHighestWaterMetres = 0.5f;

        // Off the screen by this share of it, so that no mast or line shows at the edge.
        private const float OutOfSightMargin = 0.25f;

        private sealed class Other
        {
            public BoatHullDef Hull;
            public BoatHomeDef Home;
            public BoatPlaceDto Place;      // null: nobody knows, and she has no home; she is not drawn
            public bool His;                // false: she lies here to be sold
            public bool Looked;             // her place has been checked against the ground it is on
            public bool Appears;            // she was hidden: she comes back only out of sight
            public LaidUpBoat Drawn;
            public float LookAgainIn;       // no room was found beside the boat across her: seconds until the next search
        }

        private RegionTravelCoordinator _travel;
        private Transform _player;
        private Transform _boat;
        private BoatController _controller;
        private OwnedFleet _fleet;
        private readonly List<Other> _others = new List<Other>();
        private BoatHomeDef[] _homes = Array.Empty<BoatHomeDef>();
        private string _inUse = "";      // the hull he can board, here and now
        private string _sailed = "";     // the boat he was aboard last: his boat to a buyer, a shop and the save
        private bool _settle = true;
        private bool _loading;           // she may appear in his sight: the whole island does
        private bool _carried;

        /// <summary>Where a boat of his that is not in use lies, or null.</summary>
        public BoatPlaceDto PlaceOf(string boatId) => Find(boatId)?.Place;

        /// <summary>The drawing of a boat that is not in use, or null while she is not seen.</summary>
        public LaidUpBoat DrawingOf(string boatId) => Find(boatId)?.Drawn;

        /// <summary>Wire it to the travelling rig. Called by <see cref="RegionTravelCoordinator"/>.</summary>
        internal void Configure(RegionTravelCoordinator travel, Transform player, Transform boat)
        {
            _travel = travel;
            _player = player;
            _boat = boat;
            _controller = boat != null ? boat.GetComponent<BoatController>() : null;
            if (_fleet != null) _fleet.BeforeAPurchase -= BackToTheBoatHeSailed;
            _fleet = boat != null ? boat.GetComponent<OwnedFleet>() : null;
            if (_fleet != null && isActiveAndEnabled) _fleet.BeforeAPurchase += BackToTheBoatHeSailed;
            _homes = Resources.LoadAll<BoatHomeDef>(BoatHomeDef.ResourcesFolder) ?? Array.Empty<BoatHomeDef>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<BoatPlacesNoting>(OnNoting);
            EventBus.Subscribe<CarriedAboardChanged>(OnCarried);
            if (_fleet != null) _fleet.BeforeAPurchase += BackToTheBoatHeSailed;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<BoatPlacesNoting>(OnNoting);
            EventBus.Unsubscribe<CarriedAboardChanged>(OnCarried);
            if (_fleet != null) _fleet.BeforeAPurchase -= BackToTheBoatHeSailed;
            Forget();
        }

        private void OnCarried(CarriedAboardChanged e) => _carried = e.Carried;

        // The fleet, the hold and the travel code answer the same signal; she is laid after all of them.
        private void OnGameLoaded(GameLoaded _)
        {
            Forget();
            _before = null;
            _settle = true;
        }

        // Before the pictures are posed (LateUpdate): a boat drawn now is posed now, and never shown a frame unposed.
        private void Update() => Step();

        /// <summary>One frame of it. Public for tests, which have no frames.</summary>
        public void Step()
        {
            SaveData save = GameServices.Save?.Current;
            string here = Here();
            // Behind the title his save is read and nothing of it is given back yet: the holds and decks are empty, and
            // a boat changed now would write that emptiness over what is in the save.
            if (ShellFlow.AtTitle) return;
            if (save == null || _boat == null || _controller == null || _fleet == null || string.IsNullOrEmpty(here)) return;
            if (_settle)
            {
                _settle = false;
                _loading = true;
                try { Settle(save, here); }
                finally { _loading = false; }
            }
            FollowTheHullInUse(save);
            Reconcile(save, here);
            TakeHisFirst(save);
            WalkUpToAnother(save, here);
            StepAboard(save);
        }

        // ---- a load ------------------------------------------------------------------------------------

        private void Settle(SaveData save, string here)
        {
            _inUse = _sailed = HullInUse();
            SleepPlace slept = RestLocker.Place(save);
            // He is not in the bed he slept in (waking in another region is not built): the boat in use is with him,
            // as she always was, so that he is never without one.
            bool wokeThere = !slept.IsSet || string.Equals(slept.Anchor.Region, here, StringComparison.Ordinal);
            BoatHullDef hull = _controller.Hull;
            if (!Withheld() && hull != null)
            {
                BoatPlaceDto kept = wokeThere ? Kept(save, hull.Id, slept) : null;
                if (kept != null && IsThere(kept, here) && !Usable(kept, here)) kept = null;
                BoatHomeDef home = HomeOf(hull.Id);
                // The other boats' home is where the region puts the boat in use anyway.
                if (kept == null && home != null && home.LiesHereForSale && IsThere(home.RegionId, here)) kept = home.Place();
                if (kept != null) _travel.LayExactly(kept);
            }
            LaidUpBoat.LayOars(_boat.gameObject);
            Reconcile(save, here);

            if (!slept.Aboard || !wokeThere || Withheld() || string.IsNullOrEmpty(slept.BoatHullId)) return;
            if (BoatPlaceRows.Find(save, slept.BoatHullId) == null) return;
            Other bed = Find(slept.BoatHullId);
            if (bed != null && bed.Drawn != null && bed.His) ChangePlaces(save, bed);
            if (_inUse == slept.BoatHullId && InUseIsHere(here) && Controls() != null) Controls().WakeAboard();
        }

        // Her kept place, or null. A boat slept aboard at a berth that has moved since is at the new one.
        private static BoatPlaceDto Kept(SaveData save, string boatId, in SleepPlace slept)
        {
            BoatPlaceDto row = BoatPlaceRows.Find(save, boatId);
            if (row == null) return null;
            WorldMap map = WorldMap.LoadShipped();
            if (map != null && !map.TryGet(row.RegionId, out _)) return null;
            row = Copy(row);
            if (slept.Aboard && slept.BoatHullId == boatId && slept.BoatRegion == row.RegionId
                && row.X == save.RestBoatPosX && row.Y == save.RestBoatPosY)
            {
                row.X = slept.BoatPosition.x;
                row.Y = slept.BoatPosition.y;
            }
            return row;
        }

        // Only a place in the region he is in can be looked at.
        private bool Usable(BoatPlaceDto place, string here)
        {
            var at = new Vector2(place.X, place.Y);
            if (_controller.Berths.InsideAWharf(here, at)) return false;
            ITidalTerrain ground = GameServices.TidalTerrain;
            IEnvironmentService sea = GameServices.Environment;
            if (ground != null && sea != null)
            {
                TideProfile tide = sea.ActiveTideProfile;
                if (ground.ElevationAt(at) > tide.MeanLevel + Mathf.Abs(tide.Amplitude) + AboveTheHighestWaterMetres) return false;
            }
            foreach (Collider2D solid in Physics2D.OverlapPointAll(at))
                if (!solid.isTrigger && (solid.attachedRigidbody == null
                                         || solid.attachedRigidbody.bodyType == RigidbodyType2D.Static)
                    && solid.GetComponentInParent<LaidUpBoat>() == null) return false;
            return true;
        }

        // ---- a rest ------------------------------------------------------------------------------------

        private void OnNoting(BoatPlacesNoting e)
        {
            if (e.Save == null || _boat == null || _controller == null) return;
            foreach (Other o in _others)
                if (o.His && o.Place != null) BoatPlaceRows.Put(e.Save, Copy(o.Place));
            BoatHullDef hull = _controller.Hull;
            if (hull == null) return;
            BoatPlaceDto now = Withheld() ? null : PlaceOfTheOneInUse(hull);
            if (now == null || !BoatPlaceRows.Put(e.Save, now)) BoatPlaceRows.Remove(e.Save, hull.Id);
        }

        private BoatPlaceDto PlaceOfTheOneInUse(BoatHullDef hull)
        {
            string region = string.IsNullOrEmpty(_travel.BoatRegionId) ? Here() : _travel.BoatRegionId;
            if (string.IsNullOrEmpty(region)) return null;
            var place = new BoatPlaceDto
            {
                BoatId = hull.Id, RegionId = region, X = _boat.position.x, Y = _boat.position.y,
                Heading = BoatPlaceRows.Compass(-_boat.eulerAngles.z),
            };
            if (_boat.TryGetComponent(out BoatMooring line)) line.WriteLie(place);
            if (place.Lie == BoatLie.Loose && _boat.TryGetComponent(out BoatAnchor anchor)) anchor.WriteLie(place);
            return place;
        }

        // ---- every frame -------------------------------------------------------------------------------

        // A boat bought into the place of the old one: the old one is still his, and lies there too.
        private void FollowTheHullInUse(SaveData save)
        {
            BoatPlaceDto atTheSale = _before;       // for the sale just made, and no later change of hull
            _before = null;
            string now = HullInUse();
            if (now == _inUse) return;
            string before = _inUse;
            _inUse = _sailed = now;
            SortTheHolds(save);
            if (_boat.TryGetComponent(out TrapHaulController pots)) pots.ComeWith(now);
            BoatHullDef old = _fleet.HullById(before);
            if (old == null || Withheld() || !IsHis(save, before) || Find(before) != null) return;
            BoatPlaceDto hers = PlaceOfTheOneInUse(old), place = atTheSale != null && atTheSale.BoatId == before ? atTheSale : hers;
            if (place == null) return;
            // The one he has now lies in her place, and has her line and her anchor; or was taken to a berth of her own,
            // and then the old one lies as she lay.
            if (hers != null && hers.RegionId == place.RegionId && Vector2.Distance(new Vector2(hers.X, hers.Y), new Vector2(place.X, place.Y)) < 1f)
                place.Lies = (int)BoatLie.Loose;
            _others.Add(new Other { Hull = old, Home = HomeOf(before), Place = place, His = true, Looked = true });
        }

        private static bool HasRows(SaveData save, string boatId) =>
            BoatPlaceRows.Find(save, boatId) != null || BoatIceRows.Find(save, boatId) != null
            || DeckPotRows.Find(save, boatId) != null || BoatLightsRows.Of(save, boatId) != BoatLightsRows.Untouched;

        // What was in her goes with her. The pot on her deck is his, and is with his others again, with her bait.
        private static void DropRows(SaveData save, string boatId)
        {
            BoatPlaceRows.Remove(save, boatId);
            BoatIceRows.Remove(save, boatId);
            BoatLightsRows.Remove(save, boatId);
            DeckPotDto pot = DeckPotRows.Find(save, boatId);
            if (pot != null && pot.Baited && !string.IsNullOrEmpty(pot.BaitId)) TackleBox.AddBait(save, pot.BaitId, 1);
            DeckPotRows.Remove(save, boatId);
        }

        private void Reconcile(SaveData save, string here)
        {
            for (int i = _others.Count - 1; i >= 0; i--)
            {
                Other o = _others[i];
                bool his = IsHis(save, o.Hull.Id);
                // She was his: whoever has her now has the ice in her too, and she lies nowhere of his any more.
                bool sold = !his && (o.His || HasRows(save, o.Hull.Id));
                if (!sold && o.Hull.Id != _inUse && (his || IsForSale(save, o.Home))) continue;
                // She is the one in use now by another way than walking up to her: nothing aboard her is lost.
                if (o.Hull.Id == _inUse && o.Drawn != null && o.His) LaidUpBoat.MoveThings(o.Drawn.gameObject, _boat.gameObject);
                Undraw(o);
                _others.RemoveAt(i);
                if (!sold || o.Hull.Id == _inUse) continue;
                DropRows(save, o.Hull.Id);
            }
            SleepPlace slept = RestLocker.Place(save);
            if (save.OwnedBoats != null)
                for (int i = 0; i < save.OwnedBoats.Count; i++)
                    if (IsHis(save, save.OwnedBoats[i])) Know(save, save.OwnedBoats[i], slept);
            for (int i = 0; i < _homes.Length; i++)
                if (IsForSale(save, _homes[i])) Know(save, _homes[i].BoatId, slept);

            for (int i = 0; i < _others.Count; i++) Show(save, _others[i], here);
        }

        private void Know(SaveData save, string boatId, in SleepPlace slept)
        {
            if (boatId == _inUse || Find(boatId) != null) return;
            BoatHullDef hull = _fleet.HullOrWarn(boatId);
            if (hull == null) return;
            BoatHomeDef home = HomeOf(boatId);
            _others.Add(new Other { Hull = hull, Home = home, Place = Kept(save, boatId, slept) ?? HomeOrAnywhere(hull) });
        }

        private void Show(SaveData save, Other o, string here)
        {
            bool his = IsHis(save, o.Hull.Id);
            if (o.Place == null || !IsThere(o.Place, here))
            {
                // Out of the world, not gone: what stands on her deck stays with her.
                if (o.Drawn != null && o.Drawn.gameObject.activeSelf) o.Drawn.gameObject.SetActive(false);
                return;
            }
            if (o.Drawn != null && !o.Drawn.gameObject.activeSelf) o.Drawn.gameObject.SetActive(true);
            if (!o.Looked)
            {
                o.Looked = true;
                if (!Usable(o.Place, here))
                {
                    o.Place = HomeOrAnywhere(o.Hull);
                    if (!IsThere(o.Place, here)) return;
                    if (!Usable(o.Place, here)) o.Place = Beside(o, here) ?? o.Place;
                }
            }
            if (o.Drawn == null)
            {
                // Another boat lies across her: two at one berth. His own lies beside it instead; one for sale waits
                // until there is room for her. Neither comes while he looks.
                if (AcrossAnother(o, o.Place, here))
                {
                    o.Appears = !_loading;
                    if (his && (o.LookAgainIn -= WallFrame.DeltaSeconds) > 0f) return;
                    BoatPlaceDto beside = his ? Beside(o, here) : null;
                    if (beside == null)
                    {
                        o.LookAgainIn = SearchAgainSeconds;
                        return;
                    }
                    o.Place = beside;
                }
                if (o.Appears && InSight(new Vector2(o.Place.X, o.Place.Y), o.Hull.LengthMeters)) return;
                o.Appears = false;
                Draw(o, his);
                if (his) o.Drawn.RestoreFromSave(save);
                MountPots(o);
            }
            else if (his && !o.His)
            {
                o.Drawn.MakeHis();
                o.Drawn.RestoreFromSave(save);
                MountPots(o);
            }
            o.His = his;
        }

        private void Draw(Other o, bool his)
        {
            o.Drawn = LaidUpBoat.Stand(o.Hull, o.Place, _boat.position.z, _boat.GetComponent<CapsuleCollider2D>());
            if (o.Drawn.Hold != null) o.Drawn.Hold.InUse = _boat.GetComponent<ShipHold>();
            o.His = his;
            if (his) o.Drawn.MakeHis();
            // She outlives the region's scene, as the boat in use does.
            if (Application.isPlaying) DontDestroyOnLoad(o.Drawn.gameObject);
            PoseAtOnce(o.Drawn.gameObject);
        }

        // Her lamps and windows are placed through the hull as she was last posed, and a hull drawn this frame has not
        // been posed yet: turned to her heading here, her lantern is not shown a frame as if she lay north.
        private static void PoseAtOnce(GameObject boat)
        {
            if (boat.TryGetComponent(out BoatWaveMotion sea)) sea.Tick();
            if (boat.TryGetComponent(out MeshHullDriver driver)) driver.PoseAtOnce();
        }

        private static void MountPots(Other o)
        {
            if (!o.His || o.Drawn == null || !PlayerPotStacksRuntime.AutoBind || PlayerPotStacks.Def == null) return;
            BoatDeckDef deck = o.Hull.Visual != null ? o.Hull.Visual.Deck : null;
            PotStackDef pot = NpcPotStacks.Pot;
            if (deck == null || pot == null || pot.StowageFor(deck) == null) return;
            PlayerPotStacksRuntime.MountDeck(o.Drawn.gameObject, deck, o.Hull, pot,
                PlayerPotStacksRuntime.FindTrap(PlayerPotStacks.Def.TrapDefId), PlayerPotStacks.Def);
        }

        // ---- changing boats ----------------------------------------------------------------------------

        // He has no boat in use yet, the dory still lies on the slip, and he owns one that floats: she is it.
        private void TakeHisFirst(SaveData save)
        {
            if (!Withheld()) return;
            Other his = _others.Find(o => o.His && o.Drawn != null);
            if (his == null) return;
            ChangePlaces(save, his);
            Sails(save, _inUse);
            BoatPlaceDto lies = Copy(his.Place);
            _travel.TendTheWithhold();
            _travel.LayExactly(lies);   // bringing the boat into the world puts her at the region's mark
        }

        private void WalkUpToAnother(SaveData save, string here)
        {
            ControlSwitcher switcher = Controls();
            if (_player == null || switcher == null || _carried || Withheld()) return;
            if (switcher.Mode != ControlMode.OnFoot || switcher.IsBoardingMove) return;
            if (_boat.TryGetComponent(out BoatMooring line) && line.IsHeld) return;   // he is leading the one in use

            Vector2 at = _player.position;
            Other nearest = null;
            float best = switcher.BoardReachMetres;
            if (GameServices.Config != null) best = Mathf.Max(best, GameServices.Config.SwimBoardReachMetres);
            if (InUseIsHere(here) && _boat.TryGetComponent(out HullPresence hers))
                best = Mathf.Min(best, hers.Footprint.DistanceTo(at) - NearerByMetres);
            for (int i = 0; i < _others.Count; i++)
            {
                Other o = _others[i];
                if (!o.His || o.Drawn == null || o.Drawn.Presence == null) continue;
                float away = o.Drawn.Presence.Footprint.DistanceTo(at);
                if (away >= best) continue;
                best = away;
                nearest = o;
            }
            if (nearest != null) ChangePlaces(save, nearest);
        }

        // A bought boat takes the place and the hold of the boat in use, which has to be his boat and not one he only
        // stands beside: that one would lose her place and her catch to it.
        private void BackToTheBoatHeSailed()
        {
            SaveData save = GameServices.Save?.Current;
            if (save == null || _controller == null || ShellFlow.AtTitle) return;
            Other his = _sailed != _inUse ? Find(_sailed) : null;
            if (his != null && his.His && his.Drawn != null) ChangePlaces(save, his);
            // A sale can be heard twice, and the second time the hull is the bought one already.
            if (HullInUse() != _inUse) return;
            _before = _controller.Hull != null && !Withheld() ? PlaceOfTheOneInUse(_controller.Hull) : null;
        }

        private BoatPlaceDto _before;   // where his boat lay when another was bought

        private void ChangePlaces(SaveData save, Other next)
        {
            BoatHullDef old = _controller.Hull;
            BoatPlaceDto oldPlace = old != null && !Withheld() ? PlaceOfTheOneInUse(old) : null;
            GameObject boat = _boat.gameObject;

            // The one he leaves: her drawing stands where she lies, with all her things.
            if (oldPlace != null)
            {
                // The free dory of an older game was his without a line in the list.
                save.OwnedBoats ??= new List<string>();
                if (!save.OwnedBoats.Contains(old.Id)) save.OwnedBoats.Add(old.Id);
                var left = new Other { Hull = old, Home = HomeOf(old.Id), Place = oldPlace, His = true, Looked = true };
                _others.Add(left);
                Draw(left, his: true);
                LaidUpBoat.MoveThings(boat, left.Drawn.gameObject);
                PoseAtOnce(left.Drawn.gameObject);
                if (!IsThere(oldPlace, Here())) left.Drawn.gameObject.SetActive(false);
            }

            // The one he comes to: the hull he can board takes her place, her line and her things.
            _others.Remove(next);
            _inUse = next.Hull.Id;
            _fleet.ApplyDelivery(next.Hull.Id);
            _travel.LayExactly(next.Place);
            LaidUpBoat.MoveThings(next.Drawn.gameObject, boat);
            PoseAtOnce(boat);
            if (boat.TryGetComponent(out TrapHaulController pots)) pots.ChangeBoats(next.Hull.Id);
            Undraw(next);
            foreach (Other o in _others)
                if (o.Hull == old) MountPots(o);
            SortTheHolds(save);
        }

        // Standing beside her changes nothing of his: she becomes his boat when he steps aboard or takes her line.
        private void StepAboard(SaveData save)
        {
            ControlSwitcher switcher = Controls();
            // The free dory of an older game was his without being named: she is, the first time he steps aboard.
            bool named = _sailed == _inUse && !string.IsNullOrEmpty(save.ActiveHullId);
            if (named || string.IsNullOrEmpty(_inUse) || switcher == null || _carried || Withheld()) return;
            bool aboard = switcher.Mode == ControlMode.OnDeck || switcher.Mode == ControlMode.Aboard;
            if (!aboard && !(_boat.TryGetComponent(out BoatMooring line) && line.IsHeld)) return;
            Sails(save, _inUse);
        }

        private void Sails(SaveData save, string boatId)
        {
            _sailed = boatId;
            save.ActiveHullId = boatId;
            SortTheHolds(save);
        }

        // The save keeps the catch of the boat sailed last in the row it always had, and every other boat's in one of
        // her own; a load puts him beside the first.
        private void SortTheHolds(SaveData save)
        {
            if (!_boat.TryGetComponent(out ShipHold here)) return;
            ShipHold last = null;
            here.LetGoOfHerRow();
            foreach (Other o in _others)
                if (o.His && o.Drawn != null && o.Drawn.Hold != null) o.Drawn.Hold.LetGoOfHerRow();
            foreach (Other o in _others)
            {
                if (!o.His || o.Drawn == null || o.Drawn.Hold == null || o.Hull.Id == _inUse) continue;
                bool sailed = o.Hull.Id == _sailed;
                if (sailed) last = o.Drawn.Hold;
                o.Drawn.Hold.KeepIn(sailed ? "" : LaidUpBoat.HoldKeyOf(o.Hull.Id));
            }
            here.SailedLast = last;
            here.KeepIn(last == null ? "" : LaidUpBoat.HoldKeyOf(_inUse));
            // Whichever boat has the old row now has no other.
            StoredContainers.WriteCatch(save, LaidUpBoat.HoldKeyOf(_sailed), "", null);
        }

        // ---- small answers -----------------------------------------------------------------------------

        // Whose boats these are, the travelling rig says: his controls and the region he is in.
        private ControlSwitcher Controls() => _travel != null ? _travel.HisControls() : null;

        private string Here() => _travel != null ? ((IWorldWhereabouts)_travel).Player.RegionId : null;

        private bool Withheld() => SlipDoryStory.WithholdsPlayersBoat(GameServices.Save);

        private string HullInUse() => _controller.Hull != null ? _controller.Hull.Id ?? "" : "";

        private bool InUseIsHere(string here) => _boat.gameObject.activeInHierarchy && !Withheld()
            && (string.IsNullOrEmpty(_travel.BoatRegionId) || IsThere(_travel.BoatRegionId, here));

        // A boat he owns and that is not still on the slip.
        private static bool IsHis(SaveData save, string boatId) =>
            !string.IsNullOrEmpty(boatId) && save.OwnedBoats != null && save.OwnedBoats.Contains(boatId)
            && !(boatId == SlipDoryStory.BoatOnTheSlip && SlipDoryStory.IsOnTheSlip(GameServices.Save));

        private static bool IsForSale(SaveData save, BoatHomeDef home) =>
            home != null && home.LiesHereForSale && home.Hull != null
            && (save.OwnedBoats == null || !save.OwnedBoats.Contains(home.BoatId));

        private BoatHomeDef HomeOf(string boatId)
        {
            for (int i = 0; i < _homes.Length; i++)
                if (_homes[i] != null && _homes[i].BoatId == boatId) return _homes[i];
            for (int i = 0; i < _homes.Length; i++)
                if (_homes[i] != null && _homes[i].IsHomeOf(boatId)) return _homes[i];
            return null;
        }

        /// <summary>Where a boat of his lies when nothing better is known. It is never nowhere: a boat that no home
        /// names lies by the dory's, or, with no homes at all, where the boat in use is.</summary>
        public BoatPlaceDto HomeOrAnywhere(BoatHullDef hull)
        {
            BoatHomeDef home = HomeOf(hull.Id);
            if (home == null) home = HomeOf(SlipDoryStory.BoatOnTheSlip);
            if (home == null && _homes.Length > 0) home = _homes[0];
            if (home != null) return home.PlaceFor(hull);
            return new BoatPlaceDto { BoatId = hull.Id, RegionId = Here() ?? "", X = _boat.position.x,
                                      Y = _boat.position.y, Heading = BoatPlaceRows.Compass(-_boat.eulerAngles.z) };
        }

        // The nearest water to her place where she floats at every tide, clear of wharves and of every other boat
        // of his; failing that, the nearest where she lies clear.
        private BoatPlaceDto Beside(Other o, string here)
        {
            for (int pass = 0; pass < 2; pass++)
                for (float away = SearchStepMetres; away <= SearchMetres; away += SearchStepMetres)
                    for (int turn = 0; turn < SearchBearings; turn++)
                    {
                        float b = turn * 2f * Mathf.PI / SearchBearings;
                        BoatPlaceDto place = Copy(o.Place);
                        place.X += Mathf.Sin(b) * away;
                        place.Y += Mathf.Cos(b) * away;
                        place.Lies = (int)BoatLie.Loose;
                        if (pass == 0 && !FloatsAtTheLowest(place, o.Hull)) continue;
                        if (!Usable(place, here) || _controller.Berths.IntersectsDeck(here, Outline(place, o.Hull))) continue;
                        if (!AcrossAnother(o, place, here)) return place;
                    }
            return null;
        }

        private const float SearchStepMetres = 1f, SearchMetres = 40f, SearchAgainSeconds = 1f;
        private const int SearchBearings = 16;

        private static bool FloatsAtTheLowest(BoatPlaceDto place, BoatHullDef hull)
        {
            ITidalTerrain ground = GameServices.TidalTerrain;
            IEnvironmentService sea = GameServices.Environment;
            if (ground == null || sea == null) return true;
            TideProfile tide = sea.ActiveTideProfile;
            return tide.MeanLevel - Mathf.Abs(tide.Amplitude) - ground.ElevationAt(new Vector2(place.X, place.Y)) >= hull.DraughtMeters;
        }

        private Other Find(string boatId)
        {
            for (int i = 0; i < _others.Count; i++)
                if (_others[i].Hull.Id == boatId) return _others[i];
            return null;
        }

        private static HullFootprint Outline(BoatPlaceDto place, BoatHullDef hull) =>
            HullFootprint.FromHeading(new Vector2(place.X, place.Y), place.Heading, hull.LengthMeters, HullPresence.HalfBeamOf(hull));

        private bool AcrossAnother(Other o, BoatPlaceDto place, string here)
        {
            HullFootprint lies = Outline(place, o.Hull);
            if (InUseIsHere(here) && _boat.TryGetComponent(out HullPresence hers) && lies.SignedGapTo(hers.Footprint) < 0f) return true;
            foreach (Other other in _others)
                if (other != o && other.Drawn != null && other.Drawn.Presence != null && IsThere(other.Place, here)
                    && lies.SignedGapTo(other.Drawn.Presence.Footprint) < 0f) return true;
            return false;
        }

        private static bool InSight(Vector2 at, float lengthMetres)
        {
            Camera camera = Camera.main;
            if (camera == null) return false;
            Vector3 seen = camera.WorldToViewportPoint(at);
            float margin = OutOfSightMargin + (camera.orthographic ? lengthMetres / (2f * camera.orthographicSize) : 0f);
            return seen.x > -margin && seen.x < 1f + margin && seen.y > -margin && seen.y < 1f + margin;
        }

        private static bool IsThere(BoatPlaceDto place, string here) => IsThere(place.RegionId, here);

        private static bool IsThere(string region, string here) => string.Equals(region, here, StringComparison.Ordinal);

        private static BoatPlaceDto Copy(BoatPlaceDto r) => new BoatPlaceDto
        {
            BoatId = r.BoatId, RegionId = r.RegionId, X = r.X, Y = r.Y, Heading = r.Heading, Lies = r.Lies,
            BoatCleatId = r.BoatCleatId, TiedToId = r.TiedToId, HeldX = r.HeldX, HeldY = r.HeldY, LineMetres = r.LineMetres,
        };

        private static void Undraw(Other o)
        {
            if (o.Drawn == null) return;
            GameObject go = o.Drawn.gameObject;
            if (o.Drawn.Deck != null) o.Drawn.Deck.LetAllGo();
            o.Drawn = null;
            go.SetActive(false);
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        private void Forget()
        {
            for (int i = 0; i < _others.Count; i++) Undraw(_others[i]);
            _others.Clear();
        }
    }
}
