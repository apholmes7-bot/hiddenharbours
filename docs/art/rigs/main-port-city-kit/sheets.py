"""Compose native rig cells and print plates. The presentation border is outside the art."""
import json
import math
import sys
from functools import lru_cache
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw, ImageFont
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[3]
CELLS=Path(sys.argv[1])
OUT=HERE/'proofs'
OUT.mkdir(exist_ok=True)
records=json.loads((CELLS/'cells.json').read_text())
FONTS=Path('/usr/share/fonts/truetype/dejavu')
paper,ink,muted,accent='#dedfd4','#19262b','#516566','#894130'
def font(size,face='Sans'):
    return ImageFont.truetype(str(FONTS/('DejaVu'+face+'.ttf')),size)
def write(draw,at,msg,sz,face='Sans',color=ink,anchor='la'):
    draw.text(at,msg,font=font(sz,face),fill=color,anchor=anchor)
def night_grade(im):
    r,g,b,a=im.split()
    return Image.merge('RGBA',(r.point(lambda n:14+n*.27),g.point(lambda n:23+n*.29),b.point(lambda n:36+n*.32),a))
@lru_cache(None)
def sprite(k,night=False):
    if k.startswith('tree'):
        species,variant=k[4:].split('-')
        im=Image.open(ROOT/f'Assets/_Project/Art/Foliage/TreesNext/{species}_mature_summer.png').convert('RGBA')
        w=im.width//4; i=int(variant); im=im.crop((i*w,0,(i+1)*w,im.height))
    elif k.startswith('person'):
        cast=[('ginny','Ginny',3),('packer','Packer',5),('skipper','Skipper',1),
              ('nan','Nan',7),('deckboss','DeckBoss',3)]
        folder,name,i=cast[int(k[6:])%len(cast)]
        im=Image.open(ROOT/f'Assets/_Project/Art/Characters/Iso/{folder}/{name}_idle.png').convert('RGBA')
        im=im.crop((0,i*92,64,(i+1)*92))
    else:
        has_night=(CELLS/(k+'-night.png')).exists()
        im=Image.open(CELLS/(k+('-night' if night and has_night else '')+'.png')).convert('RGBA')
        if has_night:return im
    return night_grade(im) if night else im
def place(im,k,x,y,night=False):
    pic=sprite(k,night)
    if k in records: px,py=records[k]['pivot']
    else:
        left,top,right,bottom=pic.getbbox()
        px,py=(left+right)/2,bottom
    im.paste(pic,(int(x-px),int(y-py)),pic)
def export(name,plate):
    plate.save(OUT/(name+'.png'))
    # Indexed lossless storage if possible, to keep the large nearest-neighbour plates light.
    colours=plate.getcolors(256)
    if colours: plate=plate.convert('P',palette=Image.Palette.ADAPTIVE,colors=len(colours),dither=Image.Dither.NONE)
    plate.resize((plate.width*4,plate.height*4),Image.Resampling.NEAREST).save(OUT/(name+'-4x.png'))
def framed(scene,title,eyebrow,number,footer):
    w=scene.width; pad=36
    page=Image.new('RGB',(w+2*pad,scene.height+219),paper)
    d=ImageDraw.Draw(page); write(d,(pad,16),eyebrow,20,'SansCondensed-Bold',accent)
    write(d,(pad,39),title,60,'Serif')
    write(d,(w+pad,66),'FINNIGAN’S LANDING    /    '+number,24,'SansCondensed-Bold',ink,'ra')
    d.line((pad,119,w+pad,119),fill=ink,width=3)
    page.paste(scene,(pad,137));write(d,(pad,page.height-61),footer,25,'SansCondensed')
    return page
def waterline(d,y,w,night):
    sea='#16242e' if night else '#2f6079'
    d.rectangle((0,y,w,1800),fill=sea)
    r=Random(91)
    for j in range(8):
        for i in range(9):
            x=r.randrange(-100,w);yy=y+14+j*41+r.randrange(18);width=r.randrange(26,132)
            d.polygon([(x,yy),(x+width,yy),(x+width-12,yy+3),(x+8,yy+3)],
                      fill=('#1e3a4c' if night else '#4a8aa6'))
def harbour(night):
    w,h=5440,1570
    grass='#26383d' if night else '#849071'; street='#31363a' if night else '#7a8185'
    granite='#424b44' if night else '#acada0'; walk='#51524c' if night else '#bfbfb2'
    joint='#3a4343' if night else '#96978c'; curb='#565b58' if night else '#cbccc2'
    im=Image.new('RGB',(w,h),grass);d=ImageDraw.Draw(im)
    # Stone grounds surrounding complete lots. The walks join the shore road.
    for pts in [[(0,212),(570,188),(687,620),(0,680)],
                [(602,360),(1270,270),(1490,760),(650,848)],
                [(1510,445),(1960,310),(2254,790),(1720,959)],
                [(2375,372),(3050,297),(3190,795),(2460,890)],
                [(3710,216),(w,216),(w,924),(3710,924)]]:
        d.polygon(pts,fill=walk)
    for x in [620,1470,2280,3220]:
        d.polygon([(x-262,0),(x-159,0),(x+112,781),(x+4,794)],fill=street)
    d.polygon([(0,693),(w,638),(w,733),(0,803)],fill=street)
    d.polygon([(0,796),(w,727),(w,1090),(0,1090)],fill=granite)
    for x in (328,1200,2332,3180):
        for n in range(6):
            xx=x+n*12
            yy=789-int(xx*.012)
            d.polygon([(xx,yy),(xx+6,yy),(xx-22,yy-74),(xx-28,yy-74)],fill=walk)
    # Apron expansion joints stop at the curb. Sightlines between landmarks stay open.
    for x in range(-15,w,192):
        d.line((x,914,x+34,1058),fill=joint,width=2)
    d.line((0,916,w,916),fill=curb,width=4)
    # A close, a pair of Exchange lawns and a paved hotel forecourt interrupt
    # the shore-road surface. Keep the doors and the seaward walk connected.
    for poly in [[(617,784),(1430,619),(1578,856),(758,975)],
                 [(1603,623),(2054,510),(2296,856),(1810,977)],
                 [(2405,644),(3065,597),(3193,903),(2477,954)]]:
        d.polygon(poly,fill=walk,outline=curb,width=4)
    for poly in [[(1516,751),(1627,728),(1708,911),(1582,939)],
                 [(2294,752),(2421,738),(2455,902),(2339,912)],
                 [(2985,843),(3156,823),(3172,873),(3002,897)]]:
        d.polygon(poly,fill=grass,outline=curb,width=5)
    waterline(d,1102,w,night)
    for x in range(-160,w+386,384):place(im,'quay',x,1102,night)
    lots=[(190,502,'grocer'),(550,542,'draper'),(3325,475,'tap'),
          (1130,708,'hotel'),(2002,684,'chapel'),(2822,694,'exchange'),
          (3950,788,'crane'),(4530,540,'fishPlant')]
    trees=[(70,264,'treeRedMaple-1'),(718,350,'treeWhiteCedar-2'),
           (1535,344,'treeRedMaple-2'),(1705,319,'treeWhiteCedar-0'),
           (2348,596,'treeRedMaple-1'),(1610,875,'treeWhiteCedar-2')]
    for x,y,k in sorted(lots+trees,key=lambda lot:lot[1]):place(im,k,x,y,night)
    for x in [144,540,840,1465,1690,2300,2530,3210,3940,5026]:
        place(im,'boardwalkLamp',x,1051,night)
    for x,y,k in [(338,893,'bench'),(991,924,'table'),(1104,925,'table'),(1208,962,'table'),
                  (1460,907,'bench'),(1740,947,'bench'),(2150,967,'bench'),
                  (3080,968,'lifeRingPost'),(4240,889,'toteStack'),(4330,906,'toteStack'),
                  (4580,963,'lifeRingPost')]:place(im,k,x,y,night)
    for i,(x,y) in enumerate([(190,565),(575,588),(1201,957),(1086,957),(1450,955),
                              (2002,1055),(2800,934),(3080,982),(3550,970),(4320,983)]):
        place(im,'person'+str(i%5),x,y,night)
    place(im,'float',749,1362,night)
    place(im,'dory',477,1497,night)
    place(im,'cruiser',980,1472,night)
    place(im,'tug',3930,1410,night)
    return framed(im,'The south-east waterfront' if not night else 'After the last landing',
                  'HARBOUR APPROACH    /    '+('22.30   •   NIGHT LIGHTS' if night else '14.00   •   DAYLIGHT'),
                  '03' if night else '02','WEST     Spindle Row   /   Hotel terrace   /   Chapel close   /   Exchange steps   /   Freight apron     EAST')
def block():
    w,h=1930,645
    im=Image.new('RGB',(w,h),'#849071');d=ImageDraw.Draw(im)
    d.rectangle((0,394,w,552),fill='#bfbfb2');d.rectangle((0,553,w,h),fill='#7a8185')
    d.rectangle((0,548,w,554),fill='#96978c')
    for x in range(58,w,112):
        d.line((x,490,x,548),fill='#acada0',width=2)
    # The plaza builder uses the front threshold as its origin. The chandlery
    # uses the building centre, 3.5 plan metres behind the front door.
    for x,k in [(180,'grocer'),(530,'draper'),(886,'tap'),(1335,'chandlery'),(1720,'post')]:
        place(im,k,x,480-(round(3.5*32*math.sin(math.radians(40))) if k=='chandlery' else 0))
    for x,i in [(255,4),(493,1),(898,3),(1280,0),(1735,2)]:place(im,'person'+str(i),x,522)
    place(im,'boardwalkLamp',1120,531)
    page=framed(im,'Spindle Row','STREET STUDY    /    FRONTAGE AND SCALE','04',
                'CITY BLOCK     Kettle Stores   /   Bolt House   /   Latch & Keg                       NINE MILE CREEK     Chandlery   /   Post office')
    return page
def landmarks():
    im=Image.new('RGB',(2770,1130),'#849071');d=ImageDraw.Draw(im)
    d.rectangle((0,787,2770,1024),fill='#bfbfb2');d.rectangle((0,1025,2770,1130),fill='#737872')
    for x,k,actor in [(495,'hotel',2),(1430,'exchange',4),(2340,'chapel',0)]:
        place(im,k,x,977-(sprite(k).height-records[k]['pivot'][1]))
        place(im,'person'+str(actor),x+80,1000)
    for x,t in [(42,'Soundings House   /   24 × 14 m'),(1025,'Tide Exchange   /   20 × 12 m'),(1960,'Beacon Chapel   /   14 × 22 m')]:
        write(d,(x,1050),t,27,'SansCondensed-Bold',paper)
    return framed(im,'Three bearings from the bay','LANDMARKS    /    NATIVE BUILDING SCALE','05','32 px per metre    /    Original villagers at native size   /   1.8 m reference at chapel    /    Camera looking north at 40°')
def catalogue():
    keys=['hotel','exchange','chapel','tap','draper','grocer','crane','quay','table']
    widths=[950,950,950]; rowh=[1130,655,840]; im=Image.new('RGB',(sum(widths),sum(rowh)),paper);d=ImageDraw.Draw(im)
    for i,k in enumerate(keys):
        col=i%3;row=i//3;x=sum(widths[:col]);y=sum(rowh[:row]);w=widths[col];h=rowh[row]
        d.rectangle((x+3,y+3,x+w-6,y+h-112),fill='#849071')
        pic=sprite(k);im.paste(pic,(x+(w-pic.width)//2,y+h-130-pic.height),pic)
        name,sw,sd=records[k]['label'];write(d,(x+19,y+h-95),name,33,'Serif')
        write(d,(x+19,y+h-47),f'{sw} × {sd} m  '+('base   /   13 m jib reach' if k=='crane' else 'nominal footprint'),20,'SansCondensed')
    return framed(im,'Exterior pieces','KIT INVENTORY    /    NINE NATIVE STUDIES','06','Metric footprints exclude projecting steps, cornices, awnings and jib.   /   Fit-out pieces and terrain are listed in the design note.')
plates={'shopping-block':block, 'landmarks':landmarks, 'waterfront-day':lambda:harbour(False),
        'waterfront-night':lambda:harbour(True), 'kit':catalogue}
for name in sys.argv[2:] or plates:
    export(name,plates[name]())
