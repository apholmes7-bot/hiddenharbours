# Packaging the island week

Run the Windows build with `-Demo`. The direct Unity entry point takes `-buildDemo`. Keep the project idle until Unity exits. The normal script skips the mainland road bake and moves the packed inventory into evidence before packaging. A direct build puts `demo-payload.tsv` beside the build report. Its columns are packed bytes and path. Packed sizes describe the contents before container compression. Use the build report for the installed size.

## Two checks answer different questions

The [baseline](demo-baseline.md) occupied 2,292,553,304 bytes even though its source closure measured 554,364,191 bytes. DemoContentClosureTests traces St Peters, settings, global Resources and StreamingAssets, measures project files and checks foreign folders on direct scene edges. The cap stays at 631,000,000 plus 16,777,216 bytes. A compressed PNG on disk can expand to tens of megabytes in the player. A catalog counts as a legitimate root even if some entries are unused. A folder check on St Peters misses global roots, later edges and individual files in shared folders. East Water also ships. The engine, Mono and imported data are outside the source estimate.

DemoPayload.Verify checks the successful Windows demo build. It groups actual packed source paths, inventories the player's StreamingAssets directory separately and fails with the offending paths before the completion stamp is written. An empty report fails too. DemoBuildTests exercises the policy. Check the inventory whenever moving or renaming content. This is a guard for known regional naming conventions and fleet directories, not a proof of gameplay reachability for arbitrary files.

## What stays

* Keep the dory and its island outboard, the Cape Islander arrival, working punts and Monique Landry's inshore hardtop. Keep the damaged dory offer and the outboard offer. DemoPayload.Fleet names the allowed hulls.
* Keep both island scenes. Five exceptional paths in BoundaryData support closed edges, wind and visiting characters. These are the Nine Mile Creek and West Water definitions, the Nine Mile Creek wind profile, the bar crossing and the evening passage. Nothing in StreamingAssets is required today. A new dependency should get an explicit review.
* Shared audio stays. The only region theme set in the reference report belongs to St Peters. Creek is a positional ambience. No separate foreign sprite atlas appeared in the packed list. No importer or shader settings change.

## Source safety

DemoBuildStage saves original catalog bytes under `DemoBuildStage~/Assets`, filters reference arrays, and temporarily moves unwanted automatic roots there with their metadata. Only the temporary scene copy loses its disabled developer picker roster. The scope restores inputs on success or exception and refreshes the asset database. A remaining staging directory blocks both builds through PlayerBuild. After a hard interruption close Unity, inspect the mirrored paths, restore original files with their matching metadata, and verify the working tree before moving the backup aside. Full builds use their original scene list, road bake, catalogs and compression options.
