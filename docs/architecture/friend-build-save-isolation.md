# Friend-build saves and settings — proposal

Status: **PROPOSAL; runtime integration and distribution policy are not accepted.**
Baseline inspected: `bd571ba5c7015086c3518cf911f310ff08f8986f`. This supports P5:
trying a build must not cost an existing harbour. It is release safety within the
current roadmap, not a new save-slot, cloud-save or gameplay system.

This change adds an **unwired pure resolver and EditMode tests**. It does not make
today's executable isolated. Save format remains **v28**. No existing call site,
settings key, product setting, build script, scene or presentation asset changes.

## What exists, and what is reused

Paths and line numbers below refer to the inspected baseline.

| Existing seam | Observed behavior and reuse |
| --- | --- |
| `Assets/_Project/Code/Core/Save/SaveStore.cs:24–34` | `savegame.json` lives directly in `Application.persistentDataPath`; demo adds `demo/`. Reuse `DefaultFileName` and exactly those two `Path.Combine` expressions. `PathForMode` handles a **file** override, not a root directory. |
| `SaveStore.cs:41–63` | `HH_TEST_RUN_SAVE` supplies a full filename only in the editor. Preserve its precedence and its existing demo mapping in any later integration. Do not turn a test environment variable into a player release contract. |
| `SaveStore.cs:72–80,89–125` | Three kept copies are siblings of the selected file; atomic replacement uses `<file>.tmp`. Reuse `KeptPath`, `KeptGameCount` and the write algorithm. Isolation must include all five paths, not just the main JSON. |
| `Assets/_Project/Code/Core/Save/SaveService.cs:49–70,110–116,124–129` | The service opens the save during `BeforeSceneLoad`/`Awake`, remembers `_path`, and saves there on pause/quit. Resolve once **before that read** and retain the choice for the process lifetime. A scene component is too late. |
| `Assets/_Project/Code/Core/Shell/GameSettings.cs:23–32,35–38,47–65,82–83,89–113` | Six stable keys cover four volumes, fullscreen and the tasks note. Settings stay outside save data. Preserve authored defaults when a key is absent; changing namespaces must not import legacy values implicitly. |
| `Assets/_Project/Code/Core/Config/DemoBuild.cs:10,19–45` | `DEMO_BUILD` controls a compiled player mode; the override is editor-only. Reuse the mode as an explicit resolver input. A save folder must never determine gameplay/demo mode. |
| `Assets/_Project/Code/Tools/Editor/PlayerBuild.cs:56–70,80–101,106–153` | `-buildProduct` already selects the product; company is fixed. Builds use a private output-root allowlist and an empty output directory. Product/company/version/backend are restored in `finally`. Reuse this build transaction, do not rewrite it or loosen its output guard. |
| `PlayerBuild.cs:123,132–145` | Demo supplies `DEMO_BUILD`; `build-info.txt` records source/main commits, mode, product and company. Reuse this provenance; it is **not currently a runtime settings manifest**. |
| `tools/build/build-windows.ps1:16–20,205–213` | Product, demo, development and compression are packaging inputs. Dated/source-based package folders distinguish artifacts but do not distinguish the player's saves or preferences. |
| `Assets/Tests/PlayMode/TestRunSave.cs:43–54,64–75` | Editor tests already allocate a per-run file and clear their environment override. Retain that harness; it does not test a built player's startup. |
| `Assets/Tests/EditMode/Save/SaveNeverClobberedTests.cs:62–102` | Existing tests pin editor override/default/demo selection. Keep those assertions. The new tests pin the same default path for the proposed resolver; no existing rule is migrated or weakened. |
| `Assets/_Project/Code/Core/Save/SaveMigration.cs:16` | Current schema is 28. Moving the containing directory requires no schema field or migration. No migration or automatic import is proposed here. |

On Windows, Unity derives the persistent-data directory from company/product;
moving or renaming an executable alone is not a storage namespace. See the
[Unity 6.5 persistentDataPath reference](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/Application-persistentDataPath.html).
Standalone PlayerPrefs uses a company/product registry namespace. The editor has
a **different** registry namespace, so editor-only preference tests cannot establish
player isolation. See the [Unity 6.5 PlayerPrefs reference](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/PlayerPrefs.html).

## Options and costs

`P` below means the runtime-provided persistent-data directory. Proposed switches
and the proposed sidecar **do not exist yet**.

| Option | Save root and settings identity | Benefit | Cost / failure to prevent |
| --- | --- | --- | --- |
| Command line: `--hh-save-root <absolute-directory>` plus `--hh-settings-scope <id>` | Explicit directory; prefix every owned settings key with the validated scope, e.g. `hh.playtest.<id>.full.audio.master`. Demo uses a separate `demo` settings scope. | Reproducible QA runs without rebuilding; launchers can choose disposable roots. | Missing shortcut arguments can silently select legacy state unless an isolated-build marker requires them. Duplicate, missing, blank or conflicting arguments must abort before any save/prefs access. A root alone does **not** isolate PlayerPrefs, including engine-owned display preferences. Requires parser, startup ordering and settings adapter work. |
| Read-only file beside the executable: `playtest-storage.json` | Proposed fields: manifest version, stable build key, storage scope, settings scope and required-isolation flag. Derive an absolute root under a writable per-user **playtest** parent, separate from legacy storage. | Double-click launch works; package carries its identity. Reuse `build-info.txt` provenance to validate the build key. | Parser/versioning/packaging checks; absent, malformed, duplicate-field or mismatched sidecars must fail closed for an isolated player. Read relative to executable location, never working directory. Do not put saves next to the executable: installs and archives may be read-only. Copying a manifest copies its identity; define whether copies intentionally resume one profile. |
| Distinct product name per channel using existing `-buildProduct` | Unity selects a different persistent-data and PlayerPrefs namespace. Resolver's null/default case works unchanged. | Smallest existing Win64 mechanism covering both game-owned settings and Unity's settings namespace. No runtime save redirect needed for **channel** separation. | Builds in the same channel still share progress. Per-build products create many directories/registry keys and restart settings every build; product/window/executable branding changes. Product naming is a distribution decision. Keep normal product unchanged, and verify the build transaction restores project settings even after failure. |

Recommended direction for review: first use an explicitly named **playtest product
channel** to separate friends from normal play, then, if independent builds are
required, add a required sidecar with a per-build storage/settings scope inside
that channel. CLI overrides serve QA and must be enabled explicitly by that
channel's policy. A sidecar plus a CLI override must form one validated request;
do not accept a save-root override while silently retaining a different settings
scope. Product separation alone answers “different channels”, not “every build”.

Keep the channel stable for repeat playtests if continuity is wanted. Use a stable
package identifier for fresh-per-build tests; do not generate a new root from
wall-clock time on every launch. A copied package with the same identifier resumes
the same profile unless an explicit profile choice is later designed. No implicit
copy, scan, migration or recovery from another channel is allowed.

Settings prefixing is only an application-owned-key boundary. Audit all PlayerPrefs
users, including legacy `World/FlagStore.cs:40–45`, before promising full isolation.
Unity's own display preferences are another reason to keep a separate product
channel. Do not change machine-level settings or use `PlayerPrefs.DeleteAll` to
simulate isolation. Retain the six legacy keys byte-for-byte when no scope is set.

## Pure resolver supplied here

`Core.SaveRootResolver.ResolvePath(persistentDataPath, demo, saveRoot = null)`
returns the save **filename**, using a directory root supplied by its caller.

| Inputs | Result |
| --- | --- |
| No explicit root, full | `P/savegame.json`, exactly today's expression |
| No explicit root, demo | `P/demo/savegame.json`, exactly today's expression |
| Explicit root `R`, full | `R/savegame.json` after host-OS absolute-path normalization |
| Explicit root `R`, demo | `R/demo/savegame.json` after the same normalization |
| Explicit blank, relative, drive-relative or invalid path | Exception; never fall back to `P` |

Only `null` means absent. The default branch deliberately does not normalize,
trim or reject legacy inputs that `Path.Combine` accepts. Explicit inputs must
be fully qualified on the **current host** and are normalized using `Path.GetFullPath`;
no working directory, home-variable expansion, filesystem access or Unity API is
consulted. Spaces and Unicode in directory names remain supported. A directory
already named `demo` still gets the demo child: input is always the base root.

The helper consumes no command line, manifest, environment, settings key, time,
seed or static mode. It does not create folders, probe permissions, load a save,
set PlayerPrefs or bootstrap a service. It reuses the store's filename constant.
Its only consumers are its tests. It is not a filesystem sandbox: two requests
can name the same root, or aliases can reach the same directory. It does not
verify whether a path names an existing file, a device, a network share or a link.

**Lead-architect integration proposal, one line only (not implemented):** after
preserving the editor test override branch, replace the final `return DefaultPath;`
in `SaveStore.ActivePath` with
`return SaveRootResolver.ResolvePath(Application.persistentDataPath, DemoBuild.Enabled, startup.SaveRoot);`.
Here `startup` is a **future validated, immutable startup request**, not an existing
symbol. This line is insufficient on its own: the validation and settings work
below must land together before any claim of isolated standalone play.

## Required startup boundary before integration

1. Before any save or settings read, choose legacy or required-isolation policy
   from a compiled channel marker. Requiring isolation only inside the sidecar
   cannot protect a launch where that file is missing. A missing sidecar in an
   isolated build must not turn it into a legacy build. Parse once, reject duplicates/unknown schema and
   invalid scope identifiers, and freeze root, settings scope and compiled mode.
   Preserve the editor's full-file test override separately; never pass that
   filename as `saveRoot` or append a second demo layer to it.
2. Validate the canonical root against the build's approved playtest parent and
   known protected roots. Use path-component boundaries and the filesystem's case
   rules, not a bare string prefix. Reject a root or alias that reaches legacy,
   another build, or another mode. Resolve/reject links and Windows reparse points;
   also handle device/UNC paths explicitly. String normalization alone cannot
   establish ownership, and prechecking a link does not close a later swap race.
3. Create/check only the approved target; reject a file-as-directory, unwritable
   target or ownership-marker mismatch. Mark ownership outside the v28 save, with
   no player identity or machine path in distributable metadata. Prevent two
   writers to one root with a process-lifetime lock. If validation or locking
   fails, exit without creating SaveService or reading legacy PlayerPrefs. Do
   not use `SaveStore.Read`'s null result to recover into a different root.
4. Freeze the validated path before `SaveService.Awake` and all settings readers,
   including `GameSettings.ApplyStoredDisplay`. Maintain it through New Game,
   pause, unreadable-save preservation and quit. Do not recompute it if arguments,
   sidecar or current directory change. Log source of selection and a scope ID
   for diagnostics; redact personal paths from public reports.

This is accident isolation within a trusted local account, not protection from
another process with the same account's filesystem permissions. A formal
hostile-process boundary would need OS isolation and a separately approved design.

## Demo compatibility

The compiled `DEMO_BUILD` flag continues to control scene/content restrictions.
For every selected base root, the demo keeps `demo/savegame.json`, its `.tmp` and
its three kept copies together. Full and demo never auto-import from each other.
The existing editor full-file redirect still passes through `PathForMode` once.
An isolated demo must pair that path with a demo settings scope or distinct demo
product. Today the save subfolder separates demo state but **not** the six settings
keys for standalone builds using the same product. Do not alter that legacy
behavior under this proposal's default branch.

## Proof required for a standalone isolation claim

The new `SaveRootResolverTests` is arithmetic/path proof only. It covers exact
legacy full/demo defaults (including unnormalized inputs), explicit roots,
normalization, spaces/Unicode/trailing separators, invalid roots without fallback,
and disjoint main/temp/three-kept path sets for legacy plus two builds in both modes.
It also pins the limitation that reusing or aliasing a root reuses a save. The
fixture performs no I/O and does not test a running executable or PlayerPrefs.

After integration, run this acceptance test on a disposable OS user/profile and
synthetic v28 saves only; never seed or inspect a person's real save:

1. Prepare builds A and B, each full and demo, and a legacy profile, on the same
   disposable account. Use distinct synthetic save contents and settings values.
   Include every `.tmp` and kept copy in the protected snapshot. Record hashes
   and a recursive directory/registry inventory before launch.
2. Start tracing **before process creation**. Capture filesystem opens/reads as
   well as writes/deletes/renames, and PlayerPrefs registry queries/writes for the
   player process. Alternatively use an approved store adapter that records every
   access starting before bootstrap, backed by an OS trace for bypasses. Hashes
   alone prove no changed bytes; they cannot prove a save was never opened.
3. Launch A directly, via a shortcut and from an unrelated working directory.
   Continue, change all six settings, save, pause, quit, relaunch, and start a New
   Game. Repeat with an unreadable synthetic A save to exercise kept-copy recovery.
   Repeat for B and both demo variants. Assert the exact expected profile loaded
   and resumed, and only that profile's main/temp/kept files and owned keys changed.
4. Assert **zero save opens** and zero settings-key reads/writes under every other
   profile, not merely that its hashes match. Assert all protected hashes and
   inventories are identical afterward, with no stray new files or keys. Shared
   OS/runtime registry reads are not game-settings reads; define the trace filter
   by the protected product namespaces and exact scoped keys.
5. Repeat with missing/blank/duplicate CLI values; absent/corrupt/mismatched
   manifests; relative, drive-relative and traversal paths; case aliases, junctions
   into protected roots, a file used as root, access denial, and a second instance
   claiming the same profile. Required-isolation startup must fail before **any**
   save/prefs read; never silently select legacy. Verify rejection rather than
   assuming an empty or unreadable save means success.
6. Relaunch unmodified legacy builds and the current editor test harness: their
   original paths and keys remain unchanged. Exercise build failure as well as
   success to verify product/company/version/backend restoration. Publish counts
   per executable and per mode; a zero-test or skipped run proves nothing.

The full graph, startup timing, storage permissions, packaged metadata and native
PlayerPrefs need a real player run. CI EditMode or this pure resolver cannot
certify “this executable never opens another build's save”. That release claim
remains parked until the integration and trace-based acceptance are complete.

## Findings and parked decisions

| Finding / failing case at the inspected baseline | Disposition |
| --- | --- |
| `SaveStore.cs:59–63`: set `HH_TEST_RUN_SAVE`, then launch a standalone player of the same product. It ignores the value and selects the shared default. | Existing behavior is intentional for editor tests but unsafe as a standalone isolation promise. Documented; no environment-variable widening. |
| `PlayerBuild.cs:65,113–124` and `build-windows.ps1:205–213`: put two same-product full builds in distinct dated package folders. Both select the same save/settings namespace. | Packaging folders are not runtime isolation. Park distribution policy below. |
| `GameSettings.cs:23–32,35–38,47–65,82–113`: change a setting in one same-product standalone build, then launch another, including demo. The same key is read. A save-root redirect alone leaves this unchanged. | Park settings namespace integration; no key rename, migration or default-value change here. |
| `SaveService.cs:49–70`: try to redirect from a scene script after boot. The shared save has already been opened in `Awake`. | Park startup adapter until architecture review; resolve before service creation. |
| `PlayerBuild.cs:80–84`: choose output outside the private build allowlist. Build is rejected before packaging. | Intentional build-machine constraint, not a save-isolation defect. Keep it; distribute the resulting package separately. |

**PARKED policy questions (no answer assumed):** should friends resume one stable
channel profile across updates or receive a fresh profile for each package; which
product/channel names may be distributed; should settings be shared within the
friend channel or reset per build; and may demo progress ever be imported into
full play? These require distribution/product decisions. Recommendation is
separate channels, optional explicit per-build scopes and no automatic imports.
There is no owner decision needed to review the inert resolver; none of these
choices is encoded into shipped behavior here.
