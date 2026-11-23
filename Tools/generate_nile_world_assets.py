#!/usr/bin/env python3
"""Generate Unity-importable Nile Delta terrain, boulder scatter, river meshes and tiling textures.
Requires Pillow and NumPy; use --terrain-only to iterate on the desert ground by itself.
"""
from __future__ import annotations
import math
import random
import argparse
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
MODEL_DIR = ROOT / "Assets/Resources/NileWorld/Models"
TEXTURE_DIR = ROOT / "Assets/Resources/NileWorld/Textures"
MODEL_DIR.mkdir(parents=True, exist_ok=True)
TEXTURE_DIR.mkdir(parents=True, exist_ok=True)
SEED = 7042026


def fract(x: float) -> float:
    return x - math.floor(x)


def hash2(ix: int, iz: int, seed: int = SEED) -> float:
    n = math.sin(ix * 127.1 + iz * 311.7 + seed * 0.017) * 43758.5453123
    return fract(n) * 2.0 - 1.0


def smooth(t: float) -> float:
    return t * t * (3.0 - 2.0 * t)


def value_noise(x: float, z: float, cell: float, seed: int = SEED) -> float:
    gx, gz = x / cell, z / cell
    ix, iz = math.floor(gx), math.floor(gz)
    fx, fz = smooth(gx - ix), smooth(gz - iz)
    a = hash2(ix, iz, seed)
    b = hash2(ix + 1, iz, seed)
    c = hash2(ix, iz + 1, seed)
    d = hash2(ix + 1, iz + 1, seed)
    return (a * (1-fx) + b * fx) * (1-fz) + (c * (1-fx) + d * fx) * fz


def river_x(z: float) -> float:
    return -25.0 + 2.15 * math.sin(z * 0.075) + 0.82 * math.sin(z * 0.19 + 0.7)


def terrain_height(x: float, z: float) -> float:
    # Large, low dunes with broken wind ridges; avoid the pinched, noisy look of raw value noise.
    broad = value_noise(x, z, 27.0, SEED + 1)
    medium = value_noise(x, z, 11.0, SEED + 2)
    warp = value_noise(x, z, 19.0, SEED + 3) * 5.5
    phase = (x + warp) * (2.0 * math.pi / 23.0)
    wind_ridges = 0.072 * math.sin(phase) + 0.018 * math.sin(phase * 2.0 + medium * 1.3)
    fine = value_noise(x, z, 4.2, SEED + 4)
    detail = 0.16 * broad + 0.046 * medium + wind_ridges + 0.007 * fine
    # Keep the city footprint nearly level; dunes become more pronounced beyond its edge.
    center_mask = math.exp(-((x / 17.0) ** 4 + (z / 18.5) ** 4))
    detail *= 1.0 - 0.82 * center_mask
    h = -0.025 + detail
    d = abs(x - river_x(z))
    # Broad, gently sloped Nile valley with a lower channel bed and softened floodplain.
    if d < 3.55:
        t = max(0.0, min(1.0, (d - 2.15) / (3.55 - 2.15)))
        h -= 0.90 * (1.0 - smooth(t))
    elif d < 7.5:
        t = max(0.0, min(1.0, (d - 3.55) / (7.5 - 3.55)))
        h -= 0.075 * (1.0 - smooth(t))
    # A final broad, soft shoulder frames the playable area without a flat tabletop.
    outer = max(0.0, min(1.0, (max(abs(x), abs(z)) - 28.0) / 28.0))
    h += outer * (0.055 * max(0.0, broad) + 0.022 * wind_ridges)
    return h


def write_terrain_obj(path: Path, nx: int = 250, nz: int = 250) -> None:
    # Extra margin moves the hard map edge out of the normal isometric camera frame.
    xmin, xmax, zmin, zmax = -80.0, 80.0, -75.0, 75.0
    dx, dz = (xmax-xmin)/nx, (zmax-zmin)/nz
    lines = ["mtllib SaharaDelta.mtl", "o SaharaDeltaTerrain", "usemtl SaharaGround"]
    uv_lines = []
    for iz in range(nz + 1):
        z = zmin + iz * dz
        for ix in range(nx + 1):
            x = xmin + ix * dx
            y = terrain_height(x, z)
            lines.append(f"v {x:.4f} {y:.4f} {z:.4f}")
            uv_lines.append(f"vt {(x-xmin)/(xmax-xmin):.6f} {(z-zmin)/(zmax-zmin):.6f}")
    lines.extend(uv_lines)
    stride = nx + 1
    for iz in range(nz):
        for ix in range(nx):
            a = iz * stride + ix + 1
            b, c, d = a + 1, a + stride + 1, a + stride
            # Counter-clockwise from above for Unity's Y-up convention.
            lines.append(f"f {a}/{a} {d}/{d} {c}/{c}")
            lines.append(f"f {a}/{a} {c}/{c} {b}/{b}")
    path.write_text("\n".join(lines) + "\n", encoding="ascii")


def write_river_obj(path: Path, segments: int = 260, across: int = 24) -> None:
    zmin, zmax = -40.0, 40.0
    lines = ["mtllib SaharaDelta.mtl", "o BlueNileChannel", "usemtl BlueNile"]
    uv_lines = []
    for iz in range(segments + 1):
        t = iz / segments
        z = zmin + t * (zmax-zmin)
        center = river_x(z)
        width = 6.15 + 0.56 * math.sin(z * 0.13) + 0.24 * math.sin(z * 0.31)
        width = max(5.15, width)
        for ix in range(across + 1):
            u = ix / across
            x = center + (u - 0.5) * width
            bank = math.sin(math.pi * u) ** 0.35
            y = -0.27 + 0.009 * math.sin(z * 0.22) + 0.008 * math.cos(u * math.pi * 2.0) * bank
            lines.append(f"v {x:.4f} {y:.4f} {z:.4f}")
            uv_lines.append(f"vt {u:.6f} {t*8.0:.6f}")
    lines.extend(uv_lines)
    stride = across + 1
    for iz in range(segments):
        for ix in range(across):
            a = iz * stride + ix + 1
            b, c, d = a + 1, a + stride + 1, a + stride
            lines.append(f"f {a}/{a} {d}/{d} {c}/{c}")
            lines.append(f"f {a}/{a} {c}/{c} {b}/{b}")
    path.write_text("\n".join(lines) + "\n", encoding="ascii")


def ico_sphere() -> tuple[list[tuple[float,float,float]], list[tuple[int,int,int]]]:
    p = [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]
    f = [(0,2,4),(4,2,1),(1,2,5),(5,2,0),(4,3,0),(1,3,4),(5,3,1),(0,3,5)]
    for _ in range(2):
        cache = {}
        def mid(a,b):
            key = tuple(sorted((a,b)))
            if key not in cache:
                x = (p[a][0]+p[b][0])*0.5
                y = (p[a][1]+p[b][1])*0.5
                z = (p[a][2]+p[b][2])*0.5
                length = math.sqrt(x*x+y*y+z*z)
                cache[key] = len(p)
                p.append((x/length,y/length,z/length))
            return cache[key]
        nf=[]
        for a,b,c in f:
            ab,bc,ca=mid(a,b),mid(b,c),mid(c,a)
            nf.extend([(a,ab,ca),(b,bc,ab),(c,ca,bc),(ab,bc,ca)])
        f=nf
    return p,f


def write_boulder_obj(path: Path, count: int = 96) -> None:
    rng = random.Random(SEED)
    unit, faces = ico_sphere()
    lines = ["mtllib SaharaDelta.mtl", "o NileDeltaBoulderScatter", "usemtl BasaltAndSandstone"]
    vi = ti = 1
    placed = 0
    attempts = 0
    while placed < count and attempts < count * 20:
        attempts += 1
        x = rng.uniform(-42, 42)
        z = rng.uniform(-37, 37)
        near_city = abs(x) < 14 and abs(z) < 16
        d = abs(x - river_x(z))
        if near_city or d < 7.1:
            continue
        scale = rng.uniform(0.48, 1.85)
        if rng.random() < 0.11: scale *= 1.35
        height = scale * rng.uniform(0.33, 0.72)
        base = terrain_height(x,z) - 0.03
        rockverts=[]
        for ux,uy,uz in unit:
            jitter = rng.uniform(0.82,1.16)
            rx, ry, rz = ux*scale*jitter, uy*height*jitter, uz*scale*jitter
            angle = rng.uniform(-0.08,0.08)
            xx = rx*math.cos(angle)-rz*math.sin(angle)
            zz = rx*math.sin(angle)+rz*math.cos(angle)
            rockverts.append((x+xx, base+height+ry, z+zz))
        # Split each triangle so the boulders retain crisp, hand-cut facets.
        for fa,fb,fc in faces:
            va,vb,vc=rockverts[fa],rockverts[fb],rockverts[fc]
            e1=(vb[0]-va[0],vb[1]-va[1],vb[2]-va[2])
            e2=(vc[0]-va[0],vc[1]-va[1],vc[2]-va[2])
            nx=e1[1]*e2[2]-e1[2]*e2[1]
            ny=e1[2]*e2[0]-e1[0]*e2[2]
            nz=e1[0]*e2[1]-e1[1]*e2[0]
            ln=max(1e-8,math.sqrt(nx*nx+ny*ny+nz*nz)); nx,ny,nz=nx/ln,ny/ln,nz/ln
            center_y = base + height
            centroid=((va[0]+vb[0]+vc[0])/3-x, (va[1]+vb[1]+vc[1])/3-center_y, (va[2]+vb[2]+vc[2])/3-z)
            if nx*centroid[0]+ny*centroid[1]+nz*centroid[2] < 0:
                vb,vc=vc,vb; nx,ny,nz=-nx,-ny,-nz
            tri=(va,vb,vc)
            for vx,vy,vz in tri: lines.append(f"v {vx:.4f} {vy:.4f} {vz:.4f}")
            # Use rocky regions in the ground atlas (upper-right quadrant).
            for vx,vy,vz in tri:
                u=max(0.0,min(1.0,0.72+(vx-x)/(scale*4.0)))
                v=max(0.0,min(1.0,0.68+(vz-z)/(scale*4.0)))
                lines.append(f"vt {u:.6f} {v:.6f}")
            lines.append(f"vn {nx:.5f} {ny:.5f} {nz:.5f}")
            lines.append(f"f {vi}/{ti}/{ti} {vi+1}/{ti+1}/{ti} {vi+2}/{ti+2}/{ti}")
            vi += 3; ti += 3
        placed += 1
    path.write_text("\n".join(lines) + "\n", encoding="ascii")


def resized_noise(size: int, cell: int, seed: int) -> Image.Image:
    rng = random.Random(seed)
    w, h = max(2,size//cell), max(2,size//cell)
    small = Image.new("L",(w,h))
    pix=small.load()
    for y in range(h):
        for x in range(w): pix[x,y]=rng.randrange(256)
    return small.resize((size,size),Image.Resampling.BICUBIC)


def periodic_value_noise(size: int, cells: int, seed: int) -> np.ndarray:
    """Seamless, smooth value noise in [-1, 1], generated at arbitrary texture resolution."""
    rng = np.random.default_rng(seed)
    lattice = rng.uniform(-1.0, 1.0, (cells, cells)).astype(np.float32)
    coord = np.arange(size, dtype=np.float32) * (cells / size)
    base = np.floor(coord).astype(np.int32)
    blend = coord - base
    blend = blend * blend * (3.0 - 2.0 * blend)
    x0, x1 = base % cells, (base + 1) % cells
    y0, y1 = x0, x1
    a = lattice[y0[:, None], x0[None, :]]
    b = lattice[y0[:, None], x1[None, :]]
    c = lattice[y1[:, None], x0[None, :]]
    d = lattice[y1[:, None], x1[None, :]]
    top = a + (b - a) * blend[None, :]
    bottom = c + (d - c) * blend[None, :]
    return top + (bottom - top) * blend[:, None]


def make_ground_textures(size: int = 4096) -> None:
    # Broad, tileable layers give believable color breakup without the harsh speckled noise
    # that looked like a repeating synthetic pattern in the previous terrain pass.
    broad = periodic_value_noise(size, 5, SEED + 11)
    medium = periodic_value_noise(size, 18, SEED + 12)
    fine = periodic_value_noise(size, 128, SEED + 13)
    grain = periodic_value_noise(size, 520, SEED + 14)
    micro = periodic_value_noise(size, 1500, SEED + 15)
    u = (np.arange(size, dtype=np.float32) / size)[None, :]
    v = (np.arange(size, dtype=np.float32) / size)[:, None]
    # Fine wind marks bend with the larger sand forms instead of forming a regular grid.
    phase = 2.0 * np.pi * (u * 5.0 + broad * 0.13 + medium * 0.035)
    dune_tone = np.sin(phase) * 0.72 + np.sin(phase * 2.0 + medium * 0.35) * 0.2
    ripple = np.sin(2.0 * np.pi * (v * 128.0 + u * 6.0 + broad * 0.12 + fine * 0.035))

    tone = broad * 7.2 + medium * 4.2 + fine * 1.9 + grain * 0.86 + micro * 0.4
    tone += dune_tone * 2.0 + ripple * 0.58
    # Keep the authored pigment medium-dark so Unity's warm direct sun does not wash it to ivory.
    red = np.clip(145.0 + tone + broad * 1.35, 0, 255)
    green = np.clip(125.0 + tone * 0.91 + broad * 0.85 + medium * 0.45, 0, 255)
    blue = np.clip(90.0 + tone * 0.76 + broad * 0.48 + medium * 0.4, 0, 255)
    albedo = np.stack((red, green, blue), axis=-1).astype(np.uint8)
    Image.fromarray(albedo, "RGB").save(TEXTURE_DIR / "SaharaGround_Albedo.png", optimize=True)

    # A very restrained tangent normal carries only sand-grain and ripple detail;
    # larger dunes are modeled in the terrain mesh so they shade at every distance.
    micro_height = fine * 0.007 + grain * 0.003 + micro * 0.0015 + ripple * 0.008
    dx = (np.roll(micro_height, -1, axis=1) - np.roll(micro_height, 1, axis=1)) * 18.0
    dy = (np.roll(micro_height, -1, axis=0) - np.roll(micro_height, 1, axis=0)) * 18.0
    nx, ny, nz = -dx, -dy, np.ones_like(dx)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack(((nx / length * 0.5 + 0.5) * 255.0,
                       (ny / length * 0.5 + 0.5) * 255.0,
                       (nz / length * 0.5 + 0.5) * 255.0), axis=-1).astype(np.uint8)
    Image.fromarray(normal, "RGB").save(TEXTURE_DIR / "SaharaGround_Normal.png", optimize=True)
    print(f"Generated {size}x{size} seamless desert albedo and normal textures")


def make_rock_texture() -> None:
    size=512
    n1=resized_noise(size,32,SEED+31).load(); n2=resized_noise(size,9,SEED+32).load(); n3=resized_noise(size,2,SEED+33).load()
    im=Image.new("RGB",(size,size)); px=im.load()
    for y in range(size):
        for x in range(size):
            a,b,c=n1[x,y],n2[x,y],n3[x,y]
            v=(a-128)*0.34+(b-128)*0.25+(c-128)*0.20
            strata=math.sin((y/size*8.0 + (a-128)/255*0.8)*math.pi*2.0)*4.0
            px[x,y]=(int(max(0,min(255,117+v+strata))),int(max(0,min(255,92+v*.84+strata))),int(max(0,min(255,68+v*.65+strata*.7))))
    im=im.filter(ImageFilter.GaussianBlur(0.12))
    im.save(TEXTURE_DIR/"NileBoulder_Albedo.png",optimize=True)


def write_mtl() -> None:
    (MODEL_DIR/"SaharaDelta.mtl").write_text("""newmtl SaharaGround\nKd 1.0 1.0 1.0\nKa 0.25 0.22 0.18\nmap_Kd ../Textures/SaharaGround_Albedo.png\n\nnewmtl BasaltAndSandstone\nKd 1.0 1.0 1.0\nmap_Kd ../Textures/NileBoulder_Albedo.png\n\nnewmtl BlueNile\nKd 0.025 0.22 0.29\n""",encoding="ascii")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--terrain-only", action="store_true",
                        help="regenerate only the desert terrain mesh and its two textures")
    parser.add_argument("--texture-size", type=int, default=4096,
                        help="square desert albedo/normal resolution (default: 4096)")
    args = parser.parse_args()
    if args.texture_size < 512 or args.texture_size > 8192:
        parser.error("--texture-size must be between 512 and 8192")

    make_ground_textures(args.texture_size)
    write_terrain_obj(MODEL_DIR / "SaharaDelta.obj")
    if not args.terrain_only:
        make_rock_texture()
        write_river_obj(MODEL_DIR / "BlueNileChannel.obj")
        write_boulder_obj(MODEL_DIR / "NileBoulderScatter.obj")
        write_mtl()
    for directory in (MODEL_DIR, TEXTURE_DIR):
        for path in sorted(directory.glob("*")):
            print(path.relative_to(ROOT), path.stat().st_size)

if __name__ == "__main__":
    main()
