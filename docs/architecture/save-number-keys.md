# The save's small numbers: register of keys

`SaveData.Numbers` (save v36, ADR 0072) is one list of rows, each a `Key` and a `Value` (a double). Code:
`Core/Save/SaveNumbers.cs`; `SaveNumberKeys` builds every key and refuses one that no family below covers.

Rules:
- **Append-only.** A published key is never renamed, reused or given another meaning. A retired one stays listed.
- Small letters, digits, underscores and dots; 128 characters at most.
- **No row means what the game did before the number was kept.** It is not 0.
- A key a build does not know is kept and written back: it belongs to a newer build.
- Nothing that has a place, a list or contents goes in here. Yes/no goes to the notes (`OnboardingFlags`).
- A new family needs a line here and one in `SaveNumberKeys`; `SaveNumbersTests` fails when they differ.

| Key | Value | No row means | Written by |
|---|---|---|---|
| `market.<market>.supply.<kind of fish>` | how much of that fish still lies there from his selling | full price | `Economy/Market.cs` |
| `market.<market>.settled_day` | the day number (0 is the first) that supply was last worked down to | nothing sold there yet | `Economy/Market.cs` |
| `said.<player>.line.<line>` | the day number the line was last said to him | never said | `World/NeighbourTalk/NeighbourTalk.cs` |
| `headlamp.<player>.worn` | 1 on his head, 0 in his pocket | in his pocket | `Art/WalkerLights.cs` |
| `headlamp.<player>.lit` | 1 switched on, 0 off | off | `Art/WalkerLights.cs` |
| `mending.<job>.minutes` | game minutes already worked on an unfinished job | not begun, or finished | `Economy/DoryMendingSession.cs` |
| `coupled.<vehicle>.to.<trailer>` | 1 while that trailer hangs on that vehicle (their keys in `RoadVehicles`) | not coupled | `Vehicles/BallHitch.cs` |
| `dirtloop.<loop>.best.<vehicle>` | best time in whole tenths of a second, smaller is better; the vehicle is the model's id | never finished | the dirt track, not built on this branch |
| `dirtloop.<loop>.paid_day` | the day number the daily coins were last paid | never paid | the dirt track, not built on this branch |
| `cafe.<cafe>.price.<dish>` | coins asked for one of it | the price in the cafe's asset | the price lesson, not built yet |
| `cafe.<cafe>.jar` | coins put in the till, all days together | none | `World/Cafe/CafeServing.cs` |
| `cafe.<cafe>.soup` | bowls left in the pot on the day `soup_day` names | a full pot | `World/Cafe/CafeServing.cs` |
| `cafe.<cafe>.soup_day` | the day number that count belongs to; on any other day the pot is full | a full pot | `World/Cafe/CafeServing.cs` |
| `cafe.<cafe>.lesson` | 1 the keeper has shown him the serving, 2 he has served somebody | neither | `World/Cafe/CafeServing.cs` |
| `cafe.<cafe>.meal_day` | the day number he last ate the meal a helper is given | never | `World/Cafe/CafeServing.cs` |
