# Oriha authoring pipeline

Oriha's source files live in `assets/characters/oriha/`. The pipeline keeps the original portrait and design sheet intact. The CLI expects the specific 1024 × 1536 front-facing PNG, with the origin at the upper-left corner. Left and right refer to the viewer's perspective. Another portrait of the same size still needs its own cut paths, painted fills, and rig.

## Stages

Run the commands from the repository root. `DIR` is a separate output directory. Project validation uses `artifacts/oriha` by default.

| Command | Inputs and outputs |
| --- | --- |
| `import ORIGINAL DIR` | Separates the portrait using paths, color checks, and samples along the eye edges in `Oriha.cs`. Writes `raw/*.png`, `raw.json`, and `raw.png`. |
| `inpaint ORIGINAL DIR` | Resamples the original portrait and fills hidden portions of the forehead, face, ears, neck, clothing, hair, eye whites, and irises. It also draws the inner mouth, teeth, and tongue. Writes `filled/*.png`, `manifest.json`, `landmarks.json`, and `compose.png`. |
| `compose DIR` | Reassembles a rest-pose reference with open eyes and a closed mouth from the manifest and filled layers. It applies the iris masks. |
| `mesh DIR` | Selects grid spacing from 7 to 44 pixels by layer type, drops fully transparent cells, and shares vertices. Writes `mesh/*.json` and `mesh.png`. Teal lines show triangle edges, purple points show vertices, and gold traces the alpha outline. |
| `rig DIR` | Uses the manifest, meshes, and character-specific rules to write `rig.json` with static parameters for testing the bindings. |
| `animate DIR` | Rebuilds `rig.json` and adds animation and `SimplePhysics`. It includes the rig stage. |
| `export DIR` | Packs `rig.json` and premultiplied PNGs in manifest order. It writes `Oriha.inp` only after PaperDoll.Core reloads and validates the result. |
| `validate FILE` | Checks INP1 files produced by this tool. It requires complete keyforms, consistent triangle winding, and no Core load diagnostics. Files accepted by other editors can fall outside this subset. |
| `build ORIGINAL DIR` | Reruns import, inpaint, mesh, animate, and export. It overwrites generated files in `DIR`. Keep your only copy of hand edits elsewhere. |
| `update DIR` | Reruns compose, mesh, animate, and export using the edited `filled/` layers and manifest. This preserves the painted edits. |

## Editing and reuse

Editable textures are transparent PNGs. The manifest's `Position` and `Bounds` record their crops. `Pivot` is an absolute pixel coordinate on the original portrait. `ParentId` 2 denotes the body and 3 denotes the head. `DrawOrder` stacks layers in ascending order. The exporter negates that value to match the runtime's order. `Mask` identifies the source layer. The eye whites constrain the irises, and the inner mouth constrains the teeth and tongue. Pupils and highlights follow the irises. The lashes share a texture with the upper eyelids, and the shoulders and jacket share the torso texture. The original layer extraction omits the three newly painted mouth layers.

Keep the crop size when editing a single texture in `filled/`. If the crop changes, update the manifest as well. Use `update` to rebuild. The mesh cache keys off pixel data and layer metadata. The premultiplication cache uses the PNG's SHA-256. The pipeline leaves unchanged files in place and reruns composition, rigging, packing, and validation. When changing the meshing or encoding algorithm, bump the cache version or use a new output directory.

After editing only the animation in `rig.json`, run `export` directly. Running `animate` again replaces the edited rig. `landmarks.json` is a readable snapshot of hard-coded landmarks. Edit the source landmarks in `Oriha.cs`.

## Motion

`HeadAngleX` and `HeadAngleY` offset individual vertices at different depths for the eyes, nose, mouth, face, and hair. They also adjust the near and far silhouettes and the earrings' draw order. Rotation on the Z axis uses the neck pivot. The eye-opening controls bend the lash line down and compress the eye whites, then fade out the whites, irises, and lower lashes near full closure. `MouthOpen` moves the lip line and expands the inner mouth. `MouthSmile` shifts the corners and width. Breathing moves the shoulders and chest. A single pendulum attached to the head drives `Sway`. Position and distance determine its effect on the side locks, hair tips, earrings, and cravat. PaperDoll.Core handles evaluation, interpolation, animation, and physics.

## Artwork sources

Built-in image tools generated the portrait and reference sheet. An AI assistant used the portrait and rendered screenshots to author the cut paths, sample points, fill color curves, layer boundaries, facial depths, and motion ranges. The C# pipeline reproduces the pixel processing, meshes, keyforms, and export from those rules. Human art approval and commercial licensing status have yet to be established.
