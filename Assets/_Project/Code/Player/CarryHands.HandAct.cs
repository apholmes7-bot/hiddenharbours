using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Art;

namespace HiddenHarbours.Player
{
    /// <summary>What his hands know that a reach needs: which hand it will be, and whether there is anything to reach for.</summary>
    public sealed partial class CarryHands : IReachingHands
    {
        private PlayerHandActs _acts;
        private bool _rodAlreadyHis;   // when the reach began

        /// <summary>The hand the thing is drawn in (put down) or will be drawn in (taken up), facing it.</summary>
        CarryHandSide IReachingHands.HandFor(in HandReach reach, float towardDegrees)
        {
            Resolve();
            _rodAlreadyHis = HeldFightRod != null;
            ICarriable thing = reach.Thing;
            CarryHandSide side = thing != null ? _slots.SideOf(thing) : CarryHandSide.None;
            bool other = _slots.UsedHands - (side != CarryHandSide.None ? 1 : 0) > 0;
            if (side == CarryHandSide.None)
            {
                CarryHandSide liked = RowHand(thing, towardDegrees);
                if (liked != CarryHandSide.Left) liked = CarryHandSide.Right;
                side = _slots.InHand(liked) == null ? liked
                     : liked == CarryHandSide.Left ? CarryHandSide.Right : CarryHandSide.Left;
            }
            if (!other)
            {
                // Put down, it stays in the hand it is in through the turn; taken up, it goes to the hand it will be in.
                bool put = _slots.SideOf(thing) != CarryHandSide.None;
                if (thing is CarriableTool rod && string.Equals(rod.DefId, _fightRodToolId, System.StringComparison.Ordinal))
                    return !put ? HeldRodMesh.HandForHeading(rod.Tool, towardDegrees)
                         : _fight != null && _fight.MeshRod != null && _fight.MeshRod.CarriedInOffHand ? CarryHandSide.Left
                         : CarryHandSide.Right;
                CarryHandSide drawn = RowHand(thing, put ? DrawnHeadingDegrees : towardDegrees);
                if (drawn == CarryHandSide.Left || drawn == CarryHandSide.Right) return drawn;
            }
            return side == CarryHandSide.Left ? CarryHandSide.Left : CarryHandSide.Right;
        }

        private CarryHandSide RowHand(ICarriable thing, float headingDegrees)
        {
            if (thing is not ICarryAnchored anchored || !AnchorsUsable()) return CarryHandSide.None;
            int facing = _character.Visual.FacingRowFor(headingDegrees);
            return _carryAnchors.TryRow(anchored.HandPropKey, facing, out CarryAnchorRow row) ? row.Hand : CarryHandSide.None;
        }

        /// <summary>
        /// The reach for picking <paramref name="thing"/> up or setting it down: every carriable's, so a new one has
        /// it by being carriable. False when the hands would refuse it, which is then said at once.
        /// </summary>
        internal bool TryReachFor(ICarriable thing, bool onDeck, out HandReach reach)
        {
            reach = default;
            if (thing == null || thing.Transform == null) return false;
            if (_slots.SideOf(thing) == CarryHandSide.None)
            {
                HandLoad load = HandSlots.LoadOf(thing);
                bool pair = HandSlots.NeedsBothHands(thing);
                if (!thing.IsCarriable || (load == HandLoad.Tool && Slung != null) ||
                    (_slots.CanTake(load, pair) != HandSlotRefusal.None && GivesWayTo(load, pair) == null)) return false;
                // On a deck, where it stands on the level hull: that is where his feet are reckoned too, not in the rock.
                Vector2 at = onDeck && thing is IInteractable lies ? lies.WorldPosition : (Vector2)thing.Transform.position;
                reach = new HandReach(HandMove.Take, DownTo(thing), at, thing);
                return true;
            }
            if (onDeck)
            {
                if (thing is CarriableTrap || thing is not IDeckSetDownItem ||
                    !TryDeckUnderfoot(out IDeckSetDown deck, out Vector3 feetRigLocal, out _) ||
                    TryFindDeckSpot(deck, feetRigLocal, out Vector3 onIt) != DeckSetDownRefusal.None) return false;
                reach = new HandReach(HandMove.Put, DownTo(thing), _deckWalk.FromDeck(onIt), thing);
                return true;
            }
            Vector2 spot = transform.position;
            if (TryDeckUnderfoot(out _, out _, out _) || TryFindSetDownSpot(out spot) != CarryRefusal.None) return false;
            reach = new HandReach(HandMove.Put, DownTo(thing), spot, thing);
            return true;
        }

        // To the ground for what lies on it; only to the handle of what stands there.
        private static HandPlace DownTo(ICarriable thing)
            => thing is CarriableBucket or CarriableFuelContainer or CarriableShoppingBag ? HandPlace.Handle : HandPlace.Ground;

        /// <summary>The same for the fish in his hand going into <paramref name="container"/>.</summary>
        internal static HandReach FishInto(in InteractActor actor, CarriableCatch fish, IInteractable container)
        {
            bool his = container is ICarriable c && CarriedItem.IsHeld(HandActs.HandsOf(actor), c) || container is ClamBucket;
            HandPlace place = his ? HandPlace.OtherHand : container is ICarriable ? HandPlace.Handle : HandPlace.Waist;
            return new HandReach(HandMove.Put, place, container.WorldPosition, fish);
        }

        // ---- a catch seen on its way between a chest and his bucket ---------------------------------------------

        private CarriableCatch _across;   // a picture: in no slot, on no list, in no save
        private CarriableBucket _heldPicture;

        void IReachingHands.HoldBucketPicture(bool on)
        {
            if (on) _heldPicture = _slots.FirstOf(HandLoad.Container) as CarriableBucket;
            if (_heldPicture != null) _heldPicture.HoldPicture(on);
            if (!on) _heldPicture = null;
        }

        // With his bucket on his belt his hands are empty, and the fish is seen in one of them all the same.
        private bool SeenAcross => _across != null || (_acts != null && _acts.TryAcross(out _, out _));

        private void PoseAcross()
        {
            CatchItem item = default;
            CarryHandSide hand = CarryHandSide.None;
            bool shown = _acts != null && _acts.TryAcross(out item, out hand) && !_loadsStowed;
            if (_across != null && (!shown || _across.Item.SpeciesId != item.SpeciesId || _across.Item.WeightKg != item.WeightKg))
            {
                _across.gameObject.SetActive(false);   // gone at once; Destroy waits for the end of the frame
                Destroy(_across.gameObject);
                _across = null;
            }
            if (!shown) return;
            Resolve();
            if (_across == null)
            {
                _across = CarriableCatch.Create(item, transform, EffectiveCatchArt);
                _across.enabled = false;   // nothing to press on
            }
            Pose(_across, hand);
        }

        private PlayerFishingAnimator _digger;

        private bool CatchStillComing
            => (_digger != null || TryGetComponent(out _digger)) && _digger.CatchStillComing
               && !(_acts != null && _acts.IsReaching);

        /// <summary>
        /// How far his hand is from where it hangs when he stands, in the picture, on the frame drawn. A thing with
        /// no socket of its own (a can, a fish with no mesh) hangs at his hip by a fixed offset; adding this keeps it
        /// in his hand while he bends.
        /// </summary>
        private Vector2 HandTravelLocal(CarryHandSide hand)
        {
            if (_acts == null || !_acts.HasBodyPerformance) return Vector2.zero;
            IsoCharacterFigureRenderer figure = DrawnMeshFigure();
            CharacterSkinDef skin = figure != null ? figure.SkinDef : null;
            if (skin == null || figure.FacetTransform == null || !skin.TryGetClip(_acts.Run.ClipKey, out CharacterSkinDef.SkinClip clip))
                return Vector2.zero;
            int bone = skin.IndexOfBone(hand == CarryHandSide.Left ? HeldPropSockets.LeftHandTool : HeldPropSockets.RightHandTool);
            if (bone < 0 || !figure.TryBonePoint(bone, out Vector3 now)) return Vector2.zero;
            if (_travelWorld == null || _travelWorld.Length < skin.BoneCount) _travelWorld = new Matrix4x4[skin.BoneCount];
            CharacterSkinPose.ComposeWorld(clip, clip.FrameCount - 1, skin.Bones, _travelWorld);   // he ends standing
            Vector3 moved = now - _travelWorld[bone].MultiplyPoint3x4(Vector3.zero);
            return transform.InverseTransformVector(figure.FacetTransform.TransformVector(moved));
        }

        private Matrix4x4[] _travelWorld;

        // A long fish needs both hands, but hangs from one of them by the jaw: that hand can still go to a thing.
        bool IReachingHands.ArmsFull => _slots.SpansBoth && _slots.Right is not CarriableCatch;

        // A shorter body's arm is shorter: he steps that much nearer, and the arm stays as it is.
        bool IReachingHands.TryPalmAtContact(in HandActDef.Row row, CarryHandSide hand, out float meters, out float turnDegrees)
        {
            meters = turnDegrees = 0f;
            Resolve();
            IsoCharacterFigureRenderer figure = DrawnMeshFigure();
            return figure != null && TryPalmAtContact(figure.SkinDef, in row, hand, ref _travelWorld, out meters, out turnDegrees);
        }

        public static bool TryPalmAtContact(CharacterSkinDef skin, in HandActDef.Row row, CarryHandSide hand,
                                              ref Matrix4x4[] world, out float meters, out float turnDegrees)
        {
            meters = turnDegrees = 0f;
            bool left = hand == CarryHandSide.Left;
            bool both = hand == CarryHandSide.Both;
            // For a load in both arms the row's own number holds; a bowl set before somebody goes by his hands.
            if (skin == null || (both && string.IsNullOrEmpty(row.Way)) || row.LengthSeconds <= 0f
                || !skin.TryGetClip(left ? row.ClipLeft : row.ClipRight, out CharacterSkinDef.SkinClip clip)) return false;
            int bone = skin.IndexOfBone(left ? HeldPropSockets.LeftHandTool : HeldPropSockets.RightHandTool);
            if (bone < 0) return false;
            if (world == null || world.Length < skin.BoneCount) world = new Matrix4x4[skin.BoneCount];
            CharacterSkinPose.ComposeWorld(clip, HandActRun.FrameAt(row.ContactSeconds, row.LengthSeconds, clip.FrameCount), skin.Bones, world);
            Vector3 palm = world[bone].MultiplyPoint3x4(Vector3.zero);   // x to his right, y ahead, z up
            if (both)
            {
                int other = skin.IndexOfBone(HeldPropSockets.LeftHandTool);
                if (other < 0) return false;
                palm = (palm + world[other].MultiplyPoint3x4(Vector3.zero)) * 0.5f;   // what they hold is between them
                meters = palm.y;
                return true;
            }
            meters = new Vector2(palm.x, palm.y).magnitude;
            turnDegrees = Mathf.Atan2(left ? -palm.x : palm.x, palm.y) * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>How far a long tool in his hand is still over toward the way it lay (or goes to lie), 1 = flat on
        /// the ground, and which way that is, clockwise from straight ahead of him.</summary>
        private float LyingInHand(CarriableTool tool, out float asideDegrees)
        {
            asideDegrees = 0f;
            if (_acts == null || tool == null) return 0f;
            float lying = _acts.Lying01(tool);
            if (lying <= 0f || _acts.Run.Reach.Move == HandMove.Put) return lying;
            if (float.IsNaN(tool.LayBearing)) return 0f;   // it stood
            asideDegrees = Mathf.DeltaAngle(DrawnHeadingDegrees, tool.LayBearing);
            return lying;
        }

        private bool ReachesNow => _acts != null && _acts.IsReaching;

        /// <summary>He is in the movement of a one-handed reach: what is in his other hand stays there.</summary>
        internal bool ReachesWithOneHand => _acts != null && _acts.HasBodyPerformance;

        /// <summary>While he reaches with one hand, whether the rod is in his left: the reaching hand has it when it
        /// is what he takes or puts down, the other hand when it is not. Null when he does not reach.</summary>
        internal bool? FightRodKeptInOffHand
        {
            get
            {
                if (!ReachesWithOneHand || _acts.Run.Hand == CarryHandSide.Both) return null;
                // A rack does not say what it will hand him: a rod he had not when he reached is what he took.
                bool its = !_rodAlreadyHis || (_acts.Run.Reach.Thing is CarriableTool t
                           && string.Equals(t.DefId, _fightRodToolId, System.StringComparison.Ordinal));
                return (_acts.Run.Hand == CarryHandSide.Left) == its;
            }
        }

        /// <summary>How far this tool is over from the way he carries it to the way it hangs on his back, while his hand
        /// takes it there or brings it; null otherwise.</summary>
        private float? TurningToBack(ICarriable tool)
            => _acts != null && _acts.Run.Bending && _acts.Run.Reach.Place == HandPlace.Back && ReferenceEquals(_acts.Run.Reach.Thing, tool)
               ? _acts.Run.OnBack01 : null;

        internal float? FightRodTurningToBack
            => _acts != null && _acts.Run.Reach.Thing is CarriableTool t
               && string.Equals(t.DefId, _fightRodToolId, System.StringComparison.Ordinal) ? TurningToBack(t) : null;

        /// <summary>The same for the rod its own presenter draws.</summary>
        internal float FightRodLying(out float asideDegrees)
        {
            asideDegrees = 0f;
            return LyingInHand((_acts != null ? _acts.Run.Reach.Thing : null) as CarriableTool, out asideDegrees);
        }

        // Under his palm rather than straight ahead of his nose, while he is putting it there.
        private bool PalmIsDown(out float bearing, out Vector2 under)
        {
            bearing = 0f;
            under = default;
            return _acts != null && _acts.TryPalm(out bearing, out under);
        }
    }
}
