#!/usr/bin/env python3
"""Create a deterministic handoff manifest for generated Nile World art assets."""
from __future__ import annotations

import hashlib
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
MODEL_ROOT = ROOT / "Assets/Resources/NileWorld/Buildings"
GLB_ROOT = ROOT / "ArtExports/GLB"
UI_ROOT = ROOT / "Assets/Resources/NileWorld/UI"
OUTPUT = ROOT / "ArtExports/manifest.json"


def digest(path: Path) -> str:
    sha = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            sha.update(chunk)
    return sha.hexdigest()


def model_record(obj: Path) -> dict:
    vertices = uvs = triangles = 0
    for line in obj.read_text(encoding="ascii").splitlines():
        if line.startswith("v "):
            vertices += 1
        elif line.startswith("vt "):
            uvs += 1
        elif line.startswith("f "):
            triangles += len(line.split()) - 3
    category = "characters" if obj.parent.name == "Characters" else "icons" if obj.parent.name == "Icons" else "buildings"
    glb = GLB_ROOT / category / f"{obj.stem}.glb"
    glb_data = glb.read_bytes()
    json_length = int.from_bytes(glb_data[12:16], "little")
    gltf = json.loads(glb_data[20:20 + json_length].decode("utf-8").rstrip(" "))
    glb_triangles = sum(gltf["accessors"][primitive["indices"]]["count"] // 3
                        for mesh in gltf["meshes"] for primitive in mesh["primitives"])
    mtl = obj.with_suffix(".mtl")
    material_names = []
    texture_paths = set()
    for line in mtl.read_text(encoding="ascii").splitlines():
        fields = line.split()
        if not fields:
            continue
        if fields[0] == "newmtl":
            material_names.append(fields[1])
        elif fields[0] in ("map_Kd", "map_Bump"):
            texture_paths.add((obj.parent / fields[-1]).resolve().relative_to(ROOT).as_posix())
    return {
        "name": obj.stem,
        "category": category,
        "source_obj": obj.relative_to(ROOT).as_posix(),
        "source_obj_sha256": digest(obj),
        "source_mtl": mtl.relative_to(ROOT).as_posix(),
        "source_mtl_sha256": digest(mtl),
        "glb": glb.relative_to(ROOT).as_posix(),
        "vertices_obj": vertices,
        "uvs_obj": uvs,
        "triangles_obj": triangles,
        "triangles_glb": glb_triangles,
        "materials": material_names,
        "texture_maps": [{"path": texture, "sha256": digest(ROOT / texture)} for texture in sorted(texture_paths)],
        "obj_bytes": obj.stat().st_size,
        "glb_bytes": glb.stat().st_size,
        "glb_sha256": digest(glb),
    }


def main() -> None:
    models = [model_record(path) for path in sorted(MODEL_ROOT.rglob("*.obj"))]
    ui_assets = []
    for path in sorted(UI_ROOT.glob("*.png")):
        with Image.open(path) as image:
            ui_assets.append({
                "name": path.stem,
                "path": path.relative_to(ROOT).as_posix(),
                "width": image.width,
                "height": image.height,
                "mode": image.mode,
                "bytes": path.stat().st_size,
                "sha256": digest(path),
            })
    grouped = {key: [asset for asset in models if asset["category"] == key] for key in ("buildings", "characters", "icons")}
    manifest = {
        "schema_version": 1,
        "title": "Guardians of the Nile — Generated Art Handoff",
        "provenance": "Procedural OBJ/MTL models and PNG UI art generated in this repository; static review assets, not final approved game art.",
        "models": models,
        "categories": {key: {"count": len(items), "triangles_obj": sum(item["triangles_obj"] for item in items), "triangles_glb": sum(item["triangles_glb"] for item in items)} for key, items in grouped.items()},
        "ui_png": ui_assets,
        "totals": {
            "model_count": len(models),
            "triangle_count_obj": sum(item["triangles_obj"] for item in models),
            "triangle_count_glb": sum(item["triangles_glb"] for item in models),
            "glb_bytes": sum(item["glb_bytes"] for item in models),
            "ui_png_count": len(ui_assets),
        },
    }
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"Wrote {OUTPUT.relative_to(ROOT)}: {len(models)} models, {len(ui_assets)} UI PNGs.")


if __name__ == "__main__":
    main()
