# Model load safety in KokoroNui and PaperDoll.WebGL

This document records the limits of the browser model loader and the tests used to evaluate it.

## Limits and remaining risks

Measurements used four existing models, Oriha, Mochi, Aka, and Midori. Midori was the largest file at 20,585,829 bytes and had the largest JSON payload at 3,515,291 bytes. The samples used up to 81 texture slots and a maximum texture dimension of 2,785 pixels. Aka had the largest raw RGBA total at 91,422,548 bytes. The browser limits leave room above these measurements and support the PNG and RLE TGA formats present in the samples.

| Resource | Browser loader limit |
| --- | --- |
| File and JSON | 32 MiB file, 12 MiB JSON, JSON depth of 96, and 3 million tokens |
| Scene | 1,024 nodes, node depth of 32, 128 physics objects, and up to six nested composite levels |
| Textures | 128 slots, up to 4,096 pixels per side, and an estimated 112 MiB cap including WebGL alignment and padding |
| Meshes | 250,000 vertices and 1,000,000 indices in total. The loader checks each 16-bit index and verifies that coordinates are finite. |
| Animation and deformation | 128 animations, 4,096 tracks, and 100,000 keyframes. Parameter axes, binding cells, and deformation offsets have additional limits. |
| Overall | 192 MiB weighted input budget and a maximum canvas drawing-buffer dimension of 2,048 pixels |

JavaScript and C# both enforce file-read limits exported by C#. The loader reads local files and network downloads in chunks. Exceeding a limit, switching models, or leaving the page cancels the read. The loader discards stale results before passing them to WebAssembly. Before decoding a PNG, it calculates scanline lengths from the dimensions, color format, and Adam7 interlacing, then checks the decompressed stream. For TGA it checks the type and dimensions before decoding. The GPU upload is checked against the device's limits. The current model remains usable if a replacement fails to load.

The budget estimates input and allocation sizes. Peak memory use and per-frame cost vary by device, and the current and candidate models briefly coexist. GPU memory also depends on mipmaps, composite buffers, and the browser's driver. Devices with limited shared memory or depth support still need direct testing. Browser compatibility was verified only on Chromium. The review did not cover a full audit of the image-decoding dependencies.

**Recovery.** If a valid model exceeds a limit, record the rejected resource, model size, and device measurements before adjusting the specific limit. For a loading regression, compare the same model against the last validated viewer. The trusted desktop preview uses its existing loading path.

## Test evidence

- **Model validation.** C# tests cover valid PNGs, image dimensions, file-size limits, JSON depth, indices, and non-finite physics values. Chrome tests checked that malformed and oversized models are rejected. A simulated GPU initialization failure confirmed that the previous model remains visible and that a valid model can still be loaded afterward. KokoroNui's fixed poses cover eyelids, gaze direction, head turns, expressions, and physics.
- **PaperDoll desktop.** The regression suite recorded 497 passes, 120 skips, and one failure. Most skips resulted from missing optional or non-public samples. The failure occurred in the MonoGame DesktopGL test `FilterLeavesItemsOut` at line 187 of `RenderTests.cs`, consistent with PaperDoll's existing `docs/webgl-poc.md` record. Core, FNA, and MonoGame WindowsDX passed.
- **PaperDoll in Chrome.** The existing tests cover masks, deformation, animation, physics, model switching, resource counts, and WebGL context recovery. Aka and Midori passed fixed-pose rendering and visual comparison with FNA. The samples and captures stayed in local test directories.
