# Photo loading: budgets and historical preservation

Review of [PR #1643](https://github.com/apholmes7-bot/hiddenharbours/pull/1643),
finding 2, against base `bd571ba5c7015086c3518cf911f310ff08f8986f`.
Scope: M2 photography, P3 Living Working Coast. This is a design contract;
it adds no runtime limit, changes no camera setting and does not migrate a save.

## Decision

Keep valid historical v28 photos, including images larger than today's capture
size and albums above today's per-player capacity. The capture budget is not a
load-validity rule. Do not resize, re-encode, clear, evict or rescore a valid photo
to make it fit a new budget. Keep its subject rows and ownership as well as its image.

A future bounded loader must distinguish **over resource budget** from **invalid
image** and refuse an over-budget load without replacing or changing the original
save. It must not route that refusal through today's null-means-new-game path.
This chooses preservation on refusal; it does not promise that an arbitrarily
large historical save can be loaded with bounded resources.

## What the current implementation actually limits

| Layer | Current rule | Source at the reviewed base |
|---|---|---|
| New shutter | Refuses a new row when that player's count reaches capacity; does not evict old rows | [PhotoAlbumRows.cs](../../Assets/_Project/Code/Core/Save/PhotoAlbumRows.cs), `Count` and `Add`, lines 25–74 |
| Current capture | Authored capacity 60, image 48 x 34 | [PhotoCamera.asset](../../Assets/_Project/Data/Resources/Photography/PhotoCamera.asset), lines 18–20 |
| Stored image | Each side is 1–255; decoded length must equal `2 + 2*w*h` | [PhotoThumbnail.cs](../../Assets/_Project/Code/Core/Photography/PhotoThumbnail.cs), `Bytes`, lines 129–138 |
| Loading | No photo count, subject count or image-size limit from the camera Def; valid image strings are kept verbatim | [SaveMigration.cs](../../Assets/_Project/Code/Core/Save/SaveMigration.cs), `HealPhotos`, lines 948–992 |
| File / JSON | Reads the entire file, then parses the complete DTO before migration | [SaveStore.cs](../../Assets/_Project/Code/Core/Save/SaveStore.cs), `Read`, lines 134–145; [SaveSerialization.cs](../../Assets/_Project/Code/Core/Save/SaveSerialization.cs), lines 22–36 |
| Album presentation | Builds entries for every matching player row and validates each image again | [NotebookPhotoPage.cs](../../Assets/_Project/Code/World/Photography/NotebookPhotoPage.cs), lines 23–55 |

`TryReadSize` and `IsValid` both call `Bytes`: they allocate the complete decoded
byte array, even though they do not create a pixel array. `Decode` additionally
creates `Color32[w*h]`. Base64 with a huge decoded payload is checked against its
header only **after** that allocation. A cap added only to `HealPhotos` cannot
bound the preceding file read or JSON parse. A cap on valid decoded dimensions
alone cannot bound input strings or the number of records.

Existing repair still removes null photos, subjects without ids and photos left
without subjects; normalises keys, time, scores, poses and counts; repairs numbers;
sorts by number; and clears malformed thumbnails. This review does not alter that
policy. An old size, a high row count or extra accepted Base64 whitespace is not
malformation. Nonempty unknown subject ids survive repair. Saved scores remain
historical facts rather than being evaluated against today's camera Def.

## Count the different costs separately

For valid dimensions, raw RGB565 bytes are `R = 2 + 2*w*h` and canonical Base64
characters are `C = 4*ceil(R/3)`. These calculations describe the image payload,
not the complete JSON save, peak managed memory or graphics allocations.

| Image size | Raw bytes R | Canonical Base64 characters C |
|---|---:|---:|
| 1 x 1 | 4 | 8 |
| 48 x 34 (current capture) | 3,266 | 4,356 |
| 64 x 64 | 8,194 | 10,928 |
| 255 x 255 (largest representable valid image) | 130,052 | 173,404 |

Sixty current captures contain 195,960 raw image bytes and 261,360 canonical
Base64 characters. Canonical Base64 is ASCII, so its UTF-8 payload costs 261,360
bytes; UTF-16 string content alone costs 522,720 bytes before string headers,
DTOs, JSON text, temporary decoding arrays, pixel arrays or rendering resources.
JSON field names, other saved fields, quotes and formatting cost extra.

The approximately 255 KiB figure in [ADR 0066](../adr/0066-save-v28-photo-album.md)
is therefore a **normal-capture thumbnail payload estimate per player**, not a
maximum total save, historical album or load-memory budget. Its four-player
example is 1,045,440 canonical characters; it is not an enforced player limit.

`SavePlayerKeys.Normalise` maps only null/empty keys to `player.local` and preserves
other strings. `PhotoAlbumRows.Count` applies the cap per normalised key; all players
share `SaveData.Photos` and the picture-number namespace. The reviewed photo path
has no global row cap or limit on distinct nonempty player keys. Do not multiply
60 by an assumed co-op size and call that a compatibility limit. Measure both
per-player and total rows, subjects, source characters and decoded bytes, including
unknown/inactive players. Never remove their rows to admit the local player's.

### Whitespace and source size

`Convert.FromBase64String` accepts space, tab, carriage return and newline in
the encoded text. Inserting accepted whitespace does not change decoded image
bytes. `IsValid`, `SetThumbnail` and load repair accept that string and retain its
original spelling; they do not canonicalise it. Consequently `stored.Length`
can exceed `EncodedLength(w,h)` by an arbitrary amount while the image stays valid.

Charge three distinct quantities: actual source file bytes (including JSON
escapes), actual decoded JSON string characters (including Base64 whitespace),
and decoded image bytes. Tabs/newlines need escaping inside JSON, and a JSON escape
can also spell a normal Base64 character: raw file size is not recoverable merely
from the thumbnail's string length. Normalise neither representation during load.
Canonical length remains useful for reporting normal capture cost, not for
rejecting historically accepted spellings as corrupt.

## Contract required before enforcement

The following describes a future Core/save change, not behavior implemented here.

1. Use separate load outcomes for missing, malformed, unsupported and over-budget
   input. The latter must stop before migration publishes any new current save.
   Preserve the original bytes at their original location; keep autosave, manual
   save, quit-save and fresh-game fallback from replacing that file on this path.
   A later deliberate new-game choice is a separate action.
2. Bound the bytes actually read from the opened input, not only a pre-read file
   length. Count raw bytes before full buffering. Bound JSON nesting, strings,
   collection rows and subject rows before constructing an unbounded DTO graph.
   Checks after `JsonUtility.FromJson` are insufficient for that guarantee; this
   needs a reviewed parser/preflight or streaming design with matching JSON rules.
3. Inspect the unescaped Base64 stream without allocating its full decoded output.
   Count source characters and significant characters separately; validate alphabet,
   padding and accepted whitespace. Decode the two header bytes with bounded scratch,
   derive the expected raw length using checked wide arithmetic, and require the
   complete decoded length to match. Handle the 255 x 255 case including its Base64
   padding. Only allocate the validated, budgeted image buffer afterwards.
4. Check every aggregate with overflow-safe arithmetic. Maintain independent total
   and per-player counters; an album cap is a capture rule, not a substitute for
   either. Include subjects, ids and other strings as well as images. Count total
   input before grouping by player so unbounded distinct keys cannot bypass limits.
5. A budget breach is a refusal of the whole load, with no partially repaired or
   truncated album installed. Even an image that might be malformed remains
   **unclassified** if validating it would exceed the resource budget; do not clear
   it under the malformed-image policy. Preserve the original for a compatible
   build or a separately reviewed recovery tool.
6. Keep historical image bytes, dimensions, strings and valid record values on a
   successful load. No new resampling, canonicalisation, subject pruning, score
   sorting or cap eviction. Separately cap simultaneous image-decoding/cache work
   if needed; pagination or eviction of a decoded cache must not delete saved data.

No new numerical resource thresholds are selected here. The codec supplies a
representation bound per **valid decoded image**; it supplies no compatible bound
on album count or whitespace. Before a runtime PR, measure peak allocation and
load time on representative multi-player and historical saves, then publish named
limits for input bytes, string characters, rows, subjects, total decoded work and
concurrent decoded images. Keep platform resource policy separate from editable
capture settings. Report which previously accepted inputs each limit would refuse.

The refusal path also needs service integration: currently `SaveService.Open`
(lines 110–116) turns null into `NewGame`, and `Save` (lines 146–162) can later
preserve an unreadable file as a backup and write a fresh game at the active path.
That existing backup is valuable, but does not meet this contract's requirement
to leave an over-budget active save unchanged. A photo-only validity predicate
cannot safely implement the loading decision on its own.

## Evidence and implementation acceptance cases

Reuses the current codec, album helper, player-key normalisation, v28 DTOs,
migration, store/service and album presentation. No alternative loader was built.
The existing `PhotoPolaroidTests` pin the shipped capture costs and malformed-image
repair. PR #1643's `PhotoAlbumContractTests` already cover albums above today's cap,
larger historical images and preserved whitespace; that draft's files are untouched.

A standalone .NET arithmetic/decoder probe confirmed all four sizes in the table,
five whitespace variants, and 200,000 leading spaces preserving the same 3,266-byte
image. This is not a Unity, migration, allocation-budget or load-safety test. No
native tests were rerun for this documentation-only review.

Before enforcement, the runtime change must prove:

- v27 still migrates to an empty album; v28 valid historical images (1 x 1 through
  255 x 255), over-cap albums, foreign keys and unknown subjects survive unchanged
  apart from pre-existing repair. New shutter attempts still respect each player's cap.
- Canonical and whitespace-bearing forms produce equal decoded pixels and retain
  distinct source strings. Exercise JSON-escaped whitespace and encoded characters,
  invalid padding, a zero header dimension and valid Base64 with a mismatched length.
- For every proposed threshold, exact-limit input succeeds when otherwise valid;
  one-over-limit refuses before excess allocation. Cover many players with small
  albums, one large album, many empty-image rows, long ids and large subject lists.
- Refusal leaves the original bytes/hash and active path unchanged through title,
  resume, quit and save requests, without publishing a partial save. Use isolated
  test files only; do not test by opening or writing a player's save.
- Measured peak memory includes raw JSON, decoded strings, DTOs, validation scratch
  and visible-image caches; adversarial whitespace and oversized encoded payloads
  cannot trigger a full unbounded decode before the limit is checked.
