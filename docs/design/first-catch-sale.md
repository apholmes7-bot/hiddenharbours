# Selling the first catch at LeBlanc's

## Reproduction on 80fba4b5

Start a new demo game, step ashore, and buy the shellfish licence from Marguerite.
At the morning low, lift the shovel and bucket beside the mailbox, dig a soft-shell
clam and press Interact again to stow it. Return to Marguerite with the bucket still
in hand. Pick the second conversation row.

In PlayMode on day one at 08:19 the bucket showed 1/20, the wallet held 5 coins
after the licence, and the clerk answered that there was only air in the bucket.
The wallet still held 5. The run used keyboard input for the transactions, tool
pickup, dig and stow, with accelerated arrival, creator model confirmation, clock
and position jumps. No catch, licence, money or progress flag was injected.

## Why the same clam sold with the shovel alone

The player has two different places to put the clam. With a container in hand,
ClamBucket.IsAvailable yields to that container. The physical bucket owns its
catch, saved under HeldItems by instance id. With only the shovel, the belt
inventory takes the clam and writes BucketCatch.

Marguerite's dialogue calls CounterSellDesk at seller.leblancs wherever she is.
WharfSellPoint.SellOverTheCounter used only the wired player hold there. It read
the empty belt inventory even while the player held the full physical bucket.
Wendell's delivered-only counter instead read the held container and excluded
its wired boat provider. Neither path looked for a loose catch. A container on
the beach or the deck is outside both hands, and the island store has no remote
claim on the dory's hold.

## Delivery rules

At the counter, the highlighted row quotes the total price for eligible catch.
It checks the loose catch first, then the container in either hand, then the
store's belt inventory. The wharf remains delivery-only. The same order and
market calculation apply on confirmation. The clerk counts the units actually
taken and says how much went into the wallet.

To unload a fish, stand at the deck ice box, open the lid and choose "Take a
fish ashore". The last fish in the hold comes out first. Make room in your hands
if necessary. Any time on ice counts toward its freshness. A bucket set down
on land is outside the sale. On reload it returns to its authored location with
its remaining catch, since ground positions are session-local.
