# Hidden Harbours — Vision & Pillars (CANON)

> This is the anchor document. Every other design doc, agent, and line of code must stay
> consistent with the names, scales, and decisions locked here. If something here needs to
> change, change it **here first**, then propagate. When in doubt, this file wins.

---

## 1. Logline

> Start with two hands and a tide table on a hard, beautiful stretch of the Atlantic Canadian
> coast. Dig clams at low water, earn your first boat and put it right, read the tides, the wind,
> and a market that never sits still, and work your way up from hauling handlines by hand to
> commanding a cargo fleet.

> **Opening note (owner-ratified 2026; canon below in §5.8).** You begin on **St Peters Island**,
> dig clams on the bared low-water flats, and **earn — then repair — your first dory**, which lies
> damaged at the **Nine Mile Creek wharf** (the town's own working waterfront — owner ruling
> 2026-07-25; *no shipwright stands in that region*, and who puts her right is open), before you
> ever sail it home to the cove. The earlier "inherit your uncle's
> dory" framing has been **retired in favour of an earned/repaired dory**; Uncle Ned remains the
> game's departed emotional anchor (the cottage, the memory), but the boat is now *bought and
> mended*, not handed down (§5.8). *This is a phased **M2** opening built as a greybox prototype —
> a deliberate pull-forward, not scope-creep.*

A cozy-but-dangerous fishing-and-trade RPG. Stardew Valley's warmth and daily rhythm, the
painterly atmosphere of Kingdoms Two Crowns, and the ownership/automation depth of Schedule I
and Big Ambitions — set on a working North Atlantic coast.

## 2. Fantasy & tone

You are not a hero. You are a young skipper who inherited very little and a lot of weather — a
cottage, a memory, and a tide that decides what you can do today. You don't even start with a
boat: you dig clams by hand, earn your first dory, and pay to put it right before you can sail it.
The island is beautiful, the work is real, and the sea does not care about you. Success feels
*earned*: the first hold of clams that buys back a broken dory, and the first hold of cod you
caught by hand, are both genuine triumphs;
the first time you ground your boat on a falling tide and have to wait, exposed, for the tide
or a tow, is a genuine gut-punch. Warm, weathered, salt-stained, hopeful.

## 3. The Five Pillars

Every feature must serve at least one pillar. If it serves none, cut it.

| # | Pillar | What it means | What it forbids |
|---|--------|---------------|-----------------|
| P1 | **The Sea Has Moods** | Tide, wind, weather, season and the 24h clock are *real forces you read and respect*, not set dressing. The same cove is a different place at high vs low tide, calm vs gale. | Static, "always the same" water. Weather as pure cosmetics. |
| P2 | **From Dory to Dynasty** | A long, legible ladder of scale: start hauling line by hand in a borrowed dory; end directing a fleet and shipping freight. Growth is *tangible* — bigger boats, more reach, more capability. | Flat progression. Power that isn't visible in the world. |
| P3 | **A Living Working Coast** | NPCs keep routines, the town runs on its own rhythms, the market breathes with supply and demand. The place feels inhabited and reactive, with or without you. | Quest-dispenser NPCs who stand still. A market with fixed prices. |
| P4 | **Earn It, Then Automate It** | You do every job by hand first so it has weight. Then you hire crew and build infrastructure to automate the tedium, shifting from *laborer* to *owner*. | Automation handed out for free. Busywork with no path out of it. |
| P5 | **Cozy, but with Teeth** | Stardew comfort, but the sea is genuinely dangerous: run aground, capsize, lose a load, get lost in fog, get stranded until help comes. Risk gives the coziness stakes. | Frictionless safety. Danger so punishing it stops being cozy. |

## 4. References (and how we use them)

- **Stardew Valley** — structure, readability, daily loop, NPC relationships, cozy clarity. *We borrow its skeleton.*
- **Kingdoms Two Crowns** — painterly parallax, atmospheric light, limited palette, the romance of a small craft against a big world. *We borrow its mood and light.*
- **Schedule I** — owning the supply chain, hands-on-then-delegated operations, logistics as gameplay. *We borrow its ownership depth.*
- **Big Ambitions** — property empire, hiring/managing staff, errands-to-enterprise arc. *We borrow its business scaffolding.*
- **Dredge** (adjacent) — the unsettling, weather-driven side of fishing. *We borrow its sense of menace at sea.*

## 5. Locked Canon — Quick Reference

### 5.1 Title & setting
- **Title:** Hidden Harbours
- **World:** The **Sablewick Banks** — a small fictional archipelago off Atlantic Canada (a blend of Nova Scotia / Newfoundland / Bay of Fundy). Cold North Atlantic, fog, enormous tides, lighthouses, weathered clapboard, lobster traps, working wharves.
- **Vernacular is canon flavor:** use real Maritime/Newfoundland coastal words — *sunkers* (submerged rocks), *rips* (tidal current races), *dory, punt, longliner, dragger, the banks, nor'easter, drownded* (flooded). Keep it warm, not cartoonish.

### 5.2 Perspective & art scale (see `design/art-and-audio-bible.md`)
- **Canonical camera:** ¾ top-down (Stardew base), with Kingdoms-Two-Crowns-style painterly parallax, water, and lighting for mood. **One perspective everywhere** — land, town, and on-water.
- **Scale standard (LOCKED):** **PPU = 32**, **1 world unit = 1 metre**, **base tile = 32×32 px = 1 m²**.
- **Humans** render at a slightly heroic ~1.8 m for readability. **Boats are sized in real metres** so the ladder *reads physically* on screen — a tanker genuinely dwarfs a dory. Constant PPU is what sells the scale fantasy (P2).

### 5.3 Regions (LOCKED names — a prologue home-island + 7 core + commerce layer). Detail in `design/world-and-regions.md`.
| Order | Region | Identity | Gate / why locked |
|-------|--------|----------|-------------------|
| 0 | **St Peters Island** *(prologue; owner-ratified, phased **M2**)* | Your **home island**, cut off from the mainland **except at low tide** (a pure P1 tide-gate). A village of nine homes *(seven until 2026-12-23, 6 until 2026-12-15, when Basil Samson's house was added on the tavern street)* + a school + a general store. **The first week is lived here, and it is the game's demo** *(amended 2026-11-23)*: dig clams at low water on the island flats, buy a **rod** and bait at the store, **buy the broken dory beached on the island from Basil Samson and mend her yourself**, then row and learn fishing basics in island water. **Nine Mile Creek is closed by weather** until the island gate is met (§5.8); then the **tide-gated sandbar** bares as a walking path to it. **It stays your home** for the whole game *(owner, 2026-12-24; it was to come before Coddle Cove)*. | The new opening (built **M2**); the first week and the demo; see §5.8 |
| 1 | ~~Coddle Cove~~ | **Retired on 2026-12-24 by the owner.** It was the home base you sailed to once the dory was mended; St Peters is the home island instead. | None: no player goes there. Its scene, region asset and ids stay, unused |
| 2 | **Shag Rocks** | Tidal reef field of submerged rocks; rich tide pools & shellfish; grounding hazard at low water. | Basic boat + reading tide |
| 3 | **Nine Mile Creek** | The market town: auction house, shops, housing, most named NPCs. *(No shipwright in this region — owner ruling 2026-07-25; where the shipwright's yard lives instead is **open**, see `design/nine-mile-creek-wharf.md` §1.)* | Story unlock (early): opens at the end of the first week on St Peters (§5.8, amended 2026-11-23) |
| 4 | **Cobb's Flats** | Vast tidal flats that become *walkable seabed* at low tide (clams, wrecks, secrets); flood at high. | Tide mastery + tide table |
| 5 | **Fraser's Passage** | Narrows with ferocious tidal currents; must time the tide to transit; fast pelagic fish. | Capable hull + navigation skill |
| 6 | **The Banks** | Open offshore grounds; deepwater groundfish & big pelagics. | Seaworthy offshore boat (dragger-class) |
| 7 | **Gannet Head** | Cold, storm-lashed outer islands; end-game grounds, dangerous weather, rare/legendary fish. | Weather-capable boat + skill |
| ✦ | **Bell Bank** (late/optional) | Permanent fog bank; navigate by instrument and sound; eerie, cryptid fish. | Late-game instruments |
| ⚓ | **The Shipping Lanes** (commerce layer) | Where freight/cargo gameplay and the big ships operate; routes to the mainland and wider markets. | Freighter tier + business unlocks |
| 8 | **East Point** *(added 2026-08-07)* | The **commercial fishing port** on the east side of the home bay — the fleet, the fish trade at scale; a working shore that "almost mirrors Nine Mile Creek". **Takes the market-fleet job Port Greywick held; Port Greywick is retired as a place name** (region ids stay stable — ADR 0009). | Mid-game (lobster/Cape tier) |
| 9 | **Finnigan's Landing** *(added 2026-08-07)* | The island's **main city**, up a channel inland off the bay's north shore — the commercial hub **all vessel sizes can reach**: business, buildings, the big money. A late-game destination the player may *glimpse* early without being granted it. | Late game; visitable early for flavour |
| 10 | **New Scotland** *(added 2026-08-07)* | The **cargo destination across the strait to the south-east** — a long sail, used primarily by the larger cargo vessels; the freight game's far end. | Freighter/cargo tier |
| · | **Governors Island** *(added 2026-08-07)* | **Uninhabited, rocks all around** — the rock-fringed hazard island in the middle of the home bay. Not a port; a place the sea keeps. | None — it gates itself |

> **Canon amendment — owner, 2026-12-24 (names on the chart).** **Coddle Cove is retired (owner, 2026-12-24).** St Peters is the home island, for good. No rule, gate or
> design changed with the names below, and none of these waters is in the game yet.
>
> | Old name | New name |
> |---|---|
> | The Sunkers | **Shag Rocks** |
> | The Drownded Lands | **Cobb's Flats** |
> | Fundy Rips, the Rips | **Fraser's Passage** |
> | The Smother | **Bell Bank** |
> | The Banks | The Banks *(stays)* |
> | Ironbound | **Gannet Head** |
> | Coddle Cove | *retired; home is St Peters* |
>
> Names kept for new places: Timber Bay, Hollett's Harbour, Martin Islands, Port Harding, Port St.
> Aubin, Burnt Point Shore. The common words stay words: *sunkers* are submerged rocks, *rips* are
> tidal races, a *smother* is a thick fog. Other papers may still use the old names; read them by this
> table. Decision records stay as written.

> **Canon amendment — owner-ratified 2026-08-07 (the Hillsborough Bay rulings).** The home world is
> a variant of **Hillsborough Bay, PEI** (the owner's chart): St Peters Island in the bay with the
> home fishing grounds (local fish, mussels, lobsters, crabs) to its north, east and south; Nine
> Mile Creek on the west shore, north of St Peters, reached over the tide-gated bar; coves and
> points along the north shore leading to the channel inland. **Port Greywick is retired**; its
> jobs split across **East Point** (fishing port), **Finnigan's Landing** (commercial hub), and
> **New Scotland** (cargo run). **Shipyards: one of varying sizes at each port** — boats are
> bought, sold and upgraded at yards sized to their harbour (NMC small, East Point working-fleet,
> Finnigan's Landing large). A yard is a **commercial business with a local name — the word
> "shipwright" is not used in-world**; each has an interior and a working yard (boats on supports
> under repair, perhaps boats for sale), and the old placeholder assets are ruled out
> (`design/world-map-plan.md` §3). **Resolved (owner, 2026-08-09): NMC's small yard ABSORBS the
> dory beat** — the 2026-07-25 "no shipwright stands in Nine Mile Creek" ruling is superseded; the
> damaged dory is sold from, and repaired at, the town's small yard business (still never called
> "a shipwright" in-world; the *put-her-right-by-hand* flavour survives as what the yard offers a
> broke newcomer, not as the absence of a yard). Geography detail and the build order:
> [`design/world-map-plan.md`](design/world-map-plan.md). *(Superseded for the **first** dory on
> 2026-11-23 — see the amendment below. The NMC yard keeps selling and repairing boats, for the
> player's **later** boats.)*

> **Canon amendment — owner-ratified 2026-10-06 (NMC household origins).** Nine Mile Creek's eleven
> households (four on the creek, seven at the camp) may come from real places beyond the home bay,
> as the package names them: Halifax, Toronto, Moncton, Sydney, Antigonish, Fredericton,
> Port Hawkesbury, Baddeck, Ontario and the Cabot Trail. At **11:08:49Z**, the owner ruled:
> "does art need to copy those drops? and i go with the overhaul charters 7 decisions except 1, i also lean b".
> Decision 1(b) approves origins and amends canon first. The world remains the **Sablewick Banks**
> and the **Hillsborough Bay variant** ruled above. H1 keeps household text verbatim as data on
> its lot or piece, outside Words and player-facing lines. H13 supplies NPCs, routines and lines
> after the single names slate required by decision 3.

> **Canon amendment — owner-ratified 2026-11-23 (the first week on St Peters, and the demo).** The
> owner ruled: "we will make the first week just on st peters island this will also be the demo of
> the game. we will block NMC until the player progresses within a certain point at st peters." This
> supersedes, **for the first dory only**, the 2026-07-25 (wharf) and 2026-08-09 (NMC yard) readings
> above. Ruled the same day:
> - **The first dory lies beached on St Peters**, broken, and is **sold by Basil Samson**. She is
>   her own hull, not the working dory at the island pier that is used to test boats in development.
> - **He mends her himself at the slip:** materials bought at the St Peters store, then two or three
>   jobs by hand. Each finished step is remembered as a saved progress flag.
> - **The St Peters store** sells rods (a couple of tiers), bait, a rod rack, and what basic dory
>   fishing and shellfish work need. **Boat hardware is sold in Nine Mile Creek only.** The NMC yard
>   keeps selling and repairing boats, for **later** boats.
> - **The week is island-only, blocked by weather only — never a drawn wall** (as the 2026-11-12
>   ruling already said of the intro storm). A boat pushing for another region meets rising wind and
>   sea and is **turned back gently — never damaged or capsized**. The sandbar on foot is blocked by
>   **strong wind raising surf over the bar**; once the surf clears he **walks across** to Nine Mile Creek.
> - **The gate to Nine Mile Creek:** the dory mended, the cod licence held, a fish landed from the
>   dory, shellfish sold, and day 7 or later; **then Ginny gives her word**. The next morning the
>   weather has turned.
> - **Every catch needs a licence** *(ruled later the same day)*. Ginny still buys the shellfish (clam)
>   licence. Finfish such as smelt, winter flounder, mackerel and striped bass need a licence, and so
>   do the trap species (crabs and lobster). Which licences exist, what each covers and where each is
>   sold is **open**; since the first week is on the island, the first ones must be buyable there.
> - **Nothing is ever blocked from digging, catching or trapping** *(ruled later the same day)*. A
>   catch he holds no licence for is **released automatically**; he says "I don't have a license for
>   this <named catch> yet", naming it, and no Notebook entry is made. This covers the shovel, the rod
>   and line, and traps alike.
> - **Lobster and crab licences are a higher tier** *(a direction, ruled later the same day; not a
>   finished design)*. The owner: "on pei these licesnes can worth millions for lobster and perhaps
>   100k for crab … thers a fixes amount of licenses on pei. they are only sold and not created." In
>   the game they are a **fixed number in the world**, never created, only passed between holders,
>   and **far dearer than any counter licence** (lobster dearest). They are **never sold over a
>   counter**. The player first **works as a hand on a lobster or crab boat**; a possible bridge is
>   fishing under the licence of an **older St Peters fisher who refuses to sell**; later he **buys or
>   earns** one. This comes **after the first week**; in the first week a lobster or crab he traps on
>   his own goes back with the spoken line.
> - **The calendar** already starts the game on day 1 of **High Summer** (§5.8 seasons), which is the
>   early summer the owner wants for the first week. No change needed.
> - **The demo ends at Ginny's word** with a closing beat; he can keep fishing from the dory after.
>   The camper trailer on Ginny's lot stays locked to him until he buys it.
> - **The simulation rule holds:** the block is a pure function of world seed + game time + saved
>   progress flags. It never changes or saves the world's wind, tide or sea
>   ([`adr/0062-the-first-week-is-closed-by-weather.md`](adr/0062-the-first-week-is-closed-by-weather.md)).
>
> **Open (not ruled):** which licences exist beyond the clam and cod licences, what each covers, and
> where each is sold (the first ones on the island; proposal for the counter: Rose's post office); the
> exact repair materials and jobs; the prices. For lobster and crab: the number of licences, their
> prices, who holds them, and how one comes up for sale; and recording who holds which licence is
> **saved data that needs the owner's approval before it is built**.

### 5.4 Boat ladder (LOCKED — "Dory to Dynasty"). Detail + stats in `design/boats-and-navigation.md`.
Every tier defines: **length (m)**, **draught (m)** *(how shallow it can go before grounding — ties to tide!)*, **hold capacity**, **crew slots**, **range**, **seaworthiness** *(weather tolerance)*, **handling** *(wind/current vulnerability)*.

| Tier | Boat | ~Length | Role |
|------|------|---------|------|
| 0 | **The Dory** (bought broken on St Peters from Basil Samson, then mended by hand — amended 2026-11-23) | ~4.5 m | Starter. Oars + small outboard. Tiny hold, inshore only, very tide/wind-vulnerable. *Earned with clam money and mended with his own hands at the island slip — no longer inherited (§5.8).* |
| 1 | **Punt / Skiff** | ~6 m | First purchase. A little more capacity and reach. |
| 2 | **Cape Islander** (inshore longliner) | ~13 m | The iconic Maritime workboat. Real range, lines & traps, mid capacity. |
| 3 | **Lobster Boat** (specialist) | ~12 m | Shellfish/trap specialist branch. |
| 4 | **Side Dragger / Trawler** | ~25 m | Offshore nets, big hold. First boat that can safely work The Banks. |
| 5 | **Stern Trawler / Seiner** | ~38 m | Larger offshore, weather-capable; reaches Gannet Head. |
| 6 | **Coastal Packet / Freighter** | ~60 m | Begins the cargo/commerce tier. Bulk hauling & freight contracts. |
| 7 | **Coastal Tanker / Cargo Ship** | ~110 m | End-game logistics. Fleet command, freight empire. |

> The ladder is a *tree near the top*, not a straight line: lobster specialist vs offshore
> trawler are parallel branches before they converge into the commerce tier.

### 5.5 Core systems at a glance (each has its own design doc)
- **Time:** 24-hour clock; one in-game day ≈ 20–30 real minutes (tunable; **ships at 30**). Four seasons. → `design/time-tides-weather.md`
- **Tides:** semidiurnal (two highs / two lows per tidal day), spring/neap cycle on a ~28-day moon. Tide height drives water level, grounding, and seabed access. A readable **tide table** is a core tool. → `design/time-tides-weather.md`
- **Weather & wind:** wind vector + sea state + fog + storms; wind and tidal current apply *physical forces* to boats. Forecasts exist (barometer, harbourmaster, radio). → `design/time-tides-weather.md`
- **Fish:** **100 species** as data assets (not hand-coded), spanning inshore, shellfish, pelagic, flats, deepwater, storm-grounds, and legendary. → `design/fish-and-content.md`
- **Economy:** supply-and-demand market at Nine Mile Creek; storage to time sales; refine/manufacture for value-add; ship to distant markets; hire & manage staff to automate. → `design/economy-and-business.md`
- **NPCs:** handcrafted named core cast with routines + procedurally varied "extras" for crowds/crew. → `design/npcs-and-routines.md`
- **Housing:** start at uncle's cottage; buy / upgrade / refurnish homes, plus commercial property (warehouses, plants, shops). → `design/progression-and-housing.md`
- **UI & inventory (diegetic direction, owner-ratified 2026; M2/M3 shape — *not yet built*):** the world *is* the interface — a minimal HUD where **every readout is gated behind owning its instrument** (a watch reveals the clock, a compass heading, a depth finder depth), a **physical, limited inventory** of hand-crafted objects (two hands, one tool at a time, bucket → cart → boat hold), and **merchants as conversation**. The current M1 always-on HUD and buy/sell menus are **scaffolding** that evolves toward this. → `design/diegetic-ui-and-inventory.md`

### 5.6 Platform & engine (see `adr/0001-engine-choice.md`, `adr/0005-pc-first-target.md`)
- **Engine:** **Unity 6.5**, 2D URP.
- **Target:** **PC-first** (Windows/desktop primary; **landscape**; **keyboard/mouse + gamepad**), with **mobile (iOS/Android) kept as a viable later port** (and console after). This is a *presentation/target* decision, not a design change — the five pillars and all gameplay/sim/economy/content are unchanged. Recorded in `adr/0005-pc-first-target.md`, which supersedes the earlier "mobile-first" framing. Input stays an **intent abstraction** (VS-02): KB/mouse/gamepad become the primary bindings, touch is retained for the port — *bindings retarget, gameplay does not*.
- **Language:** C#. **Content is data-driven** via ScriptableObjects (see `adr/0003-data-driven-content.md`).

### 5.7 Procedural vs handcrafted (see `adr/0002-procedural-vs-handcrafted.md`)
- **Handcrafted:** region macro-layouts, landmarks, the named core NPC cast, quests, the town.
- **Procedural / simulated:** fish spawn distribution, tide-pool & flats contents, weather, wind/current fields, flotsam, "extra" background NPCs, and an optional endless outer-banks zone for late-game.
- **Principle:** *authored where identity and story live; procedural where scale and variety live.*

### 5.8 Story & integration clarifications (resolved open questions)

These resolve questions raised while writing the system docs. They are now canon.

- **Uncle Ned is the departed figure who anchors the opening — but the dory is now EARNED, not inherited (owner-ratified 2026).** Ned remains the game's emotional origin: you inherit his **cottage** *(written as standing in Coddle Cove, retired 2026-12-24; its place on St Peters is not settled here)* and carry his memory, and the tone stays **bittersweet and hopeful, not grim**. **What changed:** the owner has **dropped the "inherit Uncle Ned's dory" framing.** Your first boat is now a **plain damaged dory you buy with clam money and put right** — you *earn* the boat (a stronger P4 "do it by hand first" beat), and only the cottage + the memory are handed down. **Amended 2026-11-23:** she lies **beached on St Peters**, is **sold by Basil Samson**, and **you mend her yourself** at the island slip (this supersedes the 2026-07-25 Nine Mile Creek wharf and the 2026-08-09 NMC yard readings; see the 2026-11-23 amendment under §5.3). Ned is still present at the very start (a remembered moment / his letter); his dog-eared logbook — the **"Ned's Unfinished Lines"** framing questline — together with **Aunt Ginny** still teaches the loop and introduces the town. His memory is carried by the cast (P3). **Reconciliation flag (do not lose this):** the already-built M1 onboarding (`M1-08` / `VS-21`: Ned's logbook + "inherit the dory" at Coddle Cove) is now **partly invalidated** — the inherited-dory beat must be **reworked into a buy-and-repair beat** when St Peters is built. That rework is a **later task**, explicitly logged here and in `design/npcs-and-routines.md` §3.1 so the change is not silently dropped. Full treatment: `design/npcs-and-routines.md` §3.1.
- **The opening arc (owner-ratified 2026, now DECIDED; amended 2026-11-23): St Peters Island, the first week → [buy + mend the dory, row, learn fishing] → [the island gate; walk the tide-gated sandbar] → Nine Mile Creek → home to St Peters.** *(Amended 2026-12-24: it ended at Coddle Cove, now retired.)* *(**Phased to M2**, built as a **greybox prototype** — a deliberate pull-forward of the M2 opening, **not** scope-creep — see `roadmap.md`. It is an onboarding/structure addition that *serves* the pillars, not a change to any pillar or system.)* The decided sequence:
  1. **St Peters Island** — a small **home island cut off from the mainland except at low tide** (a pure P1 tide-gate): nine homes *(seven until 2026-12-23, six until 2026-12-15)*, a one-room **school**, a **general store**, and a broken dory beached on the island *(not the uncle's; amended 2026-11-23)*. An **aunt** teaches the basics (compass + hand skills). You **dig CLAMS at low water** on the bared island flats with a **shovel** (the tell: "two squirting holes" in the wet sand) — the first "catch," **before any rod**. *(Clams are licence-gated — the clam licence is owned by `economy-and-business.md`'s licence system, not here.)* **The first week is lived here, and it is the game's demo** *(amended 2026-11-23)*: buy a **rod** and bait at the store, **buy the broken dory from Basil Samson and mend her yourself at the slip** (store-bought materials, two or three jobs by hand), then row and fish from her in island water. The **cod licence** is bought on the island (where is open). The rest of the world is **closed by weather only**, and opens at the **island gate**: the dory mended, the cod licence held, a fish landed from the dory, shellfish sold, day 7 or later, then **Ginny's word**; the next morning the weather has turned. The demo ends at Ginny's word. Full list under §5.3's 2026-11-23 amendment.
  2. **The tide-gated sandbar to Nine Mile Creek** — as the deterministic tide **falls**, exposed seabed becomes **walkable**, and a **sandbar between St Peters and Nine Mile Creek bares as a walking path at low water** (with boat-crossable channels that **narrow as the tide falls**). This is the **first way to reach the mainland — on foot at low tide, once the island gate has opened and the wind-driven surf over the bar has cleared** (amended 2026-11-23; see `design/time-tides-weather.md` §3.5 and `design/world-and-regions.md` §7). Dawdle past the turn of the tide and the flood seals you out until the next low — P5 at its kindest.
  3. **Nine Mile Creek** — the market town, reached on foot after the first week. Boat hardware is sold here (and only here), and the town's yard sells and repairs the player's **later** boats. *(Amended 2026-11-23: the cod licence, the rod and the first dory moved to St Peters — step 1. The dory is still a **plain bought-and-mended boat**, *not* inherited — see the Ned bullet above.)*
  4. **Home to St Peters** *(amended 2026-12-24 by the owner; it was Coddle Cove)* — once the dory is yours and seaworthy, you **sail her home to the island**, which stays the **home base** for the rest of the game.

  *(Kept as history: Coddle Cove was retired on 2026-12-24 by the owner, and St Peters is the home island.)* St Peters **prepends** the Coddle Cove opening; it does **not** delete it — Coddle Cove stays central and **everything built for it is reused** (it is just **reordered** later in the arc). **The current M1 opening — Aunt Ginny + Ned's logbook at Coddle Cove (backlog `M1-08` / `VS-21`) — remains the M1 stand-in:** when St Peters is built (M2) the *start and onboarding relocate* to the island and the **dialogue/onboarding system is reused, not rebuilt**. **Reconciliation flagged for the M2 pass (do not silently resolve here):** (a) the inherited-dory beat in VS-21 must be **reworked to a buy-and-repair beat** *(the Ned bullet above)*; (b) where **Aunt Ginny** lives across the arc (St Peters school vs Coddle Cove hearth) is settled with `design/npcs-and-routines.md` when M2 is scheduled — intent is **one teaching-aunt** placed to serve the arc.
- **Calendar:** a **7-day week** (six working days + one rest day; one weekday is **Market Day** at Nine Mile Creek). The weekday is owned by `design/time-tides-weather.md` alongside the clock and seasons; NPC routines and the market key off it.
- **Seasons (named):** **Early Spring, High Summer, The Turn** (autumn), **Hard Winter** — 28 days each.
- **Sea-state scale (calm→storm):** **Glass, Calm, Light, Moderate, Lively, Rough, Gale, Storm.**
- **Currency & units:** money is **₲** (informally "coin"); **HU** = hold units (capacity); **FU** = fuel units. Used consistently across the boats and economy docs.
- **Stamina:** a **light energy system** (cozy-genre standard). Hand labour (rowing, hauling, fishing, processing) draws energy; rest, sleep and food restore it; a comfortable home gives a morning buff. Crucially, **hiring staff and automating work removes the energy ceiling as you scale** (P4). Intentionally gentle — never punishing. Owned jointly by `design/time-tides-weather.md` and `design/progression-and-housing.md`.
- **Nine Mile Creek harbour is deliberately deep/dredged** so the market hub never strands you — an intentional exception to P1's "tide is always a force." Deep-draught freighters at the bulk terminal may still want a tide window.

## 6. What this game is NOT (anti-pillars)

- Not a twitchy action game. Tension comes from weather, tide, and risk management, not combat.
- Not a pure idle/automation game. You earn mastery by hand before you delegate (P4).
- Not a grim survival sim. It's cozy first; danger is seasoning, not the meal (P5).
- Not an open-ended procedural blob. The world has authored identity and a sense of place (P3).

## 7. Scope honesty (read this, non-negotiable)

This is a **big** vision — easily several years of work if built all at once. The roadmap
(`roadmap.md`) deliberately sequences it so there is a *fun, shippable game at every stage*,
starting from a tiny vertical slice (the fishing→sell loop, first drawn in Coddle Cove, since retired). **We build the
smallest delightful thing first and grow it.** Any agent or contributor who proposes building a
later-phase system before its phase is reached should be redirected to the roadmap.
