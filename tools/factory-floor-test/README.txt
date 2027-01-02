A small Windows program with nothing in it but the grey factory floor.

  powershell -ExecutionPolicy Bypass -File tools\factory-floor-test\make.ps1 -Out <empty folder> -Work <empty folder>

It copies the floor's own scene, code, data and sounds into an empty project in -Work and builds that.
The game's saving, regions and start-up code are not copied, so the program cannot open or write a save.
Core here is a dozen small rule files and Program\OnlyWhatTheFloorAsks.cs.

  "Factory Floor Test.exe" -selfplay <folder>   plays one round by itself through a made-up keyboard and pad,
                                                writes pictures and result.txt there, then presses Escape.
