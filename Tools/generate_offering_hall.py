#!/usr/bin/env python3
"""Build a modular, game-ready Egyptian Offering Hall OBJ from deterministic procedural geometry.
Requires Python 3, NumPy, and Pillow.
"""
from __future__ import annotations

import math
import os
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Resources/NileWorld/Buildings"
OUT.mkdir(parents=True, exist_ok=True)

MATERIALS = {
    "Sandstone": (0.68, 0.50, 0.30, 0.08),
    "SandstoneLight": (0.83, 0.68, 0.45, 0.12),
    "SandstoneShade": (0.40, 0.29, 0.18, 0.08),
    "Lapis": (0.035, 0.16, 0.32, 0.36),
    "LapisLight": (0.10, 0.35, 0.55, 0.32),
    "Gold": (0.88, 0.55, 0.11, 0.68),
    "GoldBright": (1.00, 0.77, 0.28, 0.82),
    "Bronze": (0.40, 0.21, 0.075, 0.48),
    "Basalt": (0.105, 0.105, 0.095, 0.18),
    "Obsidian": (0.035, 0.045, 0.055, 0.42),
    "Linen": (0.91, 0.82, 0.64, 0.12),
    "RedLinen": (0.56, 0.075, 0.055, 0.18),
    "Water": (0.02, 0.38, 0.52, 0.68),
    "Lotus": (0.14, 0.58, 0.60, 0.42),
}


def _tile_noise(size: int, cells: int, seed: int) -> np.ndarray:
    rng=np.random.default_rng(seed)
    grid=rng.random((cells,cells),dtype=np.float32)*2.0-1.0
    axis=np.arange(size,dtype=np.float32)*(cells/size)
    base=np.floor(axis).astype(np.int32); t=axis-base
    t=t*t*(3.0-2.0*t)
    a,b=base%cells,(base+1)%cells
    top=grid[a[:,None],a[None,:]]+(grid[a[:,None],b[None,:]]-grid[a[:,None],a[None,:]])*t[None,:]
    bottom=grid[b[:,None],a[None,:]]+(grid[b[:,None],b[None,:]]-grid[b[:,None],a[None,:]])*t[None,:]
    return top+(bottom-top)*t[:,None]


def _texture_for_material(name: str) -> str:
    if name.startswith("Lapis"): return "Lapis_Albedo.png"
    if name in ("Gold","GoldBright","Bronze"): return "Metal_Albedo.png"
    if name in ("Linen","RedLinen"): return "Linen_Albedo.png"
    if name in ("Water","Lotus"): return "Water_Albedo.png"
    return "Sandstone_Albedo.png"


def _normal_for_material(name: str) -> str:
    return _texture_for_material(name).replace("_Albedo.png", "_Normal.png")


def _save_normal(texture_dir: Path, name: str, height: np.ndarray, strength: float) -> None:
    dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*strength
    dy=(np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*strength
    nx,ny,nz=-dx,-dy,np.ones_like(dx)
    length=np.sqrt(nx*nx+ny*ny+nz*nz)
    normal=np.stack(((nx/length*.5+.5)*255,(ny/length*.5+.5)*255,(nz/length*.5+.5)*255),axis=-1).astype(np.uint8)
    Image.fromarray(normal,"RGB").save(texture_dir/name,optimize=True)


def make_surface_textures(size: int = 1024) -> None:
    texture_dir=OUT/"Textures"; texture_dir.mkdir(parents=True,exist_ok=True)
    broad=_tile_noise(size,6,9001); medium=_tile_noise(size,28,9002)
    fine=_tile_noise(size,190,9003); micro=_tile_noise(size,640,9004)
    u=(np.arange(size,dtype=np.float32)/size)[None,:]
    v=(np.arange(size,dtype=np.float32)/size)[:,None]
    base_layers={
        "Sandstone":226+broad*10+medium*6+fine*2.6+micro*0.9+np.sin(2*np.pi*(u*7+broad*.06))*1.4,
        "Metal":224+broad*8+medium*7+fine*4+micro*1.5+np.sin(2*np.pi*(u*96+medium*.1))*2.2,
        "Lapis":224+broad*7+medium*11+fine*4+micro*1.1+np.sin(2*np.pi*(v*9+broad*.12))*1.5,
        "Linen":236+broad*3+fine*5+micro*2+np.sin(2*np.pi*(u*180+v*2))*1.3,
        "Water":224+broad*5+medium*6+fine*4+micro+np.sin(2*np.pi*(v*84+u*5+broad*.04))*2.8,
    }
    # Fine, staggered mortar joints make the stone read as laid ashlar rather than a blank box.
    yy,xx=np.mgrid[0:size,0:size]
    cell=128; row=yy//cell; col=(xx+(row%2)*(cell//2))%cell
    edge=np.minimum(np.minimum(col,cell-1-col),np.minimum(yy%cell,cell-1-(yy%cell)))
    mortar=np.clip((edge-1.0)/4.0,0.0,1.0)
    base_layers["Sandstone"]-= (1.0-mortar)*34.0
    base_layers["Sandstone"] += ((row*17+col*7)%11-5)*0.35
    heights={
        "Sandstone":broad*.018+medium*.009+fine*.004+(1-mortar)*-.012,
        "Metal":broad*.004+medium*.003+fine*.006+micro*.002,
        "Lapis":broad*.004+medium*.006+fine*.003,
        "Linen":fine*.007+np.sin(2*np.pi*(u*180+v*2))*.002,
        "Water":medium*.004+fine*.004+np.sin(2*np.pi*(v*84+u*5))*.004,
    }
    for material,values in base_layers.items():
        channel=np.clip(values,0,255).astype(np.uint8)
        rgb=np.repeat(channel[:,:,None],3,axis=2)
        Image.fromarray(rgb,"RGB").save(texture_dir/f"{material}_Albedo.png",optimize=True)
        _save_normal(texture_dir,f"{material}_Normal.png",heights[material],2.5 if material=="Sandstone" else 1.4)


def _mesh_group(name: str) -> str:
    code=int(name.split("_",1)[0])
    if code < 10: return "Dais_and_Court"
    if code < 30: return "Processional_Stairs"
    if code < 50: return "Temple_Naos_and_Colonnade"
    if code < 72: return "Twin_Pylons_and_Gate"
    if code < 80: return "Winged_Solar_Emblem"
    if code < 100: return "Lapis_Roof_Pavilion"
    if code < 120: return "Obelisks_and_Guardians"
    if code < 130: return "Sacred_Water_Basins"
    if code < 140: return "Royal_Standards"
    return "Palms_and_Court_Lanterns"


class Mesh:
    def __init__(self) -> None:
        self.vertices: list[tuple[float, float, float]] = []
        self.faces: list[tuple[str, str, tuple[int, ...]]] = []

    def _face(self, obj: str, material: str, ids: tuple[int, ...]) -> None:
        self.faces.append((obj, material, ids))

    def surface(self, obj: str, material: str, points: list[tuple[float,float,float]]) -> None:
        # Roof panels are deliberately outward-facing so Unity's back-face culling keeps them visible.
        p0,p1,p2=points[0],points[1],points[2]
        e1=tuple(p1[i]-p0[i] for i in range(3)); e2=tuple(p2[i]-p0[i] for i in range(3))
        normal=(e1[1]*e2[2]-e1[2]*e2[1],e1[2]*e2[0]-e1[0]*e2[2],e1[0]*e2[1]-e1[1]*e2[0])
        if normal[1] < 0: points=list(reversed(points))
        start=len(self.vertices)+1
        self.vertices.extend(points)
        self._face(obj,material,tuple(start+i for i in range(len(points))))

    def box(self, obj: str, material: str, center: tuple[float, float, float],
            size: tuple[float, float, float]) -> None:
        x, y, z = center
        sx, sy, sz = (v * 0.5 for v in size)
        points = [(x-sx,y-sy,z-sz),(x+sx,y-sy,z-sz),(x+sx,y-sy,z+sz),(x-sx,y-sy,z+sz),
                  (x-sx,y+sy,z-sz),(x+sx,y+sy,z-sz),(x+sx,y+sy,z+sz),(x-sx,y+sy,z+sz)]
        start = len(self.vertices) + 1
        self.vertices.extend(points)
        for face in ((0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)):
            self._face(obj, material, tuple(start+i for i in face))

    def tapered_block(self, obj: str, material: str, center: tuple[float, float, float],
                      bottom: tuple[float, float, float], top: tuple[float, float, float]) -> None:
        x,y,z=center
        bx,by,bz=(v*0.5 for v in bottom); tx,ty,tz=(v*0.5 for v in top)
        points=[(x-bx,y-by,z-bz),(x+bx,y-by,z-bz),(x+bx,y-by,z+bz),(x-bx,y-by,z+bz),
                (x-tx,y+ty,z-tz),(x+tx,y+ty,z-tz),(x+tx,y+ty,z+tz),(x-tx,y+ty,z+tz)]
        start=len(self.vertices)+1; self.vertices.extend(points)
        for face in ((0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)):
            self._face(obj,material,tuple(start+i for i in face))

    def cylinder(self, obj: str, material: str, center: tuple[float,float,float],
                 radius: float, height: float, sides: int = 20, axis: str = "y",
                 top_radius: float | None = None) -> None:
        x,y,z=center; top_radius=radius if top_radius is None else top_radius
        start=len(self.vertices)+1
        for yy,rr in ((-height/2,radius),(height/2,top_radius)):
            for i in range(sides):
                a=2*math.pi*i/sides
                u,v=math.cos(a)*rr,math.sin(a)*rr
                if axis == "y": self.vertices.append((x+u,y+yy,z+v))
                elif axis == "z": self.vertices.append((x+u,y+v,z+yy))
                else: self.vertices.append((x+yy,y+u,z+v))
        for i in range(sides):
            j=(i+1)%sides
            if axis == "y":
                self._face(obj,material,(start+i,start+sides+i,start+sides+j,start+j))
            else:
                self._face(obj,material,(start+i,start+j,start+sides+j,start+sides+i))
        if axis == "y":
            self._face(obj,material,tuple(start+i for i in range(sides)))
            self._face(obj,material,tuple(start+sides+i for i in reversed(range(sides))))
        else:
            self._face(obj,material,tuple(start+i for i in reversed(range(sides))))
            self._face(obj,material,tuple(start+sides+i for i in range(sides)))

    def sphere(self, obj: str, material: str, center: tuple[float,float,float],
               scale: tuple[float,float,float], rings: int = 16, sides: int = 24) -> None:
        x,y,z=center; sx,sy,sz=(v*0.5 for v in scale); start=len(self.vertices)+1
        for r in range(rings+1):
            phi=math.pi*r/rings
            for i in range(sides):
                theta=2*math.pi*i/sides
                self.vertices.append((x+sx*math.sin(phi)*math.cos(theta),
                                      y+sy*math.cos(phi),
                                      z+sz*math.sin(phi)*math.sin(theta)))
        for r in range(rings):
            for i in range(sides):
                j=(i+1)%sides; a=start+r*sides+i; b=start+r*sides+j
                c=start+(r+1)*sides+j; d=start+(r+1)*sides+i
                self._face(obj,material,(a,b,c,d))

    def disc_front(self, obj: str, material: str, center: tuple[float,float,float],
                   radius: float, depth: float = 0.16, sides: int = 48) -> None:
        x,y,z=center; start=len(self.vertices)+1
        for zz in (z-depth/2,z+depth/2):
            self.vertices.extend((x+math.cos(2*math.pi*i/sides)*radius,
                                  y+math.sin(2*math.pi*i/sides)*radius,zz) for i in range(sides))
        for i in range(sides):
            j=(i+1)%sides
            self._face(obj,material,(start+i,start+j,start+sides+j,start+sides+i))
        self._face(obj,material,tuple(start+i for i in reversed(range(sides))))
        self._face(obj,material,tuple(start+sides+i for i in range(sides)))

    def polygon_front(self, obj: str, material: str, points: list[tuple[float,float]],
                      z: float, depth: float = 0.12) -> None:
        start=len(self.vertices)+1
        self.vertices.extend((x,y,zz) for zz in (z-depth/2,z+depth/2) for x,y in points)
        n=len(points)
        area=sum(points[i][0]*points[(i+1)%n][1]-points[(i+1)%n][0]*points[i][1] for i in range(n))
        if area >= 0:
            self._face(obj,material,tuple(start+i for i in reversed(range(n))))
            self._face(obj,material,tuple(start+n+i for i in range(n)))
            for i in range(n):
                j=(i+1)%n; self._face(obj,material,(start+i,start+j,start+n+j,start+n+i))
        else:
            self._face(obj,material,tuple(start+i for i in range(n)))
            self._face(obj,material,tuple(start+n+i for i in reversed(range(n))))
            for i in range(n):
                j=(i+1)%n; self._face(obj,material,(start+i,start+n+i,start+n+j,start+j))

    def ring(self, obj: str, material: str, center: tuple[float,float,float],
             outer: float, inner: float, height: float, sides: int = 64) -> None:
        x,y,z=center; start=len(self.vertices)+1
        for yy,rr in ((y-height/2,outer),(y+height/2,outer),(y-height/2,inner),(y+height/2,inner)):
            self.vertices.extend((x+math.cos(2*math.pi*i/sides)*rr,yy,z+math.sin(2*math.pi*i/sides)*rr) for i in range(sides))
        for i in range(sides):
            j=(i+1)%sides
            # Outer wall faces point away from the ring; inner wall faces point into the hole.
            self._face(obj,material,(start+i,start+sides+i,start+sides+j,start+j))
            self._face(obj,material,(start+2*sides+i,start+2*sides+j,start+3*sides+j,start+3*sides+i))
            # Top annulus points up; bottom annulus points down.
            self._face(obj,material,(start+sides+i,start+3*sides+i,start+3*sides+j,start+sides+j))
            self._face(obj,material,(start+i,start+j,start+2*sides+j,start+2*sides+i))

    def ring_front(self, obj: str, material: str, center: tuple[float,float,float],
                   outer: float, inner: float, depth: float, sides: int = 24) -> None:
        x,y,z=center; start=len(self.vertices)+1
        for zz,rr in ((z-depth/2,outer),(z+depth/2,outer),(z-depth/2,inner),(z+depth/2,inner)):
            self.vertices.extend((x+math.cos(2*math.pi*i/sides)*rr,
                                  y+math.sin(2*math.pi*i/sides)*rr,zz) for i in range(sides))
        for i in range(sides):
            j=(i+1)%sides
            # Front annulus faces the viewer (-Z), rear annulus faces +Z.
            self._face(obj,material,(start+i,start+2*sides+i,start+2*sides+j,start+j))
            self._face(obj,material,(start+sides+i,start+sides+j,start+3*sides+j,start+3*sides+i))
            # Outer rim points outward, the inner wall points toward the opening.
            self._face(obj,material,(start+i,start+j,start+sides+j,start+sides+i))
            self._face(obj,material,(start+2*sides+i,start+3*sides+i,start+3*sides+j,start+2*sides+j))

    def write(self, obj_path: Path) -> None:
        by_group: dict[tuple[str,str], list[tuple[int,...]]] = {}
        for obj, mat, face in self.faces:
            by_group.setdefault((_mesh_group(obj),mat), []).append(face)
        lines=[f"mtllib {obj_path.stem}.mtl", "o RoyalOfferingHall"]
        for x,y,z in self.vertices: lines.append(f"v {x:.5f} {y:.5f} {z:.5f}")
        uv_lines=[]; face_lines=[]; uv_cache={}; uv_index=1
        for (obj,mat),faces in by_group.items():
            face_lines.extend((f"g {obj}", f"usemtl {mat}"))
            for face in faces:
                # Triangulate explicitly and project each triangle along its dominant face axis.
                for i in range(1, len(face)-1):
                    tri=(face[0],face[i],face[i+1])
                    p0,p1,p2=(self.vertices[idx-1] for idx in tri)
                    e1=tuple(p1[k]-p0[k] for k in range(3)); e2=tuple(p2[k]-p0[k] for k in range(3))
                    normal=(e1[1]*e2[2]-e1[2]*e2[1],e1[2]*e2[0]-e1[0]*e2[2],e1[0]*e2[1]-e1[1]*e2[0])
                    axis=max(range(3),key=lambda k:abs(normal[k]))
                    dims=((0,2),(2,1),(0,1))[axis]
                    refs=[]
                    for idx in tri:
                        point=self.vertices[idx-1]
                        u,v=point[dims[0]]*0.48,point[dims[1]]*0.48
                        key=(idx,round(u,6),round(v,6))
                        if key not in uv_cache:
                            uv_cache[key]=uv_index
                            uv_lines.append(f"vt {u:.6f} {v:.6f}")
                            uv_index+=1
                        refs.append(f"{idx}/{uv_cache[key]}")
                    face_lines.append("f "+" ".join(refs))
        lines.extend(uv_lines); lines.extend(face_lines)
        obj_path.write_text("\n".join(lines)+"\n",encoding="ascii")
        mtl=[]
        for name,(r,g,b,shine) in MATERIALS.items():
            texture=_texture_for_material(name)
            texture_path=Path(os.path.relpath(OUT/"Textures"/texture,obj_path.parent)).as_posix()
            normal_path=Path(os.path.relpath(OUT/"Textures"/_normal_for_material(name),obj_path.parent)).as_posix()
            mtl += [f"newmtl {name}",f"Kd {r:.4f} {g:.4f} {b:.4f}",
                    f"Ka {r*.28:.4f} {g*.28:.4f} {b*.28:.4f}",
                    f"Ks {shine:.3f} {shine:.3f} {shine:.3f}",f"Ns {max(8,int(shine*128))}",
                    f"map_Kd {texture_path}",
                    f"map_Bump -bm 0.22 {normal_path}",""]
        obj_path.with_suffix(".mtl").write_text("\n".join(mtl),encoding="ascii")


def build() -> Mesh:
    m=Mesh()
    # Round stepped display court: basalt courses, warm cut-stone lip and radial paving.
    m.cylinder("01_Circular_Diorama_Base","Basalt",(0,0,0),13.1,0.62,96)
    m.ring("02_Gold_Base_Inlay","Gold",(0,0.34,0),13.08,12.93,0.08,96)
    m.cylinder("03_Sandstone_Dais","Sandstone",(0,0.50,0),12.85,0.34,96)
    m.ring("04_Dais_Coping","SandstoneLight",(0,0.69,0),12.82,12.42,0.12,96)
    m.cylinder("05_Inner_Paved_Court","SandstoneLight",(0,0.76,0),12.4,0.10,96)
    m.ring("06_Inner_Court_Lapis_Band","Lapis",(0,0.83,0),11.9,11.78,0.08,96)
    # Radial paving joints add scale and control visual rhythm around the monument.
    for i in range(48):
        a=2*math.pi*i/48
        r=10.8
        m.box("07_Radial_Paving_Joints","SandstoneShade",(math.cos(a)*r,0.825,math.sin(a)*r),(0.055,0.018,2.65))

    # Raised square sanctuary terrace with four courses and a broad gold-edged stair.
    m.box("10_Temple_Foundation","SandstoneShade",(0,1.02,1.1),(17.5,0.44,16.8))
    m.box("11_Temple_Foundation_Course","SandstoneLight",(0,1.30,1.1),(17.1,0.20,16.4))
    m.box("12_Temple_Terrace","Sandstone",(0,1.43,1.1),(16.5,0.12,15.8))
    m.box("13_Terrace_Lapis_Inlay","Lapis",(0,1.505,1.1),(15.7,0.025,0.18))
    # Long processional stair facing the camera/front (-Z).
    steps=8
    rise=0.105
    for i in range(steps):
        z=-11.12+i*0.67
        height=(i+1)*rise
        y=0.83+height/2
        width=7.2-i*0.20
        m.box("20_Processional_Stair", "SandstoneLight",(0,y,z),(width,height,0.82))
        tread_y=0.83+height+0.018
        m.box("21_Stair_Lapis_Tread", "Lapis",(0,tread_y,z),(width*0.77,0.035,0.045))
        m.box("22_Stair_Gold_Edge", "GoldBright",(-width/2+0.10,tread_y+0.01,z),(0.055,0.028,0.82))
        m.box("22_Stair_Gold_Edge", "GoldBright",(width/2-0.10,tread_y+0.01,z),(0.055,0.028,0.82))
    # Lapis carpet inset across the flight and landing.
    m.box("23_Royal_Lapis_Carpet","Lapis",(0,1.72,-8.75),(2.75,0.035,5.6))
    m.box("24_Carpet_Gold_Border","GoldBright",(-1.40,1.745,-8.75),(0.075,0.025,5.6))
    m.box("24_Carpet_Gold_Border","GoldBright",(1.40,1.745,-8.75),(0.075,0.025,5.6))
    for j in range(9):
        z=-10.9+j*0.62
        m.box("25_Carpet_Rung","Gold",(0,1.76,z),(2.72,0.025,0.045))

    # Main naos and its richly layered blue-and-gold roof.
    m.box("30_Main_Naos_Stone","Sandstone",(0,4.35,2.35),(12.4,5.75,9.2))
    m.box("31_Naos_Lower_Course","SandstoneShade",(0,1.70,2.35),(13.2,0.48,10.0))
    m.box("32_Naos_Gold_Cornice","Gold",(0,7.35,2.35),(13.0,0.22,9.8))
    m.box("33_Naos_Upper_Course","SandstoneLight",(0,7.53,2.35),(12.8,0.16,9.6))
    # Engaged side columns, flutes and lotus-bell capitals.
    for side in (-1,1):
        for j in range(5):
            z=-1.0+j*1.68
            x=side*6.22
            m.cylinder("34_Side_Papyrus_Column","SandstoneLight",(x,4.25,z),0.39,4.72,20)
            for k in range(8):
                a=2*math.pi*k/8
                m.cylinder("35_Column_Gold_Flute","Gold",(x+math.cos(a)*0.386,4.30,z+math.sin(a)*0.386),0.028,3.95,6)
            m.cylinder("36_Lotus_Capital_Band","Gold",(x,6.72,z),0.54,0.22,20)
            m.cylinder("36_Lotus_Capital_Band","SandstoneLight",(x,6.91,z),0.62,0.20,20,top_radius=0.43)
            m.cylinder("37_Column_Base","Gold",(x,1.92,z),0.52,0.20,20)
    # Front portico: papyrus columns frame a dark, readable central entrance.
    for x in (-2.72,2.72):
        m.cylinder("40_Front_Papyrus_Column","SandstoneLight",(x,4.40,-5.85),0.47,4.90,24)
        for k in range(10):
            a=2*math.pi*k/10
            m.cylinder("41_Front_Column_Flute","Gold",(x+math.cos(a)*0.464,4.43,-5.85+math.sin(a)*0.464),0.027,4.12,6)
        m.cylinder("42_Front_Lotus_Capital","Gold",(x,6.94,-5.85),0.64,0.22,24)
        m.cylinder("42_Front_Lotus_Capital","SandstoneLight",(x,7.15,-5.85),0.70,0.22,24,top_radius=0.46)
        m.cylinder("43_Front_Column_Foot","Gold",(x,1.93,-5.85),0.60,0.24,24)
    m.box("44_Portico_Architrave","SandstoneLight",(0,7.32,-5.85),(13.2,0.56,0.72))
    m.box("45_Architrave_Lapis_Inlay","Lapis",(0,7.36,-6.23),(12.1,0.12,0.05))
    for i in range(23):
        x=-5.6+i*0.51
        m.box("46_Architrave_Gold_Ticks","GoldBright",(x,7.48,-6.26),(0.035,0.15,0.035))

    # Monumental twin pylon towers, lightly battered inward and banded in lapis and gold.
    for side in (-1,1):
        x=side*5.80
        m.tapered_block("50_Pylon_Tower","Sandstone",(x,5.08,-4.80),(5.0,7.0,3.1),(4.25,7.0,2.55))
        m.box("51_Pylon_Foot_Course","SandstoneShade",(x,1.86,-4.80),(5.18,0.36,3.3))
        m.box("52_Pylon_Gold_Band","Gold",(x,2.22,-4.80),(5.10,0.11,3.22))
        m.box("53_Pylon_Lapis_Band","Lapis",(x,7.92,-4.80),(4.48,0.25,2.77))
        m.box("54_Pylon_Gold_Cornice","GoldBright",(x,8.10,-4.80),(4.68,0.14,2.9))
        m.box("55_Pylon_Roof_Cap","SandstoneLight",(x,8.32,-4.80),(4.42,0.32,2.72))
        # Pylon facade inset panel and fine golden border.
        m.box("56_Pylon_Lapis_Panel","Lapis",(x,5.18,-6.40),(2.15,3.6,0.06))
        for dx in (-1.14,1.14): m.box("57_Pylon_Panel_Frame","GoldBright",(x+dx,5.18,-6.45),(0.075,3.8,0.06))
        for yy in (3.28,7.08): m.box("57_Pylon_Panel_Frame","GoldBright",(x,yy,-6.45),(2.35,0.075,0.06))
        # Repeating abstract hieroglyph relief, sculpted as individual raised glyph strokes.
        for row in range(5):
            cy=3.85+row*0.57
            gx=x+(-0.66 if row%2 else -0.12)
            glyph="ankh" if row%2==0 else "sun"
            _front_glyph(m,"58_Pylon_Hieroglyph_Relief",gx,cy,-6.55,glyph,0.62,"GoldBright")
        # Crowned pylons carry miniature lotus torches.
        m.box("59_Pylon_Top_Altar","SandstoneShade",(x,8.72,-4.15),(1.55,0.48,1.35))
        m.cylinder("60_Pylon_Brazier","Gold",(x,9.10,-4.15),0.56,0.20,20)
        m.sphere("61_Pylon_Flame","GoldBright",(x,9.55,-4.15),(0.44,0.95,0.44),12,16)

    # Central lintel, doorway, and a layered gold frame.
    m.box("62_Gate_Lintel","SandstoneLight",(0,8.25,-4.12),(4.65,0.74,2.9))
    m.box("63_Gate_Lapis_Fascia","Lapis",(0,8.29,-5.60),(4.34,0.28,0.08))
    m.box("64_Gate_Gold_Cornice","GoldBright",(0,8.66,-4.12),(4.9,0.16,3.05))
    m.box("65_Door_Shadow","Obsidian",(0,4.30,-5.10),(2.75,4.65,0.18))
    m.box("66_Door_Gold_Reveal","Gold",(0,4.30,-5.25),(3.12,4.95,0.11))
    m.box("67_Door_Inner_Shadow","Obsidian",(0,4.18,-5.33),(2.56,4.50,0.10))
    m.box("68_Door_Lapis_Panels","LapisLight",(0,4.2,-5.40),(1.65,3.95,0.035))
    for x in (-1.28,1.28):
        m.box("69_Door_Gold_Pilaster","GoldBright",(x,4.28,-5.46),(0.11,4.88,0.12))
    m.box("70_Door_Threshold","GoldBright",(0,1.86,-5.48),(3.2,0.18,0.36))
    _front_glyph(m,"71_Door_Seal",0,4.18,-5.50,"sun",1.0,"GoldBright")

    # Winged sun disk: low-relief, individually shaped feathers plus uraeus.
    disk=(0,10.05,-5.92)
    m.polygon_front("72_Solar_Wings","Gold",_wing_points(-1),-5.72,0.18)
    m.polygon_front("72_Solar_Wings","Gold",_wing_points(1),-5.72,0.18)
    m.disc_front("73_Solar_Disk_Rim","GoldBright",disk,1.38,0.22,64)
    m.disc_front("74_Solar_Disk_Core","Gold",(0,10.05,-6.07),1.15,0.20,64)
    m.ring("75_Solar_Disk_Bezel","GoldBright",(0,10.05,-5.83),1.42,1.28,0.10,64)
    # Each side's feathers point toward the wing tips; nested sizes provide carved relief.
    for side in (-1,1):
        for i in range(8):
            x=side*(1.70+i*0.48)
            y=10.06+0.42*math.sin(i/7*math.pi)
            length=2.25-i*0.12
            m.polygon_front("76_Wing_Feather_Inlays","GoldBright",[
                (x-0.19,y),(x+0.19,y),(x+side*0.12,y+length),(x+side*0.42,y+length*0.78)],-5.88,0.07)
        m.polygon_front("77_Wing_Tip","GoldBright",[(side*5.2,10.3),(side*6.4,10.8),(side*6.0,9.7)],-5.84,0.11)
    # Uraeus cobra rising from the disk center.
    m.cylinder("78_Uraeus_Cobra_Hood","GoldBright",(0,11.58,-6.02),0.22,0.56,16)
    m.sphere("78_Uraeus_Cobra_Hood","GoldBright",(0,11.91,-6.02),(0.64,0.45,0.14),12,20)
    m.sphere("79_Uraeus_Cobra_Head","Lapis",(0,12.12,-6.04),(0.30,0.32,0.24),10,16)

    # Roof pavilion: four clearly sloped lapis panels wrap an open central clerestory.
    z_front=-1.75; z_back=6.45; outer_x=5.50; inner_x=1.83
    outer_y=8.48; inner_y=9.55; z_inner_front=0.05; z_inner_back=4.65
    m.box("80_Roof_Pavilion_Base","SandstoneShade",(0,8.00,2.35),(11.45,0.22,8.65))
    m.surface("81_Roof_Front_Lapis","Lapis",[(-outer_x,outer_y,z_front),(outer_x,outer_y,z_front),(inner_x,inner_y,z_inner_front),(-inner_x,inner_y,z_inner_front)])
    m.surface("81_Roof_Back_Lapis","Lapis",[(-outer_x,outer_y,z_back),(-inner_x,inner_y,z_inner_back),(inner_x,inner_y,z_inner_back),(outer_x,outer_y,z_back)])
    m.surface("81_Roof_Left_Lapis","Lapis",[(-outer_x,outer_y,z_front),(-inner_x,inner_y,z_inner_front),(-inner_x,inner_y,z_inner_back),(-outer_x,outer_y,z_back)])
    m.surface("81_Roof_Right_Lapis","Lapis",[(outer_x,outer_y,z_front),(outer_x,outer_y,z_back),(inner_x,inner_y,z_inner_back),(inner_x,inner_y,z_inner_front)])
    # Raised gold coping follows all four edges and leaves the roof court open to the sky.
    m.box("82_Roof_Front_Gold_Coping","GoldBright",(0,8.53,z_front),(11.15,0.14,0.18))
    m.box("82_Roof_Back_Gold_Coping","GoldBright",(0,8.53,z_back),(11.15,0.14,0.18))
    for side in (-1,1):
        m.box("84_Roof_Eave_Gold","GoldBright",(side*outer_x,8.53,(z_front+z_back)/2),(0.18,0.14,8.35))
        m.box("87_Roof_Inner_Court_Rim","GoldBright",(0,9.62,z_inner_front),(3.86,0.14,0.16))
        m.box("87_Roof_Inner_Court_Rim","GoldBright",(0,9.62,z_inner_back),(3.86,0.14,0.16))
    m.box("87_Roof_Inner_Court_Rim","GoldBright",(-inner_x,9.62,(z_inner_front+z_inner_back)/2),(0.16,0.14,4.72))
    m.box("87_Roof_Inner_Court_Rim","GoldBright",(inner_x,9.62,(z_inner_front+z_inner_back)/2),(0.16,0.14,4.72))
    m.box("88_Roof_Inner_Court_Shadow","Obsidian",(0,8.15,2.35),(3.48,0.08,4.4))
    # Solid stone court bridges the clerestory opening and supports the raised sanctuary.
    m.box("88_Roof_Court_Floor","SandstoneLight",(0,9.46,2.35),(3.55,0.22,4.45))
    # Gold ribs and small lapis/gold roof plaques articulate each sloped plane.
    for side in (-1,1):
        for z in (0.4,1.8,3.2,4.6):
            m.box("85_Roof_Gold_Rib","Gold",(side*3.7,8.67,z),(0.07,0.10,0.07))
    for x in (-4.0,-2.0,2.0,4.0):
        m.box("86_Roof_Lapis_Gold_Plaque","Gold",(x,8.56,2.35),(0.26,0.10,0.40))
    # Four little roof corner pylons and finials.
    for x in (-5.3,5.3):
        for z in (-1.5,6.0):
            m.box("89_Roof_Corner_Plinth","Gold",(x,8.58,z),(0.66,0.28,0.66))
            m.tapered_block("90_Roof_Corner_Finial","GoldBright",(x,8.98,z),(0.46,0.52,0.46),(0.02,0.24,0.02))

    # Raised rear sanctuary, matching the tall blue-and-gold crown in the art direction.
    # It sits behind the winged gate emblem, so the entry silhouette stays unobstructed.
    m.box("91_Raised_Sanctuary_Platform","SandstoneShade",(0,9.77,4.72),(7.9,0.34,4.90))
    m.box("92_Sanctuary_Platform_Coping","GoldBright",(0,9.98,4.72),(7.72,0.10,4.72))
    m.tapered_block("93_Upper_Sanctuary_Core","Sandstone",(0,11.55,4.72),
                    (7.35,3.10,4.58),(5.35,3.10,4.58))
    # Blue-and-gold facade bands and a framed central sacred panel.
    m.box("94_Sanctuary_Lapis_Fascia","Lapis",(0,10.36,2.47),(7.12,0.22,0.08))
    m.box("94_Sanctuary_Gold_Fascia","GoldBright",(0,10.52,2.42),(7.32,0.09,0.10))
    m.box("95_Sanctuary_Front_Panel","Lapis",(0,11.72,2.40),(2.72,1.88,0.09))
    for x in (-1.47,1.47):
        m.box("96_Sanctuary_Panel_Frame","GoldBright",(x,11.72,2.43),(0.09,2.05,0.10))
    for y in (10.69,12.75):
        m.box("96_Sanctuary_Panel_Frame","GoldBright",(0,y,2.43),(3.02,0.09,0.10))
    _front_glyph(m,"97_Sanctuary_Solar_Sigil",0,11.72,2.34,"sun",1.30,"GoldBright")
    for side in (-1,1):
        m.box("98_Sanctuary_Side_Lapis_Band", "Lapis",
              (side*3.12,11.60,4.72),(0.10,0.36,3.48))
        m.box("98_Sanctuary_Side_Gold_Band", "GoldBright",
              (side*3.18,11.82,4.72),(0.10,0.08,3.62))
    m.box("99_Sanctuary_Roof_Cornice","GoldBright",(0,13.20,4.72),(5.72,0.18,3.62))
    m.box("99_Sanctuary_Roof_Cap","SandstoneLight",(0,13.40,4.72),(5.42,0.24,3.34))
    m.box("99_Sanctuary_Roof_Lapis_Inlay","Lapis",(0,13.54,4.72),(4.94,0.07,2.86))

    # Two inscribed obelisks and dark seated guardian figures flank the processional stair.
    for side in (-1,1):
        x=side*9.25
        m.box("100_Obelisk_Square_Base","SandstoneShade",(x,1.02,-4.65),(2.0,0.42,2.0))
        m.box("101_Obelisk_Gold_Base","Gold",(x,1.28,-4.65),(1.70,0.12,1.70))
        m.tapered_block("102_Lapis_Obelisk","SandstoneLight",(x,4.95,-4.65),(1.14,7.2,1.14),(0.75,7.2,0.75))
        m.tapered_block("103_Obelisk_Pyramidion","GoldBright",(x,8.85,-4.65),(0.78,0.62,0.78),(0.02,0.22,0.02))
        m.box("104_Obelisk_Lapis_Inlay","Lapis",(x,4.8,-5.24),(0.18,4.3,0.05))
        for j in range(4):
            _front_glyph(m,"105_Obelisk_Engraving",x,3.45+j*0.82,-5.30,"ankh" if j%2==0 else "sun",0.40,"Gold")
        # Seated guardian on a stepped block throne.
        sx=side*6.3; sz=-7.15
        m.box("110_Guardian_Throne","Basalt",(sx,1.45,sz),(1.7,1.10,1.55))
        m.box("111_Guardian_Gold_Seat","Gold",(sx,2.05,sz),(1.86,0.16,1.65))
        m.box("112_Guardian_Torso","Obsidian",(sx,2.85,sz+0.18),(0.90,1.55,0.72))
        m.sphere("113_Guardian_Head","Obsidian",(sx,3.80,sz-0.04),(0.92,0.98,0.82),12,20)
        m.box("114_Guardian_Nemes","Lapis",(sx,3.74,sz+0.28),(1.18,1.02,0.16))
        m.box("115_Guardian_Nemes_Gold_Band","GoldBright",(sx,4.17,sz+0.20),(1.08,0.12,0.08))
        m.box("116_Guardian_Kilt","Gold",(sx,2.20,sz-0.05),(0.94,0.42,0.82))
        for arm in (-1,1):
            m.box("117_Guardian_Arm","Obsidian",(sx+arm*0.58,2.72,sz-0.07),(0.31,1.00,0.42))
            m.sphere("118_Guardian_Hand","Gold",(sx+arm*0.60,2.20,sz-0.30),(0.32,0.24,0.28),8,12)

    # Paired ceremonial water basins with lapis water and little gold lotus flowers.
    for side in (-1,1):
        x=side*7.7; z=-7.4
        m.box("120_Basin_Basalt_Foundation","Basalt",(x,0.98,z),(3.25,0.34,2.35))
        m.box("121_Basin_Sandstone_Rim","SandstoneLight",(x,1.20,z),(3.08,0.20,2.18))
        m.box("122_Basin_Water","Water",(x,1.31,z),(2.52,0.035,1.60))
        for dx in (-1,1): m.box("123_Basin_Side_Lapis","Lapis",(x+dx*1.49,1.32,z),(0.10,0.07,1.84))
        for dz in (-1,1): m.box("124_Basin_End_Gold","Gold",(x,1.32,z+dz*1.02),(2.92,0.07,0.10))
        for j in range(3):
            px=x+(j-1)*0.62; pz=z+(0.21 if j%2 else -0.18)
            m.cylinder("125_Lotus_Stem","Gold",(px,1.50,pz),0.035,0.36,8)
            m.sphere("126_Lotus_Bloom","Lotus",(px,1.70,pz),(0.36,0.12,0.30),6,12)

    # Four royal standards with blue linen banners and gold emblems.
    for side in (-1,1):
        for z in (-1.2,5.2):
            x=side*10.4
            m.box("130_Flagstone_Plinth","SandstoneShade",(x,1.02,z),(1.05,0.40,1.05))
            m.cylinder("131_Flagpole","GoldBright",(x,5.65,z),0.105,8.8,16)
            m.sphere("132_Flagpole_Finial","GoldBright",(x,10.15,z),(0.27,0.42,0.27),10,14)
            banner=[(x,9.60),(x+side*1.66,9.42),(x+side*1.55,6.46),(x+side*0.72,6.74)]
            m.polygon_front("133_Royal_Lapis_Banner","Lapis",banner,z-0.10,0.16)
            m.cylinder("134_Banner_Gold_Emblem","GoldBright",(x+side*0.78,8.15,z-0.22),0.31,0.07,20,axis="z")
            _front_glyph(m,"135_Banner_Ankh",x+side*0.78,7.48,z-0.26,"ankh",0.48,"GoldBright")

    # Small clipped garden beds, palms and scarab-topped lamps around the outer court.
    for side in (-1,1):
        for z in (-7.5,7.0):
            x=side*8.65
            m.box("140_Garden_Stone_Edge","SandstoneShade",(x,0.95,z),(1.75,0.24,1.65))
            m.box("141_Garden_Sand","Sandstone",(x,1.08,z),(1.58,0.06,1.48))
            m.cylinder("142_Palm_Trunk","SandstoneShade",(x,2.00,z),0.18,1.85,10,top_radius=0.11)
            for k in range(7):
                a=2*math.pi*k/7
                ex=x+math.cos(a)*1.25; ez=z+math.sin(a)*0.80
                m.polygon_front("143_Palm_Front_Frons","Linen",[(x,2.72),(ex-0.18,3.58),(ex+0.18,3.58)],ez,0.10)
        for z in (-9.8,8.8):
            x=side*7.8
            m.box("144_Lantern_Base","Basalt",(x,1.02,z),(0.90,0.42,0.90))
            m.cylinder("145_Lantern_Column","Gold",(x,1.88,z),0.18,1.30,12)
            m.box("146_Lantern_Cap","GoldBright",(x,2.62,z),(0.82,0.16,0.82))
            m.sphere("147_Lantern_Flame","GoldBright",(x,2.92,z),(0.30,0.56,0.30),10,14)

    return m


def _wing_points(side: int) -> list[tuple[float,float]]:
    if side < 0:
        return [(-1.18,10.15),(-2.2,11.15),(-4.5,12.05),(-6.7,11.82),(-6.28,10.48),(-4.4,9.83),(-2.2,9.55)]
    return [(1.18,10.15),(2.2,11.15),(4.5,12.05),(6.7,11.82),(6.28,10.48),(4.4,9.83),(2.2,9.55)]


def _front_glyph(mesh: Mesh, obj: str, x: float, y: float, z: float,
                 kind: str, scale: float, material: str) -> None:
    if kind == "sun":
        mesh.disc_front(obj,material,(x,y,z),0.20*scale,0.045,20)
        for i in range(8):
            a=2*math.pi*i/8
            mesh.box(obj,material,(x+math.cos(a)*0.29*scale,y+math.sin(a)*0.29*scale,z),
                     (0.055*scale,0.16*scale,0.05))
        return
    # Egyptian ankh silhouette: loop, stem and two arms, all raised from the stone.
    mesh.ring_front(obj,material,(x,y+0.15*scale,z),0.22*scale,0.14*scale,0.055,20)
    mesh.box(obj,material,(x,y-0.12*scale,z),(0.10*scale,0.40*scale,0.055))
    mesh.box(obj,material,(x,y+0.01*scale,z),(0.40*scale,0.085*scale,0.055))
    mesh.box(obj,material,(x,y-0.37*scale,z),(0.40*scale,0.09*scale,0.055))


def main() -> None:
    make_surface_textures()
    mesh=build()
    obj_path=OUT/"RoyalOfferingHall.obj"
    mesh.write(obj_path)
    print(f"Wrote {obj_path.relative_to(ROOT)}: {len(mesh.vertices):,} vertices, {len(mesh.faces):,} faces, {obj_path.stat().st_size:,} bytes")
    print(f"Wrote {OUT/'RoyalOfferingHall.mtl'}")

if __name__ == "__main__": main()
