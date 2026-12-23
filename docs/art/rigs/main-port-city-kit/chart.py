"""North-up region plan, 1,280 × 720 m, one map pixel to the metre. Everything on it is read from the plan the pictures are drawn from
(scene/plan-region.cjs, which holds scene/plan-port.cjs): shores, rivers, streets, fields, buildings and moorings. Only the labels, the
dredged lines and the page are written here.   chart.py [outDir]"""
import subprocess, sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(Path(__file__).parent / 'scene'))
import port_map as M

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent / 'proofs'
FONTS = Path('/usr/share/fonts/truetype/dejavu')
def font(size, face='Sans'): return ImageFont.truetype(str(FONTS / ('DejaVu' + face + '.ttf')), size)

# Cartographic inks, taken from the terrain, wharf and building ramps.
ink, cream, paper, slate = '#19262b', '#dedfd4', '#cfc3a2', '#394f5a'
sea, shelf, channel = '#516566', '#687d79', '#293e48'
grass, trees, field, street = '#849071', '#4f5a47', '#9fab89', '#bfbfb2'
brick, stone, roof, gold = '#a05741', '#a09776', '#61686c', '#dcb94f'
INK = [sea, shelf, grass, '#8f9b7a', '#8a9870', field, '#9c7a5e', '#66744f', '#8f8d63', '#a5b58a', '#b9c79b', '#d8c79d', paper]          # in region_map.cjs's order
size = (1280, 720); PX, PY = 220, 262          # where the drawn waterfront's own corner lies in the region
P, R = M.plan(), M.plan('region')
kinds = Image.frombytes('P', size, subprocess.check_output(['node', str(Path(__file__).parent / 'scene' / 'region_map.cjs')]))
kinds.putpalette([v for c in INK for v in bytes.fromhex(c[1:])]); chart = kinds.convert('RGB'); d = ImageDraw.Draw(chart); m = M.Map(d, PX, PY, 1)

# ---- the harbour: dredged to its depths, then the quays as the waterfront's plan has them
d.line([(664, 724), (672, 664), (690, 600), (704, 508)], fill=channel, width=76, joint='curve'); m.water()
wood = [(x, y) for x, y in M.land(P)]; m.poly(wood + [(0, 254), (0, 0), (753, 0)], grass)
d.polygon([(p[0] + PX, p[1] + PY) for p in [(0, -2), (48, -2), (48, 2), (66, 14), (54, 34), (44, 60), (42, 206), (28, 230), (36, 243), (19, 250), (0, 252)]], fill='#66744f')
m.rect(411, 38, 753, M.QUAY - .5, stone); m.rect(M.STEP, 60, 753, M.LOW - .5, stone); m.rect(44, 203, 224, 237, stone)
# ---- roads: the town's as the waterfront's map draws them, the country's by their own widths, the bridges over all, each with its ramps
for r in R['routes']:
    if r['cls'] in ('route', 'paved', 'street') or r['cls'] == 'lane': w = max(3, r.get('w') or 5.6); m.line(r['pts'], stone if r['cls'] == 'lane' and w > 6 else street, w)
for r in R['routes']:
    if r['cls'] == 'footpath': m.line(r['pts'], paper, 1.4)
for r in R['routes']:
    if r['cls'] == 'town': m.line(r['pts'], street, 7)
m.streets(P)
for x, y in ((-71.5, -187), (887, -50)):
    m.rect(x - 84, y - 6, x + 84, y + 6, stone); m.rect(x - 42, y - 6.5, x + 42, y + 6.5, ink); m.rect(x - 84, y - 4.6, x + 84, y + 4.6, street); [m.rect(x + q - .6, y - 4.6, x + q + .6, y + 4.6, stone) for q in (-36, -24, -12, 12, 24, 36)]
# ---- woods, orchards, street trees, then the buildings and the boats
for i in R['items']:
    if i['c'].startswith('y_') and 'x' in i and not (0 < i['x'] < 753 and i['y'] > -4): r = 1.7; d.ellipse([m.at(i['x'] - r, i['y'] - r), m.at(i['x'] + r, i['y'] + r)], fill=trees)
count = m.town(R); m.afloat(R, moving=False); d.ellipse([m.at(636 - 43, -150 - 23), m.at(636 + 43, -150 + 23)], outline=brick, width=1)
x, y = m.at(342, 394.6); d.ellipse((x - 5, y - 5, x + 5, y + 5), fill=cream); d.rectangle((x - 2, y - 2, x + 2, y + 2), fill=brick)

# ---- pilotage
def dashed(points, colour): M.Map(d, 0, 0, 1).dashed(points, 16, colour)
dashed([(660, 717), (672, 664), (690, 600), (704, 508)], cream); dashed([(704, 508), (760, 420), (840, 366)], cream); dashed([(704, 508), (600, 516), (470, 518)], cream); dashed([(704, 508), (700, 420), (690, 372)], cream); dashed([(640, 470), (560, 430), (400, 424)], cream); m.circle()
for b in R['regions'].values(): d.rectangle((b[0] + PX, b[1] + PY, b[2] + PX, b[3] + PY), outline='#b9a96b')
d.rectangle((PX, PY, PX + P['w'], PY + P['h']), outline=gold, width=2)
def label(pos, text, fill=ink, fs=13): d.text(pos, text, font=font(fs, 'SansCondensed-Bold'), fill=fill, stroke_width=2, stroke_fill=sea if fill == cream else street, anchor='mm')
for x, y, t in [(62, 322, 'WEST RIVER'), (150, 172, 'NORTH RIVER'), (1108, 110, 'EAST RIVER'), (300, 562, 'INNER HARBOUR'), (734, 703, 'MOUTH'), (960, 560, 'HARBOUR')]: label((x, y), t, cream)
for x, y, t in [(470, 640, 'ROCKY POINT'), (110, 632, 'THE LINKS'), (62, 60, 'ROUTE 91'), (858, 78, 'RACETRACK'), (1232, 420, 'FAR BANK')]: label((x, y), t)
label((742, 548), '220 m TURNING CIRCLE', cream, 11); label((149, 91), '5.9 m CLEAR', cream, 10); label((1107, 228), '5.9 m CLEAR', cream, 10)
def badge(draw, x, y, t, fill=ink, r=12):
    draw.ellipse((x - r, y - r, x + r, y + r), fill=fill, outline=cream, width=1); draw.text((x, y), t, font=font(r, 'Sans-Bold'), fill=cream, anchor='mm')
for code, x, y in [('1', 748, 304), ('2', 486, 318), ('3', 411, 279), ('4', 566, 282), ('5', 454, 190), ('6', 206, 420), ('7', 948, 240), ('8', 1222, 252), ('9', 562, 640), ('A', 320, 402), ('B', 560, 344), ('C', 462, 402), ('F', 700, 368), ('T', 900, 374), ('M', 340, 524)]: badge(d, x, y, code, brick if code.isalpha() else ink)

# ---- page furniture, outside the drawing
W, H = 1704, 884; page = Image.new('RGB', (W, H), cream); v = ImageDraw.Draw(page)
def text(x, y, s, sz=16, face='Sans', color=ink): v.text((x, y), s, font=font(sz, face), fill=color)
text(32, 16, 'HARBOUR ATLAS    /    CAPITAL REGION', 13, 'SansCondensed-Bold'); text(28, 32, 'Finnigan’s Landing', 50, 'Serif'); text(1161, 57, 'REGION PLAN   /   01', 14, 'SansCondensed-Bold')
v.line((30, 102, 1672, 102), fill=ink, width=2); page.paste(chart, (30, 119)); x = 1336
text(x, 116, 'ASHORE', 14, 'SansCondensed-Bold', brick)
for i, (title, sub) in enumerate([('Working waterfront', 'Fish hall, cold stores, cranes, box park'), ('Park & hotel wharves', 'Landing steps, boat yard, beds, supper'), ('Spindle Row', 'Outfitter, shops and public house'), ('Assembly Green', 'Exchange, chapel and permits'), ('Old streets', 'Houses, school, clinic, meeting hall'), ('Battery Wood', 'Boardwalk, shelter, the old battery'), ('Bridgehead', 'Tank yard, timber yard, rail shed'), ('Far bank', 'Fuel, truck dealer, houses and a farm'), ('Rocky Point', 'The light, the point road, nine holes')]):
    y = 142 + i * 41; badge(v, x + 12, y + 13, str(i + 1), ink, 11); text(x + 34, y - 3, title, 16, 'Serif'); text(x + 34, y + 17, sub, 12)
v.line((x, 516, 1672, 516), fill=stone); text(x, 527, 'ALONGSIDE AT LOW WATER', 14, 'SansCondensed-Bold', brick)
for i, (key, title, info) in enumerate([('A', 'Small marina', '22 slips to 12 m  /  2.5 m depth'), ('B', 'Park basin', 'Landing steps and floats  /  5.5 m'), ('C', 'Great marina', 'Yachts to 75 m  /  5.5 m depth'), ('F', 'Fish Quay', 'Three jetties, hulls to 38 m  /  5.5 m'), ('T', 'Long Quay', '222 m face  /  8 m depth'), ('M', 'Passenger Mole', 'Liner face 176 m, 8 m  /  yachts to 50 m')]):
    y = 556 + i * 41; badge(v, x + 12, y + 11, key, brick, 11); text(x + 34, y - 3, title, 16, 'Serif'); text(x + 34, y + 17, info, 12)
text(x, 808, 'N', 15, 'Sans-Bold'); v.polygon([(x + 25, 814), (x + 19, 830), (x + 25, 826), (x + 31, 830)], fill=ink); v.rectangle((x + 58, 829, x + 108, 834), fill=ink); v.rectangle((x + 108, 829, x + 158, 834), outline=ink); text(x + 58, 807, '0                100 m', 13)
text(420, 848, 'LOW-WATER DEPTH', 11, 'SansCondensed-Bold')
for i, (c, label_) in enumerate([(shelf, 'flats'), (sea, '2.5 m'), (slate, '5.5 m'), (channel, '8 m')]): xx = 558 + i * 93; v.rectangle((xx, 849, xx + 18, 859), fill=c); text(xx + 24, 845, label_, 12)
text(30, 851, 'NORTH UP   /   1,280 × 720 m   /   1 MAP PIXEL = 1 m', 13, 'SansCondensed-Bold')
v.rectangle((950, 848, 978, 860), outline=gold, width=2); text(986, 845, 'Cut at full size, in seventeen mini regions', 12)
text(1336, 851, 'FINNIGAN’S LANDING  •  PILOTAGE STUDY', 12, 'SansCondensed-Bold')
OUT.mkdir(exist_ok=True); page.save(OUT / 'region.png'); page.resize((4 * W, 4 * H), Image.Resampling.NEAREST).save(OUT / 'region-4x.png'); print(count, 'buildings')
