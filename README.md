# KokoroNui

## How to use

1. Open the [live demo](https://kokoronui.twdev.xyz/).
2. Use **Animation** and **Play** to try a clip, or adjust the parameter sliders. Drag the canvas to pan, scroll to zoom, and use **Reset** to restore the starting pose.
3. Click **Start camera** and allow camera access to try face tracking on a supported model. Click **Stop camera** when finished.
4. Click **Open model** to load another compatible INP1 file.

For local use, check out [PaperDoll.WebGL](https://github.com/tingwei628/PaperDoll.WebGL) next to KokoroNui and run `./scripts/webgl.ps1` from that checkout to build the viewer. From the KokoroNui repository root, run the commands below to generate and preview a small test model.

```powershell
dotnet run --project src/KokoroNui.Cli --no-launch-profile -- probe artifacts/probe.inp
dotnet run --project src/KokoroNui.Cli --no-launch-profile -- serve artifacts/probe.inp
```

Open the viewer in Chrome at [http://127.0.0.1:5093/](http://127.0.0.1:5093/).

## What the files do

| File | Purpose |
| --- | --- |
| `src/KokoroNui.Cli/Program.cs` | Parses command-line arguments and runs the requested command. |
| `src/KokoroNui.Cli/Pipeline.cs` | Runs the layer, mesh, rig, and export stages. |
| `src/KokoroNui.Cli/Oriha.cs` | Defines Oriha's layer layout and landmarks. |
| `src/KokoroNui.Cli/Separation.cs` | Extracts visible layers from the portrait. |
| `src/KokoroNui.Cli/Underpaint.cs` | Fills hidden areas exposed by motion. |
| `src/KokoroNui.Cli/Layers.cs` | Defines layer metadata and image helpers. |
| `src/KokoroNui.Cli/Mesh.cs` | Builds and caches deformable meshes. |
| `src/KokoroNui.Cli/Rig.cs` | Defines parameters, bindings, and deformation keyforms. |
| `src/KokoroNui.Cli/Clips.cs` | Defines and samples animation clips. |
| `src/KokoroNui.Cli/Inp.cs` | Packages and validates INP1 models and creates the test model. |
| `src/KokoroNui.Cli/Viewer.cs` | Serves the local model and the PaperDoll viewer. |
| `src/KokoroNui.Cli/HostPage.razor` | Embeds the viewer and adds the fallback gaze pad when needed. |
| `src/KokoroNui.Cli/GazePad.razor` | Provides gaze control for older viewers. |
| [`docs/architecture.md`](docs/architecture.md) | Explains the architecture and supported model format. |
| [`docs/character-design.md`](docs/character-design.md) | Records Oriha's design and artwork provenance. |
| [`docs/model-pipeline.md`](docs/model-pipeline.md) | Explains the authoring commands and generated files. |
| [`docs/security-review.md`](docs/security-review.md) | Records model loading limits and security tests. |
| [`docs/validation.md`](docs/validation.md) | Records rendering tests and known limitations. |

<details>
<summary>Project, test, and repository files</summary>

| File | Purpose |
| --- | --- |
| `KokoroNui.slnx` | Groups the CLI and test projects. |
| `global.json` | Selects the .NET SDK. |
| `src/KokoroNui.Cli/KokoroNui.Cli.csproj` | Configures the CLI and its dependencies. |
| `tests/KokoroNui.Tests/KokoroNui.Tests.csproj` | Configures the xUnit and Playwright tests. |
| `tests/KokoroNui.Tests/CommandTests.cs` | Checks command-line behavior. |
| `tests/KokoroNui.Tests/MeshTests.cs` | Checks mesh coverage. |
| `tests/KokoroNui.Tests/PortraitTests.cs` | Checks character assets, rigging, animation, and physics. |
| `tests/KokoroNui.Tests/ProbeTests.cs` | Checks INP1 validation, alpha handling, and test-model rendering. |
| `tests/KokoroNui.Tests/VisualTests.cs` | Compares fixed poses and playback in Chrome. |
| `.gitattributes` and `.gitignore` | Define Git file handling and exclude local assets and build output. |
| `AGENTS.md` | Records repository work and validation guidelines. |
| [`LICENSE`](LICENSE), [`assets/LICENSE.md`](assets/LICENSE.md), and [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) | Cover the code license, character asset terms, and dependency notices. |
| `README.md` and `docs/images/viewer.png` | Provide this guide and the viewer screenshot. |

</details>

## Customize your own .inp

- **Edit an existing model.** Open the editable puppet project in an INP1-compatible editor, such as Inochi Creator 0.8. Adjust the textures, meshes, parameters, or animation keyforms, then export an INP1 `.inp` file and load it with **Open model**.
- **Start from your own portrait.** Adapt the cut paths and landmarks in `Oriha.cs` and `Separation.cs`, fill hidden areas in `Underpaint.cs`, and define your rig and clips in `Rig.cs` and `Clips.cs`. Run `build ORIGINAL.png DIR` with the adapted CLI. After hand-editing generated layers in `filled/`, run `update DIR` to rebuild while keeping those edits. [Authoring and export workflow](docs/model-pipeline.md)

## Build

With the .NET 10 SDK and a sibling PaperDoll.WebGL checkout, run `dotnet build -c Release` from the KokoroNui repository root.

## Screenshot

KokoroNui's local viewer running PaperDoll.WebGL's Mochi sample under BSD-2-Clause. [Sample attribution](https://github.com/tingwei628/PaperDoll.WebGL/blob/c12a8893c7116b8e12f144194232bba07263feaa/docs/attribution.md#webgl-sample) · [License](https://github.com/tingwei628/PaperDoll.WebGL/blob/c12a8893c7116b8e12f144194232bba07263feaa/LICENSE.md)

![KokoroNui in Chrome with the Mochi model, animation controls, and parameter sliders](docs/images/viewer.png)
