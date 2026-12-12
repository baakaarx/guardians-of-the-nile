#!/usr/bin/env python3
"""Render a review sheet of all 14 standalone city building OBJ models."""
from __future__ import annotations
import importlib.util
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parents[1]
BUILDINGS=ROOT/"Assets/Resources/NileWorld/Buildings"
OUTPUT=ROOT/"ConceptRenders/CityBuildingsReview.png"
NAMES=["RoyalOfferingHall","CityWall","Watchtower","HouseOfHealing","HouseOfInscriptions",
       "NomarchCourt","ChariotryCamp","ArchersCamp","CavalryStables","AnubisBarracks",
       "WarCouncil","GrainSilos","PalmGroves","BronzeMine"]


def main() -> None:
    spec=importlib.util.spec_from_file_location("nile_obj_preview",ROOT/"Tools/render_offering_hall_preview.py")
    renderer=importlib.util.module_from_spec(spec)
    assert spec and spec.loader
    spec.loader.exec_module(renderer)
    cell_w,cell_h=420,350
    sheet=Image.new("RGB",(cell_w*4,cell_h*4),(226,231,233))
    draw=ImageDraw.Draw(sheet)
    try: font=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",18)
    except OSError: font=ImageFont.load_default()
    individual=OUTPUT.parent/"CityBuildings"
    individual.mkdir(parents=True,exist_ok=True)
    for index,name in enumerate(NAMES):
        source=BUILDINGS/f"{name}.obj"
        if not source.is_file(): raise FileNotFoundError(source)
        renderer.MODEL=source
        renderer.OUTPUT=individual/f"{name}.png"
        renderer.main()
        with Image.open(renderer.OUTPUT) as raw:
            raw=raw.convert("RGB")
            pix=raw.load(); bg=pix[0,0]
            mask=Image.new("L",raw.size,0); mp=mask.load()
            for y in range(raw.height):
                for x in range(raw.width):
                    r,g,b=pix[x,y]
                    if abs(r-bg[0])+abs(g-bg[1])+abs(b-bg[2])>30: mp[x,y]=255
            bounds=mask.getbbox()
            art=raw.crop(bounds) if bounds else raw
            art.thumbnail((cell_w-30,cell_h-58),Image.Resampling.LANCZOS)
        col,row=index%4,index//4
        x=col*cell_w+(cell_w-art.width)//2
        y=row*cell_h+8+(cell_h-58-art.height)//2
        sheet.paste(art,(x,y))
        draw.text((col*cell_w+12,row*cell_h+cell_h-36),name,fill=(42,44,45),font=font)
    OUTPUT.parent.mkdir(parents=True,exist_ok=True)
    sheet.save(OUTPUT,optimize=True)
    print(f"Wrote {OUTPUT.relative_to(ROOT)}: {len(NAMES)} model previews")


if __name__=="__main__": main()
