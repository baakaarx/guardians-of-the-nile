#!/usr/bin/env python3
"""Generate the 13 non-HQ city-building review models from guardians_art_prompts.md.
Requires Python 3, NumPy and Pillow; outputs separate Unity-importable OBJ/MTL pairs.
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(Path(__file__).resolve().parent))
from generate_offering_hall import Mesh, OUT, make_surface_textures


def foundation(m: Mesh, label: str = "Diorama") -> None:
    m.cylinder("01_"+label+"_Basalt_Base", "Basalt", (0, 0.02, 0), 4.9, 0.44, 80)
    m.ring("02_"+label+"_Gold_Inlay", "Gold", (0, 0.26, 0), 4.88, 4.78, 0.08, 80)
    m.cylinder("03_"+label+"_Sandstone_Dais", "Sandstone", (0, 0.34, 0), 4.76, 0.18, 80)
    m.ring("04_"+label+"_Dais_Coping", "SandstoneLight", (0, 0.45, 0), 4.75, 4.52, 0.08, 80)
    m.cylinder("05_"+label+"_Court", "SandstoneLight", (0, 0.48, 0), 4.53, 0.04, 80)


def column(m: Mesh, x: float, z: float, top: float, label: str = "Papyrus") -> None:
    h=top-0.56
    m.cylinder("40_"+label+"_Column", "SandstoneLight", (x, 0.56+h/2, z), 0.27, h, 18)
    m.cylinder("41_"+label+"_Base", "Gold", (x, 0.66, z), 0.36, 0.16, 18)
    m.cylinder("42_"+label+"_Capital", "GoldBright", (x, top-0.24, z), 0.42, 0.18, 18)
    m.cylinder("42_"+label+"_Capital", "SandstoneLight", (x, top-0.07, z), 0.46, 0.16, 18, top_radius=0.30)
    for k in range(8):
        a=math.tau*k/8
        m.cylinder("43_"+label+"_Flute", "Gold", (x+math.cos(a)*0.265, 0.58+h/2, z+math.sin(a)*0.265), 0.022, h*0.84, 6)


def banner(m: Mesh, x: float, z: float, height: float=4.8, side: int=1, color: str="Lapis") -> None:
    m.cylinder("130_Standard_Pole", "GoldBright", (x, height/2+0.5, z), 0.07, height, 12)
    m.sphere("131_Standard_Finial", "GoldBright", (x, height+0.57, z), (0.20,0.30,0.20), 8, 12)
    y0=height+0.25; y1=max(1.4,height-1.55)
    points=[(x,y0),(x+side*0.95,y0-0.08),(x+side*0.90,y1+0.12),(x+side*0.42,y1)]
    m.polygon_front("132_Standard_Banner", color, points, z-0.08, 0.12)
    m.disc_front("133_Standard_Sun", "GoldBright", (x+side*0.44,(y0+y1)/2,z-0.17), 0.16, 0.045, 20)


def lamp(m: Mesh, x: float, z: float, color: str="GoldBright") -> None:
    m.box("140_Lamp_Base", "Basalt", (x,0.66,z),(0.48,0.30,0.48))
    m.cylinder("141_Lamp_Stem", "Gold", (x,1.22,z),0.10,0.86,12)
    m.box("142_Lamp_Bowl", "GoldBright", (x,1.68,z),(0.44,0.12,0.44))
    m.sphere("143_Lamp_Flame",color,(x,1.91,z),(0.20,0.42,0.20),8,12)


def palm(m: Mesh, x: float, z: float, scale: float=1.0) -> None:
    h=2.4*scale
    m.cylinder("145_Palm_Trunk","SandstoneShade",(x,0.55+h/2,z),0.16*scale,h,12,top_radius=0.105*scale)
    for k in range(9):
        a=math.tau*k/9
        ex=x+math.cos(a)*1.12*scale; ez=z+math.sin(a)*0.84*scale
        m.polygon_front("146_Palm_Front_Fron","Linen",[(x,0.55+h),(ex-0.20*scale,0.55+h+0.86*scale),(ex+0.20*scale,0.55+h+0.86*scale)],ez,0.10*scale)


def horse(m: Mesh, x: float, z: float, scale: float=1.0, metal: str="Bronze", facing: int=1) -> None:
    y=1.03
    m.sphere("72_Horse_Body",metal,(x,y,z),(1.15*scale,0.63*scale,0.48*scale),10,14)
    m.sphere("73_Horse_Chest",metal,(x+facing*0.42*scale,y+0.04*scale,z),(0.48*scale,0.68*scale,0.48*scale),9,12)
    m.sphere("74_Horse_Head",metal,(x+facing*0.73*scale,y+0.54*scale,z),(0.38*scale,0.52*scale,0.36*scale),9,12)
    m.cylinder("75_Horse_Neck",metal,(x+facing*0.52*scale,y+0.37*scale,z),0.22*scale,0.85*scale,10,axis="x")
    for lx in (-0.34,0.38):
        for lz in (-0.15,0.15):
            m.cylinder("76_Horse_Leg",metal,(x+lx*scale,y-0.36*scale,z+lz*scale),0.075*scale,0.70*scale,8)
    m.cylinder("77_Horse_Plumage","LapisLight",(x+facing*0.88*scale,y+0.86*scale,z),0.07*scale,0.44*scale,8)


def chariot(m: Mesh, x: float, z: float, scale: float=1.0, trim: str="Gold") -> None:
    y=0.95
    m.box("78_Chariot_Bed","SandstoneShade",(x,y,z),(1.35*scale,0.17*scale,0.78*scale))
    m.box("79_Chariot_Front_Rail",trim,(x+0.57*scale,y+0.32*scale,z),(0.12*scale,0.60*scale,0.78*scale))
    for side in (-1,1):
        m.cylinder("80_Chariot_Wheel",trim,(x-0.24*scale,y-0.10*scale,z+side*0.48*scale),0.41*scale,0.16*scale,20,axis="z")
        m.cylinder("81_Chariot_Hub","GoldBright",(x-0.24*scale,y-0.10*scale,z+side*0.58*scale),0.10*scale,0.04*scale,12,axis="z")
        m.box("82_Chariot_Shaft", "Sandstone",(x+0.86*scale,y-0.14*scale,z+side*0.20*scale),(1.35*scale,0.10*scale,0.09*scale))


def building_city_wall(m: Mesh) -> None:
    foundation(m,"Fortification")
    m.box("20_Wall_Foot","SandstoneShade",(0,1.34,0.25),(8.2,1.55,1.25))
    m.box("21_Wall_Masonry","Sandstone",(0,2.15,0.25),(8.0,1.35,1.10))
    m.box("22_Wall_Coping","SandstoneLight",(0,2.88,0.25),(8.30,0.18,1.35))
    m.box("23_Wall_Lapis_Course","Lapis",(0,1.60,-0.34),(8.12,0.13,0.08))
    # Gate tower and bronze-reinforced door.
    for x in (-2.32,2.32):
        m.box("30_Gate_Tower","SandstoneLight",(x,2.42,-0.12),(1.38,3.55,1.75))
        m.box("31_Gate_Tower_Cap","Gold",(x,4.24,-0.12),(1.52,0.20,1.90))
        m.box("32_Gate_Battlement","SandstoneLight",(x,4.52,-0.12),(0.32,0.56,0.48))
        for dx in (-0.48,0,0.48):
            if dx: m.box("33_Tower_Crenel","SandstoneLight",(x+dx,3.85,-0.12),(0.24,0.48,0.30))
    m.box("34_Gate_Shadow","Obsidian",(0,1.80,-0.40),(3.0,2.55,0.12))
    m.box("35_Gate_Leaf","Bronze",(0,1.80,-0.49),(2.45,2.35,0.12))
    for x in (-0.8,0.8):
        for y in (0.9,1.45,2.0,2.55): m.sphere("36_Gate_Rivet","GoldBright",(x,y,-0.58),(0.11,0.11,0.06),6,8)
    for side in (-1,1): banner(m,side*3.45,0.20,4.25,side)
    lamp(m,-3.85,-1.45); lamp(m,3.85,-1.45)


def building_watchtower(m: Mesh) -> None:
    foundation(m,"Lookout")
    m.tapered_block("20_Tower_Shaft","Sandstone",(0,3.20,0.25),(2.65,5.4,2.55),(2.0,5.4,1.95))
    for y in (1.05,2.75,4.65):
        m.box("21_Tower_Lapis_Band","Lapis",(0,y,-1.00),(2.35,0.13,0.08))
        m.box("22_Tower_Corner_Trim","Gold",(0,y,1.54),(2.35,0.10,0.08))
    # Rope ladder down the front, with alternating wooden rungs.
    for x in (-0.34,0.34): m.cylinder("23_Rope_Ladder_Rope","Bronze",(x,2.34,-1.08),0.035,3.4,8)
    for i in range(13): m.box("24_Rope_Ladder_Rung","SandstoneLight",(0,0.78+i*0.26,-1.11),(0.84,0.075,0.10))
    m.box("30_Lookout_Balcony","SandstoneLight",(0,5.98,0.25),(3.15,0.30,3.1))
    for x in (-1.45,1.45):
        for z in (-1.15,1.55): m.box("31_Balcony_Parapet","Sandstone",(x,6.32,z),(0.20,0.50,0.20))
    for x in (-1.35,1.35):
        for z in (-1.1,1.5):
            m.box("32_Lookout_Post","SandstoneLight",(x,7.10,z),(0.17,1.65,0.17))
    m.box("33_Lookout_Roof","Lapis",(0,8.00,0.20),(3.25,0.24,3.0))
    m.tapered_block("34_Roof_Cap","GoldBright",(0,8.50,0.20),(1.25,0.70,1.15),(0.05,0.20,0.05))
    # Stylized falcon crest perched above the roof.
    m.sphere("35_Falcon_Body","Gold",(0,9.12,0.20),(0.70,0.55,0.45),10,14)
    for side in (-1,1):
        m.polygon_front("36_Falcon_Wing","GoldBright",[(0,9.25),(side*0.95,9.72),(side*0.68,9.04)],-0.08,0.08)
    lamp(m,-2.2,-1.8); lamp(m,2.2,-1.8)


def building_healing(m: Mesh) -> None:
    foundation(m,"Healing")
    m.box("20_Healing_Hall","Sandstone",(0,2.20,1.0),(6.1,3.2,3.8))
    m.box("21_Healing_Foundation","SandstoneShade",(0,0.92,1.0),(6.55,0.48,4.2))
    m.box("22_Healing_Roof_Lapis","Lapis",(0,3.98,1.0),(6.65,0.22,4.35))
    m.box("23_Healing_Roof_Coping","Gold",(0,4.13,1.0),(6.80,0.12,4.50))
    m.box("24_Healing_Door","Obsidian",(0,1.80,-0.96),(1.48,2.30,0.10))
    for x in (-2.2,2.2): column(m,x,-0.85,3.82,"Healing_Papyrus")
    # White linen canopy and an open-air healing pool.
    for x in (-2.8,2.8):
        m.cylinder("30_Canopy_Pole","Gold",(x,2.80,-2.00),0.055,4.4,10)
    m.box("31_White_Linen_Canopy","Linen",(0,4.92,-1.95),(5.9,0.15,2.65))
    m.box("32_Courtyard_Pool_Basalt","Basalt",(0,0.76,-3.0),(3.6,0.28,1.55))
    m.box("33_Courtyard_Pool_Water","Water",(0,0.93,-3.0),(3.1,0.06,1.15))
    # Golden ankh at the entrance; herb plots and lotus flowers flank the pool.
    _ankh(m,0,2.75,-1.35,1.65)
    for side in (-1,1):
        m.box("34_Herb_Garden_Bed","SandstoneShade",(side*3.38,0.70,-2.8),(1.05,0.22,1.15))
        for i in range(3): m.sphere("35_Healing_Herb","Lotus",(side*(3.10+i*0.18),0.98,-2.8),(0.25,0.34,0.25),7,10)
        for i in range(2):
            m.cylinder("36_Lotus_Stem","Gold",(side*(0.42+i*0.34),1.08,-3.0),0.025,0.46,7)
            m.sphere("37_Blue_Lotus","Lotus",(side*(0.42+i*0.34),1.34,-3.0),(0.35,0.13,0.28),6,12)


def building_library(m: Mesh) -> None:
    foundation(m,"Library")
    m.box("20_Scribe_Hall","Sandstone",(0,2.35,0.70),(6.5,3.7,4.8))
    m.box("21_Library_Foot","SandstoneShade",(0,0.93,0.7),(6.9,0.42,5.1))
    m.box("22_Library_Blue_Roof","Lapis",(0,4.28,0.70),(7.0,0.22,5.3))
    m.box("23_Library_Gold_Coping","GoldBright",(0,4.45,0.70),(7.20,0.12,5.48))
    # Open-front bay reveals papyrus scroll storage.
    m.box("24_Library_Left_Pier","SandstoneLight",(-2.40,2.15,-1.78),(1.55,3.25,0.30))
    m.box("24_Library_Right_Pier","SandstoneLight",(2.40,2.15,-1.78),(1.55,3.25,0.30))
    m.box("25_Library_Lintel","SandstoneLight",(0,3.92,-1.78),(5.35,0.42,0.34))
    for side in (-1,1):
        for y in (1.15,1.95,2.75):
            m.box("30_Scroll_Shelf","SandstoneShade",(side*1.22,y,-1.94),(1.70,0.12,0.28))
            for i in range(5):
                x=side*(0.62+i*0.30)
                m.cylinder("31_Papyrus_Roll","Linen",(x,y+0.25,-1.91),0.14,0.42,12,axis="x")
        column(m,side*0.28,-1.97,3.60,"Library_Papyrus")
    for y in (1.75,2.55,3.35):
        for x in (-3.27,3.27): _ankh(m,x,y,-1.85,0.42)
    # Seated scribe sculpture on a plinth.
    m.box("40_Scribe_Statue_Plinth","Gold",(0,0.88,-2.58),(1.30,0.48,0.85))
    m.box("41_Scribe_Statue_Body","Basalt",(0,1.55,-2.62),(0.85,1.05,0.66))
    m.sphere("42_Scribe_Statue_Head","Basalt",(0,2.27,-2.70),(0.62,0.67,0.58),10,14)
    m.box("43_Scribe_Papyrus","Linen",(0,1.55,-3.00),(0.65,0.10,0.14))


def building_nomarch(m: Mesh) -> None:
    foundation(m,"AltarCourt")
    m.box("20_Altar_Raised_Podium","SandstoneShade",(0,0.90,0.65),(5.8,0.55,5.0))
    m.box("21_Altar_Top","SandstoneLight",(0,1.24,0.65),(5.5,0.16,4.7))
    m.box("22_Sacred_Altar","Sandstone",(0,1.72,-0.25),(2.8,0.85,1.75))
    m.box("23_Altar_Gold_Inlay","GoldBright",(0,2.18,-1.16),(2.65,0.08,0.12))
    for x in (-2.3,2.3):
        for z in (-1.15,2.7): column(m,x,z,4.7,"Sacred_Pillar")
    # Giant solar disk behind the offering altar.
    m.disc_front("30_Golden_Sun_Disk","GoldBright",(0,4.0,3.15),1.25,0.20,48)
    m.ring_front("31_Sun_Disk_Rim","Gold",(0,4.0,3.00),1.40,1.25,0.13,48)
    # Incense stands, blue/gold ceremonial standards.
    for x in (-3.35,3.35):
        m.box("32_Incense_Base","Basalt",(x,0.85,-2.45),(0.55,0.38,0.55))
        m.cylinder("33_Incense_Stem","Bronze",(x,1.35,-2.45),0.11,0.70,12)
        m.sphere("34_Incense_Bowl","GoldBright",(x,1.75,-2.45),(0.45,0.25,0.45),8,12)
        m.sphere("35_Incense_Smoke","Linen",(x,2.15,-2.45),(0.25,0.55,0.25),8,10)
    banner(m,-4.0,0.2,4.65,-1,"RedLinen"); banner(m,4.0,0.2,4.65,1,"GoldBright")


def building_chariotry(m: Mesh) -> None:
    foundation(m,"ChariotCamp")
    m.box("20_Stable_Hut_Base","SandstoneShade",(0,0.82,2.05),(6.9,0.38,3.2))
    m.box("21_Tent_Barracks","Linen",(0,2.0,2.05),(6.5,2.05,2.9))
    m.box("22_Tent_Roof","Lapis",(0,3.24,2.05),(7.0,0.24,3.35))
    for x in (-2.85,0,2.85):
        m.box("23_Barracks_Post","SandstoneLight",(x,2.0,0.48),(0.20,2.4,0.20))
        m.box("24_Tent_Rafter","Gold",(x,3.18,0.48),(0.22,0.16,0.24))
    # Open training yard marked with timber rails.
    for x in (-3.6,3.6): m.box("30_Training_Fence_Rail","SandstoneShade",(x,0.95,-1.5),(0.13,0.72,4.2))
    for z in (-3.4,-1.8,-0.2):
        for x in (-3.6,3.6): m.box("31_Training_Fence_Post","Sandstone",(x,0.98,z),(0.24,1.05,0.24))
    chariot(m,-1.25,-1.6,0.70,"Bronze"); chariot(m,1.35,-2.25,0.65,"Gold")
    horse(m,-1.6,-3.55,0.62,"Bronze",1); horse(m,1.5,-3.55,0.62,"SandstoneShade",1)
    for x in (-2.8,2.8):
        m.box("40_Weapon_Rack","SandstoneShade",(x,1.2,0.55),(0.20,1.20,0.20))
        for i in range(4): m.cylinder("41_Spear_Rack", "Bronze", (x-0.25+i*0.17,1.65,0.52),0.035,1.45,6)


def building_archers(m: Mesh) -> None:
    foundation(m,"ArcherCamp")
    m.box("20_Shooting_Platform","SandstoneShade",(0,0.78,2.30),(6.4,0.32,2.5))
    for x in (-2.5,0,2.5):
        m.box("21_Shooting_Post","SandstoneLight",(x,2.10,2.55),(0.18,2.65,0.18))
    m.box("22_Covered_Shooting_Roof","Linen",(0,3.52,2.55),(6.4,0.18,2.75))
    for side in (-1,1):
        m.box("30_Bow_Rack_Post","SandstoneShade",(side*3.70,1.10,0.90),(0.20,1.50,0.20))
        for i in range(4):
            x=side*(3.38+i*0.20)
            m.ring_front("31_Composite_Bow","Bronze",(x,1.18,0.45),0.38,0.32,0.06,16)
    # Three straw dummies and concentric lapis/gold target rings.
    for x in (-2.4,0,2.4):
        m.box("40_Target_Dummy_Stand","SandstoneShade",(x,0.75,-2.1),(0.48,0.25,0.48))
        m.cylinder("41_Target_Dummy","Linen",(x,1.55,-2.1),0.39,1.55,16)
        m.ring_front("42_Target_Ring","GoldBright",(x,1.78,-2.52),0.27,0.20,0.05,20)
        m.disc_front("43_Target_Bullseye","Lapis",(x,1.78,-2.57),0.16,0.05,20)
    banner(m,-3.9,2.2,4.6,-1); banner(m,3.9,2.2,4.6,1)


def building_stables(m: Mesh) -> None:
    foundation(m,"Stables")
    # Long open stable front with individual stalls and hay.
    m.box("20_Stable_Back_Wall","Sandstone",(0,1.85,2.20),(7.5,2.6,0.34))
    m.box("21_Stable_Left_Wall","SandstoneLight",(-3.65,1.65,0.55),(0.30,2.4,3.0))
    m.box("21_Stable_Right_Wall","SandstoneLight",(3.65,1.65,0.55),(0.30,2.4,3.0))
    m.box("22_Stable_Roof","Linen",(0,3.25,0.95),(8.0,0.24,3.9))
    for x in (-2.5,-0.85,0.85,2.5):
        m.box("23_Stall_Divider","SandstoneShade",(x,1.25,0.75),(0.12,1.50,2.0))
        m.sphere("24_Hay_Bale","Gold",(x*0.76,0.76,1.58),(0.62,0.38,0.50),8,12)
        horse(m,x*0.64,0.05,0.50,"SandstoneShade",-1 if x>0 else 1)
    m.box("30_Water_Trough","Basalt",(0,0.75,-2.95),(4.4,0.42,0.82))
    m.box("31_Trough_Water","Water",(0,0.99,-3.02),(3.9,0.06,0.58))
    # Horse statue gateway and plume poles.
    m.box("32_Statue_Plinth","Gold",(0,0.86,-3.75),(1.30,0.48,0.85))
    horse(m,0,-3.75,0.55,"Gold",1)
    for x in (-3.7,3.7):
        m.cylinder("33_Plume_Pole","GoldBright",(x,2.9,-2.2),0.07,4.2,10)
        m.sphere("34_Colorful_Horse_Plume","LapisLight",(x,5.12,-2.2),(0.28,0.85,0.28),8,10)


def building_anubis(m: Mesh) -> None:
    foundation(m,"AnubisGarrison")
    m.box("20_Dark_Temple_Foot","Basalt",(0,0.88,0.75),(7.3,0.45,5.1))
    m.box("21_Dark_Temple","SandstoneShade",(0,2.30,0.85),(6.8,3.2,4.5))
    m.box("22_Black_Cornice","Obsidian",(0,3.96,0.85),(7.2,0.20,4.85))
    m.box("23_Gold_Roof_Band","Gold",(0,4.12,0.85),(7.35,0.12,4.95))
    m.box("24_Anubis_Gate","Obsidian",(0,1.75,-1.43),(1.7,2.35,0.10))
    for x in (-2.3,2.3): column(m,x,-1.55,3.8,"Dark_Papyrus")
    for side in (-1,1):
        x=side*1.75
        m.box("30_Jackal_Statue_Plinth","Gold",(x,0.92,-2.25),(1.4,0.42,1.1))
        m.box("31_Jackal_Statue_Body","Obsidian",(x,1.65,-2.30),(0.70,1.25,0.76))
        m.sphere("32_Jackal_Statue_Head","Obsidian",(x+side*0.22,2.55,-2.48),(0.56,0.82,0.48),10,14)
        m.cylinder("33_Jackal_Ear","Obsidian",(x+side*0.45,2.98,-2.48),0.13,0.75,8,top_radius=0.025)
    banner(m,-3.75,0.2,4.7,-1,"Obsidian"); banner(m,3.75,0.2,4.7,1,"Lapis")
    lamp(m,-3.15,-2.7,"Water"); lamp(m,3.15,-2.7,"Water")
    # Training yard target posts.
    for x in (-2.8,2.8):
        m.box("40_Training_Dummy","Sandstone",(x,1.22,-3.65),(0.42,1.2,0.30))
        m.ring_front("41_Training_Mark","GoldBright",(x,1.40,-3.85),0.18,0.12,0.05,16)


def building_warcouncil(m: Mesh) -> None:
    foundation(m,"WarCouncil")
    # Open pavilion walls so the map table reads clearly from the isometric view.
    for x in (-3.3,3.3):
        for z in (-1.8,2.0): column(m,x,z,4.3,"Council_Papyrus")
    m.box("20_Council_Roof","SandstoneLight",(0,4.40,0.20),(7.5,0.30,5.5))
    m.box("21_Council_Roof_Lapis","Lapis",(0,4.60,0.20),(6.9,0.10,4.9))
    m.box("22_Council_Roof_Coping","GoldBright",(0,4.68,0.20),(7.65,0.12,5.65))
    # Large decorated war map table, readable through the open front.
    m.box("30_Map_Table_Base","SandstoneShade",(0,1.05,0.50),(2.35,0.78,2.0))
    m.box("31_Map_Table_Lapis_Top","Lapis",(0,1.50,0.50),(3.45,0.16,2.95))
    for i in range(7): m.box("32_Map_River_Line","LapisLight",(-1.25+i*0.40,1.595,0.45),(0.06,0.025,2.1))
    # Throne-like chair and crossed spear / khopesh emblem above entrance.
    m.box("33_Council_Throne_Seat","Gold",(0,1.10,2.30),(1.55,0.25,0.72))
    m.box("34_Council_Throne_Back","GoldBright",(0,2.0,2.58),(1.55,1.8,0.24))
    m.cylinder("35_Crossed_Spear_A","Bronze",(-0.32,3.35,-2.65),0.055,2.0,8,axis="z")
    m.cylinder("35_Crossed_Spear_B","Gold",(0.32,3.35,-2.66),0.055,2.0,8,axis="z")
    banner(m,-4.0,0.2,4.75,-1,"RedLinen"); banner(m,4.0,0.2,4.75,1,"GoldBright")


def building_granary(m: Mesh) -> None:
    foundation(m,"Granary")
    for x in (-2.45,0,2.45):
        for z in (-1.55,1.70):
            m.cylinder("20_Round_Granary_Silo","Sandstone",(x,1.95,z),0.92,2.65,32,top_radius=0.84)
            m.sphere("21_Domed_Silo_Roof","SandstoneLight",(x,3.28,z),(1.78,0.85,1.78),10,24)
            m.ring("22_Silo_Gold_Band","Gold",(x,1.05,z),0.94,0.84,0.12,32)
            m.box("23_Silo_Door","SandstoneShade",(x,1.25,z-0.86),(0.48,0.84,0.08))
            for side in (-1,1):
                m.cylinder("24_Silo_Ladder_Rail","Bronze",(x+side*0.23,1.72,z-0.98),0.025,1.4,8)
            for i in range(5):m.box("25_Silo_Ladder_Rung","Gold",(x,1.15+i*0.24,z-1.00),(0.50,0.035,0.06))
    # Grain sacks, baskets and a small wheat patch.
    for i in range(5):
        x=-3.45+(i%3)*0.48; z=-3.5+(i//3)*0.52
        m.sphere("30_Grain_Sack","Linen",(x,0.78,z),(0.62,0.62,0.48),8,12)
    for x in (-3.8,3.8):
        m.cylinder("31_Grain_Basket","SandstoneShade",(x,0.82,-2.7),0.48,0.54,16,top_radius=0.37)
        m.sphere("32_Grain_Heap","Gold",(x,1.13,-2.7),(0.66,0.25,0.66),8,12)


def building_palm_groves(m: Mesh) -> None:
    foundation(m,"PalmLumber")
    # Timber yard, stacked palm trunks and a simple woodcutter hut.
    m.box("20_Woodcutter_Hut","SandstoneShade",(0,1.25,2.55),(3.8,1.45,2.4))
    m.box("21_Hut_Linen_Roof","Linen",(0,2.15,2.55),(4.25,0.20,2.8))
    m.tapered_block("22_Hut_Roof_Cap","SandstoneLight",(0,2.60,2.55),(2.5,0.72,1.65),(0.05,0.15,0.05))
    m.box("23_Hut_Door","Obsidian",(0,1.1,1.30),(0.90,1.3,0.10))
    for i in range(5):
        m.cylinder("30_Stacked_Palm_Log","SandstoneShade",(-2.2+i*0.55,0.82,-1.30),0.22,2.35,12,axis="x")
        m.cylinder("31_Log_Cut_End","SandstoneLight",(-1.02,-0.05,-1.30),0.18,0.03,16,axis="x")
    # Two date palms and a narrow irrigation runnel.
    palm(m,-3.20,-2.70,0.82); palm(m,3.20,-2.60,0.92)
    m.box("40_Irrigation_Channel_Basalt","Basalt",(0,0.60,-3.88),(4.4,0.24,0.52))
    m.box("41_Irrigation_Water","Water",(0,0.74,-3.90),(4.0,0.045,0.30))
    m.box("42_Saw_Workbench","Sandstone",(2.65,0.84,0.55),(1.35,0.24,0.75))
    m.box("43_Saw_Blade","Bronze",(2.65,1.08,0.55),(0.85,0.05,0.06))
    for x in (-3.8,3.8): lamp(m,x,0.65)


def building_bronze_mine(m: Mesh) -> None:
    foundation(m,"BronzeMine")
    # Rocky cliff shoulders and timber-framed tunnel.
    for x,z,s in ((-3.15,1.4,2.2),(3.1,1.35,2.35),(-2.9,3.0,1.8),(2.7,3.0,1.7),(0,3.3,1.6)):
        m.sphere("20_Mine_Cliff_Basalt","Basalt",(x,1.1+0.1*s,z),(s,1.4+0.35*s,s*0.9),9,14)
    m.box("21_Mine_Tunnel_Shadow","Obsidian",(0,1.72,-0.15),(2.85,2.35,0.14))
    for x in (-1.55,1.55):
        m.box("22_Tunnel_Timber_Post","SandstoneShade",(x,1.70,-0.32),(0.24,2.7,0.24))
    m.box("23_Tunnel_Timber_Lintel","SandstoneShade",(0,3.05,-0.32),(3.30,0.26,0.25))
    m.box("24_Tunnel_Gold_Marker","Gold",(0,3.32,-0.42),(1.1,0.13,0.10))
    # Rail cart, copper ore and glowing bronze smelter.
    for z in (-3.15,-2.65):m.box("30_Ore_Cart_Rail","Bronze",(0,0.68,z),(5.8,0.06,0.07))
    m.box("31_Ore_Cart_Bed","Bronze",(-1.1,1.02,-2.9),(1.35,0.20,0.88))
    for side in (-1,1):
        m.cylinder("32_Ore_Cart_Wheel","Gold",(-1.55,0.78,-2.9+side*0.42),0.24,0.12,16,axis="z")
    for i in range(7):
        x=-2.9+(i%4)*0.42; z=-1.85+(i//4)*0.62
        m.sphere("33_Copper_Ore","Bronze",(x,0.78,z),(0.55,0.50,0.50),7,10)
    m.box("34_Smelter_Base","Basalt",(2.35,0.88,-2.25),(1.55,0.55,1.45))
    m.cylinder("35_Smelter_Furnace","SandstoneShade",(2.35,1.60,-2.25),0.68,1.2,20)
    m.box("36_Smelter_Mouth","Obsidian",(2.35,1.57,-2.92),(0.52,0.56,0.08))
    m.sphere("37_Furnace_Fire","GoldBright",(2.35,1.60,-3.00),(0.30,0.45,0.12),8,12)
    lamp(m,-3.6,-3.2)


def _ankh(m: Mesh, x: float, y: float, z: float, scale: float) -> None:
    m.ring_front("60_Sacred_Ankh", "GoldBright", (x,y+0.24*scale,z), 0.25*scale,0.15*scale,0.07,20)
    m.box("60_Sacred_Ankh", "GoldBright",(x,y-0.15*scale,z),(0.12*scale,0.52*scale,0.08))
    m.box("60_Sacred_Ankh", "GoldBright",(x,y+0.02*scale,z),(0.48*scale,0.10*scale,0.08))
    m.box("60_Sacred_Ankh", "GoldBright",(x,y-0.50*scale,z),(0.45*scale,0.10*scale,0.08))


BUILDINGS = [
    ("CityWall", building_city_wall),
    ("Watchtower", building_watchtower),
    ("HouseOfHealing", building_healing),
    ("HouseOfInscriptions", building_library),
    ("NomarchCourt", building_nomarch),
    ("ChariotryCamp", building_chariotry),
    ("ArchersCamp", building_archers),
    ("CavalryStables", building_stables),
    ("AnubisBarracks", building_anubis),
    ("WarCouncil", building_warcouncil),
    ("GrainSilos", building_granary),
    ("PalmGroves", building_palm_groves),
    ("BronzeMine", building_bronze_mine),
]


def main() -> None:
    make_surface_textures()
    for name, factory in BUILDINGS:
        mesh=Mesh(); foundation(mesh,name); factory(mesh)
        path=OUT/f"{name}.obj"
        mesh.write(path)
        print(f"Wrote {path.relative_to(ROOT)}: {len(mesh.vertices):,} vertices, {len(mesh.faces):,} faces, {path.stat().st_size:,} bytes")


if __name__ == "__main__":
    main()
