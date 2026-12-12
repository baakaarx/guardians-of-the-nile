#!/usr/bin/env python3
"""Generate prompt-driven static OBJ review assets: heroes, troops, enemies and resource icons."""
from __future__ import annotations
import math
from pathlib import Path
import sys

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(Path(__file__).resolve().parent))
from generate_offering_hall import Mesh, OUT, make_surface_textures
from generate_city_buildings import horse, chariot

CHAR_OUT=OUT/"Characters"
ICON_OUT=OUT/"Icons"
CHAR_OUT.mkdir(parents=True,exist_ok=True)
ICON_OUT.mkdir(parents=True,exist_ok=True)

HEROES=[
    ("Meryt","S","Lapis","GoldBright","Bronze","Linen","falcon","bow"),
    ("Khepri","S","GoldBright","Gold","Bronze","Obsidian","sun","shield"),
    ("Neferu","S","Obsidian","GoldBright","Linen","Linen","jackal","staff"),
    ("Pashet","S","Obsidian","GoldBright","Bronze","Lapis","falcon","twin_swords"),
    ("Montu","A","Bronze","Gold","Bronze","Linen","plume","shield"),
    ("Tia","A","Linen","Gold","Bronze","SandstoneShade","jackal","balance"),
    ("Baket","A","Linen","Gold","Lapis","Linen","band","scroll"),
    ("Sobek","A","Bronze","Gold","Lapis","Obsidian","crocodile","club"),
    ("Hori","A","Obsidian","GoldBright","Linen","Linen","circlet","standard"),
    ("Nakht","B","Linen","Bronze","SandstoneShade","Linen","headcloth","hammer"),
    ("Mut","B","Bronze","Gold","Linen","Linen","vulture","spear_shield"),
    ("Amenem","B","Obsidian","Bronze","Obsidian","Linen","headcloth","khopesh"),
    ("Seshat","B","Linen","Gold","Linen","Linen","star","rod_scroll"),
]


def box(m:Mesh,name:str,mat:str,x:float,y:float,z:float,sx:float,sy:float,sz:float)->None:
    m.box(name,mat,(x,y,z),(sx,sy,sz))


def human(m:Mesh, *, armor:str, accent:str, cloth:str, cape:str, headgear:str,
          weapon:str, scale:float=1.0, rare:str="A", identity:str="Warrior") -> None:
    s=scale
    # Sandals, greaves, and pleated kilt.
    for side in (-1,1):
        x=side*0.22*s
        box(m,"10_Sandal","SandstoneShade",x,0.59*s,-0.08*s,0.38*s,0.22*s,0.56*s)
        m.cylinder("11_Leg_Greave",armor,(x,1.03*s,0.02*s),0.145*s,0.84*s,12)
        box(m,"12_Knee_Guard",accent,x,1.30*s,-0.10*s,0.31*s,0.20*s,0.10*s)
    m.tapered_block("13_Pleated_Kilt",cloth,(0,1.49*s,0.10*s),
                    (0.92*s,0.72*s,0.74*s),(0.56*s,0.56*s,0.48*s))
    box(m,"14_Kilt_Hem",accent,0,1.18*s,-0.02*s,0.92*s,0.08*s,0.72*s)
    # Torso, fitted cuirass, layered collar and crossed sash.
    m.sphere("20_Torso_Linen",cloth,(0,2.20*s,0.04*s),(0.92*s,1.18*s,0.70*s),16,24)
    m.sphere("21_Cuirass",armor,(0,2.25*s,-0.24*s),(1.00*s,0.94*s,0.34*s),14,22)
    m.sphere("22_Breastplate_Inlay",accent,(0,2.31*s,-0.40*s),(0.40*s,0.42*s,0.045*s),12,18)
    m.disc_front("22_Cuirass_Scarab", "GoldBright",(0,2.32*s,-0.46*s),0.12*s,0.04*s,20)
    m.polygon_front("23_Broad_Ceremonial_Collar",accent,
        [(-0.54*s,2.74*s),(-0.44*s,2.52*s),(-0.25*s,2.40*s),(0,2.34*s),(0.25*s,2.40*s),(0.44*s,2.52*s),(0.54*s,2.74*s),(0.33*s,2.78*s),(0,2.64*s),(-0.33*s,2.78*s)],-0.43*s,0.07*s)
    box(m,"24_Waist_Belt",accent,0,1.80*s,-0.01*s,0.98*s,0.14*s,0.62*s)
    m.disc_front("25_Belt_Scarab",accent,(0,1.80*s,-0.35*s),0.17*s,0.08*s,24)
    m.polygon_front("26_Cape",cape,[(-0.36*s,2.78*s),(-0.63*s,2.48*s),(-0.60*s,1.78*s),(-0.74*s,1.18*s),(0,1.48*s),(0.74*s,1.18*s),(0.60*s,1.78*s),(0.63*s,2.48*s),(0.36*s,2.78*s)],0.47*s,0.09*s)
    # A-pose arms, cuffs, and open hands.
    for side in (-1,1):
        m.sphere("30_Shoulder_Pauldron",accent,(side*0.48*s,2.58*s,0),(0.48*s,0.40*s,0.58*s),8,12)
        m.cylinder("31_Upper_Arm",armor,(side*0.75*s,2.50*s,0),0.16*s,0.62*s,16,axis="x")
        m.cylinder("32_Forearm",armor,(side*1.07*s,2.39*s,-0.03*s),0.125*s,0.42*s,16,axis="x")
        m.cylinder("33_Gold_Armlet",accent,(side*0.95*s,2.39*s,-0.04*s),0.145*s,0.09*s,16,axis="x")
        m.sphere("34_Hand", "SandstoneLight",(side*1.31*s,2.34*s,-0.04*s),(0.24*s,0.23*s,0.22*s),10,14)
    # Head, sculpted eyes, and signature headdress/crown.
    m.cylinder("40_Neck","SandstoneLight",(0,2.86*s,0.02*s),0.17*s,0.36*s,12)
    m.sphere("41_Face","SandstoneLight",(0,3.22*s,-0.02*s),(0.52*s,0.62*s,0.45*s),18,28)
    m.sphere("42_Nose","SandstoneLight",(0,3.17*s,-0.245*s),(0.12*s,0.19*s,0.12*s),10,14)
    for side in (-1,1):
        m.sphere("42_Kohl_Eye",accent,(side*0.12*s,3.29*s,-0.247*s),(0.065*s,0.045*s,0.035*s),8,12)
        m.box("42_Eyebrow",armor,(side*0.12*s,3.38*s,-0.26*s),(0.17*s,0.035*s,0.035*s))
    box(m,"43_Headcloth_Back",cape,0,3.20*s,0.21*s,0.72*s,0.74*s,0.25*s)
    for side in (-1,1):
        m.polygon_front("43_Headcloth_Drape",cape,
            [(side*0.30*s,3.42*s),(side*0.47*s,3.30*s),(side*0.60*s,2.32*s),(side*0.39*s,2.26*s)],-0.18*s,0.06*s)
        box(m,"43_Headcloth_Gold_Stripe",accent,side*0.48*s,2.80*s,-0.22*s,0.045*s,0.82*s,0.05*s)
    if identity in {"Meryt","Neferu","Pashet","Tia","Baket","Mut","Seshat"}:
        for side in (-1,1): m.ring_front("42_Gold_Hoop_Earring",accent,(side*0.30*s,3.08*s,-0.16*s),0.11*s,0.07*s,0.04*s,16)
    if headgear in ("falcon","sun"):
        m.box("44_Crown_Band",accent,(0,3.53*s,-0.01*s),(0.78*s,0.18*s,0.58*s))
        if headgear=="falcon":
            for side in (-1,1):
                m.polygon_front("45_Falcon_Crown_Wing",accent,[(0,3.62*s),(side*0.78*s,3.88*s),(side*0.56*s,3.40*s)],-0.08*s,0.10*s)
        else:
            m.disc_front("46_Solar_Crown",accent,(0,3.63*s,0.18*s),0.46*s,0.13*s,32)
    elif headgear in ("jackal","crocodile","vulture"):
        m.box("44_Animal_Mask",armor,(0,3.30*s,-0.25*s),(0.66*s,0.48*s,0.18*s))
        for side in (-1,1):
            h=0.82 if headgear!="crocodile" else 0.58
            m.tapered_block("45_Animal_Ear",accent,(side*0.28*s,3.71*s,-0.02*s),
                            (0.20*s,h*s,0.18*s),(0.05*s,0.18*s,0.05*s))
    elif headgear=="plume":
        for side in (-1,1):
            m.polygon_front("44_Double_Plume",accent,[(side*0.06*s,3.52*s),(side*0.45*s,4.18*s),(side*0.32*s,3.49*s)],-0.02*s,0.10*s)
        m.disc_front("45_Sun_Crown",accent,(0,3.56*s,0.16*s),0.35*s,0.12*s,28)
    elif headgear=="star":
        # Seven-pointed star approximated as a carved gold rosette.
        m.disc_front("44_Seven_Point_Star",accent,(0,3.62*s,0.12*s),0.20*s,0.08*s,14)
        for i in range(7):
            a=math.tau*i/7
            box(m,"45_Star_Ray",accent,math.sin(a)*0.27*s,3.62*s+math.cos(a)*0.27*s,0.06*s,0.08*s,0.36*s,0.08*s)
    else:
        box(m,"44_Headband",accent,0,3.48*s,-0.03*s,0.78*s,0.11*s,0.48*s)
    # Hero/troop signature details.
    if rare=="S":
        m.sphere("50_Rarity_Jewel","GoldBright",(0,2.60*s,-0.47*s),(0.18*s,0.23*s,0.07*s),8,12)
        m.polygon_front("51_Rarity_Cape_Tip","LapisLight",[(-0.58*s,2.80*s),(0,3.15*s),(0.58*s,2.80*s),(0,1.42*s)],0.49*s,0.05*s)
    if headgear=="jackal":
        for side in (-1,1): m.box("52_Jackal_Cheek_Mark",accent,(side*0.23*s,3.06*s,-0.28*s),(0.10*s,0.07*s,0.04*s))
    if headgear=="crocodile":
        for i in range(5): m.box("53_Crocodile_Gold_Tooth",accent,(-0.28*s+i*0.14*s,3.10*s,-0.37*s),(0.07*s,0.10*s,0.05*s))
    # Weapon or role prop, held close to the silhouette.
    if weapon=="bow":
        bow=[]
        for i in range(13):
            a=-math.pi/2+math.pi*i/12
            bow.append((1.23*s+math.cos(a)*0.56*s,1.97*s+math.sin(a)*0.56*s))
        for i in reversed(range(13)):
            a=-math.pi/2+math.pi*i/12
            bow.append((1.23*s+math.cos(a)*0.46*s,1.97*s+math.sin(a)*0.46*s))
        m.polygon_front("70_Composite_Recurve_Bow","Bronze",bow,-0.22*s,0.09*s)
        m.cylinder("71_Bowstring","Linen",(1.23*s,1.97*s,-0.30*s),0.014*s,1.08*s,6,axis="y")
        for i in range(3): m.cylinder("72_Arrow","GoldBright",(1.45*s+i*0.10*s,1.95*s,-0.18*s),0.018*s,0.90*s,6)
    elif weapon in ("spear","standard"):
        m.cylinder("70_Spear_Shaft","SandstoneShade",(1.12*s,2.12*s,-0.03*s),0.055*s,2.85*s,10)
        m.tapered_block("71_Spearhead","GoldBright",(1.12*s,3.57*s,-0.03*s),(0.20*s,0.56*s,0.15*s),(0.015*s,0.16*s,0.015*s))
    elif weapon=="staff":
        m.cylinder("70_Ankh_Staff","GoldBright",(1.18*s,2.03*s,-0.04*s),0.075*s,2.85*s,12)
        m.ring_front("71_Staff_Ankh","GoldBright",(1.18*s,3.65*s,-0.10*s),0.22*s,0.13*s,0.06*s,20)
    elif weapon in ("khopesh","twin_swords"):
        sides=(-1,1) if weapon=="twin_swords" else (1,)
        for side in sides:
            x=side*1.08*s
            m.cylinder("70_Sword_Hilt","Gold",(x,1.70*s,-0.12*s),0.065*s,0.45*s,8)
            m.tapered_block("71_Khopesh_Blade","Bronze",(x,2.24*s,-0.12*s),(0.15*s,0.78*s,0.12*s),(0.30*s,0.60*s,0.10*s))
            m.sphere("72_Blade_Gold_Pommel","GoldBright",(x,2.55*s,-0.12*s),(0.25*s,0.28*s,0.13*s),8,10)
    elif weapon in ("shield","spear_shield"):
        m.box("70_Royal_Shield","Bronze",(-1.04*s,1.98*s,-0.14*s),(0.20*s,1.38*s,0.88*s))
        m.box("71_Shield_Gold_Rim","GoldBright",(-1.17*s,1.98*s,-0.14*s),(0.08*s,1.48*s,0.98*s))
        m.disc_front("72_Shield_Sun_Emblem","GoldBright",(-1.22*s,2.02*s,-0.14*s),0.29*s,0.10*s,24)
    elif weapon=="club":
        m.cylinder("70_Bronze_Club_Handle","Bronze",(1.12*s,1.87*s,-0.07*s),0.09*s,1.60*s,10)
        m.sphere("71_Scarab_Club_Head","GoldBright",(1.12*s,2.85*s,-0.07*s),(0.42*s,0.56*s,0.42*s),9,12)
    elif weapon=="balance":
        m.cylinder("70_Balance_Staff","Bronze",(1.16*s,1.80*s,-0.04*s),0.045*s,1.25*s,8)
        m.cylinder("71_Balance_Beam","GoldBright",(1.16*s,2.50*s,-0.04*s),0.035*s,0.88*s,8,axis="x")
        for side in (-1,1): m.ring("72_Balance_Pan","Gold",(1.16*s+side*0.38*s,2.18*s,-0.04*s),0.22*s,0.16*s,0.04*s,16)
        box(m,"73_Travel_Satchel","SandstoneShade",-0.58*s,1.66*s,0.40*s,0.48*s,0.55*s,0.25*s)
    elif weapon=="scroll":
        m.box("70_Papyrus_Scroll","Linen",(1.12*s,2.1*s,-0.12*s),(0.50*s,0.72*s,0.10*s))
        for side in (-1,1): m.cylinder("71_Scroll_Roller","Gold",(1.12*s+side*0.25*s,2.1*s,-0.12*s),0.055*s,0.82*s,8)
    elif weapon=="hammer":
        m.cylinder("70_Stone_Mallet_Handle","SandstoneShade",(1.10*s,1.85*s,-0.04*s),0.075*s,1.35*s,10)
        m.box("71_Stone_Mallet_Head","Bronze",(1.10*s,2.62*s,-0.04*s),(0.72*s,0.36*s,0.38*s))
        box(m,"72_Architectural_Papyrus","Linen",-0.64*s,2.04*s,-0.32*s,0.38*s,0.80*s,0.07*s)
    elif weapon=="rod_scroll":
        m.cylinder("70_Scribe_Measuring_Rod","GoldBright",(1.18*s,2.03*s,-0.04*s),0.055*s,2.45*s,10)
        m.box("73_Scribe_Scroll","Linen",(1.05*s,2.15*s,-0.18*s),(0.45*s,0.74*s,0.08*s))
    if weapon=="spear_shield":
        m.cylinder("70_Spear_Shaft","SandstoneShade",(1.12*s,2.12*s,-0.03*s),0.055*s,2.85*s,10)
        m.tapered_block("71_Spearhead","GoldBright",(1.12*s,3.57*s,-0.03*s),(0.20*s,0.56*s,0.15*s),(0.015*s,0.16*s,0.015*s))
    if weapon=="standard":
        m.polygon_front("74_Jackal_Standard","Lapis",[(1.12*s,3.80*s),(1.92*s,3.68*s),(1.80*s,2.72*s),(1.34*s,2.82*s)],-0.10*s,0.08*s)
        m.sphere("75_Standard_Emblem","GoldBright",(1.48*s,3.28*s,-0.18*s),(0.18*s,0.24*s,0.07*s),8,10)


def hero_model(name:str,rarity:str,armor:str,accent:str,cloth:str,cape:str,headgear:str,weapon:str)->Mesh:
    m=Mesh(); human(m,armor=armor,accent=accent,cloth=cloth,cape=cape,headgear=headgear,weapon=weapon,rare=rarity,identity=name)
    return m


def troop_model(name:str, troop_type:str, level:str)->Mesh:
    rank={"Recruit":1,"Veteran":2,"Elite":3}[level]
    if troop_type=="Spearman":
        armor=("Linen","Bronze","Gold")[rank-1]; accent=("SandstoneShade","Bronze","GoldBright")[rank-1]
        human(m:=Mesh(),armor=armor,accent=accent,cloth="Linen",cape="Linen" if rank==1 else "Lapis",headgear="headcloth" if rank<3 else "falcon",weapon="spear_shield",rare="S" if rank==3 else "B",identity=name)
    elif troop_type=="Archer":
        armor=("Linen","Bronze","Gold")[rank-1]; accent=("SandstoneShade","Lapis","GoldBright")[rank-1]
        human(m:=Mesh(),armor=armor,accent=accent,cloth="Linen",cape="Linen" if rank==1 else "Lapis",headgear="headcloth" if rank<3 else "falcon",weapon="bow",rare="S" if rank==3 else "B",identity=name)
    else:
        m=Mesh(); trim=("SandstoneShade","Bronze","GoldBright")[rank-1]
        chariot(m,-0.2,0.15,0.95,trim)
        horse(m,-1.65,-1.0,0.82,"SandstoneShade" if rank==1 else "Bronze",1)
        horse(m,-1.65,1.0,0.82,"SandstoneShade" if rank==1 else "Bronze",1)
        human(m,armor=("Linen","Bronze","Gold")[rank-1],accent=trim,cloth="Linen",cape="Lapis",headgear="headcloth" if rank<3 else "falcon",weapon="bow",scale=0.72,rare="S" if rank==3 else "B",identity=name)
        return m
    return m


def enemy_humanoid(name:str, kind:str)->Mesh:
    m=Mesh()
    if kind=="mummy":
        human(m,armor="SandstoneShade",accent="Bronze",cloth="Linen",cape="Linen",headgear="headcloth",weapon="khopesh",rare="B",identity=name)
        for y in (1.25,1.55,1.88,2.20,2.53):
            box(m,"80_Torn_Mummy_Wrap","Linen",0,y,-0.43,1.03,0.07,0.06)
        for side in (-1,1):
            m.sphere("81_Glowing_Mummy_Eye","GoldBright",(side*0.12,3.25,-0.265),(0.07,0.06,0.035),6,8)
    elif kind=="brute":
        human(m,armor="Basalt",accent="Bronze",cloth="Linen",cape="Obsidian",headgear="headcloth",weapon="shield",scale=1.35,rare="A",identity=name)
        for y in (1.25,1.65,2.05,2.45,2.85): box(m,"80_Chain_Wrap","Bronze",0,y,-0.55,1.55,0.09,0.08)
        m.box("81_Sarcophagus_Shield","Basalt",(-1.15,2.10,-0.25),(0.28,2.0,1.25))
        m.disc_front("82_Shield_Crack","Gold",(-1.31,2.15,-0.25),0.34,0.08,12)
        for side in (-1,1): m.sphere("83_Brute_Eye","GoldBright",(side*0.15,4.45,-0.33),(0.09,0.07,0.04),6,8)
    elif kind=="priest":
        human(m,armor="Obsidian",accent="Gold",cloth="Obsidian",cape="Linen",headgear="jackal",weapon="staff",rare="A",identity=name)
        for x in (-0.55,0.50):
            m.sphere("80_Curse_Orb","Water",(x,3.45,-0.65),(0.28,0.30,0.28),10,14)
            m.sphere("81_Curse_Orb_Core","GoldBright",(x,3.45,-0.73),(0.12,0.13,0.12),8,10)
    elif kind=="pharaoh":
        human(m,armor="Obsidian",accent="GoldBright",cloth="Obsidian",cape="Lapis",headgear="sun",weapon="spear_shield",scale=1.32,rare="S",identity=name)
        m.box("80_Golden_Death_Mask","GoldBright",(0,4.22,-0.30),(0.82,0.64,0.18))
        for side in (-1,1):
            m.sphere("81_Cursed_Eye","Water",(side*0.15,4.28,-0.41),(0.09,0.08,0.04),6,8)
        # Crook and flail crossed high across the chest.
        m.cylinder("82_Royal_Crook","Gold",(-0.35,2.55,-0.50),0.07,1.3,10,axis="x")
        m.cylinder("83_Royal_Flail","GoldBright",(0.35,2.55,-0.51),0.06,1.3,10,axis="x")
    return m


def scorpion()->Mesh:
    m=Mesh()
    m.sphere("10_Scorpion_Abdomen","SandstoneShade",(0,1.05,0.45),(1.55,0.80,1.25),12,18)
    m.sphere("11_Scorpion_Carapace","Bronze",(0,1.18,0.42),(1.45,0.78,1.18),12,18)
    m.sphere("12_Scorpion_Head","Gold",(0,1.02,-0.72),(0.85,0.72,0.82),10,16)
    for side in (-1,1):
        m.sphere("13_Scorpion_Claw","GoldBright",(side*1.22,0.89,-1.25),(0.72,0.42,0.78),9,12)
        m.cylinder("14_Scorpion_Pincer", "Bronze",(side*1.50,0.82,-1.72),0.10,0.74,8,axis="z")
        for i in range(4):
            x=side*(0.48+i*0.24)
            m.cylinder("15_Scorpion_Leg","Bronze",(side*(0.78+i*0.16),0.70,-0.25+i*0.43),0.075,0.85,8,axis="x")
            m.sphere("16_Scorpion_Foot","Gold",(x,0.34,-0.25+i*0.43),(0.23,0.11,0.20),7,10)
    # Segmented tail arches behind the shell to a glowing venom barb.
    for i in range(5):
        y=1.52+i*0.30; z=1.02+i*0.12
        m.sphere("20_Tail_Segment","Bronze",(0,y,z),(0.46-i*0.045,0.42-i*0.035,0.46-i*0.04),8,12)
    m.tapered_block("21_Glowing_Stinger","GoldBright",(0,3.02,1.52),(0.48,0.62,0.45),(0.015,0.20,0.015))
    m.sphere("22_Stinger_Core","Water",(0,3.18,1.52),(0.14,0.28,0.14),8,10)
    return m


def scarab()->Mesh:
    m=Mesh(); m.sphere("10_Scarab_Body","Obsidian",(0,0.80,0),(1.45,0.75,1.24),12,18)
    m.sphere("11_Scarab_Shell","Lapis",(0,0.98,0.12),(1.55,0.75,1.30),12,18)
    m.sphere("12_Scarab_Head","Obsidian",(0,0.85,-0.94),(0.72,0.56,0.62),10,14)
    for side in (-1,1):
        for i in range(3):
            m.cylinder("13_Scarab_Leg","Obsidian",(side*(0.65+i*0.18),0.58,-0.45+i*0.50),0.085,0.78,8,axis="x")
        m.sphere("14_Scarab_Glow_Eye","GoldBright",(side*0.22,0.92,-1.22),(0.11,0.10,0.08),8,10)
        for j in range(3):
            m.box("15_Scarab_Gold_Glyph","GoldBright",(side*(0.43+j*0.25),1.18, -0.45+j*0.35),(0.10,0.20,0.08))
    # Folded gold-edged wings stay close to the shell for clean conversion.
    m.polygon_front("16_Scarab_Wing", "Bronze",[(-0.05,0.94),(-0.88,1.46),(-0.72,0.73),(-0.08,0.52)],-0.10,0.08)
    m.polygon_front("16_Scarab_Wing", "Bronze",[(0.05,0.94),(0.88,1.46),(0.72,0.73),(0.08,0.52)],-0.10,0.08)
    return m


def apophis()->Mesh:
    m=Mesh()
    # Coiled dark serpent body with a high cobra head and stylized hood.
    for i in range(16):
        a=math.tau*i/16
        x=1.55*math.cos(a); z=0.95*math.sin(a)+0.5
        y=0.62+0.10*math.sin(a*2)
        m.sphere("10_Serpent_Coil_Segment","Obsidian",(x,y,z),(0.72,0.66,0.76),10,14)
        m.ring("11_Serpent_Gold_Scale_Band","Gold",(x,y,z),0.39,0.32,0.09,12)
    m.cylinder("20_Serpent_Neck","Obsidian",(0,1.80,-0.25),0.52,2.00,18,top_radius=0.38)
    m.sphere("21_Cobra_Head","Obsidian",(0,2.88,-0.45),(1.20,1.00,1.00),12,18)
    m.polygon_front("22_Cobra_Hood","Lapis",[(-0.42,2.70),(-1.30,3.75),(0,3.40),(1.30,3.75),(0.42,2.70)],-0.25,0.14)
    for side in (-1,1):
        m.sphere("23_Serpent_Red_Eye","GoldBright",(side*0.27,3.02,-0.94),(0.15,0.14,0.08),8,10)
        m.tapered_block("24_Serpent_Fang","Linen",(side*0.34,2.52,-1.10),(0.18,0.46,0.14),(0.02,0.10,0.02))
    return m


def resource_icon(kind:str)->Mesh:
    m=Mesh()
    if kind=="GrainIcon":
        # Open, flared sack in front of a compact wheat sheaf so both read at icon size.
        m.tapered_block("20_Open_Grain_Sack","Linen",(0,0.62,0.12),(1.28,0.62,0.88),(1.02,0.56,0.72))
        m.ring("21_Sack_Open_Rim","Gold",(0,0.96,0.12),0.56,0.42,0.07,24)
        m.box("22_Sack_Woven_Band","Bronze",(0,0.70,-0.34),(1.14,0.11,0.06))
        for i in range(13):
            x=(i-6)*0.075
            m.cylinder("10_Wheat_Stem","Gold",(x,1.76,-0.02),0.022,1.82,6)
            m.sphere("11_Wheat_Grain","GoldBright",(x-0.085,2.30+(i%3)*0.055,-0.02),(0.18,0.085,0.105),6,8)
            m.sphere("11_Wheat_Grain","GoldBright",(x+0.085,2.42+(i%3)*0.055,-0.02),(0.18,0.085,0.105),6,8)
    elif kind=="PalmWoodIcon":
        for i in range(3):
            m.cylinder("10_Palm_Log","SandstoneShade",(0.0,0.72+i*0.42,0),0.31,2.35,16,axis="x")
            m.cylinder("11_Cut_End","SandstoneLight",(-1.20,0.72+i*0.42,0),0.30,0.05,20,axis="x")
            m.cylinder("11_Cut_End","SandstoneLight",(1.20,0.72+i*0.42,0),0.30,0.05,20,axis="x")
        for x in (-0.42,0.42):
            m.box("12_Log_Rope_Binding","Linen",(x,1.13,0),(0.10,1.25,0.92))
        for side in (-1,0,1):
            m.polygon_front("13_Green_Palm_Fron","Lotus",[(0,2.03),(side*0.80,3.05),(side*0.55,2.04)],-0.34,0.06)
    elif kind=="BronzeIcon":
        m.tapered_block("10_Bronze_Ingot","Bronze",(-0.52,0.65,0),(1.25,0.48,0.82),(0.90,0.22,0.62))
        m.tapered_block("11_Bronze_Ingot","Gold",(0.52,0.78,0.02),(1.25,0.48,0.82),(0.90,0.22,0.62))
        m.sphere("12_Copper_Ore","Bronze",(0,0.45,-0.45),(0.68,0.58,0.62),8,12)
    else:
        for i in range(7):
            a=math.tau*i/7
            x=0.60*math.cos(a); z=0.55*math.sin(a)
            m.tapered_block("10_Lapis_Crystal","Lapis",(x,1.04,z),(0.60,1.80,0.55),(0.02,0.30,0.02))
            m.sphere("11_Gold_Pyrite_Speck","GoldBright",(x*0.8,1.25,z-0.15),(0.08,0.08,0.05),6,8)
    return m


def write(mesh:Mesh,path:Path)->None:
    mesh.write(path)
    print(f"Wrote {path.relative_to(ROOT)}: {len(mesh.vertices):,} vertices, {len(mesh.faces):,} faces")


def main()->None:
    make_surface_textures()
    for name,rarity,armor,accent,cloth,cape,headgear,weapon in HEROES:
        write(hero_model(name,rarity,armor,accent,cloth,cape,headgear,weapon),CHAR_OUT/f"Hero_{name}.obj")
    for troop_type in ("Spearman","Archer"):
        for level in ("Recruit","Veteran","Elite"):
            write(troop_model(f"{troop_type}_{level}",troop_type,level),CHAR_OUT/f"{troop_type}_{level}.obj")
    for level in ("Recruit","Veteran","Elite"):
        write(troop_model(f"WarChariot_{level}","Chariot",level),CHAR_OUT/f"WarChariot_{level}.obj")
    write(enemy_humanoid("Mummy","mummy"),CHAR_OUT/"Enemy_Mummy.obj")
    write(enemy_humanoid("MummyBrute","brute"),CHAR_OUT/"Enemy_MummyBrute.obj")
    write(enemy_humanoid("CursedPriest","priest"),CHAR_OUT/"Enemy_CursedPriest.obj")
    write(scorpion(),CHAR_OUT/"Enemy_DesertScorpion.obj")
    write(scarab(),CHAR_OUT/"Enemy_CursedScarab.obj")
    write(enemy_humanoid("CursedPharaoh","pharaoh"),CHAR_OUT/"Boss_CursedPharaoh.obj")
    write(apophis(),CHAR_OUT/"Boss_Apophis.obj")
    for name in ("GrainIcon","PalmWoodIcon","BronzeIcon","LapisIcon"):
        write(resource_icon(name),ICON_OUT/f"{name}.obj")


if __name__=="__main__": main()
