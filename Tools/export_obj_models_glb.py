#!/usr/bin/env python3
"""Pack generated OBJ/MTL models into portable GLB files with PBR textures."""
from __future__ import annotations
import json
import math
import struct
from pathlib import Path
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
MODEL_ROOT=ROOT/"Assets/Resources/NileWorld/Buildings"
EXPORT_ROOT=ROOT/"ArtExports/GLB"
OMITTED_DEGENERATE_TRIANGLES=0


def read_obj(obj_path:Path):
    positions=[]; uvs=[]; faces={}; materials=[]; current="Sandstone"
    for line in obj_path.open(encoding="ascii"):
        if line.startswith("v "):positions.append(tuple(map(float,line.split()[1:4])))
        elif line.startswith("vt "):uvs.append(tuple(map(float,line.split()[1:3])))
        elif line.startswith("usemtl "):
            current=line.split()[1]
            if current not in faces:faces[current]=[];materials.append(current)
        elif line.startswith("f "):
            refs=[tuple(map(int,part.split("/")[:2])) for part in line.split()[1:]]
            for i in range(1,len(refs)-1):faces[current].append((refs[0],refs[i],refs[i+1]))
    mtl={};active=None
    for line in obj_path.with_suffix(".mtl").read_text(encoding="ascii").splitlines():
        parts=line.split()
        if not parts:continue
        if parts[0]=="newmtl":active=parts[1];mtl[active]={"Kd":[0.7,0.5,0.3],"Ks":[0.1,0.1,0.1],"Ns":24}
        elif active and parts[0] in ("Kd","Ks"):mtl[active][parts[0]]=[float(x) for x in parts[1:4]]
        elif active and parts[0]=="Ns":mtl[active]["Ns"]=float(parts[1])
        elif active and parts[0] in ("map_Kd","map_Bump"):
            mtl[active][parts[0]]=parts[-1]
    return positions,uvs,faces,materials,mtl


def align4(data:bytearray)->None:
    while len(data)%4:data.append(0)


def export_glb(obj_path:Path)->Path:
    global OMITTED_DEGENERATE_TRIANGLES
    positions,uvs,faces,used_materials,mtl=read_obj(obj_path)
    blob=bytearray();views=[];accessors=[];images=[];textures=[];samplers=[]
    image_indices={}; texture_indices={}
    def add_view(payload:bytes,target:int|None=None)->int:
        align4(blob);offset=len(blob);blob.extend(payload)
        view={"buffer":0,"byteOffset":offset,"byteLength":len(payload)}
        if target is not None:view["target"]=target
        views.append(view);return len(views)-1
    def accessor(payload:bytes,component:int,count:int,kind:str,target:int,minimum=None,maximum=None)->int:
        view=add_view(payload,target)
        item={"bufferView":view,"componentType":component,"count":count,"type":kind}
        if minimum is not None:item["min"]=minimum
        if maximum is not None:item["max"]=maximum
        accessors.append(item);return len(accessors)-1
    def image_texture(path_str:str)->int:
        path=(obj_path.parent/path_str).resolve()
        if path not in image_indices:
            payload=path.read_bytes();view=add_view(payload)
            image_indices[path]=len(images)
            images.append({"name":path.stem,"bufferView":view,"mimeType":"image/png"})
        image_id=image_indices[path]
        key=(image_id,"repeat")
        if key not in texture_indices:
            if not samplers:samplers.append({"magFilter":9729,"minFilter":9987,"wrapS":10497,"wrapT":10497})
            texture_indices[key]=len(textures);textures.append({"sampler":0,"source":image_id})
        return texture_indices[key]

    material_json=[];mat_index={};degenerate_triangles=0
    for name in used_materials:
        data=mtl.get(name,{"Kd":[0.7,0.5,0.3],"Ns":24})
        pbr={"baseColorFactor":[*data["Kd"],1.0],"metallicFactor":0.0,"roughnessFactor":0.78}
        lower=name.lower()
        if any(k in lower for k in ("gold","bronze","metal")):
            pbr["metallicFactor"]=0.72;pbr["roughnessFactor"]=0.28 if "bright" in lower or "gold" in lower else 0.42
        elif "lapis" in lower:pbr["metallicFactor"]=0.16;pbr["roughnessFactor"]=0.42
        elif "water" in lower or "lotus" in lower:pbr["metallicFactor"]=0.10;pbr["roughnessFactor"]=0.24
        elif "obsidian" in lower:pbr["metallicFactor"]=0.18;pbr["roughnessFactor"]=0.32
        if "map_Kd" in data:pbr["baseColorTexture"]={"index":image_texture(data["map_Kd"])}
        material={"name":name,"pbrMetallicRoughness":pbr,"doubleSided":False}
        if "map_Bump" in data:
            normal_path=data["map_Bump"]
            material["normalTexture"]={"index":image_texture(normal_path),"scale":0.72}
        if "water" in lower or "lotus" in lower:material["alphaMode"]="OPAQUE"
        mat_index[name]=len(material_json);material_json.append(material)

    primitives=[]
    for material_name in used_materials:
        triangles=faces.get(material_name,[])
        if not triangles:continue
        local_map={};verts=[];coords=[];indices=[];normal_acc=[];tangent_acc=[];bitangent_acc=[]
        for triangle in triangles:
            source_points=np.asarray([positions[vi-1] for vi,_ in triangle],dtype=np.float64)
            source_area=float(np.linalg.norm(np.cross(source_points[1]-source_points[0],source_points[2]-source_points[0]))*0.5)
            if source_area<=1e-10:
                degenerate_triangles+=1
                continue
            tri_ids=[]
            for vi,ti in triangle:
                key=(vi,ti)
                if key not in local_map:
                    local_map[key]=len(verts)
                    verts.append(positions[vi-1]);coords.append(uvs[ti-1]);normal_acc.append(np.zeros(3,dtype=np.float64));tangent_acc.append(np.zeros(3,dtype=np.float64));bitangent_acc.append(np.zeros(3,dtype=np.float64))
                tri_ids.append(local_map[key])
            p=np.asarray([verts[i] for i in tri_ids],dtype=np.float64)
            edge1=p[1]-p[0];edge2=p[2]-p[0]
            normal=np.cross(edge1,edge2)
            for i in tri_ids:normal_acc[i]+=normal
            tri_uv=np.asarray([coords[i] for i in tri_ids],dtype=np.float64)
            duv1=tri_uv[1]-tri_uv[0];duv2=tri_uv[2]-tri_uv[0]
            determinant=float(duv1[0]*duv2[1]-duv1[1]*duv2[0])
            if abs(determinant)>1e-12:
                reciprocal=1.0/determinant
                tangent=(edge1*duv2[1]-edge2*duv1[1])*reciprocal
                bitangent=(edge2*duv1[0]-edge1*duv2[0])*reciprocal
                for i in tri_ids:tangent_acc[i]+=tangent;bitangent_acc[i]+=bitangent
            indices.extend(tri_ids)
        normals=[];tangents=[]
        for normal,tangent,bitangent in zip(normal_acc,tangent_acc,bitangent_acc):
            normal_length=float(np.linalg.norm(normal))
            n=normal/normal_length if normal_length>1e-10 else np.asarray((0.,1.,0.))
            tangent=tangent-n*float(np.dot(n,tangent))
            tangent_length=float(np.linalg.norm(tangent))
            if tangent_length<=1e-10:
                reference=np.asarray((1.,0.,0.)) if abs(n[0])<0.9 else np.asarray((0.,0.,1.))
                tangent=np.cross(reference,n);tangent_length=float(np.linalg.norm(tangent))
            tangent=tangent/max(tangent_length,1e-10)
            handedness=-1.0 if float(np.dot(np.cross(n,tangent),bitangent))<0.0 else 1.0
            normals.append(n.tolist());tangents.append([*tangent.tolist(),handedness])
        pa=np.asarray(verts,dtype="<f4");na=np.asarray(normals,dtype="<f4");ta=np.asarray(tangents,dtype="<f4");ua=np.asarray(coords,dtype="<f4");ia=np.asarray(indices,dtype="<u4")
        pacc=accessor(pa.tobytes(),5126,len(verts),"VEC3",34962,pa.min(axis=0).tolist(),pa.max(axis=0).tolist())
        nacc=accessor(na.tobytes(),5126,len(verts),"VEC3",34962)
        tacc=accessor(ta.tobytes(),5126,len(verts),"VEC4",34962)
        uacc=accessor(ua.tobytes(),5126,len(verts),"VEC2",34962)
        iacc=accessor(ia.tobytes(),5125,len(indices),"SCALAR",34963,[int(ia.min())],[int(ia.max())])
        primitives.append({"attributes":{"POSITION":pacc,"NORMAL":nacc,"TANGENT":tacc,"TEXCOORD_0":uacc},"indices":iacc,"material":mat_index[material_name],"mode":4})

    gltf={"asset":{"version":"2.0","generator":"Guardians of the Nile procedural OBJ-to-GLB exporter"},
          "scene":0,"scenes":[{"nodes":[0]}],"nodes":[{"name":obj_path.stem,"mesh":0}],
          "meshes":[{"name":obj_path.stem,"primitives":primitives}],"materials":material_json,
          "buffers":[{"byteLength":len(blob)}],"bufferViews":views,"accessors":accessors}
    if images:gltf["images"]=images;gltf["textures"]=textures;gltf["samplers"]=samplers
    json_bytes=json.dumps(gltf,separators=(",",":"),ensure_ascii=False).encode("utf-8")
    while len(json_bytes)%4:json_bytes+=b" "
    align4(blob)
    total=12+8+len(json_bytes)+8+len(blob)
    relative=obj_path.relative_to(MODEL_ROOT)
    if relative.parent==Path("Characters"):category="characters"
    elif relative.parent==Path("Icons"):category="icons"
    else:category="buildings"
    output=EXPORT_ROOT/category/f"{obj_path.stem}.glb"
    output.parent.mkdir(parents=True,exist_ok=True)
    with output.open("wb") as f:
        f.write(struct.pack("<4sII",b"glTF",2,total))
        f.write(struct.pack("<II",len(json_bytes),0x4E4F534A));f.write(json_bytes)
        f.write(struct.pack("<II",len(blob),0x004E4942));f.write(blob)
    OMITTED_DEGENERATE_TRIANGLES+=degenerate_triangles
    return output


def main()->None:
    models=sorted(MODEL_ROOT.rglob("*.obj"))
    for model in models:
        result=export_glb(model)
        print(f"Wrote {result.relative_to(ROOT)} ({result.stat().st_size:,} bytes)")
    print(f"Converted {len(models)} procedural OBJ models into textured GLB files; omitted {OMITTED_DEGENERATE_TRIANGLES:,} zero-area triangles.")


if __name__=="__main__":main()
