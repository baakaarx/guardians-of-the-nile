# Nile Delta world assets

`generate_nile_world_assets.py` creates the OBJ meshes and procedural textures consumed by `NileWorldSurface`:

- `Assets/Resources/NileWorld/Models/SaharaDelta.obj` — sculpted 120 × 110 Unity-unit sandy delta with wind-shaped ridges, a flatter settlement footprint, and a broad eroded river valley (about 58k vertices / 115k triangles).
- `Assets/Resources/NileWorld/Models/BlueNileChannel.obj` — 80-unit winding, 5–7-unit-wide river surface with downstream UVs.
- `Assets/Resources/NileWorld/Models/NileBoulderScatter.obj` — 96 seeded, low-poly sandstone outcrops, placed clear of the settlement and channel.
- `Assets/Resources/NileWorld/Textures/` — generated 4K seamless sand albedo and restrained grain/ripple normal map, plus the existing boulder albedo.

The C# world builder loads these from `Resources`, assigns the textures and the `Nile/Flowing Blue Nile` shader, and is called from `AncientNileDefense.BuildScene()`. The editor texture importer marks the generated normal map as a normal map on import. Unity creates its normal `.meta` files when it imports the assets.

## Regenerate

Requires Python 3, Pillow, and NumPy. In this workspace, dependencies are installed in the local `.venv`:

```sh
# Rebuild only the first milestone, leaving river and rock assets untouched.
.venv/bin/python Tools/generate_nile_world_assets.py --terrain-only --texture-size 4096

# Rebuild the full Nile world asset set when intentionally updating all of it.
.venv/bin/python Tools/generate_nile_world_assets.py
```

The generator is deterministic (fixed seed). Open the project in Unity 2022.3.20f1 to import and inspect the OBJ meshes, texture importer settings, shader compilation, and final scene composition. The workspace generation step itself does not substitute for an Editor/play-mode validation.
