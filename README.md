# KokoroNui

*Stitching hearts into characters.*

KokoroNui is a C# and .NET 10 toolkit for turning a 2D portrait into an animated INP1 puppet. Its first character is **Oriha Tsuzurime**, a bookbinder. The command-line tool separates her portrait into layers, fills in hidden details, builds meshes, and binds them to controls for expressions and movement. [PaperDoll.WebGL](https://github.com/tingwei628/PaperDoll.WebGL) renders the puppet in a browser, with PaperDoll.Core handling animation and physics.

## How a blink works

The eyelid moves over the iris as the eye closes. A mask keeps the iris inside the visible part of the eye.

```mermaid
flowchart LR
    A["Source portrait"] --> B["Eyelid and lashes"]
    A --> C["Iris"]
    A --> D["Eye white"]
    B --> E["Deform the lid"]
    C --> F["Mask the iris"]
    D --> F
    E --> G["Blink in WebGL"]
    F --> G
    classDef art fill:#fff1e6,stroke:#bd6880,color:#412439
    classDef layer fill:#f3edff,stroke:#8872c0,color:#332449
    classDef rig fill:#def6f2,stroke:#20877e,color:#124843
    class A,G art
    class B,C,D layer
    class E,F rig
```

## Try it without character artwork

Oriha’s artwork and model are private. You can build the CLI, generate a small test model, and verify the browser renderer using the public repositories alone.

### Prerequisites

The tested environment is Windows x64 with the .NET 10 SDK (10.0.405), PowerShell, and desktop Chrome.

1. Check out [PaperDoll.WebGL](https://github.com/tingwei628/PaperDoll.WebGL) alongside KokoroNui. The build expects `../PaperDoll.WebGL/src/PaperDoll.Core`.
2. In the PaperDoll.WebGL directory, run `./scripts/webgl.ps1` to build the viewer in `artifacts/webgl`. For optional camera tracking, [prepare the tracking model](https://github.com/tingwei628/PaperDoll.WebGL/blob/78f95cf68eab23de100df7fd87929d94bd178ec4/docs/camera.md) before building the viewer.
3. Return to the KokoroNui repository root for the commands below.

For a different directory layout, set the MSBuild property `PaperDollRoot` to the PaperDoll.WebGL checkout and the environment variable `PAPERDOLL_VIEWER` to the published viewer directory. Use absolute paths.

### Build and verify

If you use the .NET 10 SDK installed inside PaperDoll.WebGL, select it for this PowerShell session first.

```powershell
$env:DOTNET_ROOT = (Resolve-Path ../PaperDoll.WebGL/.libraries/dotnet).Path
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:RestoreSources = "https://api.nuget.org/v3/index.json"
```

Build the CLI and run the tests that work without private assets.

```powershell
dotnet build -c Release
dotnet publish src/KokoroNui.Cli -c Release -o artifacts/app
$cli = ".\artifacts\app\KokoroNui.Cli.exe"
& $cli probe artifacts/probe.inp
& $cli validate artifacts/probe.inp
dotnet test -c Release --no-build --filter "Category!=Portrait"
```

Validation should print `KokoroNui probe / 2 nodes / 0 parameters`. The browser test opens Chrome and checks the rendered colors and transparency.

## Build Oriha

This section requires authorized access to Oriha’s original 1024 × 1536 portrait. The layer boundaries, landmarks, and rig are specific to this artwork. A different portrait needs its own separation and rigging rules.

**The `build` command overwrites generated files.** If you have edited layers in `filled/`, back them up and follow the [update workflow](docs/model-pipeline.md) to preserve your edits.

```powershell
$cli = ".\artifacts\app\KokoroNui.Cli.exe"
& $cli build assets/characters/oriha/original.png artifacts/oriha
& $cli validate artifacts/oriha/Oriha.inp
dotnet test -c Release --no-build --logger "trx;LogFileName=release.trx" --results-directory artifacts/tests
```

The finished model contains 30 textures, 15 parameters, five animation clips, and a physics pendulum that drives hair and accessory movement.

## Preview a model

If you already have the published CLI and Oriha’s model, start the local viewer from the repository root.

```powershell
.\artifacts\app\KokoroNui.Cli.exe serve artifacts/oriha/Oriha.inp
```

Open [the local viewer](http://127.0.0.1:5093/). The server listens only on `127.0.0.1`. You can also serve `artifacts/probe.inp` to check the renderer without Oriha.

| Control | What it does |
| --- | --- |
| Animation | **Idle** loops on startup. Choose **Blink**, **Smile**, **Surprise**, or **Turn** and use **Play** or **Pause**. |
| Drag gaze | Move the eyes. Using this control or a parameter slider stops playback. |
| Canvas | Drag to pan and scroll to zoom. |
| Reset | Return to the default pose. |
| Physics | Turn it off to adjust **Sway** manually. |

The footer shows frame rate and frame time. Recent PaperDoll viewers include a gaze control. With older versions such as [b0b20df](https://github.com/tingwei628/PaperDoll.WebGL/tree/b0b20df4d488f4cfdc5452573e1141a361da0a27), KokoroNui provides a Blazor control.

## Scope and licensing

An AI assistant helped create the artwork, reference sheets, masks, landmarks, and keyforms. The CLI reproduces the authored steps locally. Building and playing the puppet requires no AI service, model weights, or API key. Optional camera tracking uses a separate local face model.

The [MIT license](LICENSE) covers the code. Character artwork, models, and screenshots are governed by the [asset policy](assets/LICENSE.md). See the [third-party notices](THIRD-PARTY-NOTICES.md) for dependency licenses.

## Documentation

- [Architecture and compatibility](docs/architecture.md)
- [Character design and originality review](docs/character-design.md) (Traditional Chinese)
- [Model pipeline and file formats](docs/model-pipeline.md) (Traditional Chinese)
- [Validation results and known limitations](docs/validation.md) (Traditional Chinese)
