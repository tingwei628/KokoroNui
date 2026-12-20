using Microsoft.Playwright;
using SkiaSharp;
namespace KokoroNui.Tests;

public class ProbeTests
{
    [Fact]
    public void CoreReadsPremultipliedPng()
    {
        var model = Inp.Validate(Inp.Probe());
        Assert.Equal(2, model.Nodes.Count);
        var rgba = Assert.Single(model.Textures).Decode().Rgba;
        Assert.Equal(new byte[] { 120, 40, 20, 128 }, rgba[^4..]);
    }

    [Fact]
    public void InvalidPackagesAreRejected()
    {
        var good = Inp.Probe();
        var badMagic = (byte[])good.Clone();
        badMagic[0] = 0;
        Assert.Throws<PaperDoll.PuppetFormatException>(() => Inp.Validate(badMagic));
        Assert.Throws<PaperDoll.PuppetFormatException>(() => Inp.Validate(good[..^10]));
        Assert.Throws<InvalidDataException>(() => Inp.Encode(new
        {
            meta = new { name = "Empty test" },
            nodes = new { uuid = 1, name = "Root", type = "Node" }
        }, []));
    }

    [Fact]
    public async Task ChromeRendersProbe()
    {
        await using var host = Viewer.Create(Inp.Probe(), 0);
        await host.StartAsync();
        const string task = "vendor/face_landmarker.task";
        if (Environment.GetEnvironmentVariable("PAPERDOLL_VIEWER") is string root &&
            File.Exists(Path.Combine(root, task)))
        {
            using var client = new HttpClient { BaseAddress = new Uri(host.Urls.Single()) };
            using var response = await client.GetAsync(task);
            response.EnsureSuccessStatusCode();
            Assert.Equal("application/octet-stream", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(new FileInfo(Path.Combine(root, task)).Length, response.Content.Headers.ContentLength);
        }
        using var pw = await Playwright.CreateAsync();
        await using var browser = await pw.Chromium.LaunchAsync(new() { Channel = "chrome", Args = ["--enable-unsafe-swiftshader"] });
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1280, Height = 900 } });
        await page.GotoAsync(host.Urls.Single());
        await Assertions.Expect(page.Locator("#metrics")).ToContainTextAsync("FPS", new() { Timeout = 20000 });
        Assert.Contains("probe", await page.Locator("#name").InnerTextAsync());
        var bytes = await page.Locator("canvas").ScreenshotAsync(new() { Path = Path.Combine(Viewer.FindRepo(), "artifacts/probe.png") });
        using var png = SKBitmap.Decode(bytes);
        var top = png.GetPixel(png.Width / 2 - 70, png.Height / 2 - 70);
        Assert.Equal(new SKColor(15, 88, 95), top);
        Assert.True(png.GetPixel(png.Width / 2 + 70, png.Height / 2 + 70).Red > 200);
    }
}
