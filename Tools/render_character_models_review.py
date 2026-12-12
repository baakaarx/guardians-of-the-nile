#!/usr/bin/env python3
"""Render compact review sheets for generated heroes, troops, enemies, bosses and icons."""
from __future__ import annotations
import importlib.util
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parents[1]
CHAR_DIR=ROOT/"Assets/Resources/NileWorld/Buildings/Characters"
ICON_DIR=ROOT/"Assets/Resources/NileWorld/Buildings/Icons"
OUT=ROOT/"ConceptRenders/Characters"


def load_renderer():
    spec=importlib.util.spec_from_file_location("nile_obj_preview",ROOT/"Tools/render_offering_hall_preview.py")
    module=importlib.util.module_from_spec(spec)
    assert spec and spec.loader
    spec.loader.exec_module(module)
    return module


def crop_art(path:Path)->Image.Image:
    with Image.open(path) as opened:
        image=opened.convert("RGB")
    pixels=image.load(); background=pixels[0,0]
    mask=Image.new("L",image.size,0); alpha=mask.load()
    for y in range(image.height):
        for x in range(image.width):
            rgb=pixels[x,y]
            if sum(abs(rgb[c]-background[c]) for c in range(3))>30: alpha[x,y]=255
    bounds=mask.getbbox()
    return image.crop(bounds) if bounds else image


def sheet(models:list[Path],output:Path,columns:int=4)->None:
    cell_w,cell_h=380,390
    rows=(len(models)+columns-1)//columns
    canvas=Image.new("RGB",(cell_w*columns,cell_h*rows),(226,231,233))
    draw=ImageDraw.Draw(canvas)
    try: font=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",16)
    except OSError: font=ImageFont.load_default()
    renderer=load_renderer()
    OUT.mkdir(parents=True,exist_ok=True)
    for index,model in enumerate(models):
        renderer.MODEL=model
        renderer.OUTPUT=OUT/f"{model.stem}.png"
        renderer.main()
        art=crop_art(renderer.OUTPUT)
        art.thumbnail((cell_w-20,cell_h-56),Image.Resampling.LANCZOS)
        col,row=index%columns,index//columns
        x=col*cell_w+(cell_w-art.width)//2
        y=row*cell_h+8+(cell_h-56-art.height)//2
        canvas.paste(art,(x,y))
        draw.text((col*cell_w+10,row*cell_h+cell_h-38),model.stem,fill=(40,42,44),font=font)
    output.parent.mkdir(parents=True,exist_ok=True)
    canvas.save(output,optimize=True)
    print(f"Wrote {output.relative_to(ROOT)} with {len(models)} assets")


def main()->None:
    heroes=sorted(CHAR_DIR.glob("Hero_*.obj"))
    troops=sorted([p for p in CHAR_DIR.glob("*.obj") if p.stem.startswith(("Spearman_","Archer_","WarChariot_"))])
    enemies=sorted([p for p in CHAR_DIR.glob("*.obj") if p.stem.startswith(("Enemy_","Boss_"))])
    icons=sorted(ICON_DIR.glob("*.obj"))
    sheet(heroes,ROOT/"ConceptRenders/HeroesReview.png",4)
    sheet(troops,ROOT/"ConceptRenders/TroopsReview.png",3)
    sheet(enemies,ROOT/"ConceptRenders/EnemiesReview.png",3)
    sheet(icons,ROOT/"ConceptRenders/ResourceIconsReview.png",2)


if __name__=="__main__": main()
