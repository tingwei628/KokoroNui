# Third-party notices

Dependencies are restored from NuGet or used from the adjacent checkout. No third-party binaries are committed. Preserve their notices with any permitted distribution.

- [PaperDoll.Core and WebGL](https://github.com/tingwei628/PaperDoll.WebGL/blob/b0b20df4d488f4cfdc5452573e1141a361da0a27/LICENSE.md), BSD-2-Clause, © 2026 Rathinosk and contributors, including upstream notices and StbImageSharp 2.30.15 (public domain or MIT). Inochi2D 0.8.7 source used for format research only. The viewer serves the existing LICENSE.md, docs/attribution.md and licenses/ files. Keep this complete bundle together.
- NetWasm 0.17.1 host/runtime MIT with separate runtime notices. Its compiler and SDK have the NetWasm Community License 1.0. KokoroNui uses the published viewer and does not distribute these tools.
- [SkiaSharp](https://www.nuget.org/packages/SkiaSharp/3.119.1) and native Win32 assets 3.119.1 (MIT, Xamarin, Inc. and Microsoft Corporation). Keep native Skia notices and third-party licenses when packaging.
- Microsoft.AspNetCore.App 10 and the SDK-provided Blazor web assets (Microsoft.AspNetCore.App.Internal.Assets 10.0.16 on the verified machine), MIT, Microsoft Corporation. The viewer uses the framework Blazor client for its C# gaze control.
- Test only, xUnit 2.9.3 and xunit.runner.visualstudio 3.1.5 (Apache-2.0), Microsoft.NET.Test.Sdk 17.14.1 (MIT), [Microsoft.Playwright](https://github.com/microsoft/playwright-dotnet/blob/v1.55.0/LICENSE) 1.55.0 (MIT, Darío Kondratiuk) with bundled Playwright driver (Apache-2.0) and its notices. Uses the installed Chrome, not redistributed.
