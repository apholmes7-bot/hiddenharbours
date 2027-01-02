A small Windows program with nothing in it but the camper's test lot.

  powershell -ExecutionPolicy Bypass -File tools\own-lot-test\make.ps1 -Out <empty folder> -Work <empty folder>

With -Drawn it is the rough lot with its real pictures, "Own Lot Test 2.exe".

It copies the lot's own scene, code, data, sounds and the camper's picture into an empty project in -Work and
builds that. The game's saving, regions and start-up code are not copied, so the program cannot open or write a
save. Nothing is kept between runs.

  "Own Lot Test.exe" -selfplay <folder>   plays three days by itself through a made-up pad, straight and slanted,
                                          writes pictures and result.txt there, then presses Escape.
