"""Bake original branch, grass and repeating ground patterns for the Unity player."""
from PIL import Image,ImageDraw
from math import sin,cos,pi
from pathlib import Path
import numpy as np
import random
out=Path(__file__).resolve().parents[1]/'Unity/Assets/Azimut/Resources'
out.mkdir(exist_ok=True)
random.seed(173)
rnd=random.uniform
def tone(c,l):
    return tuple(min(255,max(0,int(v*l))) for v in c)
def drawbranch(x,y,u,v,r,c):
    pen.line((x,y,u,v),fill=c,width=max(1,int(r)))
def tuft(x,y,r,c):
    for i in range(165):
        a=rnd(0,2*pi);d=r*rnd(0,1)**.55
        u=x+d*cos(a);v=y+.75*d*sin(a)
        drawbranch(u,v,u+rnd(-8,8),v+rnd(2,12),rnd(2,7),tone(c,rnd(.67,1.3)*(1-(v-y)/r*.34)))
for n in range(4):
    im=Image.new('RGBA',(768,1024))
    pen=ImageDraw.Draw(im)
    if n<3:
        bark=(174,163,137) if n==2 else (82,57,38)
        pen.polygon([(369,1024),(382,55),(387,55),(399,1024)],bark)
        for i in range(1000):
            y=rnd(70,1024);x=384+rnd(-13,13)*y/1024
            drawbranch(x,y,x+rnd(-3,3),y+rnd(3,24),rnd(1,4),tone(bark,rnd(.38,1.35)))
    if n==0:
        for i in range(112):
            y=802-i*6.9;s=(-1)**i
            reach=s*(y*.39+20)*rnd(.4,1.1);drop=rnd(-.07,.31)*abs(reach)
            drawbranch(384,y,384+reach,y+drop,4,(63,46,34))
            for j in range(52):
                f=rnd(.03,1);u=384+reach*f;v=y+drop*f+12*sin(f*3.14)
                c=tone((44,74,46),rnd(.65,1.44)*(1.12-.25*y/800))
                for k in range(16):
                    drawbranch(u,v,u+s*rnd(2,25),v+rnd(-22,43),rnd(1,5),tone(c,rnd(.75,1.3)))
    elif n<3:
        tips=[]
        def fork(x,y,a,length,level):
            u=x+cos(a)*length;v=y+sin(a)*length
            if u<38 or u>730 or v<43:return
            drawbranch(x,y,u,v,level*1.6+1,tone(bark,rnd(.65,1)))
            if level==0:
                tips.append((u,v))
            else:
                for s in [-1,1]:fork(u,v,a+s*rnd(.2,.8),length*rnd(.58,.8),level-1)
        for i in range(23):
            y=705-i*24
            fork(384,y,-pi/2+(-1)**i*rnd(.45,1.36),rnd(83,144),4)
        for u,v in tips:
            tuft(u,v,rnd(24,56),tone((66,94,42) if n==1 else (86,111,53),rnd(.67,1.25)*(1.2-v/1450)))
    else:
        for i in range(630):
            x=rnd(80,688);a=rnd(-.48,.48);h=rnd(110,900)
            pen.polygon([(x-7,1024),(x+a*h*.33,1024-h*.68),(x+a*h,1024-h),(x+6,1024)],tone((96,107,48),rnd(.51,1.25)))
    im.save(out/('Flora%d.png'%n))
rng=np.random.default_rng(42)
noise=rng.normal(0,20,(512,512))
for cells in (12,48,120):
    raw=rng.normal(128,18,(cells,cells)).clip(0,255).astype('uint8')
    tile=np.tile(raw,(3,3))
    noise+=np.asarray(Image.fromarray(tile).resize((1536,1536),Image.Resampling.BICUBIC),float)[512:1024,512:1024]-128
im=Image.fromarray(np.stack([128+noise,128+noise*.95,128+noise*.8],axis=-1).clip(0,255).astype('uint8'))
pen=ImageDraw.Draw(im)
for i in range(4500):
    x=rnd(4,508);y=rnd(4,508)
    drawbranch(x,y,x+rnd(-4,4),y+rnd(-4,4),rnd(1,3),tone((134,126,107),rnd(.5,1.4)))
im.save(out/'Earth.png')
