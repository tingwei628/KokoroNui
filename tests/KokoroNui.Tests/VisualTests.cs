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
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        page.Console += (_, msg) => { if (msg.Type == "error") errors.Add(msg.Text); };
        page.Response += (_, res) => { if (res.Status >= 400) errors.Add($"{res.Status} {res.Url}"); };
        await page.Clock.InstallAsync();
        await page.GotoAsync(Environment.GetEnvironmentVariable("KOKORONUI_TEST_PUBLISHED") == "1"
            ? "http://127.0.0.1:5093/" : host.Urls.Single());
        await Task.WhenAny(page.Locator("#notice").WaitForAsync(), page.Locator("#metrics").Filter(new() { HasText = "FPS" }).WaitForAsync());
        Assert.Empty(await page.Locator("#notice").InnerTextAsync());
        Assert.Contains("Oriha", await page.Locator("#name").InnerTextAsync());
        Assert.Empty(await page.Locator("#issues").InnerTextAsync());
        Assert.Equal(15, await page.Locator("#parameters input").CountAsync());
        await page.Locator("#gaze").WaitForAsync(new(){Timeout=8000});
        await page.ScreenshotAsync(new() { Path = Path.Combine(Shots, "viewer.png") });
        await page.Locator("#reset").ClickAsync();
        await page.Locator("#physics").UncheckAsync();
        await page.Locator("#gaze").ClickAsync(new() { Position = new() { X = 129, Y = 23 } });
        await page.WaitForTimeoutAsync(600);
        Assert.True(errors.Count == 0, string.Join("\n", errors));
        await Assertions.Expect(page.GetByLabel("EyeLookX", new() { Exact = true })).ToHaveValueAsync("0.5");
        await page.Locator("#reset").ClickAsync();
        var canvas = page.Locator("canvas");
        var names = new List<string>();
        async Task Capture(string name)
        {
            await page.WaitForTimeoutAsync(130);
            names.Add(name);
            await canvas.ScreenshotAsync(new() { Path = Path.Combine(Shots, name + ".png") });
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
        await page.Clock.PauseAtAsync(DateTime.UtcNow.AddSeconds(1));
        await page.Locator("#physics").CheckAsync();
        await page.Locator("#animation").SelectOptionAsync("Turn");
        await page.Locator("#play").ClickAsync();
        await page.Clock.RunForAsync(1152);
        await page.Locator("#play").ClickAsync();
        Assert.NotEqual("0.00 s", await page.Locator("#elapsed").InnerTextAsync());
        await Capture("physics");
        await page.Locator("#physics").UncheckAsync();
        await page.Locator("#reset").ClickAsync();
        await page.Locator("#play").ClickAsync();
        await page.Clock.RunForAsync(1152);
        await page.Locator("#play").ClickAsync();
        await canvas.ScreenshotAsync(new() { Path = Path.Combine(Shots, "physics-off.png") });
        await page.Clock.ResumeAsync();
        using var on = Images.Read(Path.Combine(Shots, "physics.png"));
        using var off = Images.Read(Path.Combine(Shots, "physics-off.png"));
        int changed = 0;
        for (int y = 600; y < 710; y++)
            for (int x = 320; x < 695; x++)
                if (Math.Abs(on.GetPixel(x, y).Green - off.GetPixel(x, y).Green) > 20) changed++;
        Assert.True(changed > 50, $"Pendulum changed {changed} pixels");
        Assert.Empty(errors);
        Gallery(names.Where(n => n != "look-up" && n != "look-down").ToList());
        CheckPixels();
    }

    static void CheckPixels()
    {
        using var neutral = Images.Read(Path.Combine(Shots, "neutral.png"));
        int Delta(string name, int x, int y, int w, int h)
        {
            using var pose = Images.Read(Path.Combine(Shots, name + ".png"));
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

    static void Gallery(List<string> names)
    {
        using var sheet = Images.Blank(4 * 380, 4 * 321);
        using var canvas = new SKCanvas(sheet);
        canvas.Clear(SKColors.AliceBlue);
        using var font = new SKFont(SKTypeface.Default, 16);
        using var paint = new SKPaint { Color = SKColors.DarkSlateBlue, IsAntialias = true };
        for (int i = 0; i < names.Count; i++)
        {
            using var img = Images.Read(Path.Combine(Shots, names[i] + ".png"));
            int x = i % 4 * 380, y = i / 4 * 321;
            canvas.DrawBitmap(img, new SKRect(315, 265, 695, 561), new SKRect(x, y, x + 380, y + 296));
            canvas.DrawText(names[i], x + 10, y + 314, SKTextAlign.Left, font, paint);
        }
        Images.Save(sheet, Path.Combine(Shots, "faces.png"));
    }
}
