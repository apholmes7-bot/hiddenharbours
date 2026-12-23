"""North-up region plan, 1,280 × 720 m, one map pixel to the metre. The waterfront on it is read from scene/plan-port.cjs, so it is
the one the pictures show; the shores, rivers and streets behind it are authored here in local metres."""
import sys
from random import Random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(Path(__file__).parent / 'scene'))
import port_map as M

OUT = Path(__file__).parent / 'proofs'
FONTS = Path('/usr/share/fonts/truetype/dejavu')
def font(size, face='Sans'):
    return ImageFont.truetype(str(FONTS / ('DejaVu'+face+'.ttf')), size)

# Cartographic inks, taken from the terrain, wharf and building ramps.
ink, cream, paper, slate = '#19262b', '#dedfd4', '#cfc3a2', '#394f5a'
sea, shelf, channel = '#516566', '#687d79', '#293e48'
grass, trees, field, street = '#849071', '#4f5a47', '#9fab89', '#bfbfb2'
brick, stone, roof, gold = '#a05741', '#a09776', '#61686c', '#dcb94f'
size = (1280,720)
P = M.plan(); PX,PY = 220,262          # where the drawn waterfront's own corner lies in the region
chart = Image.new('RGB',size,sea)
d = ImageDraw.Draw(chart)
rng = Random(91)
front = [(x+PX,y+PY) for x,y in M.land(P)]          # the drawn quays, Battery Wood and the mole, from the east end round to the west
city = [(196,60),(211,30),(208,-10),(1012,-10),(1000,39),(1024,78),(1010,126),(1039,175),(1034,220),(1026,257),(1016,290),(996,318),(980,336)]+front+[
        (206,519),(196,507),(200,488),(190,470),(186,446),(194,424),(188,400),(196,378),(190,352),(200,330),(194,306),(206,284),(200,262),(205,227),(191,194),(178,143),(188,96)]
west = [(-1,-1),(123,-1),(116,67),(91,98),(83,133),(102,168),(108,202),(115,233),(98,269),(111,300),(113,333),(104,372),(118,409),(112,448),(116,475),(91,488),(51,485),(20,474),(-1,470)]
east = [(x+320,y) for x,y in [(847,-1),(834,52),(861,91),(847,119),(873,163),(858,218),(831,266),(826,302),(793,344),(776,380),(750,422),(767,454),(800,481),(830,496),(835,531),(811,564),(803,592),(776,627),(754,659),(708,682),(690,720)]]+[(1281,721),(1281,-1)]
# Rocky Point runs further east than it did, so the mouth stays sheltered in the wider region.
rocky = [(-1,553),(34,541),(75,546),(112,557),(146,557),(167,556),(187,560),(197,573),(189,587),(210,598),(286,600),(338,610),(390,627),(446,631),(503,639),(552,650),(589,661),(560,671),(500,674),(448,690),(414,720),(-1,721)]
for coast in [city,west,rocky,east]:
    d.line(coast+[coast[0]],fill=shelf,width=28,joint='curve')
m = M.Map(d,PX,PY,1)
# Dredged approaches and a clear turning circle, all physical widths in plan metres.
d.line([(664,730),(672,664),(690,600),(704,508)],fill=channel,width=76,joint='curve')
m.water()
for poly in (west,rocky,east,city):
    d.polygon(poly,fill=grass)
    d.line(poly+[poly[0]],fill=paper,width=3,joint='curve')
# Far shore, orchards and lanes.
land_mask=Image.new('1',size)
for poly in (west,rocky,east):ImageDraw.Draw(land_mask).polygon(poly,fill=1)
unplanted=chart.copy()
for x,y in [(25,90),(57,220),(40,340),(28,460),(34,580),(110,600),(1236,95),(1211,394),(1238,524),(1172,646)]:
    d.polygon([(x-34,y+10),(x+5,y-23),(x+42,y+10),(x+1,y+43)],fill=field)
    for i in range(3): d.line((x-18+i*8,y+21+i*5,x+12+i*8,y-5+i*6),fill=grass,width=2)
chart=Image.composite(chart,unplanted,land_mask);d=ImageDraw.Draw(chart)
d.line([(25,-5),(46,137),(51,258),(64,396),(75,481)],fill=street,width=6)
d.line([(-2,640),(89,630),(187,640),(280,640),(420,655),(574,661)],fill=street,width=5)
d.ellipse((570,656,580,666),fill=cream)
d.rectangle((573,656,578,661),fill=brick)
d.line([(1240,-5),(1221,131),(1198,213),(1228,329),(1191,447),(1211,561),(1124,719)],fill=street,width=7)
for i in range(20):
    x=rng.randrange(1190,1268);y=rng.randrange(150,294)
    d.rectangle((x,y,x+8,y+5),fill=rng.choice([roof,brick,stone]))
# Streets behind the waterfront. The four that climb from it run on north; the rest fill the blocks between.
base = chart.copy(); urban = ImageDraw.Draw(base)
NS = [152,196,240,287,334,387,454,521,577,633,702,771,832,893,954,1010,1060]
EW = [-22,38,98,158,218,276]
urban.rectangle((0,0,1280,262),fill=field)
for a,b in zip(EW,EW[1:]):
    for x0,x1 in zip(NS,NS[1:]):
        w = x1-x0
        if 454<=x0<577 and a==158: urban.rectangle((x0+4,a+4,x1-4,b-4),fill=grass); continue
        if 702<=x0<893 and a==38: continue
        for y in (a+6,a+34):
            if rng.random()<.12: continue
            u = x0+6
            while u < x1-14:
                bw = rng.randrange(9,15); bh = rng.randrange(9,14)
                if u+bw > x1-5: break
                if rng.random()<.82:
                    c = rng.choice([brick,stone,roof,'#7e7768',roof]); urban.rectangle((u,y,u+bw,y+bh),fill=c); urban.line((u,y+bh/2,u+bw,y+bh/2),fill=paper,width=1)
                else: urban.ellipse((u+2,y+2,u+9,y+9),fill=trees)
                u += bw+rng.randrange(3,9)
        for k in range(int(w/14)): q = (x0+8+rng.random()*(w-16),a+22+rng.random()*7); urban.ellipse((q[0]-3,q[1]-3,q[0]+3,q[1]+3),fill=trees)
for x in NS: urban.line([(x,-5),(x,278)],fill=street,width=5)
for y in EW: urban.line([(0,y),(1280,y)],fill=street,width=5)
urban.line([(521,-5),(521,278)],fill=paper,width=7)
# the racetrack on the inland edge
urban.rectangle((706,42,890,94),fill=field); urban.rounded_rectangle((760,48,840,88),radius=20,fill=brick); urban.rounded_rectangle((770,57,830,79),radius=11,fill=grass)
mask = Image.new('1',size); ImageDraw.Draw(mask).polygon(city,fill=1)
chart.paste(base,(0,0),mask); d = ImageDraw.Draw(chart)
# the town ends at a green edge along both rivers
# Assembly Green behind the Exchange, and Battery Wood behind the headland road
d.line([(470,240),(470,190),(560,190),(560,240)],fill=paper,width=3); d.rectangle((486,196,508,208),fill=stone); d.rectangle((532,200,548,222),fill=roof)
d.polygon([(206,262),(268,262),(268,276),(286,276),(286,290),(268,330),(262,362),(262,466),(247,503),(196,516),(190,470),(186,446),(194,424),(188,400),(196,378),(190,352),(200,330),(194,306),(206,284)],fill='#66744f')
m = M.Map(d,PX,PY,1)
d.rectangle((283,264,961,328),fill=grass); d.rectangle((739,314,961,342),fill=stone); d.rectangle((264,465,444,499),fill=stone)
m.streets(P); count = m.town(P); m.afloat(P,moving=False)
for x,y in [(214,300),(226,318),(216,340),(230,360),(212,378),(222,402),(214,430),(226,448),(212,472),(224,488)]: d.ellipse((x-6,y-5,x+6,y+5),fill=trees)
# The main street runs on past the freight yard to the low bridge and the far bank.
d.line([(958,296),(984,290),(1000,268),(1006,226),(1000,204)],fill=street,width=7,joint='curve')
d.line([(998,198),(1039,215),(1133,218),(1193,208),(1220,196)],fill=stone,width=14)
d.line([(998,198),(1039,215),(1133,218),(1193,208),(1220,196)],fill=street,width=8)
d.polygon([(966,226),(996,232),(990,262),(964,276)],fill=stone)
for x,y in [(975,240),(985,250),(974,260)]: d.ellipse((x-5,y-5,x+5,y+5),fill=cream)
# Route 91 comes in over the North River.
d.line([(29,68),(115,75),(197,75),(240,75),(240,98)],fill=street,width=10)
# Range towers and the head light are shore fixtures distinct from floating marks.
for x,y in [(976,330),(990,306),(440,495)]:
    d.rectangle((x-2,y-2,x+2,y+2),fill=cream)
    d.line([(x,y-5),(x,y-2)],fill=gold,width=2)
def dashed(points,colour): M.Map(d,0,0,1).dashed(points,16,colour)
dashed([(660,717),(672,664),(690,600),(704,508)],cream); dashed([(704,508),(760,420),(840,366)],cream); dashed([(704,508),(600,516),(470,518)],cream); dashed([(704,508),(700,420),(690,372)],cream); dashed([(640,470),(560,430),(400,424)],cream)
m.circle()
for x,y in [(640,684),(652,632),(668,586)]:
    d.rectangle((x-6,y-3,x,y+3),fill='#4b8963');d.polygon([(x+46,y+3),(x+54,y+3),(x+50,y-5)],fill='#b96b51')
# What is drawn at the game's scale: the whole waterfront, and the eight mini regions it is cut into.
for b in P['regions'].values(): d.rectangle((b[0]+PX,b[1]+PY,b[2]+PX,b[3]+PY),outline='#b9a96b')
d.rectangle((PX,PY,PX+P['w'],PY+P['h']),outline=gold,width=2)
def label(pos,text,fill=ink,fs=13):
    d.text(pos,text,font=font(fs,'SansCondensed-Bold'),fill=fill,stroke_width=2,stroke_fill=sea if fill==cream else street,anchor='mm')
for x,y,t in [(68,516,'WEST RIVER'),(148,183,'NORTH RIVER'),(1099,119,'EAST RIVER'),(330,574,'INNER HARBOUR'),(728,703,'MOUTH')]:label((x,y),t,cream)
label((470,686),'ROCKY POINT');label((79,59),'ROUTE 91');label((800,36),'RACETRACK');label((1190,307),'FAR BANK')
label((742,548),'220 m TURNING CIRCLE',cream,11)
def badge(draw,x,y,t,fill=ink,r=12):
    draw.ellipse((x-r,y-r,x+r,y+r),fill=fill,outline=cream,width=1)
    draw.text((x,y),t,font=font(r,'Sans-Bold'),fill=cream,anchor='mm')
for code,x,y in [('1',748,304),('2',486,318),('3',411,279),('4',566,282),('5',334,128),('6',230,420),('7',1018,204),('A',320,402),('B',560,344),('C',462,402),('F',700,368),('T',900,374),('M',340,524)]:badge(d,x,y,code,brick if code.isalpha() else ink)
# Page furniture lives outside the drawing and does not obscure fairways.
W,H=1704,884
page=Image.new('RGB',(W,H),cream);v=ImageDraw.Draw(page)
def text(x,y,s,sz=16,face='Sans',color=ink):v.text((x,y),s,font=font(sz,face),fill=color)
text(32,16,'HARBOUR ATLAS    /    CAPITAL REGION',13,'SansCondensed-Bold')
text(28,32,'Finnigan’s Landing',50,'Serif')
text(1161,57,'REGION PLAN   /   01',14,'SansCondensed-Bold')
v.line((30,102,1672,102),fill=ink,width=2)
page.paste(chart,(30,119))
x=1336
text(x,118,'ASHORE',14,'SansCondensed-Bold',brick)
for i,(title,sub) in enumerate([('Working waterfront','Fish hall, cold stores, cranes, box park'),('Park & hotel wharves','Landing steps, boat yard, beds, supper'),('Spindle Row','Outfitter, shops and public house'),('Assembly Green','Exchange, chapel and permits'),('Old streets','Clapboard houses and rentals'),('Battery Wood','Boardwalk and fishing stand'),('Bridgehead','Tank yard and eastern crossing')]):
    y=153+i*52;badge(v,x+12,y+13,str(i+1),ink,11);text(x+34,y-3,title,18,'Serif');text(x+34,y+21,sub,12)
v.line((x,508,1672,508),fill=stone)
text(x,521,'ALONGSIDE AT LOW WATER',14,'SansCondensed-Bold',brick)
for i,(key,title,info) in enumerate([('A','Small marina','22 slips to 12 m  /  2.5 m depth'),('B','Park basin','Landing steps and floats  /  5.5 m'),('C','Great marina','Yachts to 75 m  /  5.5 m depth'),('F','Fish Quay','Three jetties, hulls to 38 m  /  5.5 m'),('T','Long Quay','222 m face  /  8 m depth'),('M','Passenger Mole','Liner face 176 m, 8 m  /  yachts to 50 m')]):
    y=552+i*41;badge(v,x+12,y+11,key,brick,11);text(x+34,y-3,title,16,'Serif');text(x+34,y+17,info,12)
text(x,805,'N',15,'Sans-Bold');v.polygon([(x+25,811),(x+19,827),(x+25,823),(x+31,827)],fill=ink)
v.rectangle((x+58,826,x+108,831),fill=ink);v.rectangle((x+108,826,x+158,831),outline=ink)
text(x+58,804,'0                100 m',13)
# The chart key sits on the map margin, clear of land and pilotage marks.
text(420,848,'LOW-WATER DEPTH',11,'SansCondensed-Bold')
for i,(c,label_) in enumerate([(shelf,'1.4 m'),('#4e656e','2.5 m'),(slate,'5.5 m'),(channel,'8 m')]):
    xx=558+i*93;v.rectangle((xx,849,xx+18,859),fill=c);text(xx+24,845,label_,12)
text(30,851,'NORTH UP   /   1,280 × 720 m   /   1 MAP PIXEL = 1 m',13,'SansCondensed-Bold')
v.rectangle((950,848,978,860),outline=gold,width=2);text(986,845,'Drawn at the game’s scale, in eight mini regions',12)
text(1336,851,'FINNIGAN’S LANDING  •  PILOTAGE STUDY',12,'SansCondensed-Bold')
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else OUT
OUT.mkdir(exist_ok=True);page.save(OUT/'region.png')
page.resize((4*W,4*H),Image.Resampling.NEAREST).save(OUT/'region-4x.png')
