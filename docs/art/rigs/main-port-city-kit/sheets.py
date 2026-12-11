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
        im=Image.open(ROOT/'Assets/_Project/Art/Characters/Iso/Fisher_idle.png').convert('RGBA')
        i=int(k[-1]); im=im.crop((0,i*92,64,(i+1)*92))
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
    w,h=3936,1540
    grass='#26383d' if night else '#849071'; street='#31363a' if night else '#7a8185'
    granite='#424b44' if night else '#acada0';walk='#51524c' if night else '#c4c8ca'
    im=Image.new('RGB',(w,h),grass);d=ImageDraw.Draw(im)
    # One oblique main street, two rear cross streets, a broad uninterrupted wharf apron.
    for poly in [[(-100,530),(900,0),(1110,0),(-100,666)],[(1120,0),(1325,0),(2740,762),(2500,762)],[(1700,0),(1840,0),(359,811),(160,811)]]:
        d.polygon(poly,fill=street)
    d.rectangle((0,745,w,855),fill=street)
    d.rectangle((0,855,w,1120),fill=granite)
    waterline(d,1059,w,night)
    # Massing on inland blocks and the skyline seen over the waterfront.
    for x,y,k in [(80,235,'grocer'),(398,246,'tap'),(710,270,'draper'),(1050,278,'grocer'),
                  (1850,248,'tap'),(2170,255,'draper'),(2424,265,'grocer'),(2780,248,'tap'),
                  (3125,290,'draper'),(3500,280,'grocer'),(3890,255,'tap')]:place(im,k,x,y,night)
    for x,y in [(135,380),(880,402),(1030,389),(1920,378),(2230,380),(3560,401)]:
        place(im,'treeRedMaple-'+str(x%4),x,y,night)
    place(im,'chapel',1372,614,night);place(im,'exchange',2110,574,night)
    place(im,'fishPlant',3660,591,night)
    place(im,'hotel',546,766,night)
    for x,k in [(1140,'grocer'),(1425,'draper'),(1727,'tap')]:place(im,k,x,801,night)
    place(im,'crane',3080,823,night)
    for x,y,k in [(76,822,'treeWhiteCedar-1'),(964,861,'treeRedMaple-3'),(2115,865,'treeRedMaple-1'),
                  (2395,872,'treeWhiteCedar-3')]:place(im,k,x,y,night)
    # Dock sections hide the land/water seam. Their reference water surface is at z = 0.
    for x in range(-160,w+386,384):place(im,'quay',x,1060,night)
    d=ImageDraw.Draw(im)
    lamp_x=[94,474,818,1190,1600,1974,2327,2660,3470,3834]
    # Review-only cast on the pavement, kept out of every base-colour cell.
    if night:
        for x in lamp_x:
            for rx,ry,tone in [(54,28,'#51524c'),(34,18,'#686962')]:
                d.ellipse((x-rx,1014-ry,x+rx,1014+ry),fill=tone)
    for x in lamp_x:
        place(im,'boardwalkLamp',x,1014,night)
    for x,y,k in [(275,955,'table'),(444,968,'table'),(640,968,'table'),(1155,963,'bench'),
                  (1555,961,'table'),(1772,957,'table'),(2035,978,'bench'),(2480,986,'lifeRingPost'),
                  (3335,986,'lifeRingPost')]:place(im,k,x,y,night)
    for x,y,i in [(356,981,2),(490,1001,4),(791,948,3),(1180,993,4),(1497,967,2),
                  (1698,993,5),(1854,970,0),(2156,992,3),(2370,984,5),(3039,988,3),(3290,990,4)]:
        place(im,'person'+str(i),x,y,night)
    place(im,'float',675,1315,night)
    place(im,'dory',404,1457,night)
    place(im,'cruiser',906,1431,night)
    place(im,'tug',2840,1299,night)
    return framed(im,'The south-east waterfront' if not night else 'After the last landing',
                  'HARBOUR APPROACH    /    '+('22.30   •   NIGHT LIGHTS' if night else '14.00   •   DAYLIGHT'),
                  '03' if night else '02','WEST     Hotel terrace   /   Spindle Row   /   Assembly Green beyond   /   Freight apron     EAST')
def block():
    w,h=2020,800
    im=Image.new('RGB',(w,h),'#849071');d=ImageDraw.Draw(im)
    d.rectangle((0,598,w,703),fill='#bfbfb2');d.rectangle((0,704,w,h),fill='#7a8185')
    d.rectangle((0,697,w,704),fill='#acada0')
    for x,k in [(193,'grocer'),(482,'draper'),(772,'tap'),(1318,'chandlery'),(1683,'post')]:
        place(im,k,x,543)
    for x in (170,410):place(im,'table',x,669)
    for x,i in [(264,4),(667,5),(970,3),(1330,4),(1680,6)]:place(im,'person'+str(i),x,684)
    place(im,'boardwalkLamp',1080,667)
    page=framed(im,'Spindle Row','STREET STUDY    /    FRONTAGE AND SCALE','04',
                'CITY BLOCK     Kettle Stores   /   Bolt House   /   Latch & Keg                       NINE MILE CREEK     Chandlery   /   Post office')
    return page
def landmarks():
    im=Image.new('RGB',(2440,1080),'#849071');d=ImageDraw.Draw(im)
    d.rectangle((0,880,2440,985),fill='#bfbfb2');d.rectangle((0,986,2440,1080),fill='#737872')
    for x,k in [(440,'hotel'),(1330,'exchange'),(2035,'chapel')]:
        place(im,k,x,944-(sprite(k).height-records[k]['pivot'][1]))
    for x in [340,1260,1990]:place(im,'person4',x,985)
    for x,t in [(35,'Soundings House   /   24 × 14 m'),(982,'Tide Exchange   /   20 × 12 m'),(1770,'Beacon Chapel   /   14 × 22 m')]:
        write(d,(x,1010),t,27,'SansCondensed-Bold',paper)
    return framed(im,'Three bearings from the bay','LANDMARKS    /    NATIVE BUILDING SCALE','05','32 px per metre    /    One 1.8 m figure at each frontage    /    Camera looking north at 40°')
def catalogue():
    keys=['hotel','exchange','chapel','tap','draper','grocer','crane','quay','table']
    widths=[830,830,830]; rowh=[1010,665,840]; im=Image.new('RGB',(sum(widths),sum(rowh)),paper);d=ImageDraw.Draw(im)
    for i,k in enumerate(keys):
        col=i%3;row=i//3;x=sum(widths[:col]);y=sum(rowh[:row]);w=widths[col];h=rowh[row]
        d.rectangle((x+3,y+3,x+w-6,y+h-112),fill='#849071')
        pic=sprite(k);im.paste(pic,(x+(w-pic.width)//2,y+h-130-pic.height),pic)
        name,sw,sd=records[k]['label'];write(d,(x+19,y+h-95),name,33,'Serif')
        write(d,(x+19,y+h-47),f'{sw} × {sd} m  '+('base   /   13 m jib reach' if k=='crane' else 'nominal footprint'),20,'SansCondensed')
    return framed(im,'Exterior pieces','KIT INVENTORY    /    NINE NATIVE STUDIES','06','Metric footprints exclude projecting steps, cornices, awnings and jib.   /   Fit-out pieces and terrain are listed in the design note.')
for name,im in [('waterfront-day',harbour(False)),('waterfront-night',harbour(True)),('shopping-block',block()),('landmarks',landmarks()),('kit',catalogue())]:export(name,im)
