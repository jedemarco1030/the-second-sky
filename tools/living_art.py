"""Run after calloway_art.py. Keep painted key poses intact; pivot scanlines at joints."""
from pathlib import Path
from PIL import Image, ImageDraw

root = Path('art/port')
source = Image.open(root / 'courier.png').convert('RGBA')
atlas = Image.new('RGBA', (64*11, 288))
for row in range(3):
    for frame in range(11):
        key = 1 + (frame-3)//2 if frame >= 3 and row == 2 else 0
        body = source.crop((key*64, row*96, key*64+64, row*96+96))
        pose = Image.new('RGBA', body.size)
        if frame == 2 and row == 0:
            for x in (24,34):
                draw = ImageDraw.Draw(body)
                draw.rectangle((x,23,x+4,27), '#f4c299')
                draw.line((x,26,x+4,26), '#643b38')
        k = max(0, frame-3)
        swing = [1,.72,0,-.72,-1,-.72,0,.72][k] if frame>=3 else 0
        rise = int(frame == 1 or (frame>=3 and k%4 == 2 and row!=2))
        for y in range(96):
            for side in (-1,1):
                x = 0 if side<0 else 32
                dx = dy = 0
                if y < 68:
                    dy = -rise
                    if 22<y<37:
                        dx = round(swing*(y-22)/15)
                    if row!=2 and 39<=y<66:
                        dx = round(swing*(y-39)/21)
                    if row==2 and frame>=3 and k%2 and 45<=y<67:
                        dx = round(-side*max(0,y-49)*.31) if k in (1,5) else round(swing*min(6,y-45))
                elif frame>=3:
                    t = (y-68)/27
                    if row==2:
                        if k%4==1:
                            dx = round(-side*t*8)
                        elif k%4==3:
                            dx = round(side*t*6)
                    else:
                        dx = round(side*t*2*abs(swing))
                        lift = [4,6,7,4,0,0,0,0][(k+(4 if side<0 else 0))%8]
                        dy = -round(lift*t+rise)
                pose.alpha_composite(body.crop((x,y,x+32,y+1)),(x+dx,y+dy))
        atlas.alpha_composite(pose,(frame*64,row*96))
atlas.save(root/'stride_cycle.png')

for name, neck in [('nell',30),('tovan',26)]:
    person = Image.open(root/(name+'.png')).convert('RGBA')
    w,h = person.size
    strip = Image.new('RGBA', ((w+4)*5,h+2))
    for i,(lean,rise) in enumerate([(0,0),(0,1),(-2,0),(2,0),(0,-2)]):
        for y in range(h):
            weight = max(0,min(1,(58-y)/(58-neck)))
            strip.alpha_composite(person.crop((0,y,w,y+1)),(i*(w+4)+2+round(lean*weight),2+y-round(rise*weight)))
    strip.save(root/(name+'_idle.png'))

cats = Image.new('RGBA',(128,24))
for i in range(4):
    cat = Image.new('RGBA',(32,24))
    d = ImageDraw.Draw(cat)
    ink, fur, gold = '#3b293d','#ad5033','#ef9954'
    for x in [12,22]:
        for s in [-1,1]:
            foot = x+s*[3,0,-3,0][i]
            d.line((x,17,foot,22-int(i%2 and s==1)),ink if s<0 else fur,3)
    d.line([(11,16),(6,14),(4,5+i),(1,4+i)],fur,3)
    d.ellipse((8,11,25,19),fur,ink)
    d.ellipse((10,12,23,16),gold)
    d.polygon([(20,14),(20,5),(24,8),(28,5),(29,13),(25,16)],gold,ink)
    d.rectangle((26,11,27,12),ink)
    d.line((24,14,29,13),'#ffe6be',2)
    for x in [12,15,18]:
        d.line((x,12,x+1,14),fur)
    cats.alpha_composite(cat,(32*i,0))
cats.save(root/'mouser.png')

# A larger, seamless paving repeat with pockets of lichen along dark mortar.
from math import sin, cos, tau
from random import Random
rng = Random(71)
stone = Image.open(root/'paving.png').convert('RGB')
wear = Image.new('RGB',(512,512))
for y in range(512):
    for x in range(512):
        rgb = stone.getpixel((x%256,y%256))
        u,v = x*tau/512,y*tau/512
        wet = sin(3*u+v)+cos(4*v-u)+0.55*cos(9*u+7*v)
        amount = max(0, wet-.25)*.09
        if rgb[0]<165 and wet>1.3 and rng.random()<.65:
            amount = rng.uniform(.45,.8)
        wear.putpixel((x,y),tuple(round(a*(1-amount)+b*amount) for a,b in zip(rgb,(97,122,88))))
wear.save(root/'tidestone.png')
