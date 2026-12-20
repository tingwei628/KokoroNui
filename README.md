# KokoroNui

![Oriha Tsuzurime in the live KokoroNui WebGL viewer](docs/images/oriha-live.jpg)

[Open the live demo](https://kokoronui.twdev.xyz/)

## How to use

1. Open the live demo, choose an animation, and click **Play**. Use the sliders to adjust the pose, drag the canvas to pan, and scroll to zoom.
2. Click **Start camera** to try face tracking on a supported model. Allow camera access when the browser prompts you.
3. Click **Open model** to load your own INP1 puppet.

For local use, check out [PaperDoll.WebGL](https://github.com/tingwei628/PaperDoll.WebGL) next to KokoroNui and run `./scripts/webgl.ps1` from the PaperDoll.WebGL checkout. From the KokoroNui root, generate and serve a small test model.

```powershell
dotnet run --project src/KokoroNui.Cli --no-launch-profile -- probe artifacts/probe.inp
dotnet run --project src/KokoroNui.Cli --no-launch-profile -- serve artifacts/probe.inp
```

Open [the local viewer](http://127.0.0.1:5093/) in Chrome.

## Customize your own .inp

If you have an editable puppet project, adjust the layers, rig, or animation in an INP1-compatible editor such as Inochi Creator 0.8. Export an INP1 `.inp` file and load it with **Open model**.

To build a new puppet from your own portrait with KokoroNui, adapt these files to match your artwork.

| File | What to customize |
| --- | --- |
| [`Oriha.cs`](src/KokoroNui.Cli/Oriha.cs) | Set the portrait landmarks and layer layout. |
| [`Separation.cs`](src/KokoroNui.Cli/Separation.cs) | Adjust the cut paths, colors, and sampling points used to extract visible parts. |
| [`Underpaint.cs`](src/KokoroNui.Cli/Underpaint.cs) | Fill areas that become visible when the eyes, mouth, hair, or body move. |
| [`Rig.cs`](src/KokoroNui.Cli/Rig.cs) | Define the parameters, bindings, and deformation keyforms. |
| [`Clips.cs`](src/KokoroNui.Cli/Clips.cs) | Create or adjust the animation clips. |

Run `build ORIGINAL.png DIR` with the adapted CLI to generate the model. Use `update DIR` after editing the generated `filled/` layers to preserve those edits. [Authoring and export workflow](docs/model-pipeline.md)

## Build

With .NET 10 and a sibling PaperDoll.WebGL checkout, run `dotnet build -c Release` from the KokoroNui root.
