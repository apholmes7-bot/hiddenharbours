using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.EditMode
{
    public class Rig12WorkingDayTests
    {
        const string Characters = "Assets/_Project/Data/Characters/";

        static void CheckClip(string key, string stem, string state)
        {
            var old = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"{Characters}Skin/{key}.asset");
            var visual = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>($"{Characters}{stem}Iso.asset");
            var current = visual.Skin;
            string label = $"{key} {state}";
            Assert.AreEqual($"charskin.{key}_rig12", current.Id, label);
            Assert.IsTrue(old.TryGetClip(state, out var before), label);
            Assert.IsTrue(current.TryGetClip(state, out var after), label);
            Assert.IsTrue(current.DrawsAsMesh(state), label);
            Assert.AreEqual(before.FrameCount, after.FrameCount, label);
            Assert.AreEqual(before.FramesPerSecond, after.FramesPerSecond, label);
            Assert.AreEqual(before.Loop, after.Loop, label);
            Assert.AreEqual(before.Settle, after.Settle, label);
            TestContext.WriteLine($"{label} {after.FrameCount} frames at {after.FramesPerSecond:R} fps");
        }

        [Test]
        public void Raymond_EveryBlockAndBucketStep_KeepsItsTiming()
        {
            void Check(string state) => CheckClip("raymond_poirier", "RaymondPoirier", state);
            var day = AssetDatabase.LoadAssetAtPath<RoutineDef>("Assets/_Project/Data/Routines/RaymondPoirierRoutine.asset");
            Assert.IsNotEmpty(day.Entries);
            bool carried = false;
            foreach (var block in day.Entries.Concat(day.WeeklyDays.SelectMany(d => d.Entries)))
            {
                TestContext.WriteLine($"{block.StartHour} {block.StationId} {block.Activity}");
                Check("walk");
                Check("idle");
                if (block.Doing == null) continue;
                Assert.IsInstanceOf<NpcChoreographyActivityDef>(block.Doing, block.StationId);
                var work = (NpcChoreographyActivityDef)block.Doing;
                foreach (var step in work.Opening.Concat(work.Loop).Concat(work.Closing))
                    if (!string.IsNullOrEmpty(step.State)) Check(step.State);
                if (string.IsNullOrEmpty(work.CarryWalkState)) continue;
                Check(work.CarryWalkState);
                carried |= work.CarryWalkState == "walk_buckets";
            }
            Assert.IsTrue(carried, "The dig includes the bucket walk to and from the flats");
        }

        [Test]
        public void Wendell_EveryVisibleLegOfTheBuyersTrip_KeepsItsTiming()
        {
            // The buyer follows ScheduledTrip instead of a RoutineDef. Use his timetable and truck door.
            var trip = AssetDatabase.LoadAssetAtPath<VehicleTripDef>(NineMileCreekTrips.FishBuyerTripPath);
            var truck = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(
                "Assets/_Project/Data/Vehicles/Meshes/Dually3500VehicleMesh.asset");
            var spec = new VehicleTripSpec(
                NineMileCreekTrips.OutboundRoute(), NineMileCreekTrips.ReturnRoute(),
                NineMileCreekTrips.ParkPost(), NineMileCreekTrips.ParkPostFacing(),
                NineMileCreekTrips.WharfPost(), NineMileCreekTrips.WharfPostFacing(),
                truck.DriveDoorLocal, trip.OutboundDepartureHour, trip.ReturnDepartureHour,
                trip.CruiseMetresPerSecond, trip.WalkMetresPerSecond);
            var plan = VehicleTripPlan.Build(spec, GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay,
                                             out string problem);
            Assert.IsNotNull(plan, problem);
            Assert.AreEqual(VehicleTripPlan.LegCount, plan.BlockCount);
            for (int i = 0; i < plan.BlockCount; i++)
            {
                TestContext.WriteLine($"{plan.DepartureHours[i]} {plan.Stages[i]}");
                Assert.AreEqual(plan.Stages[i] == VehicleTripStage.Driving, plan.DriverAboard[i]);
                if (plan.DriverAboard[i]) continue; // ScheduledTrip hides the driver in the cab.
                CheckClip("wendell_arsenault", NineMileCreekTrips.FishBuyerAssetName,
                          plan.Stages[i] == VehicleTripStage.Resting ? "idle" : "walk");
            }
        }
    }
}
