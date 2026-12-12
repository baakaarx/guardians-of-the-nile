#!/usr/bin/env python3
"""Render the four prompt resource OBJ icons as transparent Unity-ready PNG sprites."""
from __future__ import annotations
import importlib.util
from pathlib import Path
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
ICON_DIR=ROOT/"Assets/Resources/NileWorld/Buildings/Icons"
OUT=ROOT/"Assets/Resources/NileWorld/UI"
NAMES={"GrainIcon":"Resource_Grain.png","PalmWoodIcon":"Resource_PalmWood.png",
       "BronzeIcon":"Resource_Bronze.png","LapisIcon":"Resource_Lapis.png"}


def main()->None:
    spec=importlib.util.spec_from_file_location("nile_icon_renderer",ROOT/"Tools/render_offering_hall_preview.py")
    renderer=importlib.util.module_from_spec(spec)
    assert spec and spec.loader
    spec.loader.exec_module(renderer)
    OUT.mkdir(parents=True,exist_ok=True)
    for model_name,file_name in NAMES.items():
        renderer.MODEL=ICON_DIR/f"{model_name}.obj"
        renderer.OUTPUT=(ROOT/"ConceptRenders/Characters"/f"{model_name}.png").resolve()
        renderer.TRANSPARENT_BACKGROUND=True
        renderer.main()
        with Image.open(renderer.OUTPUT) as source:
            rgba=source.convert("RGBA")
            bounds=rgba.getchannel("A").getbbox()
            if bounds is None: raise RuntimeError(f"No visible pixels in {model_name}")
            crop=rgba.crop(bounds)
            # Preserve silhouette with a transparent safety margin, then fit a square sprite.
            pad=max(24,round(max(crop.size)*0.09))
            canvas=Image.new("RGBA",(crop.width+pad*2,crop.height+pad*2),(0,0,0,0))
            canvas.alpha_composite(crop,(pad,pad))
            canvas.thumbnail((512,512),Image.Resampling.LANCZOS)
            sprite=Image.new("RGBA",(512,512),(0,0,0,0))
            sprite.alpha_composite(canvas,((512-canvas.width)//2,(512-canvas.height)//2))
            sprite.save(OUT/file_name,optimize=True)
        print(f"Wrote {(OUT/file_name).relative_to(ROOT)}")
    renderer.TRANSPARENT_BACKGROUND=False


if __name__=="__main__":main()
