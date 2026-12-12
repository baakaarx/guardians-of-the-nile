#!/usr/bin/env python3
"""Quick flat-shaded, textured OBJ sanity render. Unity remains the final visual check."""
from __future__ import annotations
import math
from pathlib import Path
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
MODEL=ROOT/"Assets/Resources/NileWorld/Buildings/RoyalOfferingHall.obj"
TEXTURES=MODEL.parent/"Textures"
OUTPUT=ROOT/"ConceptRenders/RoyalOfferingHallPreview.png"
TRANSPARENT_BACKGROUND=False


def main() -> None:
    vertices=[]; uvs=[]; triangles=[]; current="Sandstone"
    for line in MODEL.open(encoding="ascii"):
        if line.startswith("v "): vertices.append(tuple(map(float,line.split()[1:4])))
        elif line.startswith("vt "): uvs.append(tuple(map(float,line.split()[1:3])))
        elif line.startswith("usemtl "): current=line.split()[1]
        elif line.startswith("f "):
            refs=[tuple(map(int,part.split("/")[:2])) for part in line.split()[1:]]
            for i in range(1,len(refs)-1): triangles.append((refs[0],refs[i],refs[i+1],current))

    kd={}; maps={}; active=None
    for line in MODEL.with_suffix(".mtl").read_text(encoding="ascii").splitlines():
        if line.startswith("newmtl "): active=line.split()[1]
        elif line.startswith("Kd ") and active: kd[active]=np.asarray(list(map(float,line.split()[1:4])),dtype=np.float32)
        elif line.startswith("map_Kd ") and active: maps[active]=line.split()[-1]
    texture_cache={name:np.asarray(Image.open(MODEL.parent/path).convert("RGB"),dtype=np.float32)/255.0
                   for name,path in maps.items()}

    width,height=1440,1080
    verts=np.asarray(vertices,dtype=np.float32); texcoords=np.asarray(uvs,dtype=np.float32)
    minimum=verts.min(axis=0); maximum=verts.max(axis=0)
    target=(minimum+maximum)*0.5
    view_height=max(float(np.max(maximum-minimum))*1.14,3.5)
    direction=np.asarray((27.,29.,-47.),dtype=np.float32); direction/=np.linalg.norm(direction)
    camera=target+direction*(view_height*2.0)
    forward=target-camera; forward/=np.linalg.norm(forward)
    right=np.cross(forward,np.asarray((0.,1.,0.),dtype=np.float32)); right/=np.linalg.norm(right)
    up=np.cross(right,forward); up/=np.linalg.norm(up)
    scale=height/view_height; origin=np.asarray((width*.5,height*.52),dtype=np.float32)
    relative=verts-target
    screen=np.column_stack((relative@right,-(relative@up)))*scale+origin
    depth=(verts-camera)@forward
    zbuffer=np.full((height,width),np.inf,dtype=np.float32)
    colorbuffer=np.zeros((height,width,3),dtype=np.float32)
    light=np.asarray((-.48,.82,-.31),dtype=np.float32); light/=np.linalg.norm(light)
    triangles.sort(key=lambda tri:float(np.mean(depth[[tri[0][0]-1,tri[1][0]-1,tri[2][0]-1]])),reverse=True)

    for a,b,c,material in triangles:
        ids=np.asarray((a[0]-1,b[0]-1,c[0]-1))
        uv_ids=np.asarray((a[1]-1,b[1]-1,c[1]-1))
        p3=verts[ids]; p2=screen[ids]; d=depth[ids]; tc=texcoords[uv_ids]
        area=(p2[1,0]-p2[0,0])*(p2[2,1]-p2[0,1])-(p2[1,1]-p2[0,1])*(p2[2,0]-p2[0,0])
        if abs(area)<1e-4: continue
        x0=max(0,int(np.floor(p2[:,0].min()))); x1=min(width-1,int(np.ceil(p2[:,0].max())))
        y0=max(0,int(np.floor(p2[:,1].min()))); y1=min(height-1,int(np.ceil(p2[:,1].max())))
        if x1<x0 or y1<y0: continue
        X,Y=np.meshgrid(np.arange(x0,x1+1,dtype=np.float32)+.5,
                        np.arange(y0,y1+1,dtype=np.float32)+.5)
        w0=((p2[1,0]-X)*(p2[2,1]-Y)-(p2[1,1]-Y)*(p2[2,0]-X))/area
        w1=((p2[2,0]-X)*(p2[0,1]-Y)-(p2[2,1]-Y)*(p2[0,0]-X))/area
        w2=1.0-w0-w1
        inside=(w0>=-1e-5)&(w1>=-1e-5)&(w2>=-1e-5)
        z=w0*d[0]+w1*d[1]+w2*d[2]
        zview=zbuffer[y0:y1+1,x0:x1+1]
        visible=inside&(z<zview)
        if not visible.any(): continue
        normal=np.cross(p3[1]-p3[0],p3[2]-p3[0]); length=np.linalg.norm(normal)
        if length<1e-8: continue
        normal/=length
        # Match Unity's one-sided material convention when checking face winding.
        if float(normal@(camera-p3.mean(axis=0))) <= 0.0: continue
        diffuse=.48+.62*max(0.,float(normal@light))
        uv=w0[:,:,None]*tc[0]+w1[:,:,None]*tc[1]+w2[:,:,None]*tc[2]
        sampled=np.ones((*visible.shape,3),dtype=np.float32)
        image=texture_cache.get(material)
        if image is not None:
            tx=np.floor(np.mod(uv[:,:,0],1.0)*image.shape[1]).astype(np.int32)%image.shape[1]
            ty=np.floor((1.0-np.mod(uv[:,:,1],1.0))*image.shape[0]).astype(np.int32)%image.shape[0]
            sampled=image[ty,tx]
        base=kd.get(material,np.asarray((.68,.5,.3),dtype=np.float32))
        shaded=np.clip(sampled*base[None,None,:]*diffuse,0,1)**(1/2.2)
        zview[visible]=z[visible]
        colorbuffer[y0:y1+1,x0:x1+1][visible]=shaded[visible]

    ygradient=np.linspace(0,1,height,dtype=np.float32)[:,None,None]
    image=np.empty((height,width,3),dtype=np.float32)
    image[:]=np.asarray((.72,.75,.77),dtype=np.float32)*(1-ygradient*.14)+np.asarray((.60,.63,.65),dtype=np.float32)*ygradient*.14
    visible=np.isfinite(zbuffer); image[visible]=colorbuffer[visible]
    OUTPUT.parent.mkdir(parents=True,exist_ok=True)
    rgb=np.uint8(np.clip(image*255,0,255))
    if TRANSPARENT_BACKGROUND:
        rgba=np.dstack((rgb,np.where(visible,255,0).astype(np.uint8)))
        Image.fromarray(rgba,"RGBA").save(OUTPUT,optimize=True)
    else:
        Image.fromarray(rgb,"RGB").save(OUTPUT)
    print(f"Wrote {OUTPUT.relative_to(ROOT)}: {len(vertices):,} vertices, {len(triangles):,} triangles")
    print("This is a geometry/material sanity preview, not a Unity/PBR render.")

if __name__=="__main__": main()
