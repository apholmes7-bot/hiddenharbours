using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>No thing changes place without a hand going to it.</b> Every kind of thing the common key can act on either
    /// says where the hand goes (<see cref="IHandAct"/>), or stands here by name: because no hand moves a thing in it,
    /// or because it is still to be done. The second list may only grow shorter.
    /// </summary>
    public class EveryHandActIsShownTests
    {
        /// <summary>Nothing changes place by hand: doors, seats, talk, switches, getting aboard.</summary>
        private static readonly string[] NotByHand =
        {
            "BallHitch", "BoatBunk", "BoatCabinDoor", "CabinDoorOffer", "CabinLightSwitch",
            "CrewStepAshoreOffer", "FerryBoarding", "FerryQuestion", "HomeQuestion", "InteriorBed", "InteriorStair", "InteriorWardrobe", "KnockDoor", "SitPoint", "SlipDory",
            "StepAboardOffer", "StepAshoreOffer", "VehicleDoor", "AltMountSide", "VehicleDoorHandle", "VehicleHitch",
            "WashStationPoint",
        };

        /// <summary>Shown by its own work clip, and the catch held back until the hand comes up (ActionTimingDef).</summary>
        private static readonly string[] ByItsOwnClip = { "ClamDig", "PickingBedSite" };

        /// <summary>STILL TO DO. Take a name off when it is done; never put one on.</summary>
        private static readonly string[] StillToDo =
        {
            "BoatFuelTank", "CookingStationFixture", "DeckIceBox", "DoryMendingStation", "FuelPump", "HeldFoodInteraction",
            "PotStackHands", "RoadBed", "WetBucketPoint",
        };

        private const int StillToDoAtMost = 9;

        private static IEnumerable<Type> Kinds<T>() => AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name.StartsWith("HiddenHarbours") && !a.GetName().Name.Contains("Test") && !a.GetName().Name.Contains("Editor"))
            .SelectMany(a => a.GetTypes())
            .Where(t => typeof(T).IsAssignableFrom(t) && t.IsClass && !t.IsAbstract);

        [Test]
        public void Every_kind_of_thing_the_key_acts_on_is_shown_or_named_here()
        {
            var listed = new HashSet<string>(NotByHand.Concat(ByItsOwnClip).Concat(StillToDo));
            var silent = Kinds<IInteractable>().Where(t => !typeof(IHandAct).IsAssignableFrom(t) && !listed.Contains(t.Name))
                .Select(t => t.FullName).OrderBy(n => n).ToArray();
            Assert.IsEmpty(silent, "these change hands with no movement, and nobody said why:\n" + string.Join("\n", silent));
        }

        [Test]
        public void Everything_he_can_carry_and_press_is_taken_and_put_by_the_hand()
        {
            var silent = Kinds<ICarriable>().Where(t => typeof(IInteractable).IsAssignableFrom(t) && !typeof(IHandAct).IsAssignableFrom(t))
                .Select(t => t.FullName).ToArray();
            Assert.IsEmpty(silent, string.Join("\n", silent));
        }

        [Test]
        public void The_list_of_what_is_still_to_do_only_grows_shorter()
        {
            Assert.LessOrEqual(StillToDo.Length, StillToDoAtMost);
            var done = Kinds<IHandAct>().Select(t => t.Name).ToHashSet();
            var kinds = Kinds<IInteractable>().Select(t => t.Name).ToHashSet();
            foreach (string name in StillToDo.Concat(NotByHand).Concat(ByItsOwnClip))
            {
                Assert.IsFalse(done.Contains(name), name + " is shown now: take it off the list");
                Assert.IsTrue(kinds.Contains(name), name + " is no longer in the game: take it off the list");
            }
        }

        [Test]
        public void A_clam_and_a_mussel_are_seen_only_when_the_hand_comes_up()
        {
            foreach (string name in new[] { "DigTiming", "PickTiming" })
            {
                var def = Resources.Load<ActionTimingDef>("ActionTiming/" + name);
                Assert.IsNotNull(def, name);
                Assert.Greater(def.CatchShownSeconds, 0f, name + ": in his hand before he has bent for it");
            }
        }
    }
}
