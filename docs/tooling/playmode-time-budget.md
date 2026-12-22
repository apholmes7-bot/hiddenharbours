# Missing PlayMode reports

## Offline diagnosis at 1542ecd629686c7fe2763b884c1c87d60bda264c

The **130 minute PlayMode step** is the leading suspect in the two December
runs with green EditMode and absent PlayMode XML. The local dusk investigation
measured 127 minutes launch to exit on the original change. Two unfiltered
Null runs of the same merged revision took 134m30s and 106m26s in tests
alone. Neither triggered the hang watchdog. Normal progress can cross the
step deadline even before Unity serializes hundreds of MB of results.
Windows timings establish exposure, not the cause of a particular Linux exit.

Compare timestamps at job start, PlayMode start and cancellation. Look for a
step timeout at 130 minutes with recent, changing `[HangWatchdog] START`
lines, versus job cancellation at 210 (wins if PlayMode starts after minute
80). Check for a superseding push on the same ref, an explicit cancellation,
`playmode-hang.txt`, a long silence, fatal signal, out-of-memory kill, worker
timeout or crash stack. Check the last event, Unity result-save message and
artifact upload status. A missing artifact alone cannot distinguish these.
No failed-run logs were available offline.

### Before the change

| Scope | Limit | Effect |
| --- | --- | --- |
| Serial Ubuntu job | 210 min including checkout, cache, install, both suites and reporting | Cancellation can prevent even always() steps from running or finishing. A newer run on the same ref can cancel earlier. |
| Set up Unity | 25 min total across three attempts with 30 and 60 s waits | Failure prevents tests and the setup-conditioned reports and upload. |
| Install gdb | 5 min, best effort | Continues without guaranteed native thread stacks. |
| EditMode | No explicit step limit | Can consume the job budget. On an ordinary failure PlayMode still runs after successful setup. |
| PlayMode | 130 min including startup and shutdown | Can interrupt before or during XML write. Reporting and upload are attempted if the job survives. |
| Other steps | No separate YAML time limit | Share the job clock. Both Unity steps use the pinned Buildalon action. Its internals are external to this checkout. |
| Unity Test Framework | Default 180 s. Explicit EditMode values 600 and 1800 s. PlayMode values 60, 120, 180, 240, 300, 420, 600, 900, 1200, 1500, 1800, 3600 and 7200 s. | TimeoutCommand checks between yields and on return. A responsive editor records a case error and can finish XML. A blocked main thread cannot check. No standalone player heartbeat in these in-editor runs. |
| PlayModeHangWatchdog and TestHangWatch | Batch CI or local opt-in, polls every 10 s. More than 600 s per suite start or gap, per case max(600, ceil(declared ms / 1000) + 120) s including fixture declarations. | From RunStarted through RunFinished, resets on events. No total budget, import or final serialization coverage. Writes HANG and pulse, then terminates, normally 124, without waiting for XML. |

The watchdog tries a log thread for 5 s and sleeps 2 s. On Linux it saves
/proc states and, if frozen, allows gdb 180 s (process wait 190 s, stderr
wait 5 s) and the SIGABRT crash handler 30 s. Native exit fallback allows
managed exit 15 s. Trust the hang file over the exit code.

Previously the last-event step used the overwritten current-test file or a
log START fallback. Only the artifacts directory was explicitly uploaded
(including any hang and thread files and available XML). No per-case results
were persisted by the workflow. The upload and streaming results.py gate
run under always() after successful setup. The gate fails on absent, broken,
empty, inconsistent or unsuccessful XML. The old failure verdict attributed
missing XML to a crash even when a timer could have killed the editor.
