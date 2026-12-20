using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.StaticFiles;

namespace KokoroNui;

public record ViewerPage(string Html)
{
    public bool HasGazePad => Html.Contains("id=\"gaze\"", StringComparison.Ordinal);
}

public static class Viewer
{
    public static WebApplication Create(byte[] model, int port = 5093)
    {
        string root = Environment.GetEnvironmentVariable("PAPERDOLL_VIEWER")
            ?? Path.GetFullPath("../PaperDoll.WebGL/artifacts/webgl", FindRepo());
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(Viewer).Assembly.GetName().Name,
            ContentRootPath = AppContext.BaseDirectory
        });
        builder.WebHost.UseStaticWebAssets();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        var template = File.ReadAllText(Path.Combine(root, "index.html"))
            .Replace("Load sample · Mochi", "Reload KokoroNui")
            .Replace("<head>", "<head><base href=\"/\">");
        builder.Services.AddSingleton(new ViewerPage(template[..template.LastIndexOf("</body>", StringComparison.Ordinal)]));
        var app = builder.Build();
        var types = new FileExtensionContentTypeProvider();
        types.Mappings[".mjs"] = "text/javascript";
        types.Mappings[".task"] = "application/octet-stream";
        types.Mappings[".type-symbols"] = "application/octet-stream";
        types.Mappings[".wasm"] = "application/wasm";
        app.MapStaticAssets();
        app.MapRazorComponents<HostPage>().AddInteractiveServerRenderMode();
        app.MapGet("/mochi.inp", () => Results.Bytes(model, "application/octet-stream"));
        app.UseRouting();
        app.UseAntiforgery();
        app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(root), ContentTypeProvider = types });
        return app;
    }

    public static string FindRepo()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "KokoroNui.slnx"))) return dir.FullName;
        throw new DirectoryNotFoundException("Set PAPERDOLL_VIEWER to the published WebGL directory.");
    }
}
