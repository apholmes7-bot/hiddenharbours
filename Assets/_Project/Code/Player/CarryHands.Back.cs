using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The rod and the shovel on his back.</b> With one of them in one hand and something in the other, whatever he
    /// takes up next puts the tool on his back instead of being refused. It stays there until he uses it with a hand
    /// free, or until both hands are empty. A tool tucked away for a landed catch goes back to its hand when the catch
    /// leaves (<see cref="_tuckedForCatch"/>), as it always did.
    /// </summary>
    public sealed partial class CarryHands : IToolsOnBack, ICarriedAboard
    {
        private bool _tuckedForCatch;
        private float _emptySeconds;

        // ---- what may go there ---------------------------------------------------------------------

        ICarriable IToolsOnBack.OnBack => Slung;

        /// <inheritdoc/>
        public bool CanTakeDown => Slung != null && _slots.CanTake(HandSlots.LoadOf(Slung), false) == HandSlotRefusal.None;

        /// <inheritdoc/>
        public bool IsTakingDown => _acts != null && _acts.IsReaching
                                    && _acts.Run.Reach.Place == HandPlace.Back && _acts.Run.Reach.Move == HandMove.Take;

        private CarriableTool LongToolInHand
            => !_slots.SpansBoth && _slots.FirstOf(HandLoad.Tool) is CarriableTool t && t != null && t.Tool != null && t.Tool.StowOnBack
               ? t : null;

        /// <inheritdoc/>
        public ICarriable GivesWayTo(HandLoad load, bool bothHands)
        {
            if (load == HandLoad.Tool || load == HandLoad.Empty || Slung != null) return null;
            if (_slots.CanTake(load, bothHands) == HandSlotRefusal.None) return null;
            CarriableTool tool = LongToolInHand;
            if (tool == null) return null;
            CarryHandSide other = _slots.SideOf(tool) == CarryHandSide.Left ? CarryHandSide.Right : CarryHandSide.Left;
            HandLoad beside = _slots.LoadIn(other);
            return beside == HandLoad.Empty || (!bothHands && HandSlots.MayShare(load, beside)) ? tool : null;
        }

        ICarriable IReachingHands.GivesWayTo(in HandReach reach)
        {
            if (reach.Move != HandMove.Take || reach.Place == HandPlace.Back) return null;
            if (reach.Thing != null)
                return _slots.SideOf(reach.Thing) != CarryHandSide.None ? null
                     : GivesWayTo(HandSlots.LoadOf(reach.Thing), HandSlots.NeedsBothHands(reach.Thing));
            return reach.BothArms || reach.NeedsHand ? GivesWayTo(HandLoad.Container, reach.BothArms) : null;
        }

        // ---- on and off ----------------------------------------------------------------------------

        void IReachingHands.PutOnBack(ICarriable tool)
        {
            if (Slung != null || _slots.SideOf(tool) == CarryHandSide.None) return;
            Sling(tool);
            _tuckedForCatch = false;
            ApplyCarriedPose();
        }

        private bool MakeRoomFor(HandLoad load, bool bothHands)
        {
            ICarriable tool = GivesWayTo(load, bothHands);
            if (tool == null) return false;
            Sling(tool);
            _tuckedForCatch = false;
            return true;
        }

        /// <summary>
        /// Puts the rod or the shovel he holds on his back, for something that is about to need the hand (getting on a
        /// quad). <paramref name="atOnce"/> = without the movement of the hand. True when it is on his back, or on its way.
        /// </summary>
        public bool PutLongToolOnBack(bool atOnce = false)
        {
            CarriableTool tool = LongToolInHand;
            if (Slung != null || tool == null) return Slung != null;
            Resolve();
            if (!atOnce && _acts != null
                && _acts.TryReach(new HandReach(HandMove.Put, HandPlace.Back, transform.position, tool),
                                  (in InteractActor _) => ((IReachingHands)this).PutOnBack(tool))) return true;
            if (_acts != null && _acts.IsReaching) return false;
            ((IReachingHands)this).PutOnBack(tool);
            return true;
        }

        /// <inheritdoc/>
        public bool TakeDown()
        {
            if (!CanTakeDown) return false;
            Resolve();
            if (_acts == null || !_acts.isActiveAndEnabled) { TakeBackSlung(); return true; }
            if (_acts.IsReaching) return false;
            if (!_acts.TryReach(new HandReach(HandMove.Take, HandPlace.Back, transform.position, Slung),
                                (in InteractActor _) => TakeBackSlung())) TakeBackSlung();
            return true;
        }

        private PlayerWorkActs _work;

        private void TakeBackTucked()
        {
            if (_tuckedForCatch && !_slots.Holds(HandLoad.Catch)) TakeBackSlung();
        }

        // Both hands empty for a moment, and he stands: it comes back by itself. Never while things are going up and down.
        private void KeepBack(float seconds)
        {
            if (Slung == null || !_slots.IsEmpty || ReachesNow || (_work != null && _work.IsWorking) || ToolsStowed || InteractionGate.IsBlocked) { _emptySeconds = 0f; return; }
            _emptySeconds += seconds;
            HandActDef def = HandActDef.Shipped;
            if (def != null && _emptySeconds < def.BackReturnSeconds) return;
            if (_acts != null && _acts.isActiveAndEnabled && _acts.WantsToWalk) return;
            TakeDown();
        }

        // ---- the picture ---------------------------------------------------------------------------

        // The rod of the fight is drawn by its own presenter, on his back too.
        private void StateToolOnBack()
        {
            if (_toolMeshPosed || Slung is not CarriableTool tool || tool.Tool == null || !tool.Tool.StowOnBack
                || string.Equals(tool.DefId, _fightRodToolId, System.StringComparison.Ordinal)) return;
            Resolve();
            GameConfig config = GameServices.Config;
            bool on = config != null && config.MeshHandToolInHand && (!ToolsStowed || RidesAstride || tool.Tool.StowWhileSwimming);
            if (!on && _toolMesh == null) return;
            _toolMesh ??= new HeldRodMesh(transform, "HeldToolMesh", IsoCharacterFigureRenderer.HeldReachHandTool);
            _toolMesh.Lay(0f, 0f);
            _toolMesh.Turn(TurningToBack(tool));
            float width = config != null ? config.HeldPropLineWidthPx : GameConfig.DefaultHeldPropLineWidthPx;
            _toolMeshPosed = _toolMesh.TryDraw(on, tool.Tool, LiveFigure(), width, HeldRodMesh.Use.HandsBusy, Time.deltaTime);
        }

        // ---- in the save ---------------------------------------------------------------------------
        // A tool on his back has its own row (CarryHands.Saved.cs). What that row cannot hold (CarriedItemRows.MayBeOnBack)
        // is written lying where he can find it: on the deck he stands on (DeckSetDownHost asks, below), at his feet, or on
        // the last dry ground he stood on.

        private Vector2 _dryAt, _dryAsked = new Vector2(float.NaN, float.NaN);
        private float _dryBearing;
        private string _dryRegion, _askedRegion;
        private SaveData _drySave, _askedSave;
        private const float DryStepSqr = 0.25f;   // asked again every half metre

        private bool TryDeckHeIsOn(out IDeckSetDown deck, out Vector3 feet, out float bearing)
        {
            if (TryDeckUnderfoot(out deck, out feet, out bearing)) return deck != null;
            // At the wheel or on a thwart: aboard, and not on his feet.
            deck = transform.parent != null ? transform.parent.GetComponentInParent<IDeckSetDown>() : null;
            if (deck == null) return false;
            if (_deckWalk != null && _deckWalk.BoatRoot != null && ReferenceEquals(_deckWalk.BoatRoot.GetComponent<IDeckSetDown>(), deck))
                feet = new Vector3(_deckWalk.DeckLocalPosition.x, _deckWalk.DeckLocalPosition.y, _deckWalk.DeckHeightMeters);
            return true;
        }

        private bool TrySavedBackTool(out ISavedCarriable tool)
        {
            tool = Slung as ISavedCarriable;
            return tool != null && !string.IsNullOrEmpty(tool.SaveInstanceId) && !string.IsNullOrEmpty(tool.DefId)
                   && !CarriedItemRows.MayBeOnBack(tool.DefId);
        }

        /// <inheritdoc/>
        public bool TryBackToolOn(IDeckSetDown deck, out ISavedCarriable tool, out Vector3 spotRigLocal, out float bearingDegrees)
        {
            spotRigLocal = default;
            bearingDegrees = 0f;
            if (!TrySavedBackTool(out tool) || !TryDeckHeIsOn(out IDeckSetDown his, out Vector3 feet, out bearingDegrees)
                || !ReferenceEquals(his, deck)) return false;
            spotRigLocal = deck.CanPlace(feet, out Vector3 clear) == DeckSetDownRefusal.None ? clear : feet;
            return true;
        }

        private void WriteBackToolAshore(SaveData save)
        {
            if (!TrySavedBackTool(out ISavedCarriable tool) || !ReferenceEquals(save, _groundSave)
                || TryDeckHeIsOn(out _, out _, out _)) return;
            Vector2 feet = transform.position;
            if (!string.IsNullOrEmpty(_groundRegion) && !TryDeckUnderfoot(out _, out _, out _) && TidalWalkability.IsWalkableNow(feet))
                GroundItemRows.Put(save, RowFor(tool, _groundRegion, feet, DrawnHeadingDegrees));
            else if (ReferenceEquals(save, _drySave) && !string.IsNullOrEmpty(_dryRegion))
                GroundItemRows.Put(save, RowFor(tool, _dryRegion, _dryAt, _dryBearing));
        }

        private void NoteDryGround()
        {
            if (string.IsNullOrEmpty(_groundRegion) || !ReferenceEquals(GameServices.Save?.Current, _groundSave)) return;
            Vector2 feet = transform.position;
            if ((feet - _dryAsked).sqrMagnitude < DryStepSqr && ReferenceEquals(_askedSave, _groundSave)
                && string.Equals(_askedRegion, _groundRegion, System.StringComparison.Ordinal)) return;
            _dryAsked = feet;
            _askedRegion = _groundRegion;
            _askedSave = _groundSave;
            if (TryDeckHeIsOn(out _, out _, out _) || TryDeckUnderfoot(out _, out _, out _) || !TidalWalkability.IsWalkableNow(feet)) return;
            _dryAt = feet;
            _dryBearing = DrawnHeadingDegrees;
            _dryRegion = _groundRegion;
            _drySave = _groundSave;
        }
    }
}
