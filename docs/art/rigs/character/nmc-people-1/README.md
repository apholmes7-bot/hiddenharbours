# Nine Mile Creek people 1

Sixteen people of the town who had no figure get one, as rows of data for character rig 13 (`../rig13/`). Nothing is drawn by hand and nothing in the rig is changed: a row says which of the
rig's bodies, faces and clothes a person wears. Four more (Claudette, Celeste, Dan, Alma) were drawn already and are shown with them, unchanged.

The aim: neighbours you know from behind, across the street, by three colours and a way of standing.

> Status: finished art data, not taken into the game. Everything here was drawn and measured with the kit's own Node tools. **Nobody has seen it in the game, and no game test was run.**
> What the game side has to do: [`../../../nmc-people-1-intake.md`](../../../nmc-people-1-intake.md).

| Look at | For |
|---|---|
| `renders/town-behind.1x.png` | **the test that matters**: all 28 grown people of the town from behind (N, then NE), then in winter and in rain |
| `renders/picture-street.*.png`, `picture-wharf.*.png` | true size, in the town: summer noon, summer night, snow |
| `renders/picture-square.noon.png` | all twenty on the square |
| `renders/gate.*.png` | the first three beside three neighbours: brick, planks, snow, night; standing and walking |
| `renders/street.*.png`, `wharf.*.png` | each half in eight headings, by day and at night |
| `renders/street-weather.*.png`, `wharf-weather.*.png` | winter (left) and rain (right): S, SE, N and a step |
| `renders/street-moves.*.png`, `wharf-moves.*.png` | standing S, SE, N; four steps of the walk; the two idle moves, each S, SE, N at its fullest |
| `renders/families.*.png` | the ties side by side, by day and in winter |
| `renders/in-hand.*.png` | each person's work, once, with stand-in things. Colette, Effie and Duncan are empty-handed: there is no tray or cloth to draw |

Sheets come at 1x and 4x. Judge them at 1x: that is the game.

## Who they are

| Person | Work, age | Known by | In the pocket or the hand |
|---|---|---|---|
| Colette Vidal | baker, forties | red kerchief, white, cream; small and quick | a bread tray |
| Alphonse Doiron | sold his boat, about seventy | oat cap over a white nape, cream, wine; tall and bent | a checkers piece |
| Maureen Keating | postmistress, forties | rose, navy, long chestnut hair | a parcel under the arm |
| Samir Haddad | shopkeeper, mends radios, forties | wine, ochre sleeves, a mass of black curls | a small screwdriver |
| Vera Whalen | antiques, once the schoolteacher, seventies | plum from neck to hem, white bun; narrow as a post | a pencil |
| Delphine Thibodeau | flower grower, forties | wide white hat, rose, moss overalls | a bucket of cut stems |
| Pauline Cormier | chandlery clerk, forties | yellow, white sash, auburn curls; short and round | a box for the shelf |
| Effie Campbell | restaurant cook, fifties | white, teal, ginger going grey; short, wide, arms folded | a cloth over the arm |
| Georgina Denny | harbourmaster, fifties | white shirt, blue denim, short grey hair; broad | the berth book |
| Toby Denny | deckhand, twenty-two | orange waders, cream sleeves, close-cut black hair | a crate |
| Clarence Penney | yard hand, sixties | red hat, charcoal bib, long white beard; lean | a folding rule |
| Hughie Campbell | paints his boat, fifties | sky, teal, navy cap; the widest back in town | a line; a brush in the back pocket |
| Ana Magsino | engine mechanic, about thirty | teal cap, black, khaki; small and neat | a wrench |
| Innis Beaton | deckhand, twenties | navy and white stripes, a brown mop; the tallest, thinnest | a coiled line |
| Duncan MacPhee | gas pumps, forty | red from collar to ankle, black cap; broad and still | a rag |
| Gerard Muise | hall keeper, about sixty | a shining bald head, black vest, red sleeves; round | a ring of keys |

Ties you can see: Yvette's overalls and Alphonse's trousers are one wine, and they share a long head. Effie and Hughie share a wide pale face and one ginger. Georgina and Toby share a square head. Maureen's
winter toque is the red of Wendell's cap. Pauline's sash is the white of Lionel's new cap (once pull request 1953 is in; before it his cap is red). In winter Colette and Samir wear one teal scarf, and nobody else in town has it.

## What changed from the first draft, and why

| Who | From | To | Why |
|---|---|---|---|
| Colette | hair ash going grey | brown | under the kerchief only the fringe shows; in grey it was a white band on the forehead and made her sixty |
| Duncan | white shirt under the coveralls | red | he is meant to be red from collar to ankle, and white was also Lionel's under the same cut |
| Duncan, winter | red coat, cream toque and scarf | red coat, black toque, khaki scarf | a red coat with white trim is a Christmas costume |

| Hughie, rain | yellow slicker | orange raincoat, sky hood, teal trim | agreed with the owner: he paints more than he fishes, and there was too much yellow on the wharf |
| Gerard, rain | charcoal trim | red | fewer stray dots at the cuffs |

**Two people drawn before change in the rain too**, agreed with the owner: Wendell gives up the yellow slicker for a charcoal raincoat with a red hood, Lionel for a denim one with a cream hood. They work ashore. Their rows are in
`data/agreed-rain.v13.json`; the pictures and checks here already wear them, the rig's own table does not until the game side copies them. By day all three look as before. In winter they keep their colours and lose the padded
floater coat and rubber boots of those who work on the water, for a parka and work boots.

## The data

`data/people.nmc1.v13.json`: one row a person in the form of `rig13/data/people.v13.json`, and two fields more: `wool` (rain: coat, hood, trim, and `true` for who works on the water) and `woolWinter` (coat, toque,
scarf). They belong in the two colour tables of `characterIsoRig13.weather.js`, after the last name, **in this order**: the four backs of the yellow slicker are dealt out by position.

## The tools

Node 18 or later, nothing to install. The town pictures need the town's own pictures from Git LFS.

```
node tools/check.cjs            every check, about 25 seconds; the last line is RESULT: PASS or RESULT: FAIL
node tools/check.cjs --prove    every check on something broken on purpose: each must notice
node tools/sheets.cjs [name]    the pictures again
node tools/likeness.cjs         who is nearest to whom by day
```

`load.cjs`, `kit.js`, `draw.cjs` and `stage.cjs` are copies of `rig13/tools/` at main, commit `ec2d6ff98105d99282b5ee1dc37a5f83351f4b75`; `checks.cjs` and `likeness.cjs` are copies from pull request 1953, commit
`0f03520574697a53ddf494b167928830cd5b681a`. Only `load.cjs` and `likeness.cjs` are changed; the first lines of each say how. The rig itself is read where it lies, never copied.

## Checks, on both versions of the rig

Run on main (`ec2d6ff9`, 14 checks) and on pull request 1953 (`0f035205`, 16 checks: it brings `under hats` and `crowns`). **RESULT: PASS on both, and every check notices its broken case on both.** Run again on 2026-12-23 on main after 1938
went in (`2560410f`) and on 1953's newest commit (`5c6d747a`): PASS on both, the kit is the same.

| Check | Bar | On main | On 1953 |
|---|---|---|---|
| told apart by day (all 43 drawn, and the default player), worst of front and back | under 0.62 | 0.59 Lionel and Clarence | 0.58 Georgina and Innis |
| in winter, in the town | under 0.62 | 0.60 Yvette and Vera | 0.60 the same |
| in rain, in the town, but for two yellow slickers | under 0.62 | 0.61 Wendell and Delphine | 0.61 the same |
| two yellow slickers, **not gated** | | 0.89 Celeste and Toby | 0.87 the same |
| told apart in one outfit, by body, head, hair, beard and stance | under 0.86 | 0.85 Toby and Ana | 0.85 the same |
| hair under a hat, best side | some | 4 px, Colette | 5 px, Colette |
| least of a foot that shows | 4 px | 12 | 12 |
| nearest to the edge of the cell, 10,512 pictures | 1 px | 5 | 5 |
| edge against brick and planks by day | 0.80 | 0.82 Colette on planks | 0.82 the same |
| the same at night | 0.65 | 0.66 Colette on brick | 0.66 the same |
| winter clothes on snow, day and night | 0.80, 0.65 | 0.99, 0.97 | 0.99, 0.97 |
| faces of a body, tone slots | 900, 32 | 844 (Effie), 26 | the same |

**Dots.** A pixel unlike all its neighbours, in colour and in cloth, is mostly an eye, a mouth or a button. The rest is what the rig leaves at this size: skin at the edge of a hat or a hairline, a lock of hair, a cuff.
A row of data cannot mend those, so the bar is the cast drawn before: nobody of ours has more. The most by day, over eight headings together: Colette 10 (9 on 1953), against 19 (16) among the old cast.

**Heights** of the gate, standing, from ahead and from behind: Colette 46 and 44 px, Alphonse 48 and 54 (his stoop tips the head toward you from the front), Claudette 48 and 46, Yvette 45 and 42, Lionel 52 and 48, Bernadette 43 and 43.

## What still reads wrong

- **Yellow slickers from behind are one person.** Eight of the town's 28 still wear one in the rain (eleven before three were given raincoats). The belt, yoke, straps and hem do not carry across a street.
- **Clarence from the front** is a red hat over a long white beard: with the charcoal bib he is a yard hand, but at a glance there is a little of Father Christmas in him. From behind he is fine.
- **Eyes under caps.** Alphonse's go out from straight ahead: the stoop puts them under the peak, and only the moustache shows. At the diagonals they are there.
- **Alphonse from straight behind** stands taller than anybody and hardly looks bent; his white nape has to say seventy. In the other headings the bend is plain.
- **Hughie's side-whiskers** are nearly his skin's colour and do not read. His hair shows only from behind, so the likeness to Effie is in the face and the width.
- **Colette's skirt** is the rig's cream in shadow and comes out sand, not white. On planks it is the thinnest edge of the sixteen, and at night on brick she is saved by the blouse.
- **Rain hoods in a light colour** (Alphonse, Gerard, Pauline in teal) look a little like long hair from behind. That is the hood's shape.
- **Coats in winter** let a white pixel of shirt through at the elbow on Colette, Hughie, Duncan and Gerard, as they do on people drawn before.
- **On main** Delphine's sun hat is a flat white box from the front and back; 1953 rounds it.
