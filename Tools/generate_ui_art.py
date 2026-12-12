#!/usr/bin/env python3
"""Procedurally draw transparent UI frame/button/logo PNG prototypes from the art prompt."""
from __future__ import annotations
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/"Assets/Resources/NileWorld/UI"
OUT.mkdir(parents=True,exist_ok=True)
GOLD=(224,168,62,255); BRIGHT=(255,215,105,255); LAPIS=(22,66,111,255)
BRONZE=(139,88,43,255); LINEN=(235,217,176,255); DARK=(47,34,24,255)


def font(size:int,bold:bool=False):
    options=["/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf" if bold else "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
             "/usr/share/fonts/truetype/liberation2/LiberationSans-Bold.ttf"]
    for path in options:
        try:return ImageFont.truetype(path,size)
        except OSError:pass
    return ImageFont.load_default()


def gradient(size,top,bottom):
    im=Image.new("RGBA",size)
    pix=im.load()
    for y in range(size[1]):
        t=y/max(1,size[1]-1)
        c=tuple(round(top[i]*(1-t)+bottom[i]*t) for i in range(4))
        for x in range(size[0]):pix[x,y]=c
    return im


def rosette(draw:ImageDraw.ImageDraw,cx:int,cy:int,r:int,color,points:int=8):
    import math
    coords=[]
    for i in range(points*2):
        a=-math.pi/2+i*math.pi/points
        radius=r if i%2==0 else r*0.45
        coords.append((cx+math.cos(a)*radius,cy+math.sin(a)*radius))
    draw.polygon(coords,fill=color)
    draw.ellipse((cx-r*.22,cy-r*.22,cx+r*.22,cy+r*.22),fill=BRIGHT)


def hieroglyph_border(draw,box,color,step=36):
    x0,y0,x1,y1=box
    for x in range(x0+16,x1-10,step):
        for y in (y0+11,y1-20):
            draw.line((x,y,x+10,y+8),fill=color,width=3)
            draw.ellipse((x+11,y+2,x+18,y+9),outline=color,width=2)
    for y in range(y0+32,y1-24,step):
        for x in (x0+10,x1-20):
            draw.line((x,y,x+8,y+12),fill=color,width=3)
            draw.rectangle((x+9,y+3,x+15,y+10),outline=color,width=2)


def card_frame(name:str,rarity:str)->None:
    w,h=512,720
    image=Image.new("RGBA",(w,h),(0,0,0,0)); d=ImageDraw.Draw(image)
    if rarity=="S": outer=GOLD; accent=LAPIS; inner=(33,57,81,255); border=15
    elif rarity=="A": outer=BRONZE; accent=(39,91,132,255); inner=(47,63,75,255); border=13
    else: outer=BRONZE; accent=LINEN; inner=(85,72,55,255); border=11
    d.rounded_rectangle((14,14,w-14,h-14),radius=42,fill=(26,31,38,230),outline=outer,width=border)
    d.rounded_rectangle((34,34,w-34,h-34),radius=32,outline=accent,width=8)
    d.rounded_rectangle((54,68,w-54,h-54),radius=24,outline=outer,width=4)
    # Portrait aperture stays transparent so a hero image can sit behind it.
    d.rounded_rectangle((77,128,w-77,h-136),radius=22,fill=(0,0,0,0),outline=accent,width=5)
    # Small wing-like crown plate and rarity gem.
    d.polygon([(w//2,20),(w//2-80,76),(w//2-30,69),(w//2,94),(w//2+30,69),(w//2+80,76)],fill=outer)
    rosette(d,w//2,56,18,accent,7)
    for y in (112,h-115):
        rosette(d,64,y,14,outer,8);rosette(d,w-64,y,14,outer,8)
    hieroglyph_border(d,(48,86,w-48,h-50),accent,52)
    image.save(OUT/f"HeroCardFrame{rarity}.png",optimize=True)


def button()->None:
    w,h=768,224
    image=Image.new("RGBA",(w,h),(0,0,0,0))
    shadow=Image.new("RGBA",(w,h),(0,0,0,0));sd=ImageDraw.Draw(shadow)
    sd.rounded_rectangle((24,25,w-24,h-14),radius=64,fill=(0,0,0,100))
    shadow=shadow.filter(ImageFilter.GaussianBlur(12));image.alpha_composite(shadow)
    d=ImageDraw.Draw(image)
    d.rounded_rectangle((22,14,w-22,h-34),radius=63,fill=GOLD,outline=BRIGHT,width=8)
    inner_mask=Image.new("L",(w,h),0);ImageDraw.Draw(inner_mask).rounded_rectangle((38,30,w-38,h-50),radius=49,fill=255)
    image.paste(gradient((w,h),(210,158,66,255),(122,74,30,255)),(0,0),inner_mask)
    d=ImageDraw.Draw(image)
    d.rounded_rectangle((38,30,w-38,h-50),radius=49,outline=DARK,width=5)
    d.rounded_rectangle((56,48,w-56,h-68),radius=39,outline=BRIGHT,width=3)
    hieroglyph_border(d,(48,42,w-48,h-66),BRIGHT,48)
    rosette(d,68,h//2-10,18,BRIGHT,8);rosette(d,w-68,h//2-10,18,BRIGHT,8)
    image.save(OUT/"PrimaryButton.png",optimize=True)


def panel()->None:
    w,h=1024,768
    image=Image.new("RGBA",(w,h),(0,0,0,0));d=ImageDraw.Draw(image)
    d.rounded_rectangle((18,18,w-18,h-18),radius=46,fill=(42,37,29,238),outline=GOLD,width=18)
    d.rounded_rectangle((42,42,w-42,h-42),radius=32,fill=(212,190,149,250),outline=BRIGHT,width=5)
    d.rounded_rectangle((62,64,w-62,164),radius=20,fill=(31,65,99,255),outline=GOLD,width=5)
    d.rectangle((69,178,w-69,h-70),fill=(235,220,187,246),outline=BRONZE,width=4)
    hieroglyph_border(d,(49,48,w-49,h-48),GOLD,48)
    for x in (36,w-36):
        for y in (36,h-36):rosette(d,x,y,22,BRIGHT,8)
    image.save(OUT/"GameWindowPanel.png",optimize=True)


def logo()->None:
    w,h=1200,560
    image=Image.new("RGBA",(w,h),(0,0,0,0));glow=Image.new("RGBA",(w,h),(0,0,0,0));gd=ImageDraw.Draw(glow)
    gd.ellipse((470,18,730,278),fill=(255,183,52,110));glow=glow.filter(ImageFilter.GaussianBlur(36));image.alpha_composite(glow)
    d=ImageDraw.Draw(image)
    # Bilateral falcon wings and sun disk.
    d.ellipse((510,38,690,218),fill=GOLD,outline=BRIGHT,width=8)
    d.ellipse((535,63,665,193),fill=(247,183,60,255),outline=DARK,width=5)
    for side in (-1,1):
        for i in range(8):
            x0=600+side*(70+i*10);x1=600+side*(150+i*16)
            y=110+i*11
            d.polygon([(x0,y-22),(x1,y-65+i*7),(x1-side*14,y+12),(x0,y+22)],fill=GOLD if i%2 else BRIGHT,outline=DARK)
    title="GUARDIANS OF THE NILE"
    f=font(66,True);bb=d.textbbox((0,0),title,font=f,stroke_width=2)
    tx=(w-(bb[2]-bb[0]))//2
    d.text((tx,290),title,font=f,fill=GOLD,stroke_width=4,stroke_fill=DARK)
    d.line((190,386,1010,386),fill=BRIGHT,width=7)
    subtitle="ANCIENT EGYPT • STRATEGY • SURVIVAL"
    f2=font(27,True);bb=d.textbbox((0,0),subtitle,font=f2)
    d.text(((w-(bb[2]-bb[0]))//2,412),subtitle,font=f2,fill=LINEN,stroke_width=2,stroke_fill=DARK)
    image.save(OUT/"GuardiansOfTheNileLogo.png",optimize=True)


def main()->None:
    for rarity in ("S","A","B"):card_frame(f"HeroCardFrame{rarity}",rarity)
    button();panel();logo()
    print("Wrote three hero card frames, primary button, game panel and title logo to",OUT.relative_to(ROOT))


if __name__=="__main__":main()
