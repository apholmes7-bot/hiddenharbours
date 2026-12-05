# Status

Branch `claude/funny-curie-vfm8sk`, 2026-12-05.

1. **Asked to do:** finish the gameplay art for two Nine Mile Creek key scenes, the gas station (`keyscene.nmc_fuel_stop`) and the weather face (`keyscene.nmc_weather_face`), and open one draft pull request with a stock table, checks, contact sheets, open questions and the editor steps still owed.

2. **Pull requests and branches**
   - Pull request: none. Creating the draft was refused twice by this session's permission check. **Blocked.**
   - Branch `claude/funny-curie-vfm8sk`, pushed. **Part done:** the gas station art is finished; the weather face pieces are baked but not in the scene.

3. **Not done, and why**
   - The draft pull request is not open (permission refused). Its title and full text are written but live only in this session's scratch folder, not in the repository.
   - The weather face is not placed in the scene. It needs two editor steps: slice the five new sheets and build one game piece per row (the existing builder names pieces by kind and would overwrite the gas station's bench, so it needs a by-row variant, which was not written blind), then a named scene patch for the 11 rows and the record set to placed.
   - The new and edited editor tests have never been compiled or run; only the node checks were run (all pass).
   - The four new sign lamps are drawn on the store but are not lights in the scene at night.
   - The life ring's missing hole was not fixed, because it lives in the shared set pieces kit.

4. **Questions waiting on an answer**
   1. May the draft pull request be opened for this branch, or will someone open it by hand?
   2. What is the gas station's name, since all three name boards are still blank?
   3. Should the price sign keep its fixed drawn prices (REG 172.9, SUP 199.9, DSL 189.4), go blank, or read the live price?
   4. Should the four new sign lamps also be real lights at night in the scene?
   5. May the life ring be redrawn with a hole in the shared kit, given the landing scene uses the same piece?
   6. Is the wording behind `words.nmc_gully_sign` ruled, since the weather face sign is baked blank and takes its text at run time?

5. **Unsure against the look rules**
   - Flat tones: the gas station and the weather face pieces carry the shared lighting pass's speckled wear (scattered single pixels along tone boundaries, heaviest on the gully steps' treads and the store's siding). That reads as dots. It was there before and comes from the shared lighting file, which was not changed.
   - Mixed pixel sizes: the large letters now step one pixel at a time, but their strokes are still two or three pixels thick, grown from a 5 by 7 font. Not certain this fully satisfies the one-pixel-size rule.
   - The new lamp shades are small (about ten pixels) and seen mostly from above; their shadows fall as dark patches on the entry canopy roof and may read as stains.
   - The four lamps are left out of the store's straight-from-behind frame to keep its size; that frame is not used by the scene.
   - The life ring reads as a solid orange disc, not a ring.
   - The weather face rail and steps were only looked at from their rows' own facings and a few others, not all eight.
   - Sure of: no dark outline colour and no soft-edged pixel on any sheet touched (checked pixel by pixel), 32 pixels per metre, three-quarter top-down view.

6. **State:** stopped and waiting. Nothing merged, nothing marked ready.
