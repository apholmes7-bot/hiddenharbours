#!/bin/bash
# make.sh <work folder> [step ...]   draws everything again. Steps, in order: plan cells ground scenes stages joins city first black sheets lists bake check.
# No packages beyond Node and Python with PIL and numpy. A piece or a block of ground that is already in the work folder is kept (FORCE=1 draws it again). All of it takes about an hour and a half on four processors.
set -e; cd "$(dirname "$0")"; W=$(realpath -m "$1"); shift; STEPS=${*:-plan cells ground scenes stages joins city first black sheets lists bake check}; N=$(nproc); mkdir -p "$W"/{c,g2,faces,none,ks,st,jn,gt,city,fl}
paint() { MISS=1 python3 lib/compose2.py "$1" "$W/$2" "$W/$3" "$W/c" "$4" "${@:5}" | tail -1; }   # scene, ground, faces, picture, hour, x0 y0 x1 y1 (m stands for minus)
export -f paint; export W
plan() { node ground/build2.cjs > /dev/null; python3 lib/plan_sheets.py; node lib/scene.cjs > "$W/scene.json"; }
# lib/spares.txt: pieces that stand in no scene yet, the empty tram cars, the crane at other headings, more people and cats
cells() { node lib/keyscenes.cjs "$W/ks" > "$W/ks/l.txt"; node lib/stages.cjs "$W/st"; seq 0 $((N - 1)) | xargs -P $N -I{} sh -c "node lib/cells2.cjs '$W/c' {}/$N '$W/scene.json' '$W'/ks/[0-9]*.json '$W'/st/*.json $(tr '\n' ' ' < lib/spares.txt) | tail -1"; }
ground() { node lib/faces2.cjs "$W/faces" | tail -1; seq 0 $((N - 1)) | xargs -P $N -I{} sh -c "node lib/groundRun2.cjs '$W/g2' {}/$N day,dusk 0 m280 960 560 > '$W/ground-{}.log'"; node lib/groundRun2.cjs "$W/g2" 0/1 winter 480 m56 660 56; TODAY=1 node lib/groundRun2.cjs "$W/gt" 0/1 day 642 170 692 185; }
scenes() { node lib/keyscenes.cjs "$W/ks" > "$W/ks/l.txt"; while IFS=$'\t' read -r id hour box env; do env $env MISS=1 python3 lib/compose2.py "$W/ks/$id.json" "$W/g2" "$W/faces" "$W/c" "$W/ks/$id.png" "$hour" ${box//m/-} | tail -1; done < "$W/ks/l.txt"; }
stages() { node lib/stages.cjs "$W/st"; for s in keel spring summer autumn launch; do paint "$W/st/$s.json" g2 faces "$W/st/$s.png" day 818 326 930 370; done; paint "$W/st/afloat.json" g2 faces "$W/st/afloat.png" day 674 262 786 306; python3 lib/sheets.py ship "$W/st" review/08-the-ship.png; }
joins() { node ../new-scotland-1/lib/scene.cjs > "$W/today.json"; S="$W/scene.json"; paint "$S" g2 faces "$W/jn/wood.png" day 196 m5 246 5; paint "$S" g2 faces "$W/jn/stair.png" day 518 m5 568 5; paint "$S" g2 faces "$W/jn/tram.png" day 651 m5 701 5; paint "$S" g2 faces "$W/jn/road.png" day 876 m5 926 5
  paint "$W/today.json" gt none "$W/jn/was.png" day 642 170 692 185; paint "$S" g2 faces "$W/jn/now.png" day 642 170 692 185; python3 lib/sheets.py joins "$W/jn" review/11-joins.png; }
tenth() { t="$W/city/big-$1-$2-$3.png"; paint "$W/scene.json" g2 faces "$t" "$1" "$2" "${3//-/m}" $(($2 + 240)) "$(echo $(($3 + 168)) | tr - m)"; python3 -c "import sys; from PIL import Image; Image.open(sys.argv[1]).convert('RGB').resize((960, 672), Image.BOX).save(sys.argv[2])" "$t" "$W/city/$1-$2-$3.png"; rm "$t"; }; export -f tenth
city() { for h in day dusk; do for y in -280 -112 56 224 392; do for x in 0 240 480 720; do echo "$h $x $y"; done; done; done | xargs -P $N -L 1 bash -c 'tenth "$@"' _ > /dev/null
  python3 -c "
import sys; from PIL import Image
for h in ('day', 'dusk'):
    o = Image.new('RGB', (3840, 3360))
    for j, y in enumerate((-280, -112, 56, 224, 392)):
        for i, x in enumerate((0, 240, 480, 720)): o.paste(Image.open('%s/city/%s-%d-%d.png' % (sys.argv[1], h, x, y)), (i * 960, j * 672))
    o.save('%s/city-%s.png' % (sys.argv[1], h))" "$W"; python3 lib/sheets.py city "$W/city-day.png" "$W/city-dusk.png" review/12-the-whole-city.png; }
# a piece of Finnigan's Landing, 120 x 200 m, put together from its kit's own three pictures
other() { for h in day dusk; do python3 -c "
import sys; from PIL import Image; Image.MAX_IMAGE_PIXELS = None; h, out = sys.argv[1:]; K = '../main-port-city-kit/proofs/'; o = Image.new('RGB', (3840, 6400))
for f, box, at in (('region/12-old-streets', (512, 0, 4352, 2944), (0, 0)), ('waterfront/2-marinas', (3584, 0, 6528, 3456), (0, 2944)), ('waterfront/3-landing', (0, 0, 896, 3456), (2944, 2944))): o.paste(Image.open(K + f + '-' + h + '.png').convert('RGB').crop(box), at)
o.save(out)" $h "$W/other-$h.png"; done; }
first() { other; for h in day dusk; do paint "$W/scene.json" g2 faces "$W/f-$h.png" $h 626 2 746 296; done; python3 lib/first_sheet.py "$W/f-day.png" "$W/f-dusk.png" "$W/other-day.png" "$W/other-dusk.png" review/05-first-picture.png; }
black() { M=../main-port-city-kit/scene; W2="$W/fl"; [ -f "$W2/hotel.json" ] || { node $M/front.cjs "$W2" hotel chapel exchange latch kettle bolt; node $M/harbour.cjs "$W2" liner_w; for n in tallcrane_a terminal yachtclub icehouse sloop88_w; do node lib/cells2.cjs "$W2" 0/1 $n; done; } > /dev/null; paint "$W/scene.json" g2 faces "$W/sa.png" day 684.2 29.2 709.2 43.2
  python3 -c "import sys; from PIL import Image; Image.open('../main-port-city-kit/proofs/waterfront/2-marinas-day.png').convert('RGB').crop((4684, 556, 5484, 1004)).save(sys.argv[1])" "$W/sb.png"; python3 lib/silhouettes.py "$W/c" "$W2" "$W/sa.png" "$W/sb.png" review/06-in-black.png; }
sheets() { python3 lib/sheets.py pieces "$W/c" review/07-new-pieces.png "The great yard, and the oil store on the quay|n2_hammerhead n2_plate_shop n2_mould_loft n2_foundry n2_joiners n2_yard_gates n2_oil_store" "The quay and Office Street|n2_ware_1 n2_ware_4 n2_ware_6 n2_customs n2_ship_office_a n2_charts n2_seamens_bank n2_time_ball n2_tea_room" "Rows of houses|n2_row_back_a n2_row_rope_a n2_row_middle_c n2_row_long_c n2_row_church_c n2_row_church_e n2_row_upper_a n2_row_top_a" "High Street and the hill|n2_row_high_a n2_library n2_concert_hall n2_church_spire n2_church_round n2_school n2_hospital" "Works, quarry and the tram|n2_boat_shed n2_smithy n2_cooperage n2_stone_shed n2_laundry n2_derrick n2_tram_green_full n2_tram_red_full n2_tram_top"
  python3 lib/sheets.py scenes "$W/ks" review/09-key-scenes-day.png "Key scenes: by day" "01-slip-autumn|The slip in autumn" "02-launch-day|Launch day" "04-time-ball|Noon, and the time ball" "06-washing-out|Washing out under Middle Row" "07-market-saturday|The market hall on Saturday" "11-quarry|The quarry" "09-stairs-in-ice|The Long Stair in ice" "12-high-street|High Street"
  python3 lib/sheets.py scenes "$W/ks" review/10-key-scenes-evening.png "Key scenes: evening" "03-warehouses-rain|The warehouse row in rain" "05-trams-pass|The two cars pass" "08-late-window|One window lit late" "13-late-shift|The late shift at the slip" "10-ferry-from-the-top|At the look-out, high up" "10-ferry-in-the-glass|Through its telescope: 66 x 37 m"; }
lists() { node lib/lists.cjs "$W/c" | tail -1; python3 lib/memory.py "$W/c" "$W/scene.json"; }
bake() { rm -rf bake; python3 lib/bake.py "$W/c" bake; }
check() { node checks/ground2.cjs --prove; node checks/joins2.cjs --prove; node checks/art2.cjs "$W/c" --prove; }
for s in $STEPS; do echo "== $s"; $s; done
