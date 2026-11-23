#!/usr/bin/env python3
"""Generate Unity-importable Nile Delta terrain, boulder scatter, river meshes and tiling textures.
Requires Pillow: python -m pip install Pillow
"""
from __future__ import annotations
import math
import random
from pathlib import Path
from PIL import Image, ImageFilter, ImageOps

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
    broad = value_noise(x, z, 18.0, SEED + 1)
    dune = value_noise(x, z, 7.0, SEED + 2)
    grit = value_noise(x, z, 2.0, SEED + 3)
    detail = 0.21 * broad + 0.085 * dune + 0.022 * grit
    center_mask = math.exp(-((x / 15.5) ** 4 + (z / 17.0) ** 4))
    detail *= 1.0 - 0.74 * center_mask
    h = -0.055 + detail
    d = abs(x - river_x(z))
    # Broad, sloped Nile valley with a lower gravel bed and raised natural banks.
    if d < 3.55:
        t = max(0.0, min(1.0, (d - 2.15) / (3.55 - 2.15)))
        valley = -0.90 * (1.0 - smooth(t))
        h += valley
    elif d < 7.5:
        t = max(0.0, min(1.0, (d - 3.55) / (7.5 - 3.55)))
        h -= 0.075 * (1.0 - smooth(t))
    # Wind-shaped low dunes beyond the settlement perimeter.
    outer = max(0.0, min(1.0, (max(abs(x), abs(z)) - 17.0) / 24.0))
    h += outer * max(0.0, broad) * 0.22
    return h


def write_terrain_obj(path: Path, nx: int = 184, nz: int = 164) -> None:
    xmin, xmax, zmin, zmax = -45.0, 45.0, -40.0, 40.0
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


def make_ground_textures() -> None:
    size=1024
    broad=resized_noise(size,72,SEED+11)
    medium=resized_noise(size,22,SEED+12)
    fine=resized_noise(size,5,SEED+13)
    grain=resized_noise(size,2,SEED+14)
    bp,mp,fp,gp=(im.load() for im in (broad,medium,fine,grain))
    albedo=Image.new("RGB",(size,size)); ap=albedo.load()
    heightmap=Image.new("L",(size,size)); hp=heightmap.load()
    for y in range(size):
        for x in range(size):
            b,m,f,g=bp[x,y],mp[x,y],fp[x,y],gp[x,y]
            patch=0.62*b+0.38*m
            grit=(f-128)*0.24+(g-128)*0.16
            # Broad ochre dunes fade into dark, fractured sandstone shelves.
            rock=max(0.0,min(1.0,(patch-147)/47.0))
            vein=max(0.0,1.0-abs((0.55*b+0.45*m)-148)/10.0)*rock
            sand=(197+grit,151+grit*0.78,91+grit*0.55)
            stone=(105+grit*0.72,86+grit*0.63,66+grit*0.52)
            col=[]
            for a,c in zip(sand,stone): col.append(int(max(0,min(255,a*(1-rock)+c*rock+vein*10))))
            ap[x,y]=tuple(col)
            hp[x,y]=int(max(0,min(255,128+(0.46*b+0.34*m+0.20*f-128)*0.92)))
    # Subtle warm mineral flecks and wind-ripple detail, kept low contrast for tiled distance.
    albedo=albedo.filter(ImageFilter.GaussianBlur(0.22))
    albedo.save(TEXTURE_DIR/"SaharaGround_Albedo.png",optimize=True)
    # Tangent-space normal map from the procedural height field.
    hpx=heightmap.load(); normal=Image.new("RGB",(size,size)); np=normal.load(); strength=2.2
    for y in range(size):
        ym=(y-1)%size; yp=(y+1)%size
        for x in range(size):
            xm=(x-1)%size; xp=(x+1)%size
            dx=(hpx[xp,y]-hpx[xm,y])/255.0*strength
            dy=(hpx[x,yp]-hpx[x,ym])/255.0*strength
            nx,ny,nz=-dx,-dy,1.0
            ln=math.sqrt(nx*nx+ny*ny+nz*nz)
            np[x,y]=(int((nx/ln*.5+.5)*255),int((ny/ln*.5+.5)*255),int((nz/ln*.5+.5)*255))
    normal.save(TEXTURE_DIR/"SaharaGround_Normal.png",optimize=True)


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
    make_ground_textures(); make_rock_texture()
    write_terrain_obj(MODEL_DIR/"SaharaDelta.obj")
    write_river_obj(MODEL_DIR/"BlueNileChannel.obj")
    write_boulder_obj(MODEL_DIR/"NileBoulderScatter.obj")
    write_mtl()
    for p in sorted(MODEL_DIR.glob("*")):
        print(p.relative_to(ROOT),p.stat().st_size)
    for p in sorted(TEXTURE_DIR.glob("*")):
        print(p.relative_to(ROOT),p.stat().st_size)

if __name__ == "__main__": main()
