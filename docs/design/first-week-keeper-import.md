# First-week light keeper: import evidence

The keeper's routine does not need a speculative YAML repair. Unity imported it
on the audited baseline, and the existing keeper tests passed. Its authored
schedule and words are unchanged by this follow-up.

The source is `Assets/_Project/Data/Regions/StPetersKeepers/AlbanDoucetRoutine.asset`.
Lines 22 and 30 contain unquoted `: ` inside the `Why` notes. A strict PyYAML check
rejects that spelling, but a generic parser's result does not establish how
Unity imports the asset.

[CI run 47016787897](https://github.com/apholmes7-bot/hiddenharbours/actions/runs/47016787897)
completed successfully at `242ae6bd50ad632f3b390f71813727e30307e44e`.
Its EditMode results record **5 passed, 0 failed, 0 skipped** cases in
`StPetersKeepersTests`. These include loading both keeper routines, resolving
their stations and checking the committed scene against the keeper builder.
`FirstWeekCompletionTraceTests.FirstWeekData_13_GivenPaint` also passed; it loads
the paint giver's routine and requires an interruptible island appointment.
The routine and existing keeper fixture at that head are identical to the
`bd571ba5c7015086c3518cf911f310ff08f8986f` baseline used here.

The added `TheLightKeepersRoutine_ImportsEveryStopAndItsFullWhyText` case requires
all four imported hours, station ids and complete notes, including both colons.
The keeper fixture now has **6 cases**. This new check still needs current-head
Unity execution; the earlier five passing cases are baseline evidence, not a
claim that the new case ran. A local editor launch was refused because another
editor was running, and no local editor was launched.

If the new guard fails, inspect the imported fields and importer messages before
changing content. Do not change the schedule, rewrite the prose, relax the
assertions or infer a visual failure from a strict-parser warning.
