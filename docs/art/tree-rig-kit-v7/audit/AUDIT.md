# What was wrong with pass 6's shapes

Looked at first at game size (`audit-1x.png`: every species, its four drawings, noon), then at four times game size
(`audit-4x.png`: the foot, and the tree at half its height). The leaves, light, bark and snow of pass 6 are right and stay.
The shapes are what this pass is for. Numbers are from `checks/measure.js`, the same ruler the pass 7 checks use.

| Species | Shared outline, worst pair | Bare trunk | Foot over trunk | Leaves in the two dark tones, noon | What it reads as at 1x |
|---|---|---|---|---|---|
| Red spruce | 0.81 | 13-15 % | 1.2-1.4 | 61-63 % | a cone of even, level tiers; four copies of one tree |
| Red maple | 0.61 | 38-40 % | 1.2-1.3 | 59-67 % | eight equal ovals on umbrella spokes from one point |
| Tamarack | 0.66 | 16-21 % | 1.3-1.4 | 50-52 % | even tiers with gaps, like beads |
| Black spruce | 0.65 | 22-23 % | 1.2-1.4 | 52-56 % | beads on a stick; no club top |
| Balsam fir | 0.87 | 4-5 % | hidden | 44-49 % | one smooth cone, drawn four times |
| White pine | 0.59 | 35-38 % | 1.1-1.3 | 46-49 % | pads round a pole; no long level arms |
| White cedar | 0.76 | 0-3 % | hidden | 57-61 % | a green post |
| White birch | 0.72 | 42-45 % | 1.1-1.4 | 57-60 % | a round maple with white bark |
| Red oak | 0.73 | 39-51 % | 1.2-1.3 | 59-64 % | a cloud on spokes; limbs all one thickness |
| Trembling aspen | 0.67 | 49-53 % | 1.3 | 55-59 % | an oval on a pole |
| Apple | 0.59 | 19-32 % | 1.2-1.4 | 55-58 % | the best of them: it already leans and spreads |

(Shared outline: pixels two drawings share, foot on foot, over all the pixels either covers. 1 is the same drawing.)

Six things cause it, and each became a rule with a number in the checks:

1. **One way of growing.** A tree by a house, a tree in a wood and a tree on a headland are the same drawing.
2. **Equal masses.** A broadleaf crown is eight or so ovals of nearly one size, spaced evenly, so it reads as pom-poms.
3. **One fork point.** Every limb leaves the trunk at one height, like umbrella ribs. In winter that is all there is to see.
4. **Poles.** The trunk hardly widens at the ground and is cut off level there, so trees stand on the grass, not in it.
5. **Level tiers.** Conifer boughs come in rings at even steps, all the same length for their height.
6. **Shared greens.** Red spruce and balsam fir have the same two summer tones, and so do red maple and red oak, and
   tamarack and aspen, and white cedar, white birch and apple, so in a wood they melt together.

One thing the shapes also decide: a crown of flat, overlapping ovals keeps its lower ones in shade by the light rule, so the
maple and the oak are 60 % or more dark at noon. The rule stays. Opening the crown's underside and letting big masses sit
at different depths is what lightens it.
