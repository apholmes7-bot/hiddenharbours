# Fishing from the St Peters shore

## Starting point before this change

The loose tool.rod uses the hand blank, light line and hand reel. The ₲60 gear.rod offer records ownership only. It neither delivers another object nor changes the setup. A coast setup already exists in Tools/RodCoast.

DevFishingInput accepts a held rod on foot or on deck. Hold Space or left mouse, draw back, flick the pointer over water and release. Wait through nibbles, strike on the take, then pull in bursts and rest to shed tension. Space alone will not cast. Both input and FishingController live on the sailing dory. RegionTravelCoordinator hides it until launch, taking the whole fishing loop with it. Its fallback hold also belongs to that boat.

The wharf-head ShoreSpotDef names mackerel, cunner, tomcod, winter flounder and rainbow smelt. Species region rules exclude cunner and tomcod here. Mackerel is the High Summer catch, with smelt and flounder in other seasons. The dory's scene pool includes larger fish such as striped bass and cod. No bait or tackle is assigned to the island handline, so the existing empty-kit rule permits a cast without buying bait. The shipped cod paper covers Atlantic cod alone. None of the wharf species requires it under the current licence catalogue. Unlicensed catches still go back.

CarryHands receives a landed fish. With the loose pail left behind, use E to put it into the starting bucket (PlayerHold / BucketCatch), then sell at LeBlanc's through WharfSellPoint. With a physical bucket, the fish can instead enter the separate container inventory. The carried-container sale is a separate change.

## Verification after the change

On foot, pick up the worn rod in the grass. At the north edge of the wharf or on the bank above it, hold Space, pull the mouse back, flick toward open water and release. Tap Space at the take and ease off between pulls. Stow the fish with E and ask Marguerite to buy the bucket. A fish from the wharf leaves the first dory catch outstanding. The ₲60 coast rod replaces the setup on the same physical item, keeping its location. At base skill it extends a full shore cast from 6 to 8 m and a full boat cast from 12 to 16 m.

Run FirstShoreRodPlayTests in PlayMode for the day-one loop, including a disk reload, followed by a separately funded shop check. The test skips the voyage, moves between stations and samples the actual input state machine. It uses the starting bucket and leaves the loose pail on the ground. With a graphics device, set HH_SHORE_SHOTS to a writable path prefix in an existing directory to save game-camera views. The same assertions run without graphics.

FirstShoreRodTests compares three two-hour windows starting at 08:00, 12:00 and 16:00 on seed 12345. The benchmark gives each attempt ten seconds of handling plus its rolled wait and assumes successful strikes, calm moving water, fresh sales, no prior supply and no paid bait. A dory with cod paper stops at six fish each trip. At the current settings shore lands 13 mackerel for ₲48, the dory 18 fish for ₲149. These are gross scenario figures. Travel, feeding the player, skill, local schools and spoilage are outside the model.

Tune shore range, bite odds and waiting time in Fish/ShoreSpots/StPetersWharfHead.asset. Both rods use Tools/RodParts. Sale values and elasticity come from Fish species assets, island demand and price level from Config/GameConfig.asset, dory capacity from Boats/Dory.asset. All paths are under Assets/_Project/Data.
