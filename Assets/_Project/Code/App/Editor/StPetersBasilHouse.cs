#if UNITY_EDITOR
using System;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Basil Samson's house</b> (the tavern street, stage 2; owner 2026-12-15: option 3 in stages, the second stage
    /// one house on the south road for Basil, who shared the sage cottage with Junior). It stands on the ground the
    /// first stage kept for it, between the net loft and the woodshed, its door to the road.
    ///
    /// <para><b>The shell and the rooms are the white gable's</b>, the village kit's sheet and the interior kit's two
    /// rooms (the painted kitchen, stair and parlour below, the bedroom above), stood the way every village house is:
    /// the village decor prefab's renderer, sorter and light binder (its windows glow by the same dusk as every other
    /// home), and <see cref="StPetersInteriors.Stand"/> under it with this site's own plan
    /// (<see cref="PlanKey"/>), which gives the ground floor his bed. The white gable's own twin stands 77 m away at the
    /// east end of Green Row, in no frame with this one.</para>
    ///
    /// <para>Built as one prefab (<see cref="StPetersTavernStreetBuilder"/>, piece <see cref="Name"/>) and stood by the
    /// tavern street's named scene step, which also gives the instance the stripped room the routine station points at.
    /// His home station and the lane from his door are <see cref="StPetersRoutines"/>' own, measured from here.</para>
    /// </summary>
    public static class StPetersBasilHouse
    {
        /// <summary>The piece's name: the house's GameObject name in the scene, which is how the routine layer finds
        /// the room (<c>StPetersRoutines.Place</c> indexes rooms by their building's name).</summary>
        public const string Name = "basil_house";

        /// <summary>The village kit sheet and the interior kit rooms the house is made from.</summary>
        public const string ShellKey = "whiteGable";

        /// <summary>The house's upper-level plan key, named after the SITE (the build is shared with the white gable,
        /// whose ground floor keeps its own furniture).</summary>
        public const string PlanKey = "basilHouse";

        /// <summary>The ground centre: the house reserve the first stage kept between the net loft and the woodshed.</summary>
        public static readonly Vector2 Site = new Vector2(-24f, 8.6f);

        /// <summary>The village sheet's placement (refuses when the kit is not baked).</summary>
        public static VillageBuildingCatalog.Placement Shell()
        {
            VillageBuildingCatalog.Placement shell = VillageBuildingCatalog.Find(ShellKey);
            if (!shell.IsValid) throw new InvalidOperationException($"no {ShellKey} in the village building contract.");
            return shell;
        }

        /// <summary>The facing that turns the door to the road, south: found from the bake's door anchors, as every
        /// village door is (<see cref="StPetersVillage.FacingToward"/>), never typed.</summary>
        public static int Facing() => StPetersVillage.FacingToward(Shell().Entry, Site, Site + Vector2.down);

        /// <summary>The ground floor's footprint as it stands at <see cref="Site"/>.</summary>
        public static InteriorFootprint Footprint()
        {
            InteriorCatalog.Placement room = InteriorCatalog.FindRoom(ShellKey);
            if (!room.IsValid) throw new InvalidOperationException($"the interior kit has no room '{ShellKey}'.");
            return LightStationInteriors.FootprintFor(room, Facing(), Site);
        }

        /// <summary>His lane junction: a stride in front of the door, as the tavern's is.</summary>
        public static Vector2 Dooryard => Footprint().DoorWorld + Vector2.down * StPetersTavern.DooryardStrideMetres;

        /// <summary>Why his home station is where it is (the routine table's words for it).</summary>
        public const string HomeWhy =
            "Basil's own house on the tavern street, just inside his door — the boat man's, on the road to the slip";

        /// <summary>His home station: just inside the door, as every villager's home station is.</summary>
        public static Vector2 HomeStand => StPetersRoutines.InsideStandPoint(Footprint(), 0f);

        // ---- the rooms ------------------------------------------------------------------------------
        // The white gable's ground room, door at +y, +x to the left coming in (the room frame of every furnishing):
        // the kitchen is painted at the back left (stove x 1.7, table x 1.1, y -3 to -4), the stair rises up the
        // middle from y +0.7 to the back wall (x -0.3 to -1.4), the fridge and a cupboard stand at the back right
        // and the parlour's settee and armchair at the front left. The front right, between the stair foot and the
        // right wall's painted cupboard, is the one clear floor: his bed goes there, its head to the front wall.

        /// <summary>His bed's place on the ground floor (room frame).</summary>
        public static readonly Vector2 BedAt = new Vector2(-1.95f, 2.55f);

        /// <summary>The site's plan: the white gable's empty upper room, as the white gable has it (no way up is
        /// stood in any white gable yet), and the ground floor with his bed.</summary>
        public static StPetersInteriors.UpperLevelPlan Plan() => new StPetersInteriors.UpperLevelPlan(
            ShellKey + "Upper",
            Array.Empty<StPetersInteriors.Furnishing>(),
            Array.Empty<StPetersInteriors.Furnishing>(),
            Array.Empty<StPetersInteriors.WallRect>(),
            groundFurnishings: new[]
            {
                new StPetersInteriors.Furnishing("bed", BedAt, 4,
                    "Basil's bed, on the clear floor at the front right between the stair foot and the right wall's " +
                    "cupboard, its head to the front wall. Somebody else's bed: a polite refusal, never a save",
                    StPetersInteriors.InteriorFixture.OwnerBed, HiddenHarbours.Core.PillowSide.PlusY),
            });

        /// <summary>The house's GameObject (the caller saves it as the prefab): the white gable's village decor
        /// prefab at the south-door facing, with the rooms stood under it. Throws when the art or the rooms are missing.</summary>
        public static GameObject Build(string objectName)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(
                             $"{StPetersTavernStreetBuilder.VillagePrefabFolder}/Village_{ShellKey}.prefab")
                         ?? throw new InvalidOperationException($"no Village_{ShellKey}.prefab");
            int facing = Facing();
            var go = (GameObject)UnityEngine.Object.Instantiate(source);
            go.name = objectName;
            var shell = go.GetComponent<SpriteRenderer>();
            shell.sprite = VillageBuildingCatalog.LoadFacing(Shell(), facing)
                           ?? throw new InvalidOperationException($"no {ShellKey} sprite at facing {facing}.");
            if (go.GetComponent<YSortSprite>() == null) throw new InvalidOperationException($"Village_{ShellKey} has no sorter.");
            if (!StPetersInteriors.Stand(go, shell, ShellKey, facing, null, PlanKey))
            {
                UnityEngine.Object.DestroyImmediate(go);
                throw new InvalidOperationException($"the {ShellKey} rooms did not stand under {objectName}.");
            }
            return go;
        }
    }
}
#endif
