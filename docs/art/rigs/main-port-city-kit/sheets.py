"""Compose native rig cells and print plates. The presentation border is outside the art."""
import json
import math
import sys
from functools import lru_cache
from pathlib import Path
from random import Random
import numpy as np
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
def brick_tile(dark):
    # Each colour change belongs to a whole paver. At 32 PPU a stretcher is
    # 0.25 m wide and a bed course occupies three pixels on the ground plane.
    ground=Image.new('RGB',(288,144),'#49414a' if dark else '#a68b78')
    d=ImageDraw.Draw(ground)
    brick=['#83614f','#966b54','#a1775e','#916c5c','#ad8067','#9d7564']
    if dark: brick=['#36333c','#3a343d','#413a41','#3b363e','#463d42','#3f3940']
    rng=Random(49)
    for y in range(0,144,3):
        shift=(y//3%2)*4
        for x in range(-shift,288,8):
            d.rectangle((x,y,x+6,y+1),fill=rng.choice(brick))
    # Narrow end-on courses divide the walk into bays.
    for y in (0,72):
        for x in range(0,288,4):
            d.rectangle((x,y,x+2,y+5),fill=brick[(x//4)%len(brick)])
    return ground

def pave(im,polygon,dark):
    mask=Image.new('1',im.size);ImageDraw.Draw(mask).polygon(polygon,fill=1)
    box=mask.getbbox()
    if not box: return
    left,top,right,bottom=box; tile=brick_tile(dark)
    field=Image.new('RGB',(right-left,bottom-top))
    for y in range(-(top%tile.height),field.height,tile.height):
        for x in range(-(left%tile.width),field.width,tile.width): field.paste(tile,(x,y))
    im.paste(field,(left,top),mask.crop(box))

def pavement_light(im,x,y,reach,strength):
    # Composited before people and buildings. The falloff reveals the existing
    # brick, curb and road colours continuously across their shared boundary.
    ry=round(reach*math.sin(math.radians(40)))
    l,t=max(0,x-reach),max(0,y-ry); r,b=min(im.width,x+reach+1),min(im.height,y+ry+1)
    if r<=l or b<=t:return
    yy,xx=np.ogrid[t:b,l:r]
    power=strength*np.maximum(0,1-((xx-x)/reach)**2-((yy-y)/ry)**2)**2
    patch=np.asarray(im.crop((l,t,r,b))).astype(float)
    patch+=power[:,:,None]*(patch*.54+[79,54,27])
    im.paste(Image.fromarray(np.uint8(np.clip(patch,0,255))),(l,t))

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
        suffix='-dusk' if night=='dusk' else '-night'
        if night and (CELLS/(k+suffix+'.png')).is_file():
            return Image.open(CELLS/(k+suffix+'.png')).convert('RGBA')
        if night and (CELLS/(k+'-night.png')).is_file():
            return Image.open(CELLS/(k+'-night.png')).convert('RGBA')
        im=Image.open(CELLS/(k+'.png')).convert('RGBA')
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
    for left,top,right,bottom in [(0,240,674,810),(729,281,1510,909),(1710,312,2290,910),
                                  (2430,320,3108,910),(3210,265,3530,813),(3695,208,w,938)]:
        d.rectangle((left,top,right,bottom),fill=walk)
    for x in [684,1555,2300,3550]:
        d.rectangle((x,0,x+87,850),fill=street)
    d.rectangle((0,743,w,818),fill=street)
    d.rectangle((0,821,w,1090),fill=granite)
    for x in (681,1555,2300,3550):
        for n in range(6):
            xx=x+n*15
            d.rectangle((xx,754,xx+7,813),fill=walk)
    # Apron expansion joints stop at the curb. Sightlines between landmarks stay open.
    for x in range(-15,w,192):
        d.line((x,914,x+34,1058),fill=joint,width=2)
    d.line((0,916,w,916),fill=curb,width=4)
    # A close, a pair of Exchange lawns and a paved hotel forecourt interrupt
    # the shore-road surface. Keep the doors and the seaward walk connected.
    for left,top,right,bottom in [(749,653,1541,958),(1712,593,2265,958),(2460,643,3173,948)]:
        d.rectangle((left,top,right,bottom),fill=walk,outline=curb,width=4)
    for left,top,right,bottom in [(1603,842,1688,945),(2340,840,2446,939),(3117,839,3160,916)]:
        d.rectangle((left,top,right,bottom),fill=grass,outline=curb,width=5)
    waterline(d,1102,w,night)
    for x in range(-160,w+386,384):place(im,'quay',x,1102,night)
    pave(im,[(0,933),(3210,933),(3210,1049),(0,1049)],night)
    lamps=[144,540,840,1465,1690,2300,2530,3210,3940,5026]
    if night:
        for x in lamps:pavement_light(im,x,1045,112,.55)
    lots=[(178,897,'grocer'),(504,897,'draper'),(3360,897,'tap'),
          (1130,753,'hotel'),(2002,684,'chapel'),(2822,694,'exchange'),
          (3950,788,'crane'),(4530,540,'fishPlant')]
    trees=[(70,264,'treeRedMaple-1'),(718,350,'treeWhiteCedar-2'),
           (1535,344,'treeRedMaple-2'),(1705,319,'treeWhiteCedar-0'),
           (2348,596,'treeRedMaple-1'),(1610,875,'treeWhiteCedar-2')]
    for x,y,k in sorted(lots+trees,key=lambda lot:lot[1]):place(im,k,x,y,night)
    for x in lamps:
        place(im,'boardwalkLamp',x,1051,night)
    for x,y,k in [(338,893,'bench'),(991,924,'table'),(1104,925,'table'),(1208,962,'table'),
                  (1460,907,'bench'),(1740,947,'bench'),(2150,967,'bench'),
                  (3080,968,'lifeRingPost'),(4240,889,'toteStack'),(4330,906,'toteStack'),
                  (4580,963,'lifeRingPost')]:place(im,k,x,y,night)
    for i,(x,y) in enumerate([(178,930),(504,930),(1201,957),(1130,939),(1450,955),
                              (2002,1055),(2800,934),(3080,982),(3360,930),(4320,983)]):
        place(im,'person'+str(i%5),x,y,night)
    place(im,'float',749,1362,night)
    place(im,'dory',477,1497,night)
    place(im,'cruiser',980,1472,night)
    place(im,'tug',3930,1410,night)
    return framed(im,'The south-east waterfront' if not night else 'After the last landing',
                  'HARBOUR APPROACH    /    '+('22.30   •   NIGHT LIGHTS' if night else '14.00   •   DAYLIGHT'),
                  '03' if night else '02','WEST     Spindle Row   /   Hotel terrace   /   Chapel close   /   Exchange steps   /   Freight apron     EAST')
def block():
    w,h=1950,690
    def exposure(dusk):
        grass='#303639' if dusk else '#737e65'
        road='#363841' if dusk else '#646968'
        edge='#565962' if dusk else '#a8a69a'
        im=Image.new('RGB',(w,h),grass);d=ImageDraw.Draw(im)
        # A service street borders the backs of the lots. Brick extends out to
        # the kerb and turns down the lane between the two sets of frontages.
        d.rectangle((0,57,w,145),fill=road)
        d.rectangle((0,444,w,h),fill=road)
        pave(im,[(0,425),(1020,425),(1020,145),(1130,145),(1130,425),(w,425),(w,603),(0,603)],dusk)
        d.rectangle((0,602,w,609),fill=edge)
        for x in range(0,w,62):
            d.line((x,603,x+2,608),fill=road)
        for x in range(80,w,154):d.rectangle((x,665,x+70,668),fill='#777469' if dusk else '#c3bba0')
        for x in range(1017,1135,20):
            d.polygon([(x,621),(x+10,621),(x,680),(x-10,680)],fill='#777469' if dusk else '#c3bfb0')
        # A planted pocket and a seat mark the mouth of the pedestrian lane.
        d.rounded_rectangle((1046,452,1123,531),radius=9,fill=edge)
        d.rounded_rectangle((1050,456,1119,527),radius=7,fill=grass)
        lights=[95,478,910,1190,1594,1880]
        if dusk:
            for x in lights:pavement_light(im,x,578,120,.69)
        view='dusk' if dusk else False
        for x,k in [(176,'grocer'),(475,'draper'),(796,'tap'),(1337,'chandlery'),(1693,'post')]:
            threshold=507
            y=threshold-(round(3.5*32*math.sin(math.radians(40))) if k=='chandlery' else 0)
            place(im,k,x,y,view)
        place(im,'treeRedMaple-3',1085,506,view)
        for x,y,k in [(66,548,'bench'),(867,548,'table'),(958,549,'table'),(1493,550,'bench')]:
            place(im,k,x,y,view)
        for x,i in [(181,4),(467,1),(830,3),(1337,0),(1694,2)]:place(im,'person'+str(i),x,553,view)
        for x in lights:place(im,'boardwalkLamp',x,584,view)
        return im
    gap=66
    stacked=Image.new('RGB',(w,2*h+gap),paper)
    stacked.paste(exposure(False),(0,0));stacked.paste(exposure(True),(0,h+gap))
    d=ImageDraw.Draw(stacked)
    write(d,(4,h+13),'20.45   /   DUSK',26,'SansCondensed-Bold',accent)
    write(d,(w-5,h+15),'Same doors, lamps and villagers',24,'SansCondensed',muted,'ra')
    return framed(stacked,'Spindle Row','STREET STUDY    /    14.00  DAYLIGHT','04',
                  'Kettle Stores   /   Bolt House   /   Latch & Keg                          NINE MILE CREEK     Chandlery   /   Post office')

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
