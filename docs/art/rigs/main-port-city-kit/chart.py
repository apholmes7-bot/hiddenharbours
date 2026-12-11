"""North-up layout, authored in local metres, independent of the game camera."""
import math
from random import Random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

OUT = Path(__file__).parent / 'proofs'
FONTS = Path('/usr/share/fonts/truetype/dejavu')
def font(size, face='Sans'):
    return ImageFont.truetype(str(FONTS / ('DejaVu'+face+'.ttf')), size)

# Cartographic inks, taken from the terrain, wharf and building ramps.
ink, cream, paper, slate = '#19262b', '#dedfd4', '#cfc3a2', '#394f5a'
sea, shelf, channel = '#516566', '#687d79', '#293e48'
grass, trees, field, street = '#849071', '#4f5a47', '#9fab89', '#bfbfb2'
brick, stone, roof, gold = '#a05741', '#a09776', '#61686c', '#dcb94f'
size = (960,720)
chart = Image.new('RGB',size,sea)
d = ImageDraw.Draw(chart)
rng = Random(91)
city = [(208,-10),(692,-10),(680,39),(704,78),(690,126),(719,175),(712,220),(698,257),(687,301),(668,336),(637,360),(610,378),(580,399),(543,416),(518,429),(482,435),(455,451),(425,450),(402,438),(379,445),(351,456),(324,451),(295,467),(267,494),(239,506),(212,497),(197,477),(203,447),(216,414),(218,386),(212,360),(224,326),(216,297),(200,262),(205,227),(191,194),(178,143),(188,96),(211,60)]
west = [(-1,-1),(123,-1),(116,67),(91,98),(83,133),(102,168),(108,202),(115,233),(98,269),(111,300),(119,333),(110,372),(132,409),(128,448),(143,493),(113,540),(103,563),(140,590),(181,606),(199,633),(224,651),(253,663),(286,684),(343,685),(372,697),(380,720),(-1,721)]
east = [(847,-1),(834,52),(861,91),(847,119),(873,163),(858,218),(831,266),(826,302),(793,344),(776,380),(750,422),(767,454),(800,481),(830,496),(835,531),(811,564),(803,592),(776,627),(754,659),(708,682),(690,720),(961,721),(961,-1)]
# West River cuts the western land into a north bank and the Rocky Point peninsula.
west = west[:14] + [(116,475),(91,488),(51,485),(20,474),(-1,470)]
rocky = [(-1,553),(34,541),(75,546),(112,557),(146,557),(167,546),
         (187,548),(197,563),(189,577),(205,588),(248,590),(277,604),
         (302,625),(331,627),(360,637),(386,648),(403,659),(381,669),
         (350,672),(324,688),(309,720),(-1,721)]
for coast in [city,west,rocky,east]:
    d.line(coast+[coast[0]],fill=shelf,width=28,joint='curve')
# Dredged approaches and a clear turning circle, all physical widths in plan metres.
d.line([(513,730),(527,648),(549,570),(613,496),(651,439)],fill=channel,width=76,joint='curve')
d.ellipse((457,491,677,711),fill=channel)
d.line([(552,574),(504,495),(480,465)],fill=slate,width=52,joint='curve')
d.line([(577,558),(563,470),(565,426)],fill=slate,width=48)
d.line([(511,513),(431,475)],fill=sea,width=36)
d.polygon([(593,536),(605,484),(607,357),(676,334),(682,476),(635,521)],fill=channel)
d.polygon([(478,514),(461,473),(464,426),(516,414),(525,466),(536,490)],fill=slate)
d.polygon([(539,504),(538,397),(582,379),(588,484),(567,519)],fill=slate)
# Keep the tanker swing clear where the working and yacht fairways join it.
d.ellipse((457,491,677,711),fill=channel)
d.polygon([(315,447),(370,437),(370,474),(320,474)],fill=shelf)
d.polygon([(386,432),(455,428),(457,497),(385,494)],fill='#4e656e')
for poly in (west,rocky,east,city):
    d.polygon(poly,fill=grass)
    d.line(poly+[poly[0]],fill=paper,width=3,joint='curve')
# Far shore, orchards and lanes.
land_mask=Image.new('1',size)
for poly in (west,rocky,east):ImageDraw.Draw(land_mask).polygon(poly,fill=1)
unplanted=chart.copy()
for x,y in [(25,90),(57,220),(40,340),(28,460),(34,580),(916,95),(891,394),(918,524),(852,646)]:
    d.polygon([(x-34,y+10),(x+5,y-23),(x+42,y+10),(x+1,y+43)],fill=field)
    for i in range(3): d.line((x-18+i*8,y+21+i*5,x+12+i*8,y-5+i*6),fill=grass,width=2)
chart=Image.composite(chart,unplanted,land_mask);d=ImageDraw.Draw(chart)
d.line([(25,-5),(46,137),(51,258),(64,396),(75,481)],fill=street,width=6)
d.line([(-2,640),(89,624),(187,625),(240,624),(323,649),(390,657)],fill=street,width=5)
d.ellipse((387,652,397,662),fill=cream)
d.rectangle((390,652,395,657),fill=brick)
d.line([(920,-5),(901,131),(878,213),(908,329),(871,447),(891,561),(804,719)],fill=street,width=7)
for i in range(20):
    x=rng.randrange(870,948);y=rng.randrange(150,294)
    d.rectangle((x,y,x+8,y+5),fill=rng.choice([roof,brick,stone]))
# Draw urban parcels on a separate layer clipped to the peninsula.
base=chart.copy()
urban=ImageDraw.Draw(base)
a=math.radians(37)
def xy(u,v):
    return (round(472+math.cos(a)*u+math.sin(a)*v),round(235-math.sin(a)*u+math.cos(a)*v))
def block(u,v,w,h,fill):
    urban.polygon([xy(u,v),xy(u+w,v),xy(u+w,v+h),xy(u,v+h)],fill=fill)
# Regular survey blocks at the core. Tree lots and service yards occupy whole blocks
# towards the edge. Footprints describe land use at chart scale.
roadblocks=[]
for u in range(-520,521,52):
    for v in range(-540,541,60):
        x,y=xy(u+26,v+30)
        block(u,v,47,54,field)
        if 0<x<960 and 0<y<500:roadblocks.append((u,v,x,y))
    urban.line([xy(u-3,-650),xy(u-3,650)],fill=street,width=5)
for v in range(-540,541,60):
    urban.line([xy(-640,v-3),xy(640,v-3)],fill=street,width=5)
urban.line([xy(-27,-540),xy(-27,560)],fill=paper,width=9)
for u,v,x,y in roadblocks:
    if (435<x<520 and 186<y<261) or (382<x<458 and 376<y<430):continue
    if y>290 and x>530:
        block(u+3,v+5,34,21,roof);block(u+4,v+6,31,4,stone)
        for j in range(3):block(u+6+j*11,v+38,8,4,[brick,roof,stone][j])
    elif 293<x<571 and 225<y<415:
        for j in range(3):
            wid=[12,13,14][j];depth=[17,14,18][j];c=[brick,roof,stone][(j+int(x))%3]
            block(u+3+j*14,v+3,wid,depth,c)
            block(u+3+j*14,v+2,wid,2,paper)
        block(u+5,v+35,23,13,roof)
    elif rng.random()<.73:
        for du,dv in [(5,6),(27,32)]:
            bw,bh=rng.randrange(11,16),rng.randrange(10,15)
            block(u+du,v+dv,bw,bh,rng.choice([brick,stone,roof,'#7e7768']))
            urban.line((xy(u+du,v+dv+bh/2),xy(u+du+bw,v+dv+bh/2)),fill=paper,width=1)
        for du,dv in [(34,9),(12,40),(23,29)]:
            xx,yy=xy(u+du,v+dv)
            urban.ellipse((xx-4,yy-4,xx+4,yy+4),fill=trees)
    else:
        block(u+7,v+9,26,21,stone)
        block(u+10,v+12,19,4,paper)
        for du,dv in [(8,38),(29,44)]:
            xx,yy=xy(u+du,v+dv);urban.ellipse((xx-5,yy-5,xx+5,yy+5),fill=grass)
mask=Image.new('1',size); ImageDraw.Draw(mask).polygon(city,fill=1)
chart.paste(base,(0,0),mask); d=ImageDraw.Draw(chart)
# Public green, battery wood, park road, paved cargo yards and covered walks.
park=[(218,380),(250,357),(274,374),(284,407),(311,453),(292,465),(264,491),(239,502),(216,493),(201,475)]
d.polygon(park,fill=trees)
d.line([(214,405),(214,460),(226,482),(242,490),(267,474),(289,452),(327,438),(375,427),(409,419),(451,428),(510,413),(582,383),(656,328)],fill=paper,width=5,joint='curve')
for x,y in [(233,408),(248,433),(231,454),(263,448),(245,391),(270,429),(239,477)]:
    d.polygon([(x-7,y+5),(x-5,y-4),(x,y-8),(x+6,y-4),(x+8,y+3),(x+2,y+7)],fill=grass)
d.line([(226,469),(231,464),(242,468),(244,475)],fill=stone,width=5)
d.polygon([(391,405),(437,377),(469,409),(447,428),(413,426)],fill=grass)
d.line([(396,410),(434,387),(451,409),(432,419)],fill=paper,width=3)
def polygon(vertices,colour): d.polygon([xy(*p) for p in vertices],fill=colour)
polygon([(-37,-33),(3,-33),(3,16),(-37,16)],grass)
for u,v,w,h in [(-34,-27,17,10),(-17,-11,13,19)]:
    polygon([(u,v),(u+w,v),(u+w,v+h),(u,v+h)],stone)
d.line([(29,68),(115,75),(197,75),(262,77),(327,103)],fill=street,width=10)
d.line([(678,198),(719,215),(813,218),(873,208),(900,196)],fill=stone,width=14)
d.line([(678,198),(719,215),(813,218),(873,208),(900,196)],fill=street,width=8)
d.rounded_rectangle((569,73,642,111),radius=19,fill=brick)
d.rounded_rectangle((578,81,633,103),radius=11,fill=grass)
d.polygon([(659,172),(694,151),(710,178),(702,207),(676,197)],fill=stone)
for x,y in [(675,174),(687,168),(688,183)]:d.ellipse((x-5,y-5,x+5,y+5),fill=cream)
d.polygon([(536,373),(647,307),(664,333),(582,390),(550,405)],fill=stone)
for x,y in [(559,377),(578,366),(597,354),(616,342)]:d.polygon([(x-5,y),(x+7,y-7),(x+12,y),(x,y+8)],fill=roof)
# Public, yacht and commercial berths. All dimensions here are local metres.
def pier(x,y,length,width):
    d.rectangle((x-width//2,y,x+width//2,y+length),fill=stone)
    d.line((x-width//2,y+length,x+width//2,y+length),fill=cream,width=2)
for x,y in [(334,448),(348,449),(362,447)]:
    pier(x,y,22,3)
    for j in [7,15,22]:d.line((x,y+j,x+8,y+j),fill=paper,width=2)
pier(380,438,26,6)
for x,y in [(405,437),(430,446)]:
    pier(x,y,41,3)
    for j in [12,25,38]:d.line((x,y+j,x+20,y+j),fill=paper,width=2)
pier(476,432,48,5);pier(507,426,36,5)
d.line([(386,442),(377,475),(385,499),(460,503)],fill=stone,width=5,joint='curve')
pier(562,400,107,14);pier(640,350,135,19)
d.line([(649,404),(660,404),(660,479)],fill=paper,width=4)
def ship(x,y,length,beam,colour):
    pts=[(x,y),(x-beam/2,y+length*.15),(x-beam/2,y+length*.93),(x+beam/2,y+length*.93),(x+beam/2,y+length*.15)]
    d.polygon(pts,fill=colour)
    d.rectangle((x-beam*.31,y+length*.33,x+beam*.31,y+length*.65),fill=roof)
# Range towers and the head light are shore fixtures distinct from floating marks.
for x,y in [(661,324),(670,300),(458,503)]:
    d.rectangle((x-2,y-2,x+2,y+2),fill=cream)
    d.line([(x,y-5),(x,y-2)],fill=gold,width=2)
for x,y,l,b in [(341,454,6,3),(354,456,6,3),(412,453,13,4),(438,465,14,4),(484,440,37,8),(514,434,26,6),(548,447,38,9),(577,436,22,6),(620,367,110,15),(670,409,60,10)]:ship(x,y,l,b,cream)
def dashed(points, colour, step=16):
    for (x,y),(xx,yy) in zip(points,points[1:]):
        length=math.hypot(xx-x,yy-y)
        for i in range(0,int(length),step):
            j=min(length,i+step*.5);d.line([(x+(xx-x)*i/length,y+(yy-y)*i/length),(x+(xx-x)*j/length,y+(yy-y)*j/length)],fill=colour,width=2)
dashed([(514,717),(529,650),(554,593),(582,552),(610,510)],cream)
for x,y in [(519,655),(544,594),(582,539)]:
    d.rectangle((x-22,y-5,x-17,y),fill='#4b8963');d.polygon([(x+14,y),(x+21,y),(x+17,y-7)],fill='#b96b51')
def label(pos,text,fill=ink,fs=13):
    d.text(pos,text,font=font(fs,'SansCondensed-Bold'),fill=fill,stroke_width=2,stroke_fill=sea if fill==cream else street,anchor='mm')
for x,y,t in [(76,513,'WEST RIVER'),(156,183,'NORTH RIVER'),(779,119,'EAST RIVER'),(361,584,'INNER HARBOUR'),(475,703,'MOUTH')]:label((x,y),t,cream)
# Civic and hotel roofs, set in public ground with room for a footpath.
d.polygon([(431,209),(474,179),(503,219),(460,249)],fill=grass)
d.line([(440,237),(477,211),(488,227)],fill=paper,width=3)
d.polygon([(437,207),(455,195),(462,206),(444,218)],fill=stone)
d.polygon([(466,209),(478,201),(489,218),(477,226)],fill=roof)
d.polygon([(322,420),(346,405),(356,420),(332,435)],fill=brick)
d.polygon([(329,420),(345,410),(350,417),(334,427)],fill=paper)
label((320,674),'ROCKY POINT');label((79,59),'ROUTE 91');label((602,61),'RACETRACK');label((870,307),'FAR BANK')
d.line([(562,506),(550,525),(506,525)],fill=cream,width=1)
label((473,525),'FISH PIER',cream,11)
d.line([(659,487),(690,503),(725,503)],fill=cream,width=1)
label((748,503),'TERMINAL',cream,11)
def badge(draw,x,y,t,fill=ink,r=12):
    draw.ellipse((x-r,y-r,x+r,y+r),fill=fill,outline=cream,width=1)
    draw.text((x,y),t,font=font(r,'Sans-Bold'),fill=cream,anchor='mm')
for code,x,y in [('1',555,389),('2',429,409),('3',427,301),('4',459,248),('5',334,169),('6',251,421),('7',714,206),('A',347,481),('B',415,489),('C',493,488),('T',643,494)]:badge(d,x,y,code,brick if code.isalpha() else ink)
# Page furniture lives outside the drawing and does not obscure fairways.
W,H=1384,884
page=Image.new('RGB',(W,H),cream);v=ImageDraw.Draw(page)
def text(x,y,s,sz=16,face='Sans',color=ink):v.text((x,y),s,font=font(sz,face),fill=color)
text(32,16,'HARBOUR ATLAS    /    CAPITAL REGION',13,'SansCondensed-Bold')
text(28,32,'Finnigan’s Landing',50,'Serif')
text(841,57,'REGION PLAN   /   01',14,'SansCondensed-Bold')
v.line((30,102,1352,102),fill=ink,width=2)
page.paste(chart,(30,119))
x=1016
text(x,118,'ASHORE',14,'SansCondensed-Bold',brick)
for i,(title,sub) in enumerate([('Working waterfront','Buyer, yard and freight apron'),('Park & hotel wharves','Marina office, beds and supper'),('Spindle Row','Outfitter, shops and public house'),('Assembly Green','Exchange, chapel and permits'),('Old streets','Clapboard houses and rentals'),('Battery Wood','Boardwalk and fishing stand'),('Bridgehead','Tank yard and eastern crossing')]):
    y=153+i*52;badge(v,x+12,y+13,str(i+1),ink,11);text(x+34,y-3,title,18,'Serif');text(x+34,y+21,sub,12)
v.line((x,521,1352,521),fill=stone)
text(x,536,'ALONGSIDE AT LOW WATER',14,'SansCondensed-Bold',brick)
for i,(key,title,info) in enumerate([('A','Headland slips','8 m fingers  /  1.4 m depth'),('B','Park basin','20 m fingers  /  2.5 m depth'),('C','Outer yacht basin','36–48 m faces  /  5.5 m depth'),('T','Freight terminal','75–135 m faces  /  8 m depth')]):
    y=573+i*48;badge(v,x+12,y+11,key,brick,11);text(x+34,y-3,title,17,'Serif');text(x+34,y+19,info,12)
text(x,764,'Commercial fish & service faces',15,'Serif')
text(x,784,'18–48 m faces  /  5.5 m depth',12)
text(x,805,'N',15,'Sans-Bold');v.polygon([(x+25,811),(x+19,827),(x+25,823),(x+31,827)],fill=ink)
v.rectangle((x+58,826,x+108,831),fill=ink);v.rectangle((x+108,826,x+158,831),outline=ink)
text(x+58,804,'0                100 m',13)
# The chart key sits on the map margin, clear of land and pilotage marks.
text(420,848,'LOW-WATER DEPTH',11,'SansCondensed-Bold')
for i,(c,label_) in enumerate([(shelf,'1.4 m'),('#4e656e','2.5 m'),(slate,'5.5 m'),(channel,'8 m')]):
    xx=558+i*93;v.rectangle((xx,849,xx+18,859),fill=c);text(xx+24,845,label_,12)
text(30,851,'NORTH UP     /     960 × 720 m     /     1 MAP PIXEL = 1 m',13,'SansCondensed-Bold')
text(1016,851,'FINNIGAN’S LANDING  •  PILOTAGE STUDY',12,'SansCondensed-Bold')
OUT.mkdir(exist_ok=True);page.save(OUT/'region.png')
page.resize((4*W,4*H),Image.Resampling.NEAREST).save(OUT/'region-4x.png')
