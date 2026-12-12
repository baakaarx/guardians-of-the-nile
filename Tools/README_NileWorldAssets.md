# Nile Delta world assets

`generate_nile_world_assets.py` creates the OBJ meshes and procedural textures consumed by `NileWorldSurface`. `generate_offering_hall.py` builds the first bespoke headquarters model as a separate, material-grouped OBJ with tiled surface maps:

- `Assets/Resources/NileWorld/Models/SaharaDelta.obj` — sculpted 160 × 150 Unity-unit sandy delta with wind-shaped ridges, a flatter settlement footprint, and a broad eroded river valley (about 63k vertices / 125k triangles).
- `Assets/Resources/NileWorld/Models/BlueNileChannel.obj` — 80-unit winding, 5–7-unit-wide river surface with downstream UVs.
- `Assets/Resources/NileWorld/Models/NileBoulderScatter.obj` — 96 seeded, low-poly sandstone outcrops, placed clear of the settlement and channel.
- `ConceptRenders/RoyalOfferingHall_ArtDirection.png` — first text-to-image direction image based on the Offering Hall prompt; it is a concept, not a 3D asset or the user's original reference.
- `Assets/Resources/NileWorld/Buildings/RoyalOfferingHall.obj` — a procedural modular HQ review model with a stepped round plinth, lapis processional stair, twin pylons, papyrus colonnade, winged solar disk, raised rear sanctuary, obelisks, seated guardians, water basins, standards, and clipped palms. It was not converted from the concept image.
- `Assets/Resources/NileWorld/Buildings/` — OBJ/MTL review models for all 14 city buildings (HQ plus the 13 buildings listed in `GameDefinitions`).
- `Assets/Resources/NileWorld/Buildings/Characters/` — 13 hero meshes, 9 troop-tier meshes, and 7 enemy/boss OBJ review models.
- `Assets/Resources/NileWorld/Buildings/Icons/` — 4 resource icon OBJ meshes (grain, palm wood, bronze, lapis).
- `ArtExports/GLB/` — self-contained textured GLB 2.0 copies of all 47 OBJ models, kept outside `Assets/` so Unity does not try to import them without a glTF importer.
- `ArtExports/manifest.json` — inventory of model categories, source/export topology counts, materials/maps, output sizes and SHA-256 hashes, plus UI image dimensions and hashes.
- `Tools/guardians_art_prompts.md` — transparent reconstruction of the procedural art briefs from the generator code; the original prompt file was not present, so this is not verbatim source wording.
- `Assets/Resources/NileWorld/UI/` — transparent resource sprites, S/A/B hero frames, primary button, game panel, and logo PNGs.
- `Assets/Resources/NileWorld/Buildings/Textures/` — tileable sandstone, gold/bronze, lapis, linen, water surface maps; the MTL paths are relative for nested OBJ folders.
- `Assets/Resources/NileWorld/Textures/` — generated 4K seamless sand albedo and restrained grain/ripple normal map, plus the existing boulder albedo.

The new hall is a standalone review asset with separate named mesh groups, UVs, tileable albedo/normal maps, gold/lapis/stone material slots, and a separate Unity preview-scene command. It is not wired over the existing playable city yet: scale, silhouette, and materials should be approved in that preview first. The editor texture importer configures the tiled HQ maps and imports `NileWorld/UI` PNGs as sprites with alpha. Unity creates its normal `.meta` files when it imports the assets.

## Regenerate

Requires Python 3, Pillow, and NumPy. In this workspace, dependencies are installed in the local `.venv`:

```sh
# Rebuild only the first milestone, leaving river and rock assets untouched.
.venv/bin/python Tools/generate_nile_world_assets.py --terrain-only --texture-size 4096

# Build or update the bespoke headquarters model and its surface maps.
.venv/bin/python Tools/generate_offering_hall.py

# Build the remaining 13 city buildings from the art prompt.
.venv/bin/python Tools/generate_city_buildings.py

# Build the prompt's hero, troop, enemy, boss and resource-icon OBJ prototypes.
.venv/bin/python Tools/generate_characters_and_icons.py

# Build UI frames/panel/button/logo and render resource OBJ models as transparent sprites.
.venv/bin/python Tools/generate_ui_art.py
.venv/bin/python Tools/render_resource_icons.py

# Export all generated OBJ/MTL models as textured GLB 2.0 files.
.venv/bin/python Tools/export_obj_models_glb.py

# Check OBJ/MTL references, GLB structure/geometry/embedded PNGs, repeated-texture seams, and UI alpha.
.venv/bin/python Tools/validate_nile_world_assets.py

# Rebuild the deterministic artist handoff inventory and file hashes.
.venv/bin/python Tools/create_nile_world_manifest.py

# Optional geometry/material sanity previews (not Unity/PBR renders).
.venv/bin/python Tools/render_offering_hall_preview.py
.venv/bin/python Tools/render_city_buildings_review.py
.venv/bin/python Tools/render_character_models_review.py

# Rebuild the full Nile world asset set when intentionally updating all of it.
.venv/bin/python Tools/generate_nile_world_assets.py
```

Art workflow status: the first concept-image step is done for the headquarters. All 47 static OBJ prototypes also have self-contained textured GLB 2.0 exports under `ArtExports/GLB/`, generated by `export_obj_models_glb.py` with normals, UVs, and tangent bases for normal mapping. The exporter omits 15,220 zero-area source triangles, leaving 284,128 renderable triangles in GLB (OBJ sources remain unchanged). The GLBs pass both the local asset regression checks and Khronos glTF Validator (zero errors and warnings); they are still hand-authored procedural meshes, not Image-to-3D conversions, FBX exports, or rigged characters. The prompt's image conversion and character-rig steps require external services such as Meshy/Tripo/Hunyuan3D and Mixamo, which are not available from this workspace. Review the silhouette/materials in Unity before wiring any model into gameplay. Use **Tools → Guardians of the Nile → Create Offering Hall Preview**, **Review All City Buildings**, or **Review Heroes, Troops, Enemies and Resource Icons**. Save each scene separately; none edits `Main.unity`.

The generator is deterministic (fixed seed). Open the project in Unity 2022.3.20f1 to import and inspect the OBJ meshes, texture importer settings, shader compilation, and final scene composition. The workspace generation step itself does not substitute for an Editor/play-mode validation.
