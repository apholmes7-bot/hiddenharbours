# Nine Mile Creek fish plant and parish hall

The scene already places both prefabs under the buildings root. Their doors stay at
(-245, -49) on the plant and (-159, 62.82) on the hall. The new art travels with
the prefabs, their set pieces, lamp mounts and the two StoreFront assets. No scene
step is needed. Leave the scene closed.

## Reapply the dressing

With the checked-in sprites and definitions, run the Unity editor method
`HiddenHarbours.App.Editor.NmcCommunityHallArt.DressPlantAndHall`.
It updates both prefabs and fronts. For a changed plant kit, first run
`HiddenHarbours.App.Editor.NmcFishPlantArt.BakeAndDress` to import the set pieces.
Keep the existing asset identities. Check the empty placement plan with
`NmcBuildingShellsTests.TheStepsOverTheCommittedSceneChangeNothing` and walk both
entrances with `NmcPlantHallPlayTests`.

The plant uses 24 of 28 kit sheets. The time clock has no support at the low cut wall,
the stalls conflict with the fitted washroom, and the kerb and bollard have no
assigned locations. Their definitions are available. The original ice box, skip and
wheel stops remain. The intake, gate and court lights use kit anchors.
The working day is 05:30 to 18:00. The roof lights and wall glass share one sheet
at 100/255 opacity during that shift, including daylight. The sign and outside lamps can light after closing.

The board reads THE PARISH HALL from `lot.nmc_parish_hall`. Eight existing gym
sprites sit over the fitted layout. Both buildings use the wholesalers' shell
renderer and material. Main has no separate roof snow mask for these four shells.

## Unplaced building art

- `NmcVehicleDealer` has offers and a planned key scene, with no placed showroom or assigned lot. Site the proposed 36 × 28 m lot, check road access and fit a seller counter and vehicle handover.
- `NmcIndustrialShed` has a seller and offers but no assigned repair yard. Site the proposed 48 × 36 m yard, check truck turns and fit the shed, loading space, counter and handover.
- `NmcGymHall` has no separate lot. The gym occupies the 8 × 6 m back room on the wharf plan’s parish lot. A standalone gym needs a siting decision and a new entrance and interior plan.

See [dealer lot](../world/nmc-dealer-lot.md), [gym](../world/nmc-gym.md) and `KeyScene_nmc_wharf`.

## The old store

The teal `GeneralStore` at (-206, 116) still sells the player `gear.rod` through `GearShop` and `seller.nmc_chandlery`. Claudette Boudreau keeps the shop, stands on its step and starts and ends her van’s fuel run there. The existing walk-in `NmcChandlery` on Water Street (`NmcMainStreet_chandlery`, planned lot at -160, 237.26) is the drawn replacement. The wharf plan marks the teal site as the old location. The Water Street shell already stands, with trade still at the teal house. Move the offer, keeper, van bay and routes together and update the arrival check before retiring the old store.
