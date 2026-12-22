# PlayMode order and timing

The two archived PlayMode journals have the same 1,817 case names in the
same order. Cases 40, 819 and 1,054 (one-based) failed in only one run
each. Reducing the prefix to the three affected methods and adding a
controlled main-thread stall at each measurement reproduced all three
assertions. The stalls were diagnostic only. No earlier fixture is required
to explain these failures.

* **VenueMusicPlayTests** compares the beat sampled in Tick with a new
  timeSamples read after yielding or logging while the mixer continues.
  The archived join passed the wrap and DSP checks but differed by 0.0704
  beat (64 ms at 66 bpm). A 100 ms delay before the comparison gave 1.0692
  versus 1.1865. The source must be measured at the tick under test.
* **IntroCabinPassagePlayTests** measures the moving hull plus the passenger
  in world metres per frame with no bound on frame duration. A 140 ms stall
  in the walk produced a 1.547 m step. Sample the same crossing at a known
  frame rate to keep the 0.5 m continuity check meaningful.
* **NpcPotCrewRidePlayTests** limits a deltaTime-driven hop with unscaledTime.
  A 5.3 s stall spent 5.374 s of its five-second deadline with just 0.333 s
  of movement at scale one. The rider was still riding. Budget the same five
  seconds on the movement clock.

Case 389, **CodLicenceAtTheCounterPlayTests**, needs graphics and skipped
in both archived runs. With graphics, running just **CloudShadowPlayTests**
then the counter reproduced the null at line 156. The scene-loading
Off_IsZeroPixelsAgainstTheSystemAbsent tears down WharfNightStage and calls
GameServices.Reset again, restoring Save but dropping Licenses. The
WorldAnchoring camera-only case does not load that stage. Running just
that camera case then the counter passed both tests. The licence service
bootstraps once per session. Another scene load cannot republish it.
Other fixtures also intentionally reset the whole registry, so the counter
needs its own fresh save and wallet even with the cloud cleanup repaired.
