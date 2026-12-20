using Microsoft.Playwright;
using SkiaSharp;

namespace KokoroNui.Tests;

public class VisualTests
{
    static readonly string Dir = Path.Combine(Viewer.FindRepo(), "artifacts", "oriha");
    static readonly string Shots = Path.Combine(Dir, "shots");

    [PortraitFact]
    [Trait("Category", "Portrait")]
    public async Task PoseGallery()
    {
        var model = File.ReadAllBytes(Path.Combine(Dir, "Oriha.inp"));
        await using var host = Viewer.Create(model, 0);
        await host.StartAsync();
        using var pw = await Playwright.CreateAsync();
        await using var browser = await pw.Chromium.LaunchAsync(new() { Channel = "chrome", Args = ["--enable-unsafe-swiftshader"] });
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1330, Height = 1220 } });
        await VerifyPoses(page, Environment.GetEnvironmentVariable("KOKORONUI_TEST_PUBLISHED") == "1"
            ? "http://127.0.0.1:5093/" : host.Urls.Single(), Shots);
    }

    internal static async Task VerifyPoses(IPage page, string url, string shots)
    {
        Directory.CreateDirectory(shots);
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        page.Console += (_, msg) => { if (msg.Type == "error") errors.Add(msg.Text); };
        page.Response += (_, res) => { if (res.Status >= 400) errors.Add($"{res.Status} {res.Url}"); };
        // Pause before navigation so no real-time animation loop is already in flight.
        await page.Clock.InstallAsync();
        await page.Clock.PauseAtAsync(DateTime.UtcNow.AddMinutes(1));
        await page.GotoAsync(url);
        await Assertions.Expect(page.Locator("#name")).ToContainTextAsync("Oriha", new() { Timeout = 15000 });
        await page.Clock.RunForAsync(640);
        await Assertions.Expect(page.Locator("#metrics")).ToContainTextAsync("FPS");
        Assert.Empty(await page.Locator("#notice").InnerTextAsync());
        Assert.Empty(await page.Locator("#issues").InnerTextAsync());
        Assert.Equal(15, await page.Locator("#parameters input").CountAsync());
        var gaze = page.Locator("#gaze");
        await gaze.WaitForAsync(new() { Timeout = 8000 });
        await Assertions.Expect(gaze).ToHaveCountAsync(1);
        await page.ScreenshotAsync(new() { Path = Path.Combine(shots, "viewer.png") });
        await page.Locator("#reset").ClickAsync();
        await page.Locator("#physics").UncheckAsync();
        await gaze.ScrollIntoViewIfNeededAsync();
        var bounds = await gaze.BoundingBoxAsync();
        Assert.NotNull(bounds);
        // The WebGL pad measures from its outer edge, including the border.
        await page.Mouse.ClickAsync(bounds.X + bounds.Width * .75f, bounds.Y + bounds.Height * .5f);
        await page.WaitForTimeoutAsync(600);
        Assert.True(errors.Count == 0, string.Join("\n", errors));
        await Assertions.Expect(page.GetByLabel("EyeLookX", new() { Exact = true })).ToHaveValueAsync("0.5");
        await page.Locator("#reset").ClickAsync();
        var canvas = page.Locator("canvas");
        var names = new List<string>();
        async Task Capture(string name)
        {
            await page.Clock.RunForAsync(32);
            names.Add(name);
            await canvas.ScreenshotAsync(new() { Path = Path.Combine(shots, name + ".png") });
            Assert.Empty(await page.Locator("#notice").InnerTextAsync());
        }
        async Task Pose(string name, params (string, string)[] values)
        {
            await page.Locator("#reset").ClickAsync();
            foreach (var (param, value) in values) await page.GetByLabel(param, new() { Exact = true }).FillAsync(value);
            await Capture(name);
        }
        await Pose("neutral");
        await Pose("blink", ("EyeOpenLeft", "0"), ("EyeOpenRight", "0"));
        await Pose("look-left", ("EyeLookX", "-1"));
        await Pose("look-right", ("EyeLookX", "1"));
        await Pose("look-up", ("EyeLookY", "-1"));
        await Pose("look-down", ("EyeLookY", "1"));
        await Pose("mouth", ("MouthOpen", "1"));
        await Pose("smile", ("MouthSmile", "1"), ("MouthOpen", "0.48"));
        await Pose("surprise", ("MouthOpen", "1"), ("MouthSmile", "-1"), ("BrowLeft", "1"), ("BrowRight", "1"));
        await Pose("left", ("HeadAngleX", "-1"));
        await Pose("right", ("HeadAngleX", "1"));
        await Pose("up", ("HeadAngleY", "-1"));
        await Pose("down", ("HeadAngleY", "1"));
        await Pose("tilt", ("HeadAngleZ", "1"));
        await Pose("extreme", ("HeadAngleX", "1"), ("HeadAngleY", "1"), ("HeadAngleZ", "-1"),
            ("MouthOpen", "1"), ("MouthSmile", "1"), ("EyeOpenRight", "0"), ("EyeLookY", "-1"), ("Sway", "1"), ("Breath", "1"));
        await Pose("half", ("EyeOpenLeft", "0.5"), ("EyeOpenRight", "0.5"), ("MouthOpen", "0.5"));
        await Pose("sway", ("Sway", "-1"));
        await page.Locator("#reset").ClickAsync();
        // Establish a paused frame boundary before measuring both runs of Turn.
        await page.Clock.RunForAsync(32);
        async Task PlayTurn()
        {
            var play = page.Locator("#play");
            await Assertions.Expect(play).ToHaveTextAsync("Play");
            await play.ClickAsync();
            await Assertions.Expect(play).ToHaveTextAsync("Pause");
            await page.Clock.RunForAsync(1152);
            Assert.Empty(await page.Locator("#notice").InnerTextAsync());
            Assert.NotEqual("0.00 s", await page.Locator("#elapsed").InnerTextAsync());
            await play.ClickAsync();
            Assert.NotEqual("0.00 s", await page.Locator("#elapsed").InnerTextAsync());
        }
        await page.Locator("#physics").CheckAsync();
        await page.Locator("#animation").SelectOptionAsync("Turn");
        await PlayTurn();
        await Capture("physics");
        await page.Locator("#physics").UncheckAsync();
        await page.Locator("#reset").ClickAsync();
        await PlayTurn();
        await canvas.ScreenshotAsync(new() { Path = Path.Combine(shots, "physics-off.png") });
        await page.Clock.ResumeAsync();
        using var on = Images.Read(Path.Combine(shots, "physics.png"));
        using var off = Images.Read(Path.Combine(shots, "physics-off.png"));
        int changed = 0;
        for (int y = 600; y < 710; y++)
            for (int x = 320; x < 695; x++)
                if (Math.Abs(on.GetPixel(x, y).Green - off.GetPixel(x, y).Green) > 20) changed++;
        Assert.True(changed > 50, $"Pendulum changed {changed} pixels");
        Assert.Empty(errors);
        Gallery(shots, names.Where(n => n != "look-up" && n != "look-down").ToList());
        CheckPixels(shots);
    }

    static void CheckPixels(string shots)
    {
        using var neutral = Images.Read(Path.Combine(shots, "neutral.png"));
        int Delta(string name, int x, int y, int w, int h)
        {
            using var pose = Images.Read(Path.Combine(shots, name + ".png"));
            int changed = 0;
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                {
                    var a = neutral.GetPixel(i, j);
                    var b = pose.GetPixel(i, j);
                    if (Math.Abs(a.Red - b.Red) + Math.Abs(a.Green - b.Green) + Math.Abs(a.Blue - b.Blue) > 70) changed++;
                }
            return changed;
        }
        Assert.True(Delta("blink", 400, 385, 210, 70) > 1800);
        Assert.True(Delta("look-up", 400, 385, 210, 70) > 600);
        Assert.True(Delta("look-down", 400, 385, 210, 70) > 600);
        Assert.True(Delta("mouth", 466, 474, 82, 57) > 600);
        foreach (var side in new[] { "left", "right" })
        {
            Assert.True(Delta("look-" + side, 400, 385, 210, 70) > 600);
            Assert.True(Delta(side, 400, 385, 210, 70) > 1500);
        }
        Assert.True(Delta("sway", 335, 576, 350, 145) > 500);
        Assert.True(Delta("physics", 310, 180, 400, 490) > 3000);
    }

    static void Gallery(string shots, List<string> names)
    {
        using var sheet = Images.Blank(4 * 380, 4 * 321);
        using var canvas = new SKCanvas(sheet);
        canvas.Clear(SKColors.AliceBlue);
        using var font = new SKFont(SKTypeface.Default, 16);
        using var paint = new SKPaint { Color = SKColors.DarkSlateBlue, IsAntialias = true };
        for (int i = 0; i < names.Count; i++)
        {
            using var img = Images.Read(Path.Combine(shots, names[i] + ".png"));
            int x = i % 4 * 380, y = i / 4 * 321;
            canvas.DrawBitmap(img, new SKRect(315, 265, 695, 561), new SKRect(x, y, x + 380, y + 296));
            canvas.DrawText(names[i], x + 10, y + 314, SKTextAlign.Left, font, paint);
        }
        Images.Save(sheet, Path.Combine(shots, "faces.png"));
    }
}
