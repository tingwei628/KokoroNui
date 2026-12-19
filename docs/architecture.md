# Authoring and playback

KokoroNui targets .NET 10, with a small CLI and a separate xUnit project. System.Text.Json writes UTF-8, System.Numerics handles coordinates. SkiaSharp 3.119.1 supplies CPU path rasterization and PNG codecs on Windows x64. A regular grid can follow alpha occupancy without triangulation libraries. OpenCvSharp, ONNX Runtime and Triangle.NET would add dependencies without solving a current need. No weights. Microsoft.Playwright 1.55.0 controls installed Chrome.

## Compatibility notes

Reviewed [Inochi2D v0.8.7](https://github.com/Inochi2D/inochi2d/tree/e2235f6f29688d4013a0eec116a37ec8af8f1fb5/source/inochi2d) README, fmt/binfmt.d, fmt/package.d, core/param and [PaperDoll.WebGL b0b20df](https://github.com/tingwei628/PaperDoll.WebGL/tree/b0b20df4d488f4cfdc5452573e1141a361da0a27) docs/design/format, docs/webgl-poc, Core Format/InpContainer, PuppetReader, Textures, Evaluation/BindingEvaluator, Physics, PuppetRenderer and viewer.mjs. The fork's Core is the runtime under test.

- INP1 is TRNSRTS plus NUL, a sized JSON block, TEX_SECT, count, then length, encoding byte and payload per image. Lengths and counts are big-endian uint32. Optional EXT_SECT omitted. PNG stored top-down with premultiplied RGBA. Preserve straight alpha for editable PNGs.
- Root Node contains a tree. Transforms inherit, rotations use radians, coordinates are pixels with +Y down. Larger zsort draws earlier. A Part maps flat XY pairs to UV pairs and ushort triangles. Texture indices start at zero. Mask sources feed stencil inclusion or exclusion. Composite isolates draws in an offscreen buffer.
- Parameter bounds and defaults are physical values. Normalized axis_points address values[x][y], with a list of [dx,dy] for each deform keyform. Core interpolates and adds offsets. Opacity multiplies. Animation lanes target parameter UUID and axis, keyframes in frames, timestep in seconds. SimplePhysics drives parameters from the moving anchor.
- WebGL 2 requires stencil and loopback or HTTPS. Supported subset includes normal premultiplied blending, masks, nested composites and PNG/TGA. No INP2, BC7, emission/lighting, automation or parameter chaining. DestinationIn on Composite is rejected. The demo hosts the original published viewer with a local model route. No engine source changes or renderer copy.
- The probe has a dark upper left corner and half-transparent coral elsewhere. It verifies orientation, pixel storage and a real Chrome draw. It is never used as character art.
