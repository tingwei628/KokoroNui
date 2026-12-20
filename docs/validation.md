# Validation report

Validation ran on December 20, 2026, on Windows x64 with the neighboring PaperDoll.WebGL checkout at `b0b20df`, .NET SDK 10.0.405, desktop Chrome, and Microsoft.Playwright 1.55.0. C# drove headless Chrome with SwiftShader available. The run did not measure performance on a physical GTX 1650. [Build and test instructions](../README.md)

## Results and evidence

| Check | Result |
| --- | --- |
| Release CLI and tests | The build reported zero warnings and zero errors. All 12 tests passed, with no failures or skips. The run recorded results in `artifacts/tests/release.trx`. |
| Published CLI | `PoseGallery` passed against the live viewer at `127.0.0.1:5093`. The run recorded results in `artifacts/tests/live.trx`. |
| Minimal probe | Core read RGBA `(120, 40, 20, 128)` from a 50% alpha swatch. Chrome drew a dark green upper-left corner and translucent coral elsewhere. The tool rejected invalid headers, truncated files, and empty scenes. |
| Artwork and mesh | The pipeline produced 27 raw slices, 30 finished layers, and 6,400 triangles. Checks covered transparency, bounds, reconstruction error, coverage of all nontransparent pixels, UV back-projection, duplicated directed edges, indices, and triangle winding. |
| INP1 | The model was 2,799,611 bytes with 34 nodes, 30 textures, 15 parameters, five animation clips, and one `SimplePhysics` object. Core reported no load diagnostics. |
| Rebuild | A rebuild in a fresh directory and an `update` produced byte-identical results. Editing a single iris changed the model while preserving the `Face` mesh file's modification time. |
| Deformation and physics | Checks covered interpolation midpoints, differences between nose and silhouette displacement, masks, and single-eye closure. The run checked 64 extreme parameter combinations, stepped `Idle` 1,200 times at 1/60 second, and sampled the animation every six frames. No reversed triangles or non-finite triangle coordinates appeared in those samples. |
| Browser rendering | Checks covered model loading, 15 controls, a click on the gaze pad, playback and pause, error messages, pixel changes around the eyes and mouth, and hair movement. The Playwright clock ran `Turn` twice for 1,152 ms each time to compare the hair region with physics enabled and disabled. |

The `Oriha.inp` file from this run had SHA-256 `6709E22BDD5153D71E2D355308FFB997F75856CC141A3C1CE42C9973FE640C67`. The hash applies to the inputs and tool versions from this run.

## Reproduce the tests

Before the merge, all 12 tests passed against the PaperDoll.WebGL viewers at both `b0b20df` and `78f95cf`. The latter includes its own gaze control. KokoroNui supplies a Blazor gaze pad for the older viewer. Tests confirmed that only one gaze control appeared and that clicking 75% of the way across it set `EyeLookX` to 0.5. To start both runs of the turn animation at the same time, the tests pause the browser clock before loading the page and check playback time when playing and pausing. If `PAPERDOLL_VIEWER` points to a directory with the tracking model, the tests check the media type and content length of its HTTP response. They leave the physical camera off.

Build the model using the README before you run `dotnet test`. The test runner marks the `Portrait` tests as skipped when the private portrait is unavailable. To test a published CLI instance that is already running locally, set `$env:KOKORONUI_TEST_PUBLISHED="1"` in PowerShell and run `dotnet test -c Release --no-build --filter FullyQualifiedName~VisualTests`. With the variable unset, the tests start a temporary local server on a random port. The fixed inputs are in [VisualTests.cs](../tests/KokoroNui.Tests/VisualTests.cs).

The headless browser writes native screenshots under `artifacts/oriha/shots/` during the tests. `viewer.png` shows the full page and `faces.png` combines 16 face crops. Individual canvas captures cover neutral, blink, half-closed eyes, gaze left/right/up/down, open mouth, smile, surprise, head turns left/right/up/down, tilt, an extreme pose, sway, and physics on and off. The reported FPS is the value shown at capture time.

## Iteration notes

| Symptom | Cause and fix | Verification and remaining issues |
| --- | --- | --- |
| The right iris lost its texture | Horizontal mirroring during a fill affected subsequent layers. Each underpaint pass now saves and restores canvas state. | Reassembled images and left/right gaze captures showed highlights in both eyes. A slight color difference remained at the iris edge during extreme side glances. |
| Closed eyes left a visible trace, and turning the head revealed gaps at the shoulders and hair | Cutting only visible pixels left gaps where motion exposed previously hidden areas. The fix removed lash traces from the skin underpaint, extended fills at the shoulders and hair seams, and used outline and connected-component filtering to remove stray pixels from overcropped side locks. | Comparing `artifacts/review-v1` with the later captures showed that the lids covered the eye whites and the larger gaps were filled. Small seams remained at extreme poses near the hairline, outer eye corners, ears, and neck. |
| `Sway` stayed at its previous value after disabling physics | Checks of `PuppetInstance.PhysicsEnabled` confirmed that disabling the driver retains its last value. The tests check both freezing the value and resetting it from the host. | The fixed-step and browser toggle tests passed. A single pendulum makes the hair and cravat move in phase. |
| The gaze control did not respond | The Razor SDK did not provide the framework script. The project switched to the Web SDK and added a MIME mapping for `.type-symbols`. When the published app was started from the repository root, the script response was empty. Using the executable directory as the content root resolved this. The gaze pad appears after the connection is ready. | The published script response contained 200,648 bytes, and clicking in Chrome set `EyeLookX` to 0.5. The gaze pad depends on local Blazor Server. The model can load independently. |

## Limitations

Oriha is a front-facing 2.5D bust with a limited range of head angles. The model lacks full profile and rear-view animation. Mouth movement uses continuous opening and corner controls with limited expression shaping and no phoneme rig. Hidden areas are painted only as far as needed for supported motion. Isolating those layers can reveal simplified fills.

An AI assistant reviewed rendered poses and compared selected pixel regions. That work did not cover every parameter combination, every possible self-intersection, long-running stability, or how natural the character appears in motion. Other browsers, mobile devices, and round-tripping through Inochi Creator were outside the validation scope. Human art approval, commercial licensing, and a comprehensive similarity review remain open.
