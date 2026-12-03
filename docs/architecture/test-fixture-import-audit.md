# Test fixture import audit

The two reported import warnings have different causes. Neither requires a new
fixture identity, an importer change, or a change to the frozen identity ledger.

## Identity ledger: incomplete local checkout

The native editor reported that `DefIdentityLedger.json.meta` had no corresponding
asset. Inspection found that the worktree's non-cone sparse-checkout patterns
excluded `Assets/Tests/EditMode/Fixtures/DefIdentityLedger.json` alone. Git marked
the JSON as skip-worktree while its meta remained present. A clean tracked status
therefore did not mean that this fixture existed on disk.

The baseline commit contains the JSON (blob
`89013616e4eda7ebb97abe548b260a97ced82f00`). Restore that exact committed file in
the affected checkout before starting Unity; remove its sparse-checkout exclusion
so subsequent branch switches retain the fixture. This is checkout repair, not a
repository content change. Keep the original meta and its GUID
`062d598ae80f430894f44aed6abdc297`. Do not invent a placeholder ledger, append rows,
or accept a regenerated identity to silence the warning.

## Oar test: incomplete final YAML line

The native editor reported that it could not extract the GUID from
`DoryOarMathTests.cs.meta` using its YAML parser and fell back to string matching.
The committed bytes contain an LF after `fileFormatVersion: 2` but end the GUID
line with a lone CR. Replace only that last CR with LF. Keep the existing two-line
meta shape and GUID `5d2ae1e6643343848000fff30a14d774`; the test source and oar
behaviour do not change.

## Verification and limits

`FixtureImportMetadataTests` checks both fixture/meta pairs, exact original GUIDs,
and complete LF or CRLF lines. Its four cases run without Unity as well as in
EditMode. The existing `tools/check-metas.mjs` remains the project-wide identity
and pairing guard; its rules and assertions are unchanged.

The original checkout reproduces two focused failures: the missing ledger and
the oar meta's trailing CR. After checkout repair and the one-byte correction,
all four focused cases pass. The materialized ledger must hash to the blob above;
neither its contents nor its meta is part of this diff.

No native editor was launched for this audit: the allocated leases were consumed.
The prior native warnings establish the symptoms, while these checks establish
the disk repairs. A fresh native import still needs to confirm that both warnings
are absent; no native import or full Unity test-suite pass is claimed here.
