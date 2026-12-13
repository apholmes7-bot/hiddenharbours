# A trial starting place outlives transport delay

The opt-in two-boat trial used `JoinTimeoutSeconds` twice: once to report an
unanswered connection, and again to abandon a connected participant's starting
place. On main `bd571ba5c7015086c3518cf911f310ff08f8986f`,
`Assets/_Project/Code/App/CoopComposition/CoopDevStart.cs:286` marked placement
complete before the coroutine began. Lines 294-304 then stopped waiting on a
local wall-clock deadline. An assignment arriving one frame later could never
move that boat from the berth, even on subsequent replica binding.

The connection diagnostic keeps its existing timeout and authored value. A
connected, spawned, locally owned replica now waits for the host's valid slot
without a time deadline. `CoopStartingPlace` makes that decision using only
availability, assignment and capacity. Delay changes when the assignment is
observed, not the destination. No slot is invented when the host has not assigned
one. Disconnect, despawn or loss of ownership ends that attempt. A replacement
replica can begin another attempt on binding; the trial's existing restart
policy after disconnection is unchanged.

Only a successful placement marks the bootstrap placed. A separate pending bit
prevents overlapping placement coroutines and is released when the attempt ends.
The berth, authored offsets, capacity, boat movement and teleport call are reused
unchanged. A late assignment now follows the same existing placement path as an
immediate assignment. No ground, buoyancy, geometry or visual asset is changed.

The EditMode fixture checks zero, one and 100,000 waiting frames, all four slots,
invalid assignments and capacity, cancellation, replacement and independent
participants. These are logic tests; they do not prove a two-machine connection
or rendered boat support. The optional trial remains off for ordinary solo play.
This is not the campaign's future saved-bed placement system and changes no save.
