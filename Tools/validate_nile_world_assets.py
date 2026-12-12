#!/usr/bin/env python3
"""Structural regression checks for generated Nile World models, exports, and UI art."""
from __future__ import annotations

import hashlib
import io
import json
import math
import struct
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
MODEL_ROOT = ROOT / "Assets/Resources/NileWorld/Buildings"
GLB_ROOT = ROOT / "ArtExports/GLB"
UI_ROOT = ROOT / "Assets/Resources/NileWorld/UI"
MANIFEST = ROOT / "ArtExports/manifest.json"
COMPONENTS = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT2": 4, "MAT3": 9, "MAT4": 16}
DTYPES = {5121: np.dtype("u1"), 5123: np.dtype("<u2"), 5125: np.dtype("<u4"), 5126: np.dtype("<f4")}


def validate_tiled_texture(path: Path) -> None:
    with Image.open(path) as image:
        image.verify()
    with Image.open(path) as image:
        pixels = np.asarray(image.convert("RGB"), dtype=np.int16)
    assert pixels.ndim == 3 and pixels.shape[0] > 1 and pixels.shape[1] > 1, path
    horizontal = np.abs(pixels[:, 0] - pixels[:, -1])
    vertical = np.abs(pixels[0] - pixels[-1])
    assert float(horizontal.mean()) < 3.0 and float(vertical.mean()) < 3.0, (path, horizontal.mean(), vertical.mean())
    assert max(int(horizontal.max()), int(vertical.max())) <= 8, path


def validate_obj(path: Path) -> None:
    positions = 0
    uvs = 0
    faces = 0
    for line_number, line in enumerate(path.read_text(encoding="ascii").splitlines(), 1):
        fields = line.split()
        if not fields:
            continue
        if fields[0] == "v":
            assert len(fields) >= 4 and all(math.isfinite(float(value)) for value in fields[1:4]), (path, line_number)
            positions += 1
        elif fields[0] == "vt":
            assert len(fields) >= 3 and all(math.isfinite(float(value)) for value in fields[1:3]), (path, line_number)
            uvs += 1
        elif fields[0] == "f":
            assert len(fields) == 4, (path, line_number, "expected triangulated face")
            for ref in fields[1:]:
                indices = ref.split("/")
                assert len(indices) >= 2 and int(indices[0]) > 0 and int(indices[1]) > 0, (path, line_number, ref)
                assert int(indices[0]) <= positions and int(indices[1]) <= uvs, (path, line_number, ref)
            faces += 1
    assert positions and uvs and faces, path

    mtl_path = path.with_suffix(".mtl")
    assert mtl_path.is_file(), mtl_path
    for line_number, line in enumerate(mtl_path.read_text(encoding="ascii").splitlines(), 1):
        fields = line.split()
        if fields and fields[0] in ("map_Kd", "map_Bump"):
            texture = (path.parent / fields[-1]).resolve()
            assert texture.is_file(), (mtl_path, line_number, texture)


def accessor_array(gltf: dict, binary: bytes, accessor_index: int) -> np.ndarray:
    accessor = gltf["accessors"][accessor_index]
    view = gltf["bufferViews"][accessor["bufferView"]]
    dtype = DTYPES[accessor["componentType"]]
    width = COMPONENTS[accessor["type"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    count = accessor["count"]
    packed_size = dtype.itemsize * width
    stride = view.get("byteStride", packed_size)
    assert stride >= packed_size
    assert start + (count - 1) * stride + packed_size <= len(binary)
    if stride == packed_size:
        values = np.frombuffer(binary, dtype=dtype, count=count * width, offset=start).reshape(count, width)
    else:
        values = np.stack([np.frombuffer(binary, dtype=dtype, count=width, offset=start + i * stride) for i in range(count)])
    if dtype.kind == "f":
        assert np.isfinite(values).all()
    return values


def validate_glb(path: Path) -> None:
    data = path.read_bytes()
    magic, version, total_length = struct.unpack_from("<4sII", data)
    assert (magic, version, total_length) == (b"glTF", 2, len(data)), path
    json_length, json_type = struct.unpack_from("<II", data, 12)
    assert json_type == 0x4E4F534A and json_length % 4 == 0, path
    json_start = 20
    gltf = json.loads(data[json_start:json_start + json_length].decode("utf-8").rstrip(" "))
    bin_header = json_start + json_length
    bin_length, bin_type = struct.unpack_from("<II", data, bin_header)
    assert bin_type == 0x004E4942 and bin_header + 8 + bin_length == len(data), path
    binary = data[bin_header + 8:]
    assert gltf["buffers"][0]["byteLength"] <= len(binary), path

    for view in gltf.get("bufferViews", []):
        assert view["buffer"] == 0
        assert view.get("byteOffset", 0) + view["byteLength"] <= len(binary), path
    for image in gltf.get("images", []):
        assert image["mimeType"] == "image/png" and "bufferView" in image, path
        view = gltf["bufferViews"][image["bufferView"]]
        begin = view.get("byteOffset", 0)
        payload = binary[begin:begin + view["byteLength"]]
        assert payload.startswith(b"\x89PNG\r\n\x1a\n"), (path, image.get("name"))
        with Image.open(io.BytesIO(payload)) as texture:
            texture.verify()

    for mesh in gltf["meshes"]:
        for primitive in mesh["primitives"]:
            attrs = primitive["attributes"]
            assert {"POSITION", "NORMAL", "TANGENT", "TEXCOORD_0"} <= attrs.keys(), path
            points = accessor_array(gltf, binary, attrs["POSITION"])
            normals = accessor_array(gltf, binary, attrs["NORMAL"])
            tangents = accessor_array(gltf, binary, attrs["TANGENT"])
            uvs = accessor_array(gltf, binary, attrs["TEXCOORD_0"])
            indices = accessor_array(gltf, binary, primitive["indices"]).reshape(-1)
            assert len(points) == len(normals) == len(tangents) == len(uvs) and len(indices) % 3 == 0, path
            assert len(indices) and int(indices.max()) < len(points), path
            triangles = points[indices.reshape(-1, 3)]
            face_areas = np.linalg.norm(np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0]), axis=1) * 0.5
            assert np.all(face_areas > 1e-10), (path, "zero-area exported triangles")
            lengths = np.linalg.norm(normals, axis=1)
            tangent_lengths = np.linalg.norm(tangents[:, :3], axis=1)
            assert np.all((lengths > 0.98) & (lengths < 1.02)), path
            assert np.all((tangent_lengths > 0.98) & (tangent_lengths < 1.02)), path
            assert np.all(np.abs(np.sum(normals * tangents[:, :3], axis=1)) < 0.01), path
            assert np.all(np.abs(np.abs(tangents[:, 3]) - 1.0) < 1e-6), path
            assert 0 <= primitive["material"] < len(gltf["materials"]), path
    assert gltf.get("images") and gltf.get("materials"), path


def file_sha256(path: Path) -> str:
    sha = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            sha.update(chunk)
    return sha.hexdigest()


def validate_manifest(obj_files: list[Path], glb_files: list[Path], ui_files: list[Path]) -> None:
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    assert manifest["schema_version"] == 1
    assert len(manifest["models"]) == len(obj_files) == len(glb_files)
    assert len(manifest["ui_png"]) == len(ui_files)
    assert manifest["totals"]["triangle_count_obj"] == sum(item["triangles_obj"] for item in manifest["models"])
    assert manifest["totals"]["triangle_count_glb"] == sum(item["triangles_glb"] for item in manifest["models"])
    assert manifest["totals"]["glb_bytes"] == sum(path.stat().st_size for path in glb_files)
    model_records = {record["name"]: record for record in manifest["models"]}
    for obj in obj_files:
        record = model_records[obj.stem]
        glb = ROOT / record["glb"]
        assert glb.is_file() and glb.stat().st_size == record["glb_bytes"]
        assert file_sha256(glb) == record["glb_sha256"], glb
        assert record["source_obj"] == obj.relative_to(ROOT).as_posix()
        assert file_sha256(obj) == record["source_obj_sha256"], obj
        mtl = obj.with_suffix(".mtl")
        assert file_sha256(mtl) == record["source_mtl_sha256"], mtl
        for texture in record["texture_maps"]:
            texture_path = ROOT / texture["path"]
            assert file_sha256(texture_path) == texture["sha256"], texture_path
    for item in manifest["ui_png"]:
        path = ROOT / item["path"]
        assert path.is_file() and file_sha256(path) == item["sha256"], path


def main() -> None:
    obj_files = sorted(MODEL_ROOT.rglob("*.obj"))
    glb_files = sorted(GLB_ROOT.rglob("*.glb"))
    assert len(obj_files) == len(glb_files) == 47, (len(obj_files), len(glb_files))
    obj_names = {path.stem for path in obj_files}
    glb_names = {path.stem for path in glb_files}
    assert obj_names == glb_names
    for path in obj_files:
        validate_obj(path)
    for path in glb_files:
        validate_glb(path)

    texture_files = sorted((MODEL_ROOT / "Textures").glob("*.png"))
    assert len(texture_files) == 10, len(texture_files)
    for path in texture_files:
        validate_tiled_texture(path)

    ui_files = sorted(UI_ROOT.glob("*.png"))
    assert len(ui_files) == 10, len(ui_files)
    for path in ui_files:
        with Image.open(path) as image:
            image.verify()
        with Image.open(path) as image:
            assert image.mode == "RGBA" and image.width > 0 and image.height > 0, path
    validate_manifest(obj_files, glb_files, ui_files)
    print(f"Validated {len(obj_files)} OBJ/MTL models, {len(glb_files)} textured GLB 2.0 exports, {len(texture_files)} seamless texture maps, {len(ui_files)} RGBA UI PNGs, and manifest hashes.")
    print(f"GLB payload: {sum(path.stat().st_size for path in glb_files) / (1024 * 1024):.1f} MiB.")


if __name__ == "__main__":
    main()
