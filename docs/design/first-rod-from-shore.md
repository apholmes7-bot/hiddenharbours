# St Peters rod audit

The loose tool.rod uses the hand blank, light line and hand reel. The ₲60 gear.rod offer records ownership only. It neither delivers another object nor changes the setup. A coast setup already exists in Tools/RodCoast.

DevFishingInput accepts a held rod on foot or on deck. Hold Space or left mouse, draw back, flick the pointer over water and release. Wait through nibbles, strike on the take, then pull in bursts and rest to shed tension. Space alone will not cast. Both input and FishingController live on the sailing dory. RegionTravelCoordinator hides it until launch, taking the whole fishing loop with it. Its fallback hold also belongs to that boat.

The wharf-head ShoreSpotDef names mackerel, cunner, tomcod, winter flounder and rainbow smelt. Species region rules exclude cunner and tomcod here. Mackerel is the High Summer catch, with smelt and flounder in other seasons. The dory's scene pool includes larger fish such as striped bass and cod. No bait or tackle is assigned to the island handline, so the existing empty-kit rule permits a cast without buying bait. The shipped cod paper covers Atlantic cod alone. None of the wharf species requires it under the current licence catalogue. Unlicensed catches still go back.

CarryHands receives a landed fish. With the loose pail left behind, use E to put it into the starting bucket (PlayerHold / BucketCatch), then sell at LeBlanc's through WharfSellPoint. With a physical bucket, the fish can instead enter the separate container inventory. The carried-container sale is a separate change.
